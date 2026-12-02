using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Temiang.Dal.Core;
using Temiang.Dal.Interfaces;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;
using Temiang.Avicenna.Common.Admedika;
using AdmedikaService = Temiang.Avicenna.Common.Admedika.Service;

namespace Temiang.Avicenna.Module.RADT.Admedika
{
    internal static partial class AdmedikaInpatientHelper
    {
        public static AdmedikaClaimTransaction LoadClaim(long id)
        {
            var claim = new AdmedikaClaimTransaction();
            var registration = new Registration();
            if (!claim.LoadByPrimaryKey(id) || claim.CovID != AdmedikaConstant.CoverageID.HNS ||
                !registration.LoadByPrimaryKey(claim.RegistrationNo) || registration.IsVoid == true ||
                registration.SRRegistrationType != AppConstant.RegistrationType.InPatient)
                throw new InvalidOperationException("The inpatient claim is unavailable.");
            return claim;
        }

        public static string DefaultDiagnosis(AdmedikaClaimTransaction claim)
        {
            if (!string.IsNullOrWhiteSpace(claim.DiagnosisCodeList)) return claim.DiagnosisCodeList;
            var query = new EpisodeDiagnoseQuery();
            query.Select(query.DiagnoseID);
            query.Where(query.RegistrationNo == claim.RegistrationNo, query.IsVoid == false);
            query.OrderBy(query.SequenceNo.Ascending);
            var diagnoses = query.LoadDataTable().AsEnumerable()
                .Select(row => Convert.ToString(row["DiagnoseID"]))
                .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct().ToArray();
            if (diagnoses.Length > 0) return string.Join(", ", diagnoses);

            // Inpatient assessments record working diagnoses separately from final diagnoses.
            var working = new RegistrationInfoMedicDiagnoseQuery();
            working.Select(working.DiagnoseID);
            working.Where(working.RegistrationNo == claim.RegistrationNo, working.IsVoid == false);
            working.OrderBy(working.SequenceNo.Ascending);
            return string.Join(", ", working.LoadDataTable().AsEnumerable()
                .Select(row => Convert.ToString(row["DiagnoseID"]))
                .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct());
        }

        public static FinalBillPayload BuildBill(AdmedikaClaimTransaction claim, DataTable billing,
            string diagnosis, DateTime admission, DateTime? discharge, bool final,
            string invoiceNo, DateTime? invoiceDate, string remarks, string preparedBy)
        {
            if (billing.Rows.Count == 0) throw new InvalidOperationException("No billing items are available.");
            if (admission > DateTime.Now || (discharge.HasValue &&
                (discharge < admission || discharge > DateTime.Now)))
                throw new InvalidOperationException("Check the admission and discharge dates and times.");
            if (final && (!discharge.HasValue || string.IsNullOrWhiteSpace(diagnosis)))
                throw new InvalidOperationException("Diagnosis and discharge date are required for the final bill.");
            var groups = new List<FinalBillGroup>();
            foreach (var group in billing.AsEnumerable().GroupBy(row => Convert.ToString(row["GroupCode"])))
            {
                if (string.IsNullOrWhiteSpace(group.Key))
                    throw new InvalidOperationException("A billing item group is missing.");
                var items = new List<FinalBillItem>();
                foreach (var row in group)
                {
                    var gross = AdmedikaInpatientBillingProvider.Amount(row, "GrossAmount");
                    var discount = AdmedikaInpatientBillingProvider.Amount(row, "DiscountAmount");
                    var qty = AdmedikaInpatientBillingProvider.Amount(row, "Quantity");
                    if (gross < 0 || discount < 0 || discount > gross || qty < 0 || qty > 999)
                        throw new InvalidOperationException("Billing contains corrections, returns, or amounts that require reconciliation before submission.");
                    items.Add(new FinalBillItem
                    {
                        Code = Convert.ToString(row["ItemID"]), Name = Convert.ToString(row["ItemName"]),
                        DateIssue = Convert.ToDateTime(row["IssueDate"]).ToString("ddMMyyyy"),
                        Qty = qty.ToString(CultureInfo.InvariantCulture),
                        TotPrice = gross.ToString(CultureInfo.InvariantCulture),
                        Discount = (gross == 0 ? 0 : discount * 100 / gross).ToString(CultureInfo.InvariantCulture),
                        NonMedicalFlag = "N", BenID = string.Empty
                    });
                }
                groups.Add(new FinalBillGroup
                {
                    GroupCode = group.Key, GroupName = Convert.ToString(group.First()["GroupName"]),
                    ItemList = items.ToArray()
                });
            }
            return new FinalBillPayload
            {
                CardNo = claim.CardNo, ClID = claim.ClID, ProviderTransID = claim.RegistrationNo,
                DiagnosisCodeList = diagnosis, FinalFlag = final ? "Y" : "N",
                DateAdmission = admission.ToString("ddMMyyyy HHmmss"),
                DateDischarge = discharge.HasValue ? discharge.Value.ToString("ddMMyyyy HHmmss") : null,
                InvoiceNo = invoiceNo, InvoiceDate = invoiceDate.HasValue ? invoiceDate.Value.ToString("ddMMyyyy") : null,
                PreparedBy = preparedBy, Remarks = remarks,
                ItemizedBill = groups.ToArray(), TotItems = billing.Rows.Count.ToString(CultureInfo.InvariantCulture),
                TotAmountDue = billing.AsEnumerable().Sum(row => AdmedikaInpatientBillingProvider.Amount(row, "GrossAmount"))
                    .ToString(CultureInfo.InvariantCulture)
            };
        }

        public static AssessmentResult SendBill(long claimId, FinalBillPayload bill)
        {
            var claim = LoadClaim(claimId);
            if (claim.IsClosed == true || claim.ClStatus == AdmedikaConstant.ClaimStatusID.ValidClaims)
                throw new InvalidOperationException("The claim is already completed.");
            if (new[] { "22", "34", "36", "38", "44", "47" }.Contains(claim.ClStatus))
                throw new InvalidOperationException("The claim status requires assessment or document review before bill submission.");
            if (bill.ClID != claim.ClID || bill.CardNo != claim.CardNo)
                throw new InvalidOperationException("Claim details have changed. Reload the page.");
            var history = AdmedikaInpatientSubmissionStore.History(claimId);
            if (history.AsEnumerable().Any(row => Convert.ToString(row["FinalFlag"]) == "Y" &&
                Convert.ToString(row["SubmissionStatus"]) == "Succeeded"))
                throw new InvalidOperationException("The final bill has already been accepted. Check the assessment result.");
            var service = new AdmedikaService();
            if (!string.IsNullOrWhiteSpace(bill.DiagnosisCodeList))
            {
                var exclusion = service.CheckIcdExclusion(claim.CardNo, claim.CovID, bill.DiagnosisCodeList);
                if (!Successful(exclusion))
                    return new AssessmentResult { Message = exclusion.TechnicalError ?? exclusion.ErrorDesc ?? exclusion.StatusMsg };
            }
            var id = AdmedikaInpatientSubmissionStore.Begin(claimId, AdmedikaConstant.ServiceID.FinalBill,
                bill.FinalFlag, JsonConvert.SerializeObject(bill));
            var response = service.FinalBill(bill);
            var matches = Successful(response) && response.ClID == claim.ClID;
            using (var transaction = new esTransactionScope())
            {
                AdmedikaInpatientSubmissionStore.Complete(id, response, SubmissionStatus(response, matches), null);
                if (matches)
                {
                    claim.ClStatus = response.ClStatus;
                    claim.ClDesc = response.ClDesc;
                    claim.DiagnosisCodeList = bill.DiagnosisCodeList;
                    claim.ServiceID = AdmedikaConstant.ServiceID.FinalBill;
                    claim.Save();
                }
                transaction.Complete();
            }
            return new AssessmentResult
            {
                Succeeded = matches,
                RequiresReview = matches && bill.FinalFlag == "Y" && response.ClStatus == "08",
                Message = matches ? string.Format("{0} Claim status {1} — {2}.{3}",
                    bill.FinalFlag == "Y" ? "AdMedika accepted the final bill." : "AdMedika accepted the interim bill.",
                    response.ClStatus, response.ClDesc,
                    bill.FinalFlag == "Y" && response.ClStatus == "08"
                        ? " The claim status does not yet meet the Discharge IP requirement. Check the status again or contact AdMedika."
                        : bill.FinalFlag == "Y" ? " Awaiting assessment results." : string.Empty)
                    : response.TechnicalError ?? response.ErrorDesc ?? "Check the submission history and claim status."
            };
        }
    }
}

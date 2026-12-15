using System;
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
        internal sealed class AssessmentResult
        {
            public string Message { get; set; }
            public string FormFUrl { get; set; }
            public bool Succeeded { get; set; }
            public bool RequiresReview { get; set; }
        }

        public static AssessmentResult CheckAssessment(long claimTransactionId, bool discharge)
        {
            var claim = new AdmedikaClaimTransaction();
            var registration = new Registration();
            if (!claim.LoadByPrimaryKey(claimTransactionId) ||
                claim.CovID != AdmedikaConstant.CoverageID.HNS ||
                !registration.LoadByPrimaryKey(claim.RegistrationNo) || registration.IsVoid == true ||
                registration.SRRegistrationType != AppConstant.RegistrationType.InPatient)
                return new AssessmentResult { Message = "The inpatient claim is unavailable." };

            var service = new AdmedikaService();
            if (discharge)
            {
                var id = AdmedikaInpatientSubmissionStore.Begin(claimTransactionId,
                    AdmedikaConstant.ServiceID.DischargeIp, null,
                    JsonConvert.SerializeObject(new { cardNo = claim.CardNo, clID = claim.ClID }));
                var response = service.DischargeIp(claim.CardNo, claim.ClID);
                var matches = Successful(response) && response.ClID == claim.ClID;
                using (var transaction = new esTransactionScope())
                {
                    AdmedikaInpatientSubmissionStore.Complete(id, response,
                        SubmissionStatus(response, matches), matches ? response.FormFLink : null);
                    if (matches)
                    {
                        claim.ClStatus = response.ClStatus;
                        claim.ClDesc = response.ClDesc;
                        claim.ServiceID = AdmedikaConstant.ServiceID.DischargeIp;
                        claim.TotAmtIncurred = ParseAmount(response.TotAmtIncurred);
                        claim.TotAmtApproved = ParseAmount(response.TotAmtApproved);
                        claim.TotAmtNotApproved = ParseAmount(response.TotAmtNotApproved);
                        claim.IsClosed = response.ClStatus == AdmedikaConstant.ClaimStatusID.ValidClaims;
                        if (claim.IsClosed == true) claim.DischargeDateTime = DateTime.Now;
                        claim.Save();
                    }
                    transaction.Complete();
                }
                return BuildResult(claim.ClID, response, response.ClID, response.StatusText,
                    response.ClStatus, response.ClDesc, response.TotAmtApproved,
                    response.TotAmtNotApproved, response.FormFLink);
            }

            var assessment = service.PreAssessmentStatus(claim.CardNo, claim.ClID);
            var assessmentMatches = Successful(assessment) && assessment.ClID == claim.ClID;
            using (var transaction = new esTransactionScope())
            {
                AdmedikaInpatientSubmissionStore.RecordAssessment(claimTransactionId,
                    JsonConvert.SerializeObject(new { cardNo = claim.CardNo, clID = claim.ClID }),
                    assessment, SubmissionStatus(assessment, assessmentMatches),
                    assessmentMatches ? assessment.FormFLink : null);
                if (assessmentMatches && !string.IsNullOrWhiteSpace(assessment.ClStatus) &&
                    claim.IsClosed != true && claim.ClStatus != AdmedikaConstant.ClaimStatusID.ValidClaims)
                {
                    claim.ClStatus = assessment.ClStatus;
                    claim.ClDesc = assessment.ClDesc;
                    claim.ServiceID = AdmedikaConstant.ServiceID.PreAssessmentStatus;
                    claim.TotAmtIncurred = ParseAmount(assessment.TotAmtIncurred);
                    claim.TotAmtApproved = ParseAmount(assessment.TotAmtApproved);
                    claim.TotAmtNotApproved = ParseAmount(assessment.TotAmtNotApproved);
                    claim.Save();
                }
                transaction.Complete();
            }
            return BuildResult(claim.ClID, assessment, assessment.ClID, assessment.StatusText,
                assessment.ClStatus, assessment.ClDesc, assessment.TotAmtApproved,
                assessment.TotAmtNotApproved, assessment.FormFLink);
        }

        private static decimal? ParseAmount(string value)
        {
            decimal amount;
            return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount)
                ? amount : (decimal?)null;
        }

        private static bool Successful(AdmedikaResponse response)
        {
            return response.IsSuccess && string.IsNullOrEmpty(response.ErrorCode) &&
                string.IsNullOrEmpty(response.TechnicalError);
        }

        private static string SubmissionStatus(AdmedikaResponse response, bool matches)
        {
            if (!string.IsNullOrEmpty(response.TechnicalError) || response.ErrorCode == "1990" ||
                (Successful(response) && !matches)) return "Unknown";
            return matches ? "Succeeded" : "Rejected";
        }

        private static AssessmentResult BuildResult(string claimId, AdmedikaResponse response,
            string responseId, string statusText, string status, string description,
            string approved, string excess, string formFUrl)
        {
            if (!response.IsSuccess || !string.IsNullOrEmpty(response.ErrorCode) ||
                !string.IsNullOrEmpty(response.TechnicalError))
                return new AssessmentResult
                {
                    Message = response.TechnicalError ?? response.ErrorDesc ?? response.StatusMsg
                };

            if (string.IsNullOrWhiteSpace(responseId) || responseId != claimId)
                return new AssessmentResult { Message = "The claim ID in the AdMedika response does not match." };

            var result = new AssessmentResult
            {
                Succeeded = true,
                RequiresReview = status == AdmedikaConstant.ClaimStatusID.EligibilityApproved,
                Message = string.Format("{0} | Status: {1} {2} | Approved: {3} | Patient excess: {4}",
                    statusText, status, description, approved, excess)
            };
            Uri uri;
            if (Uri.TryCreate(formFUrl, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps)
                result.FormFUrl = uri.AbsoluteUri;
            return result;
        }
    }
}

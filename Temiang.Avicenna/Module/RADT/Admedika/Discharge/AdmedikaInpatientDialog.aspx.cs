using System;
using System.Data;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using Newtonsoft.Json;
using Telerik.Web.UI;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;
using Temiang.Avicenna.Common.Admedika;

namespace Temiang.Avicenna.Module.RADT.Admedika
{
    public class AdmedikaInpatientDialog : BasePageDialog
    {
        protected Label lblMessage, lblClaim, lblHistoryInfo;
        protected RadTextBox txtDiagnosis, txtInvoice, txtRemarks;
        protected RadDateTimePicker dtAdmission, dtDischarge;
        protected RadDatePicker dtInvoice;
        protected RadGrid grdBilling, grdHistory;
        protected Button btnRefresh, btnInterim, btnFinal, btnAssessment, btnDischarge;
        protected HyperLink lnkFormF, lnkMonitoring, lnkDocuments;
        private bool _claimUnavailable;

        private long ClaimId
        {
            get { return Convert.ToInt64(Request.QueryString["id"], CultureInfo.InvariantCulture); }
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            ProgramID = AppConstant.Program.AdmedikaDischargeIp;
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (!_claimUnavailable)
            {
                try
                {
                    var claim = AdmedikaInpatientHelper.LoadClaim(ClaimId);
                    var closed = claim.IsClosed == true || claim.ClStatus == "40";
                    var viewingHistory = Equals(ViewState["ViewingHistory"], true);
                    lblHistoryInfo.Visible = viewingHistory;
                    btnRefresh.Text = viewingHistory ? "Back to Current Billing" : "Refresh Billing";
                    var finalReceived = new[] { "22", "34", "36", "44", "47" }.Contains(claim.ClStatus);
                    btnFinal.Enabled = !closed && !viewingHistory && !finalReceived;
                    btnInterim.Enabled = btnFinal.Enabled && claim.ClStatus != "38";
                    txtDiagnosis.ReadOnly = txtInvoice.ReadOnly = txtRemarks.ReadOnly = closed || viewingHistory;
                    dtAdmission.Enabled = dtDischarge.Enabled = dtInvoice.Enabled = !closed && !viewingHistory;
                    grdBilling.Enabled = !closed && !viewingHistory;
                    btnRefresh.Enabled = !closed;
                    lblClaim.Text = Server.HtmlEncode(string.Format("{0} | {1} | Claim {2} | {3} {4}",
                        claim.RegistrationNo, claim.PatientName, claim.ClID, claim.ClStatus, claim.ClDesc));
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                    btnInterim.Enabled = btnFinal.Enabled = btnAssessment.Enabled = btnDischarge.Enabled = false;
                }
            }
            lblMessage.Visible = !string.IsNullOrWhiteSpace(lblMessage.Text);
            if (lblMessage.Visible)
                System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "showInpatientMessage",
                    "document.getElementById('" + lblMessage.ClientID + "').scrollIntoView({block:'nearest'});", true);
            else if (lblHistoryInfo.Visible)
                System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "showInpatientHistory",
                    "document.getElementById('" + lblHistoryInfo.ClientID + "').scrollIntoView({block:'nearest'});", true);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            ButtonOk.Visible = false;
            ButtonCancel.Text = "Close";
            ButtonCancel.OnClientClick = "closeInpatient();return false;";
            try
            {
                var claim = AdmedikaInpatientHelper.LoadClaim(ClaimId);
                var closed = claim.IsClosed == true || claim.ClStatus == "40";
                btnInterim.Enabled = btnFinal.Enabled = !closed && !Equals(ViewState["ViewingHistory"], true);
                lnkMonitoring.NavigateUrl = "../DailyMonitoring/AdmedikaDailyMonitoringDetail.aspx?id=" + ClaimId;
                lnkDocuments.NavigateUrl = "../Edocs/AdmedikaEdocsDetail.aspx?id=" + ClaimId;
                if (IsPostBack) return;
                var registration = new Registration();
                registration.LoadByPrimaryKey(claim.RegistrationNo);
                lblClaim.Text = Server.HtmlEncode(string.Format("{0} | {1} | Claim {2} | {3} {4}",
                    claim.RegistrationNo, claim.PatientName, claim.ClID, claim.ClStatus, claim.ClDesc));
                txtDiagnosis.Text = AdmedikaInpatientHelper.DefaultDiagnosis(claim);
                dtAdmission.SelectedDate = WithTime(registration.RegistrationDate, registration.RegistrationTime);
                dtDischarge.SelectedDate = WithTime(registration.DischargeDate, registration.DischargeTime);
                ViewState["Billing"] = AdmedikaInpatientBillingProvider.Load(claim.RegistrationNo);
                var history = AdmedikaInpatientSubmissionStore.History(ClaimId);
                var formF = history.AsEnumerable().Where(row => Convert.ToString(row["SubmissionStatus"]) == "Succeeded")
                    .Select(row => Convert.ToString(row["FormFUrl"]))
                    .FirstOrDefault(url => !string.IsNullOrWhiteSpace(url));
                Uri uri;
                if (Uri.TryCreate(formF, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps)
                {
                    lnkFormF.NavigateUrl = uri.AbsoluteUri;
                    lnkFormF.Visible = true;
                }
                if (closed)
                {
                    var billId = AdmedikaInpatientSubmissionStore.LatestBillId(ClaimId);
                    if (billId > 0) ShowBillSnapshot(billId);
                    else lblMessage.Text = "Current billing is displayed. Previous submission details are unavailable.";
                }
            }
            catch (Exception ex)
            {
                _claimUnavailable = true;
                ShowError(ex);
                btnInterim.Enabled = btnFinal.Enabled = btnAssessment.Enabled = btnDischarge.Enabled = false;
            }
        }

        private static DateTime? WithTime(DateTime? date, string time)
        {
            TimeSpan value;
            return date.HasValue ? date.Value.Date.Add(TimeSpan.TryParse(time, out value) ? value : TimeSpan.Zero)
                : (DateTime?)null;
        }

        protected void Billing_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            var billing = ViewState["Billing"] as DataTable;
            grdBilling.DataSource = billing;
        }

        protected void History_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            try { grdHistory.DataSource = AdmedikaInpatientSubmissionStore.History(ClaimId); }
            catch (Exception ex) { ShowError(ex); }
        }

        protected void Refresh_Click(object sender, EventArgs e)
        {
            try
            {
                var claim = AdmedikaInpatientHelper.LoadClaim(ClaimId);
                if (Equals(ViewState["ViewingHistory"], true))
                {
                    var registration = new Registration();
                    registration.LoadByPrimaryKey(claim.RegistrationNo);
                    txtDiagnosis.Text = AdmedikaInpatientHelper.DefaultDiagnosis(claim);
                    dtAdmission.SelectedDate = WithTime(registration.RegistrationDate, registration.RegistrationTime);
                    dtDischarge.SelectedDate = WithTime(registration.DischargeDate, registration.DischargeTime);
                    txtInvoice.Text = txtRemarks.Text = string.Empty;
                    dtInvoice.SelectedDate = null;
                }
                CaptureNonMedical();
                ViewState["ViewingHistory"] = false;
                btnInterim.Enabled = btnFinal.Enabled = claim.IsClosed != true && claim.ClStatus != "40";
                ViewState["Billing"] = AdmedikaInpatientBillingProvider.Load(claim.RegistrationNo);
                grdBilling.Rebind();
                grdHistory.Rebind();
            }
            catch (Exception ex) { ShowError(ex); }
        }

        protected void Interim_Click(object sender, EventArgs e) { SendBill(false); }
        protected void Final_Click(object sender, EventArgs e) { SendBill(true); }

        private static string RowKey(DataRow row)
        {
            return Convert.ToString(row["SourceType"]) + "|" + Convert.ToString(row["TransactionNo"]) + "|" +
                Convert.ToString(row["SequenceNo"]);
        }

        private void CaptureNonMedical()
        {
            var selections = new Dictionary<string, bool>();
            foreach (GridDataItem row in grdBilling.MasterTableView.Items)
                selections[Convert.ToString(row.GetDataKeyValue("SourceType")) + "|" +
                    Convert.ToString(row.GetDataKeyValue("TransactionNo")) + "|" +
                    Convert.ToString(row.GetDataKeyValue("SequenceNo"))] =
                    ((CheckBox)row.FindControl("chkNonMedical")).Checked;
            ViewState["NonMedical"] = selections;
        }

        protected bool IsNonMedical(object dataItem)
        {
            var row = (DataRowView)dataItem;
            var selections = ViewState["NonMedical"] as Dictionary<string, bool>;
            bool selected;
            return selections != null && selections.TryGetValue(RowKey(row.Row), out selected) && selected;
        }

        protected void History_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName != "ViewBill") return;
            var row = e.Item as GridDataItem;
            if (row == null || Convert.ToString(row.GetDataKeyValue("ServiceID")) != "FINAL_BILL") return;
            ShowBillSnapshot(Convert.ToInt64(row.GetDataKeyValue("AdmedikaInpatientSubmissionID")));
        }

        private void ShowBillSnapshot(long submissionId)
        {
            try
            {
                AdmedikaInpatientHelper.LoadClaim(ClaimId);
                var json = AdmedikaInpatientSubmissionStore.BillRequest(ClaimId, submissionId);
                var bill = JsonConvert.DeserializeObject<FinalBillPayload>(json);
                if (bill == null) throw new InvalidOperationException("Submission details are unavailable.");
                txtDiagnosis.Text = bill.DiagnosisCodeList;
                txtInvoice.Text = bill.InvoiceNo;
                txtRemarks.Text = bill.Remarks;
                dtAdmission.SelectedDate = ParseDate(bill.DateAdmission, "ddMMyyyy HHmmss");
                dtDischarge.SelectedDate = ParseDate(bill.DateDischarge, "ddMMyyyy HHmmss");
                dtInvoice.SelectedDate = ParseDate(bill.InvoiceDate, "ddMMyyyy");
                var table = ((DataTable)ViewState["Billing"]).Clone();
                var selections = new Dictionary<string, bool>();
                var sequence = 0;
                foreach (var group in bill.ItemizedBill)
                foreach (var item in group.ItemList)
                {
                    var detail = table.NewRow();
                    detail["SourceType"] = "HISTORY";
                    detail["TransactionNo"] = submissionId.ToString(CultureInfo.InvariantCulture);
                    detail["SequenceNo"] = (++sequence).ToString(CultureInfo.InvariantCulture);
                    detail["GroupCode"] = group.GroupCode;
                    detail["GroupName"] = group.GroupName;
                    detail["ItemID"] = item.Code;
                    detail["ItemName"] = item.Name;
                    detail["IssueDate"] = (object)ParseDate(item.DateIssue, "ddMMyyyy") ?? DBNull.Value;
                    detail["Quantity"] = decimal.Parse(item.Qty, CultureInfo.InvariantCulture);
                    var gross = decimal.Parse(item.TotPrice, CultureInfo.InvariantCulture);
                    var quantity = (decimal)detail["Quantity"];
                    detail["UnitPrice"] = quantity == 0 ? 0 : gross / quantity;
                    var discount = decimal.Parse(item.Discount, CultureInfo.InvariantCulture) * gross / 100;
                    detail["GrossAmount"] = gross;
                    detail["DiscountAmount"] = discount;
                    detail["NetAmount"] = gross - discount;
                    table.Rows.Add(detail);
                    selections[RowKey(detail)] = item.NonMedicalFlag == "Y";
                }
                ViewState["Billing"] = table;
                ViewState["NonMedical"] = selections;
                ViewState["ViewingHistory"] = true;
                btnInterim.Enabled = btnFinal.Enabled = false;
                grdBilling.Rebind();
                var submission = AdmedikaInpatientSubmissionStore.History(ClaimId).AsEnumerable()
                    .FirstOrDefault(value => Convert.ToInt64(value["AdmedikaInpatientSubmissionID"]) == submissionId);
                var sentAt = submission == null ? string.Empty
                    : Convert.ToDateTime(submission["CreatedDateTime"]).ToString("dd/MM/yyyy HH:mm");
                lblHistoryInfo.Text = Server.HtmlEncode(string.Format("Submission details {0} — {1}",
                    sentAt, bill.FinalFlag == "Y" ? "Final Bill" : "Interim Bill"));
                lblMessage.Text = string.Empty;
            }
            catch (Exception ex) { ShowError(ex); }
        }

        private static DateTime? ParseDate(string value, string format)
        {
            DateTime date;
            return DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                ? date : (DateTime?)null;
        }

        private void SendBill(bool final)
        {
            try
            {
                if (Equals(ViewState["ViewingHistory"], true))
                    throw new InvalidOperationException("Click Refresh Billing to load current billing.");
                var claim = AdmedikaInpatientHelper.LoadClaim(ClaimId);
                var current = AdmedikaInpatientBillingProvider.Load(claim.RegistrationNo);
                var previous = ViewState["Billing"] as DataTable;
                if (previous == null || JsonConvert.SerializeObject(current) != JsonConvert.SerializeObject(previous))
                {
                    CaptureNonMedical();
                    ViewState["Billing"] = current;
                    grdBilling.Rebind();
                    lblMessage.Text = "Billing has changed. Review the updated details before submitting again.";
                    SetMessageStyle(false, true);
                    return;
                }
                if (!dtAdmission.SelectedDate.HasValue)
                    throw new InvalidOperationException("Admission date and time are required.");
                var bill = AdmedikaInpatientHelper.BuildBill(claim, current, txtDiagnosis.Text.Trim(),
                    dtAdmission.SelectedDate.Value, dtDischarge.SelectedDate, final, txtInvoice.Text.Trim(),
                    dtInvoice.SelectedDate, txtRemarks.Text.Trim(), AppSession.UserLogin.UserID);
                foreach (GridDataItem gridRow in grdBilling.MasterTableView.Items)
                {
                    var source = current.AsEnumerable().First(row =>
                        Convert.ToString(row["SourceType"]) == Convert.ToString(gridRow.GetDataKeyValue("SourceType")) &&
                        Convert.ToString(row["TransactionNo"]) == Convert.ToString(gridRow.GetDataKeyValue("TransactionNo")) &&
                        Convert.ToString(row["SequenceNo"]) == Convert.ToString(gridRow.GetDataKeyValue("SequenceNo")));
                    var group = bill.ItemizedBill.First(value => value.GroupCode == Convert.ToString(source["GroupCode"]));
                    var index = current.AsEnumerable().Where(row => Convert.ToString(row["GroupCode"]) == group.GroupCode)
                        .ToList().IndexOf(source);
                    group.ItemList[index].NonMedicalFlag = ((CheckBox)gridRow.FindControl("chkNonMedical")).Checked ? "Y" : "N";
                }
                ShowResult(AdmedikaInpatientHelper.SendBill(ClaimId, bill));
            }
            catch (Exception ex) { ShowError(ex); }
        }

        protected void Assessment_Click(object sender, EventArgs e) { CheckAssessment(false); }
        protected void Discharge_Click(object sender, EventArgs e) { CheckAssessment(true); }

        private void CheckAssessment(bool discharge)
        {
            try { ShowResult(AdmedikaInpatientHelper.CheckAssessment(ClaimId, discharge)); }
            catch (Exception ex) { ShowError(ex); }
        }

        private void ShowResult(AdmedikaInpatientHelper.AssessmentResult result)
        {
            lblMessage.Text = Server.HtmlEncode(result.Message);
            SetMessageStyle(result.Succeeded, result.RequiresReview);
            lnkFormF.NavigateUrl = result.FormFUrl ?? string.Empty;
            lnkFormF.Visible = !string.IsNullOrEmpty(result.FormFUrl);
            grdHistory.Rebind();
        }

        private void ShowError(Exception ex)
        {
            SetMessageStyle(false, false);
            lblMessage.Text = Server.HtmlEncode(ex is InvalidOperationException ? ex.Message
                : "The operation could not be completed. Check the connection and inpatient submission history setup.");
        }

        private void SetMessageStyle(bool success, bool warning)
        {
            lblMessage.Style["border"] = warning ? "1px solid #faebcc"
                : success ? "1px solid #b7d7bd" : "1px solid #ebccd1";
            lblMessage.Style["background-color"] = warning ? "#fcf8e3" : success ? "#edf7ef" : "#fdf0ef";
            lblMessage.Style["color"] = warning ? "#8a6d3b" : success ? "#286238" : "#a94442";
        }
    }
}

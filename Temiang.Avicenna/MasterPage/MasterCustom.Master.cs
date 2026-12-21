using System;
using System.Data;
using Temiang.Avicenna.Common;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.BusinessObject.Common;
using Newtonsoft.Json;

namespace Temiang.Avicenna.MasterPage
{
    public partial class MasterCustom : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack &&
                Session["ShowMdsValidationPopup"] != null &&
                Convert.ToBoolean(Session["ShowMdsValidationPopup"]))
            {
                try
                {
                    int count = GetMdsValidationCount();

                    if (count > 0)
                    {
                        lblMdsNotificationCount.Text = count.ToString();

                        pnlMdsNotification.Style["display"] = "flex";
                    }
                }
                finally
                {
                    // Notifikasi hanya diperiksa sekali setelah login
                    Session.Remove("ShowMdsValidationPopup");
                }
            }
        }

        private int GetMdsValidationCount()
        {
            var paramedicID = AppSession.UserLogin.ParamedicID;

            if (string.IsNullOrEmpty(paramedicID))
                return 0;

            var qr = new RegistrationQuery("r");
            var mdsCmx = new MedicalDischargeSummaryCmxQuery("mdsCmx");

            qr.Select(qr.RegistrationNo);

            qr.InnerJoin(mdsCmx)
                .On(qr.RegistrationNo == mdsCmx.RegistrationNo);

            qr.Where(
                qr.IsClosed == false,
                qr.IsVoid == false,
                mdsCmx.IsNeedDPJPValidation == true
            );

            DataTable tbl = qr.LoadDataTable();

            int count = 0;

            foreach (DataRow row in tbl.Rows)
            {
                string registrationNo = row["RegistrationNo"].ToString();

                if (ParamedicTeam.IsParamedicTeamStatusDpjp(
                    registrationNo,
                    paramedicID))
                {
                    count++;
                }
            }

            return count;
        }

        protected void fw_RadNotification_CallbackUpdate(
            object sender,
            Telerik.Web.UI.RadNotificationEventArgs e)
        {
            var ws = new WebService.NotificationService();

            var response = JsonConvert.DeserializeObject
                <WebService.NotificationServiceResponse>(
                    ws.GetDeceasedPatientContent(string.Empty)
                );

            if (response.Status == "1")
            {
                var img = Helper.UrlRoot() + "/Images/black-ribbon.png";

                litNotification.Text = response.Value.Replace("@", img);
            }
        }
    }
}
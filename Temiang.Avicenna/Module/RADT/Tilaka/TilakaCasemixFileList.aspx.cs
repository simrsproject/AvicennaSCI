using System;
using System.Data;
using Telerik.Web.UI;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Module.RADT.Tilaka
{
    public partial class TilakaCasemixFileList : BasePageList
    {
        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            ProgramID = AppConstant.Program.TilakaCasemixFile;
            UrlPageSearch = "TilakaCasemixFileList.aspx";
            UrlPageDetail = "TilakaSigningDetail.aspx";
        }

        protected override void OnLoadComplete(EventArgs e)
        {
            base.OnLoadComplete(e);

            ToolBarMenuAdd.Visible = false;
            ToolBarMenuEdit.Visible = false;
            ToolBarMenuSearch.Visible = false;
            ToolBarMenuView.Visible = false;
        }

        protected void btnFilter_Click(object sender, System.Web.UI.ImageClickEventArgs e)
        {
            grdList.Rebind();
        }

        protected void grdList_NeedDataSource(object source, GridNeedDataSourceEventArgs e)
        {
            grdList.DataSource = GetList();
        }

        protected void grdList_ItemCommand(object source, GridCommandEventArgs e)
        {
            if (e.CommandName == "status")
            {
                var requestId = Convert.ToString(e.CommandArgument);
                if (!string.IsNullOrWhiteSpace(requestId))
                    Response.Redirect("TilakaSigningDetail.aspx?id=" + Server.UrlEncode(requestId));
                return;
            }

            if (e.CommandName == "delete")
            {
                DeleteCasemixFile(Convert.ToString(e.CommandArgument));
                grdList.Rebind();
                return;
            }

            if (e.CommandName != "process") return;

            long id;
            if (!long.TryParse(Convert.ToString(e.CommandArgument), out id)) return;

            lblMessage.Text = string.Empty;

            string guardMessage;
            if (!CanProcessCasemixFile(id, out guardMessage))
            {
                lblMessage.Text = TilakaAlertHtml.Error(guardMessage);
                grdList.Rebind();
                return;
            }

            var result = ProcessSignature(id);
            if (result.IsSuccess)
            {
                var requestId = result.Record == null
                    ? string.Empty
                    : Convert.ToString(result.Record.RequestID);

                lblMessage.Text = TilakaAlertHtml.Success(
                    string.IsNullOrWhiteSpace(requestId)
                        ? "Request signature berhasil dibuat. Gunakan tombol Status untuk melihat detail dan auth."
                        : "Request signature berhasil dibuat dengan ID : "
                          + Server.HtmlEncode(requestId)
                          + ". Gunakan tombol Status untuk melihat detail dan auth.");
            }
            else
            {
                lblMessage.Text = TilakaAlertHtml.Error(string.IsNullOrWhiteSpace(result.Message)
                    ? "Gagal memproses tanda tangan."
                    : result.Message);
            }

            grdList.Rebind();
        }

        private void DeleteCasemixFile(string commandArgument)
        {
            long id;
            if (!long.TryParse(commandArgument, out id)) return;

            var repository = new TilakaCasemixFileRepository();
            var record = repository.FindByID(id);
            if (record == null) return;

            if (!TilakaCasemixFileRules.CanDelete(HasQuickSignRequest(id)))
            {
                lblMessage.Text = TilakaAlertHtml.Error("File Casemix yang sudah diproses tidak dapat dihapus.");
                return;
            }

            try
            {
                repository.SoftDelete(id, AppSession.UserLogin.UserID);
                lblMessage.Text = TilakaAlertHtml.Success("File Casemix berhasil dihapus.");
            }
            catch (Exception ex)
            {
                lblMessage.Text = TilakaAlertHtml.Error(ex.Message);
            }
        }

        private static bool HasQuickSignRequest(long casemixFileId)
        {
            var query = new TilakaQuickSignRequestQuery();
            query.Where(query.CasemixFileID == casemixFileId);
            query.es.Top = 1;

            return new TilakaQuickSignRequest().Load(query);
        }

        private static string GetLatestRequestStatus(long casemixFileId)
        {
            var query = new TilakaQuickSignRequestQuery();
            query.Where(query.CasemixFileID == casemixFileId);
            query.es.Top = 1;
            query.OrderBy(query.QuickSignRequestID.Descending);

            var request = new TilakaQuickSignRequest();
            return request.Load(query) ? request.Status : null;
        }

        private static bool CanProcessCasemixFile(long casemixFileId, out string message)
        {
            message = null;

            var casemix = new TilakaCasemixFile();
            if (!casemix.LoadByPrimaryKey(casemixFileId))
            {
                message = "File Casemix tidak ditemukan.";
                return false;
            }

            var paramedic = new Paramedic();
            if (!paramedic.LoadByPrimaryKey(casemix.ParamedicID)
                || paramedic.IsUsingESignature != true)
            {
                message = "Dokter tidak menggunakan tanda tangan elektronik.";
                return false;
            }

            var status = GetLatestRequestStatus(casemixFileId);
            if (!TilakaCasemixFileRules.CanProcess(true, status))
            {
                message = "File Casemix sedang diproses atau sudah selesai.";
                return false;
            }

            return true;
        }

        protected static bool HasSignedFile(object downloadPath, object requestId)
        {
            return !string.IsNullOrWhiteSpace(Convert.ToString(downloadPath))
                   && !string.IsNullOrWhiteSpace(Convert.ToString(requestId));
        }

        protected static string GetSignedFileUrl(object requestId)
        {
            var id = Convert.ToString(requestId);
            return string.IsNullOrWhiteSpace(id)
                ? string.Empty
                : "TilakaSignedFileHandler.ashx?id=" + Uri.EscapeDataString(id);
        }

        protected static string GetParamedicDisplay(object paramedicId, object paramedicName)
        {
            var id = Convert.ToString(paramedicId);
            var name = Convert.ToString(paramedicName);

            if (string.IsNullOrWhiteSpace(id)) return name;
            if (string.IsNullOrWhiteSpace(name)) return id;

            return id + " - " + name;
        }

        protected string GetCasemixDetailUrl(object registrationNo)
        {
            var regNo = Convert.ToString(registrationNo);
            if (string.IsNullOrWhiteSpace(regNo))
                return string.Empty;

            return ResolveUrl("~/Module/RADT/Bpjs/Casemix/CasemixDetail.aspx")
                + "?md=new&regno=" + regNo
                + "&appst=&tab=pgDocument";
        }

        private TilakaQuickSignSubmitResult ProcessSignature(long casemixFileId)
        {
            try
            {
                var config = new TilakaConfig();
                if (!config.IsQuickSignConfigured)
                    return new TilakaQuickSignSubmitResult
                    {
                        IsSuccess = false,
                        Message = "Quick Sign belum dikonfigurasi (TilakaLiteBaseUrl kosong)."
                    };

                var service = TilakaQuickSignServiceFactory.Create(config);
                var requestService = new TilakaQuickSignRequestService(
                    service,
                    config,
                    new TilakaQuickSignRepository(),
                    new TilakaCasemixFileRepository(),
                    new TilakaTemplateSignFileRepository(),
                    new TilakaRegistrationRepository(),
                    new TilakaUserProfileProvider(),
                    new TilakaCasemixFileReader(AppSession.Parameter.ApplicationDocumentFolder));

                return requestService.Submit(casemixFileId, null, null, null, null,
                    AppSession.UserLogin.UserID);
            }
            catch (Exception ex)
            {
                return new TilakaQuickSignSubmitResult { IsSuccess = false, Message = ex.Message };
            }
        }

        private DataTable GetList()
        {
            var query = new TilakaCasemixFileQuery("a");
            var paramedic = new ParamedicQuery("b");
            query.LeftJoin(paramedic).On(query.ParamedicID == paramedic.ParamedicID);
            query.Select(query,
                paramedic.ParamedicName,
                paramedic.IsUsingESignature);
            query.Where(query.IsVoid == false, query.IsDeleted == false);

            if (!string.IsNullOrWhiteSpace(txtRegistrationNo.Text))
                query.Where(query.RegistrationNo.Like("%" + txtRegistrationNo.Text.Trim() + "%"));

            if (!string.IsNullOrWhiteSpace(txtFileName.Text))
                query.Where(query.FileName.Like("%" + txtFileName.Text.Trim() + "%"));

            var doctorKeyword = txtParamedicID.Text.Trim();
            if (!string.IsNullOrWhiteSpace(doctorKeyword))
            {
                var keyword = "%" + doctorKeyword + "%";
                query.Where(query.Or(
                    query.ParamedicID.Like(keyword),
                    paramedic.ParamedicName.Like(keyword)));
            }

            query.es.Top = AppSession.Parameter.MaxResultRecord;
            query.OrderBy(query.CasemixFileID.Descending);

            var table = query.LoadDataTable();
            table.Columns.Add("RequestID", typeof(string));
            table.Columns.Add("RequestStatus", typeof(string));
            table.Columns.Add("CanProcess", typeof(bool));
            table.Columns.Add("CanDelete", typeof(bool));
            table.Columns.Add("AuthUrl", typeof(string));
            table.Columns.Add("SignerStatus", typeof(string));
            table.Columns.Add("CanOpenAuth", typeof(bool));

            foreach (DataRow row in table.Rows)
            {
                var isUsingESignature = row["IsUsingESignature"] != DBNull.Value
                                        && Convert.ToBoolean(row["IsUsingESignature"]);

                var requestQuery = new TilakaQuickSignRequestQuery();
                requestQuery.Where(requestQuery.CasemixFileID == Convert.ToInt64(row["CasemixFileID"]));
                requestQuery.es.Top = 1;
                requestQuery.OrderBy(requestQuery.QuickSignRequestID.Descending);

                var request = new TilakaQuickSignRequest();
                if (request.Load(requestQuery))
                {
                    var status = request.Status;
                    row["RequestID"] = request.RequestID;
                    row["RequestStatus"] = status;
                    row["CanProcess"] = TilakaCasemixFileRules.CanProcess(
                        isUsingESignature, status);
                    row["CanDelete"] = TilakaCasemixFileRules.CanDelete(true);

                    var signers = new TilakaQuickSignRepository()
                        .LoadSigners(request.QuickSignRequestID ?? 0);
                    var signer = signers.Count > 0 ? signers[0] : null;

                    row["AuthUrl"] = signer == null || string.IsNullOrWhiteSpace(signer.AuthUrl)
                        ? (object)DBNull.Value
                        : signer.AuthUrl;
                    row["SignerStatus"] = signer == null || string.IsNullOrWhiteSpace(signer.Status)
                        ? (object)DBNull.Value
                        : signer.Status;

                    var hasSignedFile = !string.IsNullOrWhiteSpace(request.SignedFilePath)
                        || !string.IsNullOrWhiteSpace(Convert.ToString(row["DownloadPath"]));
                    row["CanOpenAuth"] = signer != null
                        && TilakaQuickSignState.CanOpenAuth(
                            signer.Status, signer.AuthUrl, hasSignedFile);
                }
                else
                {
                    row["RequestID"] = DBNull.Value;
                    row["RequestStatus"] = "Belum diproses";
                    row["CanProcess"] = TilakaCasemixFileRules.CanProcess(
                        isUsingESignature, null);
                    row["CanDelete"] = TilakaCasemixFileRules.CanDelete(false);
                    row["AuthUrl"] = DBNull.Value;
                    row["SignerStatus"] = DBNull.Value;
                    row["CanOpenAuth"] = false;
                }
            }

            var selectedStatus = cboStatus.SelectedValue;
            if (!string.IsNullOrWhiteSpace(selectedStatus))
            {
                var filtered = table.Clone();
                foreach (DataRow row in table.Rows)
                {
                    if (string.Equals(
                            Convert.ToString(row["RequestStatus"]),
                            selectedStatus,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        filtered.ImportRow(row);
                    }
                }

                table = filtered;
            }

            return table;
        }
    }
}

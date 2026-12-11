using System;
using System.Collections.Generic;
using System.Web.UI;
using Telerik.Web.UI;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Module.RADT.Tilaka
{
    public partial class TilakaSigningDetail : BasePageDetail
    {
        private string RequestID
        {
            get { return hfRequestID.Value; }
            set { hfRequestID.Value = value; }
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            ProgramID = AppConstant.Program.TilakaSigning;
            UrlPageList = "TilakaSigningList.aspx";
            UrlPageSearch = "TilakaSigningList.aspx";
        }

        protected override void OnLoadComplete(EventArgs e)
        {
            base.OnLoadComplete(e);

            ToolBarMenuAdd.Enabled = false;
            ToolBarMenuEdit.Enabled = false;
            ToolBarMenuDelete.Enabled = false;
            ToolBarMenuMovePrev.Enabled = false;
            ToolBarMenuMoveNext.Enabled = false;
            ToolBarMenuSearch.Enabled = false;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RequestID = Request.QueryString["id"];
                LoadData();
            }
        }

        protected static bool CanOpenAuth(object status, object authUrl)
        {
            return TilakaQuickSignState.CanOpenAuth(
                Convert.ToString(status),
                Convert.ToString(authUrl));
        }

        private void LoadData()
        {
            var record = new TilakaQuickSignRepository().FindByRequestId(RequestID);
            if (record == null)
            {
                lblMessage.Text = TilakaAlertHtml.Error("Data request tidak ditemukan.");
                return;
            }

            lblRequestID.Text = record.RequestID;
            lblCasemixFileID.Text = Convert.ToString(record.CasemixFileID);
            lblFileName.Text = record.FileName;
            lblTemplateNo.Text = record.TemplateNo;
            lblStatus.Text = record.Status;
            lblError.Text = record.ErrorMessage;

            if (record.CasemixFileID.HasValue)
                lnkCasemix.NavigateUrl = "TilakaCasemixFileHandler.ashx?id=" + record.CasemixFileID.Value;

            lnkSignedFile.Visible = !string.IsNullOrWhiteSpace(record.SignedFilePath);
            if (lnkSignedFile.Visible)
                lnkSignedFile.NavigateUrl = "TilakaSignedFileHandler.ashx?id=" +
                                            Server.UrlEncode(record.RequestID);

            grdSigner.DataSource = new TilakaQuickSignRepository().LoadSigners(record.QuickSignRequestID);
            grdSigner.DataBind();
        }

        protected void grdSigner_NeedDataSource(object source, GridNeedDataSourceEventArgs e)
        {
            var record = new TilakaQuickSignRepository().FindByRequestId(RequestID);
            grdSigner.DataSource = record == null
                ? new List<TilakaQuickSignSignerRecord>()
                : new TilakaQuickSignRepository().LoadSigners(record.QuickSignRequestID);
        }

        protected void btnCheck_OnClick(object sender, EventArgs e)
        {
            var step = "memuat konfigurasi";

            try
            {
                var config = new TilakaConfig();
                if (!config.IsQuickSignConfigured)
                {
                    lblMessage.Text = TilakaAlertHtml.Error(
                        "Quick Sign belum dikonfigurasi: TilakaLiteBaseUrl kosong.");
                    return;
                }

                if (!IsValidHttpUrl(config.LiteBaseUrl))
                {
                    lblMessage.Text = TilakaAlertHtml.Error(
                        "TilakaLiteBaseUrl tidak valid: " + config.LiteBaseUrl);
                    return;
                }

                if (!IsValidHttpUrl(config.BaseUrl))
                {
                    lblMessage.Text = TilakaAlertHtml.Error(
                        "TilakaBaseUrl tidak valid: " + config.BaseUrl);
                    return;
                }

                step = "mencari request";
                var repository = new TilakaQuickSignRepository();
                var record = repository.FindByRequestId(RequestID);
                if (record == null)
                {
                    lblMessage.Text = TilakaAlertHtml.Error(
                        "Data request tidak ditemukan: " + RequestID);
                    return;
                }

                step = "memuat signer";
                var signers = repository.LoadSigners(record.QuickSignRequestID);
                if (signers == null || signers.Count == 0)
                {
                    lblMessage.Text = TilakaAlertHtml.Error(
                        "Signer untuk request ini tidak ditemukan.");
                    return;
                }

                step = "membuat service Tilaka";
                var service = TilakaQuickSignServiceFactory.Create(config);

                step = "memanggil checksignstatus";
                var status = service.CheckSignStatus(record.RequestID);

                string message;
                if (!service.IsOk(status, out message))
                {
                    var detail = "Cek Status ke Tilaka Lite gagal.";
                    if (!string.IsNullOrWhiteSpace(message))
                        detail += " " + message;
                    if (status != null && status.HttpStatus > 0)
                        detail += " (HTTP " + status.HttpStatus + ")";

                    lblMessage.Text = TilakaAlertHtml.Error(detail);
                    return;
                }

                step = "menerapkan status";
                ApplyStatus(record, signers, status);

                var state = TilakaQuickSignState.Evaluate(record, signers);
                if (state == TilakaQuickSignConstant.RequestStatus.Completed)
                    TryDownload(record, config, signers);

                if (state == TilakaQuickSignConstant.RequestStatus.Completed
                    && !string.IsNullOrWhiteSpace(record.SignedFilePath))
                {
                    record.Status = TilakaQuickSignConstant.RequestStatus.Completed;
                    record.IsActive = false;
                    record.CompletedDateTime = DateTime.Now;
                }
                else if (state == TilakaQuickSignConstant.RequestStatus.Failed)
                {
                    record.Status = TilakaQuickSignConstant.RequestStatus.Failed;
                    record.IsActive = false;
                    record.CompletedDateTime = DateTime.Now;
                }
                else
                {
                    record.Status = TilakaQuickSignConstant.RequestStatus.InProgress;
                    record.IsActive = true;
                }

                record.LastUpdateByUserID = AppSession.UserLogin.UserID;

                step = "menyimpan status";
                repository.Save(record, signers);

                var resultMessage = BuildCheckStatusMessage(record, state);

                step = "memuat ulang data";
                try
                {
                    LoadData();
                }
                catch (Exception ex)
                {
                    resultMessage = TilakaAlertHtml.Error(
                        "Status tersimpan, tetapi gagal memuat ulang data: "
                        + GetErrorMessage(ex));
                }

                lblMessage.Text = resultMessage;
            }
            catch (Exception ex)
            {
                lblMessage.Text = TilakaAlertHtml.Error(
                    "Cek Status gagal saat " + step + ": " + GetErrorMessage(ex));
            }
            finally
            {
                ResetCheckButton();
            }
        }

        private void ResetCheckButton()
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "tilakaCheckStatusReset",
                "var b=document.getElementById('" + btnCheck.ClientID + "');"
                + "if(b){b.value='Cek Status';b.style.cursor='';}", true);
        }

        private static bool IsValidHttpUrl(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static string GetErrorMessage(Exception ex)
        {
            var message = ex.GetBaseException().Message;
            return string.IsNullOrWhiteSpace(message) ? ex.Message : message;
        }

        private static string BuildCheckStatusMessage(TilakaQuickSignRecord record, string state)
        {
            if (state == TilakaQuickSignConstant.RequestStatus.Completed)
            {
                if (!string.IsNullOrWhiteSpace(record.SignedFilePath))
                    return TilakaAlertHtml.Success(
                        "Status diperbarui: Completed. PDF bertanda tangan berhasil diunduh.");

                var message = "Semua signer sudah DONE, tetapi PDF belum berhasil diunduh. "
                              + "Status request tetap InProgress.";
                if (!string.IsNullOrWhiteSpace(record.ErrorMessage))
                    message += " " + record.ErrorMessage;

                return TilakaAlertHtml.Warning(message);
            }

            if (state == TilakaQuickSignConstant.RequestStatus.Failed)
                return TilakaAlertHtml.Error("Status diperbarui: Failed.");

            var progress = "Status diperbarui: InProgress. Masih ada signer yang belum DONE.";
            if (!string.IsNullOrWhiteSpace(record.ErrorMessage))
                progress += " " + record.ErrorMessage;

            return string.IsNullOrWhiteSpace(record.ErrorMessage)
                ? TilakaAlertHtml.Info(progress)
                : TilakaAlertHtml.Warning(progress);
        }

        private static void ApplyStatus(TilakaQuickSignRecord record,
            IList<TilakaQuickSignSignerRecord> signers, QuickSignStatusResponse status)
        {
            if (status.Status != null)
            {
                foreach (var item in status.Status)
                {
                    foreach (var signer in signers)
                    {
                        if (signer.Sequence != item.Sequence
                            && !string.Equals(signer.UserIdentifier, item.UserIdentifier,
                                StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (TilakaQuickSignState.CanApplySignerStatus(signer.Status, item.Status))
                        {
                            signer.Status = item.Status;
                            signer.NumSignatures = item.NumSignatures ?? signer.NumSignatures;
                            signer.NumSignaturesDone = item.NumSignaturesDone ?? signer.NumSignaturesDone;
                            signer.LastCheckedDateTime = DateTime.Now;
                            signer.LastUpdateByUserID = AppSession.UserLogin.UserID;
                        }
                    }
                }
            }

            if (status.ListPdf != null)
            {
                foreach (var pdf in status.ListPdf)
                {
                    if (string.IsNullOrWhiteSpace(pdf.PresignedUrl)) continue;
                    foreach (var signer in signers) signer.SignedUrl = pdf.PresignedUrl;
                }
            }

            record.ErrorMessage = null;
        }

        private static void TryDownload(TilakaQuickSignRecord record, TilakaConfig config,
            IList<TilakaQuickSignSignerRecord> signers)
        {
            if (!string.IsNullOrWhiteSpace(record.SignedFilePath)) return;

            string url = null;
            foreach (var signer in signers)
            {
                if (!string.IsNullOrWhiteSpace(signer.SignedUrl))
                {
                    url = signer.SignedUrl;
                    break;
                }
            }

            if (string.IsNullOrWhiteSpace(url)) return;

            try
            {
                var casemix = record.CasemixFileID.HasValue
                    ? new TilakaCasemixFileRepository().FindByID(record.CasemixFileID.Value)
                    : null;

                var downloader = new TilakaSignedFileDownloader(
                    config.QuickSignSignedFolder, TilakaQuickSignServiceFactory.Create(config));
                record.SignedFilePath = downloader.Download(
                    record.RequestID,
                    record.FileName,
                    url,
                    casemix == null ? null : casemix.FilePath);

                if (record.CasemixFileID.HasValue)
                {
                    new TilakaCasemixFileRepository().UpdateDownloadPath(
                        record.CasemixFileID.Value,
                        record.QuickSignRequestID,
                        record.SignedFilePath);
                }
            }
            catch (Exception ex)
            {
                record.ErrorMessage = "Gagal mengunduh dokumen bertanda tangan: " + ex.Message;
            }
        }
    }
}

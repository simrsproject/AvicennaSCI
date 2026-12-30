using System;
using System.Collections.Generic;
using System.Web.Script.Services;
using System.Web.Services;
using Newtonsoft.Json;
using Temiang.Avicenna.BusinessObject;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.WebService
{
    [WebService(Namespace = "http://tempuri.org/",
        Description = "Rekonsiliasi status Tilaka dan registrasi Quick Sign.")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [ScriptService]
    public class TilakaWS : System.Web.Services.WebService
    {
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ReconcilePending(string accessKey, int max)
        {
            ValidateAccessKey(accessKey);

            if (max <= 0 || max > 50) max = 10;

            var service = new Service();
            var repository = new TilakaRegistrationRepository();
            var checkedCount = 0;
            var changedCount = 0;
            var failed = 0;
            var messages = new List<string>();

            foreach (var record in repository.FindPending(max))
            {
                checkedCount++;

                try
                {
                    var changed = false;
                    var failedThisRecord = false;
                    var certificateRejected = false;

                    var isReEnroll = string.Equals(record.RequestType,
                        TilakaConstant.RequestType.ReEnroll,
                        StringComparison.OrdinalIgnoreCase);

                    if (!string.IsNullOrWhiteSpace(record.RegistrationRequestID))
                    {
                        string message;

                        if (isReEnroll)
                        {
                            var reEnroll = service.GetUserReEnrollStatus(record.RegistrationRequestID);
                            if (!service.IsOk(reEnroll, out message))
                            {
                                record.LastErrorMessage = message;
                                try
                                {
                                    StampAndSave(repository, record);
                                }
                                catch
                                {
                                    // Kegagalan menyimpan tidak boleh menghentikan proses batch.
                                }
                                failed++;
                                messages.Add(Truncate(record.RelatedID + ": " + message, 1000));
                                continue;
                            }

                            if (ApplyUserReEnrollStatus(record, reEnroll.Data)) changed = true;
                            record.ClearStaleReEnrollRevocation();
                        }
                        else
                        {
                            var registration = service.GetUserRegistrationStatus(record.RegistrationRequestID);
                            if (!service.IsOk(registration, out message))
                            {
                                record.LastErrorMessage = message;
                                try
                                {
                                    StampAndSave(repository, record);
                                }
                                catch
                                {
                                    // Kegagalan menyimpan tidak boleh menghentikan proses batch.
                                }
                                failed++;
                                messages.Add(Truncate(record.RelatedID + ": " + message, 1000));
                                continue;
                            }

                            if (ApplyUserRegistrationStatus(record, registration.Data)) changed = true;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(record.TilakaName))
                    {
                        var certificate = service.CheckCertificateStatus(record.TilakaName);
                        string message;
                        if (!service.IsOk(certificate, out message))
                        {
                            record.LastErrorMessage = message;
                            failedThisRecord = true;
                            failed++;
                            messages.Add(Truncate(record.RelatedID + ": " + message, 1000));
                        }
                        else if (isReEnroll
                                 && TilakaReEnrollRules.IsStaleCertificateStatus(
                                     record, certificate.Status))
                        {
                            // Status sertifikat lama dari siklus re-enroll sebelumnya.
                            // Jangan dianggap gagal dan jangan menimpa status re-enroll yang baru.
                        }
                        else if (TilakaCertificateStatusRules.CanApply(record.CertificateStatus, certificate))
                        {
                            if (record.CertificateStatus != certificate.Status) changed = true;
                            record.ApplyCertificateStatus(certificate);
                        }
                        else
                        {
                            // Status mundur/tidak valid tidak menimpa status yang sudah lebih maju.
                            certificateRejected = true;
                            failedThisRecord = true;
                            failed++;
                            messages.Add(Truncate(record.RelatedID +
                                ": status sertifikat diabaikan karena tidak lebih maju.", 1000));
                        }
                    }

                    if (certificateRejected)
                        record.LastErrorMessage = "Status sertifikat dari Tilaka diabaikan karena tidak lebih maju.";
                    else if (!failedThisRecord)
                        record.LastErrorMessage = null;

                    record.ClearStaleReEnrollRevocation();

                    var previousState = record.RegistrationState;
                    record.LastCheckedDateTime = DateTime.Now;
                    record.LastCheckSource = TilakaConstant.LogSource.Reconcile;
                    record.RegistrationState = TilakaRegistrationState.Evaluate(record, DateTime.Now);
                    if (!string.Equals(previousState, record.RegistrationState, StringComparison.Ordinal))
                        changed = true;

                    repository.Save(record);
                    if (changed) changedCount++;
                }
                catch (Exception ex)
                {
                    record.LastErrorMessage = Truncate(ex.Message, 1000);
                    try
                    {
                        StampAndSave(repository, record);
                    }
                    catch
                    {
                        // Kegagalan menyimpan tidak boleh menghentikan proses batch.
                    }
                    failed++;
                    messages.Add(Truncate(record.RelatedID + ": " + ex.Message, 1000));
                }
            }

            return JsonConvert.SerializeObject(new
            {
                @checked = checkedCount,
                changed = changedCount,
                failed,
                messages
            });
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string ReconcileSigning(string accessKey, int max)
        {
            ValidateAccessKey(accessKey);

            if (max <= 0 || max > 50) max = 10;

            var config = new TilakaConfig();
            var messages = new List<string>();

            if (!config.IsQuickSignConfigured)
            {
                messages.Add("Quick Sign belum dikonfigurasi (TilakaLiteBaseUrl kosong).");
                return JsonConvert.SerializeObject(new { @checked = 0, changed = 0, failed = 1, messages });
            }

            var service = TilakaQuickSignServiceFactory.Create(config);
            var repository = new TilakaQuickSignRepository();

            var downloader = new TilakaSignedFileDownloader(
                config.QuickSignSignedFolder, service);

            var result = new TilakaQuickSignReconcileService(
                repository, service, downloader, "TILAKA-RECONCILE",
                new TilakaCasemixFileRepository()).Reconcile(max);

            return JsonConvert.SerializeObject(new
            {
                @checked = result.Checked,
                changed = result.Changed,
                failed = result.Failed,
                messages = result.Messages
            });
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string EncryptValue(string accessKey, string value)
        {
            ValidateAccessKey(accessKey);

            if (string.IsNullOrWhiteSpace(value))
                throw new Exception("Value yang akan dienkripsi tidak boleh kosong.");

            var config = new TilakaConfig();
            var encrypted = TilakaConfigProtector.Protect(value, config.ConfigEncryptionKey);
            return JsonConvert.SerializeObject(new { value = encrypted });
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public string RegisterQuickSignUsers(string accessKey, int max)
        {
            ValidateAccessKey(accessKey);

            if (max <= 0 || max > 50) max = 10;

            var config = new TilakaConfig();
            var messages = new List<string>();

            if (!config.IsQuickSignConfigured)
            {
                messages.Add("Quick Sign belum dikonfigurasi (TilakaLiteBaseUrl kosong).");
                return JsonConvert.SerializeObject(new
                {
                    @checked = 0,
                    registered = 0,
                    failed = 1,
                    messages
                });
            }

            var service = TilakaQuickSignServiceFactory.Create(config);
            var store = new TilakaRegistrationRepository();
            var result = new TilakaQuickSignRegistrationService(
                store, service, "TILAKA-REGISTER").Register(max);

            return JsonConvert.SerializeObject(new
            {
                @checked = result.Checked,
                registered = result.Registered,
                failed = result.Failed,
                messages = result.Messages
            });
        }

        private static bool ApplyUserRegistrationStatus(TilakaRegistrationRecord record, TilakaKycData data)
        {
            if (data == null) return false;

            var previousName = record.TilakaName;
            var previousKyc = record.KycStatus;
            var previousManual = record.ManualRegistrationStatus;
            var previousReason = record.KycReasonCode;

            record.ApplyUserRegistrationStatus(data);

            return !string.Equals(previousName, record.TilakaName, StringComparison.Ordinal)
                   || !string.Equals(previousKyc, record.KycStatus, StringComparison.Ordinal)
                   || !string.Equals(previousManual, record.ManualRegistrationStatus, StringComparison.Ordinal)
                   || previousReason != record.KycReasonCode;
        }

        private static bool ApplyUserReEnrollStatus(TilakaRegistrationRecord record,
            TilakaUserReEnrollData data)
        {
            if (data == null) return false;

            var previousKyc = record.KycStatus;
            var previousReason = record.KycReasonCode;
            var previousError = record.LastErrorMessage;

            record.ApplyUserReEnrollStatus(data);

            return !string.Equals(previousKyc, record.KycStatus, StringComparison.Ordinal)
                   || previousReason != record.KycReasonCode
                   || !string.Equals(previousError, record.LastErrorMessage, StringComparison.Ordinal);
        }

        private static void StampAndSave(TilakaRegistrationRepository repository, TilakaRegistrationRecord record)
        {
            record.LastErrorMessage = Truncate(record.LastErrorMessage, 1000);
            record.LastCheckedDateTime = DateTime.Now;
            record.LastCheckSource = TilakaConstant.LogSource.Reconcile;
            record.RegistrationState = TilakaRegistrationState.Evaluate(record, DateTime.Now);
            repository.Save(record);
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
            return value.Substring(0, maxLength);
        }

        private static void ValidateAccessKey(string accessKey)
        {
            if (string.IsNullOrWhiteSpace(accessKey))
                throw new Exception("AccessKey required.");

            var collection = new WebServiceAccessKeyCollection();
            var query = new WebServiceAccessKeyQuery();
            query.Where(
                query.ClientCode == "TilakaKey",
                query.AccessKey == accessKey);
            if (!collection.Load(query)) throw new Exception("AccessKey tidak valid.");

            var key = collection[0];
            var now = DateTime.Now;
            if ((key.StartDate.HasValue && key.StartDate.Value > now) ||
                (key.EndDate.HasValue && key.EndDate.Value < now))
                throw new Exception("AccessKey tidak valid.");
        }
    }
}

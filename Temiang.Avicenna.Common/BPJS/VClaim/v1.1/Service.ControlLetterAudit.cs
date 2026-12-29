using System;
using System.Diagnostics;
using System.Web;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Temiang.Avicenna.BusinessObject;
using Temiang.Dal.Interfaces;

namespace Temiang.Avicenna.Common.BPJS.VClaim.v11
{
    public partial class Service
    {
        public RencanaKontrol.Insert.Response.Root Insert(RencanaKontrol.Insert.Request.Root root)
        {
            return ExecuteControlLetter("C", null, root.Request.User, root,
                () => InsertControlLetter(root));
        }

        public RencanaKontrol.Update.Response.Root Update(RencanaKontrol.Update.Request.Root root)
        {
            return ExecuteControlLetter("U", root.Request.NoSuratKontrol, root.Request.User, root,
                () => UpdateControlLetter(root));
        }

        public RencanaKontrol.Delete.Response.Root Delete(RencanaKontrol.Delete.Request.Root root)
        {
            return ExecuteControlLetter("D", root.Request.TSuratkontrol.NoSuratKontrol,
                root.Request.TSuratkontrol.User, root, () => DeleteControlLetter(root));
        }

        private T ExecuteControlLetter<T>(string action, string controlNo, string user, object request, Func<T> send)
        {
            var started = DateTime.Now;
            var elapsed = Stopwatch.StartNew();
            JObject before = null;
            if (action != "C")
            {
                try
                {
                    // Use another instance: Service methods append paths to _url.
                    var previous = new Service().GetRencanaKontrolByNoSuratKontrol(controlNo);
                    if (previous != null && previous.MetaData != null && previous.MetaData.IsValid && previous.Response != null)
                        before = JObject.FromObject(previous.Response);
                }
                catch (Exception)
                {
                    Trace.TraceWarning("Unable to read previous BPJS control letter for audit.");
                }
            }

            T response = default(T);
            string error = null;
            try
            {
                response = send();
                return response;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                throw;
            }
            finally
            {
                elapsed.Stop();
                // BPJS changes cannot be rolled back by a caller's database transaction.
                // Logging must never replace the BPJS result or cause an automatic retry.
                try
                {
                    var result = (object)response == null ? null : JObject.FromObject(response);
                    var success = error == null && (string)result?["metaData"]?["code"] == "200";
                    var number = controlNo ?? (string)result?["response"]?["noSuratKontrol"];
                    var context = HttpContext.Current;
                    var source = context == null ? "WEBSERVICE" : context.Request.AppRelativeCurrentExecutionFilePath;
                    try
                    {
                        using (var scope = new esTransactionScope(esTransactionScopeOption.Suppress))
                        {
                            var apiLog = new WebServiceAPILog
                            {
                                DateRequest = started,
                                IPAddress = context == null ? string.Empty : context.Request.UserHostAddress,
                                UrlAddress = "RencanaKontrol/" + action,
                                Params = JsonConvert.SerializeObject(request),
                                Response = error == null ? JsonConvert.SerializeObject(response) : JsonConvert.SerializeObject(new { Error = error }),
                                Totalms = (int)Math.Min(elapsed.ElapsedMilliseconds, int.MaxValue)
                            };
                            apiLog.Save();
                        }
                    }
                    catch (Exception)
                    {
                        Trace.TraceError("Unable to write BPJS control letter API log.");
                    }
                    if (success && !string.IsNullOrWhiteSpace(number))
                        SaveControlLetterAudit(action, number, user, source, started, before, JObject.FromObject(request));
                }
                catch (Exception)
                {
                    Trace.TraceError("Unable to write BPJS control letter log.");
                }
            }
        }

        private static void SaveControlLetterAudit(string action, string number, string user, string source,
            DateTime started, JObject before, JObject request)
        {
            using (var scope = new esTransactionScope(esTransactionScopeOption.RequiresNew))
            {
                var log = new AuditLog
                {
                    TableName = "BpjsRencanaKontrol",
                    PrimaryKeyData = "NoSuratKontrol='" + number + "'",
                    AuditActionType = action,
                    ActionByUserID = user,
                    LogDateTime = started
                };
                log.Save();
                var details = new AuditLogDataCollection();
                AddControlLetterAuditData(details, log.AuditLogID, "SourceMenu", null, source);
                if (action != "C")
                    AddControlLetterAuditData(details, log.AuditLogID, "PreviousDataStatus", null,
                        before == null ? "Unavailable" : "Available");

                var fields = new[] { "noSuratKontrol", "noSEP", "tglRencanaKontrol", "poliKontrol", "kodeDokter" };
                foreach (var field in fields)
                {
                    var oldValue = before == null ? null : (string)before[field == "poliKontrol" ? "poliTujuan" : field];
                    if (field == "noSEP" && before != null) oldValue = (string)before["sep"]?["noSep"];
                    var newValue = action == "D" ? null : (string)request["request"]?[field];
                    if (field == "noSuratKontrol")
                    {
                        oldValue = action == "C" ? null : number;
                        newValue = action == "D" ? null : number;
                    }
                    if (action != "U" || oldValue != newValue)
                        AddControlLetterAuditData(details, log.AuditLogID, field, oldValue, newValue);
                }
                details.Save();
                scope.Complete();
            }
        }

        private static void AddControlLetterAuditData(AuditLogDataCollection details, int? auditLogID,
            string column, string oldValue, string newValue)
        {
            var detail = details.AddNew();
            detail.AuditLogID = auditLogID;
            detail.ColumnName = column;
            detail.IsInPrimaryKey = column == "noSuratKontrol";
            detail.OldValue = oldValue ?? string.Empty;
            detail.NewValue = newValue ?? string.Empty;
        }
    }
}

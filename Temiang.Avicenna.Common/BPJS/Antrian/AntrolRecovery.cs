using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using ListRequest = Temiang.Avicenna.Common.BPJS.Antrian.Update.WaktuAntrian.Request.Root;
using HistoryRow = Temiang.Avicenna.Common.BPJS.Antrian.List.TaskId.Response.List;

namespace Temiang.Avicenna.Common.BPJS.Antrian
{
public static partial class AntrolTaskQueueService
{
    public class RecoveryResult
    {
        public bool Preview;
        public int Remaining;
        public int Deferred;
        public int Success;
        public int Review;
        public List<RecoveryItem> Details = new List<RecoveryItem>();
    }

    public class RecoveryItem
    {
        public string Booking;
        public int TaskId;
        public string Status;
        public string Message;
        internal string Stage;
        internal bool Sending;
        internal bool ReconcileOnly;
    }

    // Only controlled messages may reach ASMX. Service exceptions can contain request details.
    private sealed class RecoveryIssue : Exception
    {
        public RecoveryIssue(string reason, string code = null)
            : base(reason + (code != null && code.Length == 3 && code.All(c => c >= '0' && c <= '9')
                ? " (kode BPJS " + code + ")" : "")) { }
    }

    private static string RecoveryError(string stage, Exception error, bool sending)
    {
        var reason = error is RecoveryIssue ? error.Message : error.GetType().Name;
        return stage + " gagal. " + reason + (sending
            ? " Hasil pengiriman belum pasti. Periksa audit dan riwayat BPJS sebelum mengirim ulang." : "");
    }

    private class RecoveryTask
    {
        public int Id;
        public long Time;
        public long? OriginalTime;
        public long Started;
        public string Status;
        public bool Confirmed;
        public bool AddCheckIn;
        public bool Resume;
        public string PreviousGap;
    }

    private static DateTime RecoveryDate(long time)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(time).ToOffset(TimeSpan.FromHours(7)).Date;
    }

    private static DateTime ParseDay(string value)
    {
        return DateTime.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static RecoveryResult Recover(string startDate, string endDate, int batchSize, bool preview)
    {
        if (!string.Equals(ConfigurationManager.AppSettings["BpjsAntrolRecoveryEnabled"], "true", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(AppSession.Parameter.HealthcareID, "RSI", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Recovery Antrol belum aktif untuk RSI.");

        var start = ParseDay(startDate);
        var end = ParseDay(endDate);
        var today = DateTime.UtcNow.AddHours(7).Date;
        if (start > end || start < today.AddDays(-7) || end > today || batchSize < 1 || batchSize > 10)
            throw new ArgumentException("Gunakan tanggal H-7 sampai hari ini (WIB) dan batch 1–10 booking.");

        var result = WithWorkerLock<RecoveryResult>((db, hasColumn) =>
        {
            var report = new RecoveryResult { Preview = preview };
            var items = Candidates(db, start, end, batchSize, report);
            foreach (var item in items)
            {
                report.Details.Add(item);
                if (preview) continue;
                var candidateTask = item.TaskId;
                item.Stage = "Pemeriksaan queue";
                try
                {
                    RecoverBooking(db, item, hasColumn);
                }
                catch (SqlException) { throw; }
                catch (System.Threading.ThreadAbortException) { throw; }
                catch (Exception ex)
                {
                    item.Status = "Review";
                    item.Message = RecoveryError(item.Stage, ex, item.Sending);
                    if (!item.Sending)
                    {
                        // Preserve the original Detail and audit used by the resume checks.
                        using (var delay = Command(db, @"UPDATE dbo.BpjsAntrolTaskQueue
                            SET DueUtc=DATEADD(minute,5,SYSUTCDATETIME())
                            WHERE Booking=@b AND TaskId=@t AND Status='Review'
                              AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolRecoveryAudit
                                  WHERE Booking=@b AND Outcome='Sending')", item.Booking, candidateTask))
                            if (delay.ExecuteNonQuery() == 1)
                                item.Message += " Pemeriksaan ditunda 5 menit.";
                    }
                }
                if (item.Status == "Sent") report.Success++;
                else report.Review++;
            }
            if (!preview) Candidates(db, start, end, 0, report);
            return report;
        }, null);
        if (result == null) throw new InvalidOperationException("Worker sedang berjalan. Silakan coba kembali.");
        return result;
    }

    private static List<RecoveryItem> Candidates(SqlConnection db, DateTime start, DateTime end, int size, RecoveryResult report)
    {
        var items = new List<RecoveryItem>();
        using (var cmd = new SqlCommand(@"DECLARE @now datetime2=SYSUTCDATETIME();
            ;WITH eligible AS (
            SELECT q.Booking, MIN(q.TaskId) AS TaskId, MIN(q.EventMs) AS FirstEvent
            FROM dbo.BpjsAntrolTaskQueue q
            JOIN dbo.BpjsAntrolTaskQueue p ON p.Booking=q.Booking AND p.TaskId=q.TaskId-1
            WHERE q.EventMs>=@start AND q.EventMs<@end AND q.TaskId IN (2,4)
              AND q.Status='Review' AND (q.Detail LIKE '%TaskId sebelumnya belum terkirim%'
                OR (q.TaskId=4 AND q.Detail LIKE '%TaskId=3 belum ada%')
                OR (q.TaskId=2 AND q.Detail LIKE '%TaskId=1 belum ada%'))
              AND p.Status='Sent' AND p.Detail='Terkonfirmasi dari riwayat'
              AND p.EventMs/1000<q.EventMs/1000
              AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolRecoveryAudit a WHERE a.Booking=q.Booking)
              AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolTaskQueue x
                  WHERE x.Booking=q.Booking AND x.TaskId<q.TaskId AND x.Status NOT IN ('Sent','Skipped'))
            GROUP BY q.Booking
            UNION ALL
            SELECT q.Booking,q.TaskId,q.EventMs
            FROM dbo.BpjsAntrolTaskQueue q
            JOIN dbo.BpjsAntrolRecoveryAudit a ON a.Booking=q.Booking AND a.TaskId=q.TaskId AND a.EventMs=q.EventMs
            JOIN dbo.BpjsAntrolTaskQueue p ON p.Booking=q.Booking AND p.TaskId=q.TaskId-1
            WHERE q.EventMs>=@start AND q.EventMs<@end AND q.TaskId IN (2,4)
              AND q.Status='Review' AND p.Status='Sent' AND p.Detail='Terkonfirmasi dari riwayat'
              AND p.EventMs/1000<q.EventMs/1000
              AND a.PostAttempted=0 AND a.Outcome='Review' AND a.PreviousStatus='Review'
              AND a.Detail=q.Detail AND (q.Detail=CASE WHEN q.TaskId=2 THEN @arrival ELSE @gap END
                OR (q.TaskId=2 AND q.Detail=@arrivalGap)
                OR (q.TaskId=4 AND q.Detail LIKE @clinicalGap AND EXISTS (
                    SELECT 1 FROM dbo.BpjsAntrolTaskQueue f WHERE f.Booking=q.Booking
                      AND f.TaskId=7 AND f.Status='Pending' AND f.Attempts=0)))
              AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolTaskQueue x WHERE x.Booking=q.Booking
                  AND x.TaskId<q.TaskId AND x.Status NOT IN ('Sent','Skipped'))
              AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolRecoveryAudit x WHERE x.Booking=q.Booking AND x.TaskId<>q.TaskId)
            UNION ALL
            SELECT q.Booking,q.TaskId,q.EventMs
            FROM dbo.BpjsAntrolTaskQueue q
            JOIN dbo.BpjsAntrolRecoveryAudit a ON a.Booking=q.Booking AND a.TaskId=q.TaskId AND a.EventMs=q.EventMs
            JOIN dbo.BpjsAntrolTaskQueue p ON p.Booking=q.Booking AND p.TaskId=4
            WHERE q.EventMs>=@start AND q.EventMs<@end AND q.TaskId=5
              AND q.Status='Review' AND q.Attempts=0 AND p.Status='Sent'
              AND p.EventMs/1000<q.EventMs/1000
              AND a.PostAttempted=0 AND a.Outcome='Review' AND a.PreviousStatus='Pending'
              AND a.Detail=q.Detail AND q.Detail=@blocked
              AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolRecoveryAudit x
                  WHERE x.Booking=q.Booking AND (x.TaskId>5 OR x.Outcome='Sending')))
            , work AS (
                SELECT Booking,TaskId,FirstEvent,0 AS ReconcileOnly FROM eligible
                UNION ALL
                SELECT q.Booking,q.TaskId,q.EventMs,1
                FROM dbo.BpjsAntrolTaskQueue q
                JOIN dbo.BpjsAntrolRecoveryAudit a ON a.Booking=q.Booking AND a.TaskId=q.TaskId AND a.EventMs=q.EventMs
                WHERE q.EventMs>=@start AND q.EventMs<@end AND q.TaskId=2 AND q.Status='Review'
                  AND a.PostAttempted=1 AND a.Outcome='Review' AND a.Detail=q.Detail
                  AND q.Detail LIKE '%TaskId sebelumnya belum terkirim%'
                  AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolRecoveryAudit x
                      WHERE x.Booking=q.Booking AND x.Outcome='Sending')
            )
            SELECT TOP (@size) e.Booking,e.TaskId,
                SUM(CASE WHEN q.DueUtc<=@now THEN 1 ELSE 0 END) OVER(),
                SUM(CASE WHEN q.DueUtc>@now THEN 1 ELSE 0 END) OVER(),e.ReconcileOnly
            FROM work e JOIN dbo.BpjsAntrolTaskQueue q ON q.Booking=e.Booking AND q.TaskId=e.TaskId
            ORDER BY q.DueUtc,CASE WHEN e.TaskId=5 THEN 0 ELSE 1 END,e.FirstEvent,e.Booking", db))
        {
            cmd.Parameters.AddWithValue("@start", new DateTimeOffset(start, TimeSpan.FromHours(7)).ToUnixTimeMilliseconds());
            cmd.Parameters.AddWithValue("@end", new DateTimeOffset(end.AddDays(1), TimeSpan.FromHours(7)).ToUnixTimeMilliseconds());
            cmd.Parameters.AddWithValue("@size", Math.Max(1, size));
            cmd.Parameters.AddWithValue("@gap", BlockedAdmission);
            cmd.Parameters.AddWithValue("@clinicalGap", PreviousClinicalGap + "%");
            cmd.Parameters.AddWithValue("@arrival", BlockedArrival);
            cmd.Parameters.AddWithValue("@arrivalGap", PreviousArrivalGap);
            cmd.Parameters.AddWithValue("@blocked", BlockedTaskFive);
            report.Remaining = 0;
            report.Deferred = 0;
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                {
                    report.Remaining = reader.GetInt32(2);
                    report.Deferred = reader.GetInt32(3);
                    if (items.Count >= report.Remaining) break;
                    items.Add(new RecoveryItem { Booking = reader.GetString(0), TaskId = reader.GetInt32(1), Status = "Candidate",
                        ReconcileOnly = reader.GetInt32(4) == 1, Message = reader.GetInt32(4) == 1 ? "Rekonsiliasi saja, tanpa pengiriman." : null });
                }
        }
        return items;
    }

    private static List<HistoryRow> ReadHistory(string booking)
    {
        var history = new Service().GetListWaktuTaskId(new List.TaskId.Request.Root { Kodebooking = booking }, 10000);
        if (history?.Metadata?.IsAntrolValid != true || history.Response == null)
            throw new RecoveryIssue("Riwayat task tidak tersedia.", history?.Metadata?.Code);
        if (history.Response.Any(row => row == null || row.Kodebooking != booking))
            throw new RecoveryIssue("Riwayat task tidak sesuai dengan booking.");
        return history.Response;
    }

    private static bool ClinicalGap(int task, IEnumerable<int> ids)
    {
        return (task == 4 || task == 5) && !ids.Contains(task) && !ids.Contains(99)
            && (ids.Contains(6) || ids.Contains(7));
    }

    private static string GapDetail(int task, IEnumerable<int> ids)
    {
        return "Task " + task + " belum tercatat. Task terakhir BPJS adalah " + (ids.Contains(7) ? 7 : 6) + ".";
    }

    private static string DecideRecovery(string booking, int task, long time, bool confirmed,
        List<HistoryRow> history)
    {
        if (history == null || history.Count == 0 || history.Any(x => x == null || x.Kodebooking != booking || x.Taskid == 99)) return "Review";
        if (confirmed) return "Sent";
        var exists = history.Any(x => x.Taskid == task);
        if (task <= 3)
        {
            var status = AdmissionHistoryStatus(booking, task, time, history);
            if (status != null) return status;
        }
        else if (exists) return MatchesEvent(booking, task, time, history) ? "Sent" : "Review";
        if (history.Any(x => x.Taskid > task)) return "Review";
        if (task == 2 && history.Any(x => x.Taskid == 1 && !EarlierOnServiceDay(x.Wakturs, time)))
            return "Review";
        if (task == 7 && history.Any(x => x.Taskid == 6 && !EarlierOnServiceDay(x.Wakturs, time)))
            return "Review";
        if (task != 1 && !history.Any(x => x.Taskid == task - 1)
            && !(task == 3 && exists && !history.Any(x => x.Taskid == 1))) return "Review";
        return "Post";
    }

    private const string BlockedTaskFive = "Periksa status booking dan waktu task 5 di riwayat BPJS.";
    private const string PreviousClinicalGap = "Periksa waktu dan prasyarat Task 3 di BPJS (";
    private const string BlockedAdmission = "Periksa riwayat Task 3 dan status booking BPJS (Belum dilayani).";
    private const string BlockedArrival = "Periksa riwayat Task 1 dan status booking BPJS (Belum dilayani).";
    private const string PreviousArrivalGap = "Periksa waktu dan prasyarat Task 1 di BPJS (Belum dilayani).";

    private static bool ValidArrivalEvidence(string booking, long arrival, long service, List<HistoryRow> history)
    {
        return arrival > 0 && arrival / 1000 < service / 1000 && RecoveryDate(arrival) == RecoveryDate(service)
            && history != null && history.Count > 0 && history.All(x => x != null && x.Kodebooking == booking
                && x.Taskid == 1 && EarlierOnServiceDay(x.Wakturs, arrival));
    }

    private static long FindArrivalEvidence(SqlConnection db, string booking, long service, List<HistoryRow> history)
    {
        var day = RecoveryDate(service);
        using (var cmd = new SqlCommand(@"SELECT UrlAddress,Params FROM dbo.WebServiceAPILog
            WHERE DateRequest>=@day AND DateRequest<DATEADD(day,1,@day)
              AND UrlAddress IN ('SelfChechkIn','RegistrationDetail')
              AND Params LIKE @filter AND Response LIKE '%Dicatat ke queue Antrol%'
            ORDER BY CASE WHEN UrlAddress='SelfChechkIn' THEN 0 ELSE 1 END,DateRequest,ID", db))
        {
            cmd.Parameters.AddWithValue("@day", day);
            cmd.Parameters.AddWithValue("@filter", "%" + booking + "%");
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                {
                    ListRequest request;
                    try { request = Newtonsoft.Json.JsonConvert.DeserializeObject<ListRequest>(reader.GetString(1)); }
                    catch (Newtonsoft.Json.JsonException) { continue; }
                    if (request == null || request.Kodebooking != booking || request.Taskid != 1) continue;
                    if (ValidArrivalEvidence(booking, request.Waktu, service, history)) return request.Waktu;
                }
        }
        return 0;
    }

    private static bool CanPostRecovery(string status, int task)
    {
        return string.Equals(status, "Belum dilayani", StringComparison.OrdinalIgnoreCase)
            || (task >= 5 && task <= 7 && string.Equals(status, "Sedang dilayani", StringComparison.OrdinalIgnoreCase));
    }

    private static void RecoverBooking(SqlConnection db, RecoveryItem item, bool hasColumn)
    {
        var tasks = new List<RecoveryTask>();
        using (var cmd = Command(db, @"SELECT TaskId,EventMs,Status,Detail,StartedMs," +
            (hasColumn ? "RsConfirmedUtc" : "CAST(NULL AS datetime2)") + @"
            FROM dbo.BpjsAntrolTaskQueue WHERE Booking=@b AND TaskId BETWEEN @t AND 7 ORDER BY TaskId",
            item.Booking, item.TaskId == 4 ? 2 : item.TaskId - 1))
        using (var reader = cmd.ExecuteReader())
            while (reader.Read())
                tasks.Add(new RecoveryTask { Id = reader.GetInt32(0), Time = reader.GetInt64(1),
                    Status = reader.GetString(2), Confirmed = !reader.IsDBNull(5),
                    Started = reader.IsDBNull(4) ? 0 : reader.GetInt64(4),
                    PreviousGap = (reader.GetInt32(0) == 2 && reader[3] as string == PreviousArrivalGap)
                        || (reader.GetInt32(0) == 4 && reader[3].ToString().StartsWith(PreviousClinicalGap, StringComparison.Ordinal))
                        ? reader[3].ToString() : null,
                    Resume = (reader.GetInt32(0) == 4 && reader[3] as string == BlockedAdmission)
                        || (reader.GetInt32(0) == 2 && reader[3] as string == BlockedArrival) });

        var target = tasks.SingleOrDefault(t => t.Id == item.TaskId);
        if (target == null || target.Status != "Review") throw new RecoveryIssue("Status queue berubah.");
        if (target.PreviousGap != null) target.Resume = true;
        var day = RecoveryDate(target.Time);
        if (item.ReconcileOnly)
        {
            item.Stage = "Rekonsiliasi tanpa pengiriman";
            var recorded = ReadHistory(item.Booking);
            var pending = tasks.Where(t => t.Id == 2 || (t.Id > 2 && t.Status == "Pending")).ToList();
            if (recorded.Any(x => x.Taskid == 99) || !recorded.Any(x => x.Taskid == 1)
                || recorded.Any(x => x.Taskid == 1 && !EarlierOnServiceDay(x.Wakturs, target.Time))
                || pending.Any(t => RecoveryDate(t.Time) != day || !MatchesEvent(item.Booking, t.Id, t.Time, recorded)))
                throw new RecoveryIssue("Riwayat BPJS belum lengkap atau berbeda dari queue.");
            // Preserve the original failed POST audit. A history match is not a new RS acknowledgement.
            using (var tx = db.BeginTransaction())
            {
                foreach (var row in pending)
                using (var cmd = Command(db, @"UPDATE dbo.BpjsAntrolTaskQueue
                    SET Status='Sent',Detail=N'Rekonsiliasi dari riwayat BPJS tanpa pengiriman ulang'
                    WHERE Booking=@b AND TaskId=@t AND Status=@old AND EventMs=@time
                      AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolRecoveryAudit WHERE Booking=@b AND Outcome='Sending')",
                    item.Booking, row.Id))
                {
                    cmd.Transaction = tx;
                    cmd.Parameters.AddWithValue("@old", row.Status);
                    cmd.Parameters.AddWithValue("@time", row.Time);
                    if (cmd.ExecuteNonQuery() != 1) throw new RecoveryIssue("Status queue berubah.");
                }
                tx.Commit();
            }
            item.Status = "Sent";
            item.Message = "Rekonsiliasi dari riwayat BPJS tanpa pengiriman ulang.";
            return;
        }
        item.Stage = "Pengecekan detail booking BPJS";
        var registration = new Service().GetAntreanPerKodeBooking(item.Booking);
        if (registration?.Metadata?.IsAntrolValid != true && registration?.Metadata?.Code != "204")
            throw new RecoveryIssue("Detail booking belum dapat diverifikasi.", registration?.Metadata?.Code);
        var match = registration?.Metadata?.IsAntrolValid == true
            ? registration.Response?.List?.FirstOrDefault(x => x != null && x.Kodebooking == item.Booking)
            : null;
        item.Stage = "Pengecekan riwayat task BPJS";
        var history = match == null ? null : ReadHistory(item.Booking);
        item.Stage = "Validasi waktu dan prasyarat task";
        if (match == null || match.Tanggal != day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            || history == null || !history.Any() || history.Any(x => x.Taskid == 99))
        {
            RecordResult(db, item, target, "Review", registration?.Metadata?.Code == "204"
                ? "Booking belum dapat diverifikasi di BPJS, code 204, No Content."
                : "Periksa tanggal, status booking dan riwayat BPJS. Detail booking "
                + registration?.Metadata?.Code, false, false);
            return;
        }

        var ids = history.Select(x => x.Taskid).ToList();
        var pharmacyStarted = target.Id >= 4 && ids.Contains(6);
        if (target.Id == 4 && target.PreviousGap != null && !pharmacyStarted)
        {
            RecordResult(db, item, target, "Review", "Task 6 belum terkonfirmasi. Periksa riwayat Task 3 dan 4 di BPJS.", false, false);
            return;
        }
        var first = target.Id - 1;
        if (target.Id == 2 && !ids.Contains(2))
        {
            var arrival = tasks.SingleOrDefault(t => t.Id == 1);
            if (arrival != null && arrival.Status == "Sent" && !arrival.Confirmed && ids.All(id => id == 1)
                && CanPostRecovery(match.Status, 2) && RecoveryDate(arrival.Time) == day
                && !ValidArrivalEvidence(item.Booking, arrival.Time, target.Time, history))
            {
                item.Stage = "Verifikasi log Task 1 RS";
                var alternative = FindArrivalEvidence(db, item.Booking, target.Time, history);
                if (alternative == 0)
                {
                    RecordResult(db, item, target, "Review",
                        "Tidak ada log Task 1 RS setelah Task 1 BPJS dan sebelum Task 2.", false, false);
                    return;
                }
                arrival.OriginalTime = arrival.Time;
                arrival.Time = alternative;
            }
        }
        var existingTwo = target.Id == 4 && tasks.RemoveAll(t => t.Id == 2) > 0;
        if (!pharmacyStarted && target.Id == 4 && target.Resume && !existingTwo && history.Any(x => x.Taskid == 2))
        {
            var checkIn = tasks.Single(t => t.Id == 3);
            if (checkIn.Started > 0 && RecoveryDate(checkIn.Started) == day
                && MatchesEvent(item.Booking, 2, checkIn.Started, history)
                && MatchesEvent(item.Booking, 3, checkIn.Time, history)
                && !AdmissionTimeIsOutOfOrder(db, item.Booking, 2, checkIn.Started))
                tasks.Insert(0, new RecoveryTask { Id = 2, Time = checkIn.Started, Status = "Pending", AddCheckIn = true });
        }
        if (target.Id == 4 && history.Any(x => x.Taskid == 1) && history.Any(x => x.Taskid == 3)
            && !history.Any(x => x.Taskid == 2 || x.Taskid > 3))
        {
            var checkIn = tasks.Single(t => t.Id == 3);
            var start = CheckInGapStart(db, item.Booking, checkIn.Time, history);
            if (existingTwo || start == 0 || checkIn.Confirmed || RecoveryDate(start) != day
                || !CanPostRecovery(match.Status, 2) || AdmissionTimeIsOutOfOrder(db, item.Booking, 2, start))
            {
                RecordResult(db, item, target, "Review", "Task 2 belum ada. Periksa waktu mulai check-in dan riwayat BPJS.", false, false);
                return;
            }
            tasks.Insert(0, new RecoveryTask { Id = 2, Time = start, Status = "Pending", AddCheckIn = true });
        }
        if (!pharmacyStarted && target.Id == 5 && !tasks.Any(t => t.Id == 4 && t.Status == "Sent"
            && MatchesEvent(item.Booking, 4, t.Time, history)))
        {
            RecordResult(db, item, target, "Review", "Waktu Task 4 belum terverifikasi di BPJS.", false, false);
            return;
        }
        long previous = 0;
        foreach (var task in tasks)
        {
            if (task.Id == first && (pharmacyStarted || history.Any(x => x.Taskid == target.Id))) continue;
            if (task.Id > target.Id && task.Status == "Sent") continue;
            if (task.Id > target.Id && task.Status != "Pending")
            {
                item.TaskId = task.Id;
                item.Status = "Review";
                item.Message = "Periksa task " + task.Id + " di Monitoring Task.";
                return;
            }
            var today = DateTime.UtcNow.AddHours(7).Date;
            if (day < today.AddDays(-7) || day > today || day != RecoveryDate(task.Time)
                || task.Time / 1000 <= previous / 1000 || task.Status == "Skipped")
            {
                RecordResult(db, item, task.Id == first ? target : task, "Review", "Periksa tanggal dan urutan waktu pelayanan.", false, false);
                return;
            }
            previous = task.Time;

            if (!task.Confirmed && ClinicalGap(task.Id, ids))
            {
                RecordResult(db, item, task, "Review", GapDetail(task.Id, ids), false, false);
                continue;
            }

            var decision = task.AddCheckIn && !history.Any(x => x.Taskid == 2)
                ? "Post" : DecideRecovery(item.Booking, task.Id, task.Time, task.Confirmed, history);
            if (decision == "Sent")
            {
                if (task.Status != "Sent")
                    RecordResult(db, item, task, "Sent", "Terkonfirmasi dari riwayat", false, false);
                continue;
            }
            if (decision != "Post" || !CanPostRecovery(match.Status, task.Id)
                || (task.Id == first && !history.Any(x => x.Taskid == first)))
            {
                RecordResult(db, item, task.Id == first ? target : task, "Review",
                    "Periksa waktu dan prasyarat Task " + task.Id + " di BPJS (" + match.Status + ").", false, false);
                return;
            }

            // Commit before the HTTP call. An interrupted submission must not be picked up twice.
            RecordResult(db, item, task, "Review", "Pengiriman belum terkonfirmasi. Periksa riwayat BPJS.", true, false);
            item.Sending = true;
            item.Stage = "Pengiriman Task " + task.Id;
            var result = new Service().UpdateWaktuAntrianDirect(new ListRequest
                { Kodebooking = item.Booking, Taskid = task.Id, Waktu = task.Time });
            var metadata = result?.Metadata;
            if (metadata == null) throw new RecoveryIssue("Respons BPJS kosong.");
            bool accepted = metadata.IsAntrolValid;
            if (IsDuplicateResponse(task.Id, metadata.Code, metadata.Message))
            {
                item.Stage = "Verifikasi riwayat setelah respons 208";
                history = ReadHistory(item.Booking);
                accepted = history != null && !history.Any(x => x.Taskid == 99)
                    && MatchesEvent(item.Booking, task.Id, task.Time, history);
            }
            RecordResult(db, item, task, accepted ? "Sent" : "Review",
                metadata.Code == "208" && !accepted ? "BPJS 208. Waktu task belum terverifikasi di riwayat BPJS."
                    : metadata.Message ?? "Respons BPJS kosong", false, hasColumn && metadata.IsAntrolValid, true);
            item.Sending = false;
            item.Stage = "Validasi waktu dan prasyarat task";
            if (!accepted) return;
            if (metadata.IsAntrolValid)
                history.Add(new HistoryRow { Kodebooking = item.Booking, Taskid = task.Id,
                    Wakturs = DateTimeOffset.FromUnixTimeMilliseconds(task.Time).ToOffset(TimeSpan.FromHours(7))
                        .ToString("dd-MM-yyyy HH:mm:ss 'WIB'", CultureInfo.InvariantCulture) });
        }
    }

    private static void RecordResult(SqlConnection db, RecoveryItem item, RecoveryTask task, string status,
        string detail, bool posting, bool confirmed, bool complete = false)
    {
        var audit = complete
            ? @"UPDATE dbo.BpjsAntrolRecoveryAudit SET Outcome=@status,Detail=LEFT(@detail,500),FinishedUtc=SYSUTCDATETIME()
                WHERE Booking=@b AND TaskId=@t AND EventMs=@time AND Outcome='Sending';"
            : task.Resume || (task.Id == 5 && task.Status == "Review")
            ? @"UPDATE dbo.BpjsAntrolRecoveryAudit SET PostAttempted=@post,
                    Outcome=CASE WHEN @post=1 THEN 'Sending' ELSE @status END,
                    Detail=LEFT(@detail,500),FinishedUtc=CASE WHEN @post=0 THEN SYSUTCDATETIME() END
                WHERE Booking=@b AND TaskId=@t AND EventMs=@time AND Outcome='Review'
                  AND PreviousStatus=@previous AND PostAttempted=0 AND Detail=@blocked
                  AND EXISTS (SELECT 1 FROM dbo.BpjsAntrolTaskQueue WITH (UPDLOCK,HOLDLOCK)
                      WHERE Booking=@b AND TaskId=@t AND EventMs=@time AND (@t IN (2,4) OR Attempts=0) AND Detail=@blocked);"
            : @"INSERT dbo.BpjsAntrolRecoveryAudit
                (Booking,TaskId,EventMs,PreviousStatus,PreviousDetail,PostAttempted,Outcome,Detail,FinishedUtc)
                SELECT Booking,TaskId,@time,Status,Detail,@post,CASE WHEN @post=1 THEN 'Sending' ELSE @status END,
                    LEFT(@detail,500),CASE WHEN @post=0 THEN SYSUTCDATETIME() END
                FROM dbo.BpjsAntrolTaskQueue WITH (UPDLOCK,HOLDLOCK)
                WHERE Booking=@b AND TaskId=@t AND EventMs=@original AND Status=@old;";
        if (task.AddCheckIn && !complete)
            audit = @"INSERT dbo.BpjsAntrolTaskQueue(Booking,TaskId,EventMs,StartedMs)
                SELECT @b,2,@time,@time WHERE NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolTaskQueue
                    WITH (UPDLOCK,HOLDLOCK) WHERE Booking=@b AND TaskId=2);
                IF @@ROWCOUNT<>1 THROW 50001,'Task 2 sudah tercatat.',1;" + audit;
        using (var tx = db.BeginTransaction())
        using (var cmd = Command(db, audit + @"
            IF @@ROWCOUNT<>1 THROW 50001,'Data audit berubah.',1;
            UPDATE dbo.BpjsAntrolTaskQueue SET Status=@status, Detail=LEFT(@detail,500), Attempts=Attempts+@post"
            + (confirmed ? ", RsConfirmedUtc=SYSUTCDATETIME()" : "") + @"
            WHERE Booking=@b AND TaskId=@t AND EventMs=@original AND Status=@old;
            IF @@ROWCOUNT<>1 THROW 50001,'Data queue berubah.',1;", item.Booking, task.Id))
        {
            cmd.Transaction = tx;
            cmd.Parameters.AddWithValue("@time", task.Time);
            cmd.Parameters.AddWithValue("@original", task.OriginalTime ?? task.Time);
            cmd.Parameters.AddWithValue("@old", task.Status);
            cmd.Parameters.AddWithValue("@blocked", task.PreviousGap ?? (task.Resume
                ? (task.Id == 2 ? BlockedArrival : BlockedAdmission) : BlockedTaskFive));
            cmd.Parameters.AddWithValue("@previous", task.Resume ? "Review" : "Pending");
            cmd.Parameters.AddWithValue("@status", status);
            cmd.Parameters.AddWithValue("@detail", detail);
            cmd.Parameters.AddWithValue("@post", posting ? 1 : 0);
            cmd.ExecuteNonQuery();
            tx.Commit();
        }
        task.Status = item.Status = status;
        item.TaskId = task.Id;
        item.Message = detail;
    }
}
}

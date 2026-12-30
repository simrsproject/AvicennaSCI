using System;
using Temiang.Dal.Interfaces;
using System.Data.SqlClient;
using System.Linq;
using Temiang.Avicenna.Common;
using BpjsAntrian = Temiang.Avicenna.Common.BPJS.Antrian;

namespace Temiang.Avicenna.Common.BPJS.Antrian
{
public static partial class AntrolTaskQueueService
{
    public static bool QueueEnabled
    {
        get
        {
            return string.Equals(System.Configuration.ConfigurationManager.AppSettings["BpjsAntrolTaskQueueEnabled"], "true", StringComparison.OrdinalIgnoreCase)
                && string.Equals(AppSession.Parameter.HealthcareID, "RSI", StringComparison.OrdinalIgnoreCase);
        }
    }

    public static bool AdmissionQueueEnabled
    {
        get
        {
            return string.Equals(System.Configuration.ConfigurationManager.AppSettings["BpjsAntrolAdmissionQueueEnabled"], "true", StringComparison.OrdinalIgnoreCase)
                && QueueEnabled;
        }
    }

    // Estimated admission times when separate arrival/service timestamps are unavailable.
    // Keep the legacy two-minute spacing when it fits, bounded by registration completion.
    public static long[] EstimateAdmissionTimes(DateTimeOffset started, DateTimeOffset finished)
    {
        long end = finished.ToUnixTimeMilliseconds() / 1000 * 1000;
        long first = Math.Min(started.ToUnixTimeMilliseconds() / 1000 * 1000, end - 2000);
        long second = Math.Min(first + 120000, end - 1000);
        return new[] { first, second, end };
    }

    public static void EnqueueAdmission(string booking, int task, long eventMs)
    {
        if (string.IsNullOrWhiteSpace(booking) || booking.Trim().Length > 50
            || task < 1 || task > 3 || eventMs <= 0)
            throw new ArgumentException("Data task admisi tidak valid.");

        var parameters = new esParameters();
        parameters.Add("Booking", booking.Trim(), esParameterDirection.Input, System.Data.DbType.String, 50);
        parameters.Add("TaskId", task, esParameterDirection.Input, System.Data.DbType.Int32, 0);
        parameters.Add("EventMs", eventMs, esParameterDirection.Input, System.Data.DbType.Int64, 0);
        new Temiang.Dal.Core.esUtility().ExecuteNonQuery("dbo", "BpjsAntrolEnqueueAdmission", parameters);
    }

    public static string ScheduleManualTask(string booking, int task, long eventMs)
    {
        if (string.IsNullOrWhiteSpace(booking) || booking.Trim().Length > 50 || task < 1 || task > 7 || eventMs <= 0)
            throw new ArgumentException("Data task tidak valid.");

        var info = esConfigSettings.ConnectionInfo;
        using (var db = new SqlConnection(info.Connections[info.Default].ConnectionString))
        {
            db.Open();
            using (var command = Command(db, @"DECLARE @lock int;
                EXEC @lock=sys.sp_getapplock @Resource='BpjsAntrolTaskQueue.Worker',
                    @LockMode='Exclusive',@LockOwner='Session',@LockTimeout=0;
                IF @lock < 0
                    THROW 50001,'Worker sedang memproses task. Silakan coba kembali.',1;
                SELECT Status,EventMs FROM dbo.BpjsAntrolTaskQueue WHERE Booking=@b AND TaskId=@t;", booking.Trim(), task))
            {
                string status = null;
                long originalTime = 0;
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        status = reader.GetString(0);
                        originalTime = reader.GetInt64(1);
                    }
                }

                if (status == "Sent" || status == "Skipped")
                    return "Task sudah " + status + ". Pengiriman ulang tidak dijadwalkan.";
                if (status != null && originalTime != eventMs)
                    return "Task sudah tercatat dengan waktu berbeda. Gunakan waktu pelayanan asli pada Monitoring Task.";
                if (status == "Pending")
                    return "Task masih Pending. Worker akan memproses sesuai jadwal retry.";

                using (var save = Command(db, @"IF EXISTS
                    (SELECT 1 FROM dbo.BpjsAntrolTaskQueue WITH (UPDLOCK,HOLDLOCK) WHERE Booking=@b AND TaskId=@t)
                    UPDATE dbo.BpjsAntrolTaskQueue SET Status='Pending',DueUtc=SYSUTCDATETIME()
                    WHERE Booking=@b AND TaskId=@t AND Status='Review';
                    ELSE
                    INSERT dbo.BpjsAntrolTaskQueue(Booking,TaskId,EventMs,StartedMs)
                    VALUES(@b,@t,@time,@time);", booking.Trim(), task))
                {
                    save.Parameters.Add("@time", System.Data.SqlDbType.BigInt).Value = eventMs;
                    using (var transaction = db.BeginTransaction(System.Data.IsolationLevel.Serializable))
                    {
                        save.Transaction = transaction;
                        save.ExecuteNonQuery();
                        transaction.Commit();
                    }
                }
                return "Task dijadwalkan melalui queue. Worker akan memeriksa riwayat BPJS sebelum mengirim.";
            }
        }
    }
    public static bool EmrQueueEnabled
    {
        get
        {
            return string.Equals(System.Configuration.ConfigurationManager.AppSettings["BpjsAntrolEmrQueueEnabled"], "true", StringComparison.OrdinalIgnoreCase)
                && QueueEnabled;
        }
    }

    public static bool PharmacyQueueEnabled
    {
        get
        {
            return EmrQueueEnabled
                && string.Equals(System.Configuration.ConfigurationManager.AppSettings["BpjsAntrolPharmacyQueueEnabled"], "true", StringComparison.OrdinalIgnoreCase);
        }
    }

    public enum PharmacyRoute { Ignore, Queue, Direct }

    public static PharmacyRoute RecordPharmacy(string booking, string prescriptionNo, int task, long eventMs)
    {
        if (!string.Equals(AppSession.Parameter.HealthcareID, "RSI", StringComparison.OrdinalIgnoreCase))
            return PharmacyRoute.Direct;
        if (string.IsNullOrWhiteSpace(booking) || booking.Length > 50
            || string.IsNullOrWhiteSpace(prescriptionNo) || prescriptionNo.Length > 50
            || (task != 6 && task != 7) || eventMs <= 0)
            throw new ArgumentException("Invalid pharmacy task.");

        var parameters = new esParameters();
        parameters.Add("Booking", booking, esParameterDirection.Input, System.Data.DbType.String, 50);
        parameters.Add("PrescriptionNo", prescriptionNo, esParameterDirection.Input, System.Data.DbType.String, 50);
        parameters.Add("TaskId", task, esParameterDirection.Input, System.Data.DbType.Int32, 0);
        parameters.Add("EventMs", eventMs, esParameterDirection.Input, System.Data.DbType.Int64, 0);
        parameters.Add("UseQueue", PharmacyQueueEnabled, esParameterDirection.Input, System.Data.DbType.Boolean, 0);
        // The DAL quotes schema and procedure names separately.
        var result = new Temiang.Dal.Core.esUtility().FillDataTable(
            "dbo", "BpjsAntrolRecordPharmacy", parameters);
        switch (result.Rows[0]["Route"] as string)
        {
            case "Queue": return PharmacyRoute.Queue;
            case "Direct": return PharmacyRoute.Direct;
            case "Ignore": return PharmacyRoute.Ignore;
            default: throw new InvalidOperationException("Invalid Antrol pharmacy route.");
        }
    }
    public static void EnqueueAttendance(string booking, int task, long eventMs)
    {
        if (eventMs <= 0)
            throw new InvalidOperationException("Waktu attendance belum tercatat.");

        var info = esConfigSettings.ConnectionInfo;
        using (var db = new SqlConnection(info.Connections[info.Default].ConnectionString))
        using (var cmd = Command(db, @"INSERT dbo.BpjsAntrolTaskQueue(Booking,TaskId,EventMs,StartedMs)
            SELECT @b,@t,@time,@time WHERE NOT EXISTS
            (SELECT 1 FROM dbo.BpjsAntrolTaskQueue WITH (UPDLOCK,HOLDLOCK) WHERE Booking=@b AND TaskId=@t)", booking, task))
        {
            cmd.Parameters.Add("@time", System.Data.SqlDbType.BigInt).Value = eventMs;
            db.Open();
            cmd.ExecuteNonQuery();
        }
    }

    private static SqlCommand Command(SqlConnection db, string sql, string booking, int task)
    {
        var cmd = new SqlCommand(sql, db);
        cmd.Parameters.AddWithValue("@b", booking);
        cmd.Parameters.AddWithValue("@t", task);
        return cmd;
    }

    private static void Finish(SqlConnection db, string booking, int task, string status, string detail, bool saveConfirmation = false)
    {
        var confirmation = saveConfirmation ? ", RsConfirmedUtc=SYSUTCDATETIME()" : string.Empty;
        using (var cmd = Command(db, @"UPDATE dbo.BpjsAntrolTaskQueue
            SET Status=@status, Detail=LEFT(@detail,500), DueUtc=DATEADD(minute,5,SYSUTCDATETIME())" + confirmation + @"
            WHERE Booking=@b AND TaskId=@t", booking, task))
        {
            cmd.Parameters.AddWithValue("@status", status);
            cmd.Parameters.AddWithValue("@detail", detail ?? "");
            cmd.ExecuteNonQuery();
        }
    }

    private static bool RequiresHospitalConfirmation(int task)
    {
        return task == 1 || task == 3;
    }

    private static string HistoryStatus(int task, System.Collections.Generic.IEnumerable<int> ids)
    {
        // Mobile JKN can record 1 or 3 before the hospital sends its own event.
        // A later completed stage closes the gap without replaying an older event.
        if (RequiresHospitalConfirmation(task))
        {
            if (ids.Contains(99)) return "Skipped";
            // Pharmacy can start independently of the clinical tasks.
            bool passed = task == 3 ? ids.Contains(4) || ids.Contains(5)
                : ids.Any(id => id > task && id <= 7);
            if (passed) return ids.Contains(task) ? "Sent" : "Skipped";
            return null;
        }
        if (ids.Contains(task)) return "Sent";
        if (ids.Contains(99) || (task <= 2 && ids.Any(id => id > task && id <= 7)))
            return "Skipped";
        return null;
    }

    private static bool IsDuplicateResponse(int task, string code, string message)
    {
        return code == "208" && string.Equals(message?.Trim().TrimEnd('.'),
            "TaskId=" + task + " sudah ada", StringComparison.OrdinalIgnoreCase);
    }

    private static bool MatchesEvent(string booking, int task, long time,
        System.Collections.Generic.IEnumerable<BpjsAntrian.List.TaskId.Response.List> rows)
    {
        if (rows == null) return false;
        var localTime = DateTimeOffset.FromUnixTimeMilliseconds(time).ToOffset(TimeSpan.FromHours(7))
            .ToString("dd-MM-yyyy HH:mm:ss 'WIB'", System.Globalization.CultureInfo.InvariantCulture);
        return rows.Any(row => row != null && row.Kodebooking == booking
            && row.Taskid == task && row.Wakturs == localTime);
    }

    private static bool EarlierOnServiceDay(string value, long time)
    {
        DateTime recorded;
        var local = DateTimeOffset.FromUnixTimeMilliseconds(time / 1000 * 1000)
            .ToOffset(TimeSpan.FromHours(7)).DateTime;
        return DateTime.TryParseExact(value, "dd-MM-yyyy HH:mm:ss 'WIB'",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out recorded)
            && recorded.Date == local.Date && recorded < local;
    }

    // A null result leaves the caller's prerequisite and booking checks in force.
    private static string AdmissionHistoryStatus(string booking, int task, long time,
        System.Collections.Generic.IEnumerable<BpjsAntrian.List.TaskId.Response.List> rows)
    {
        var same = rows.Where(x => x != null && x.Kodebooking == booking && x.Taskid == task).ToList();
        if (!same.Any()) return null;
        if (MatchesEvent(booking, task, time, same)) return "Sent";
        if (!RequiresHospitalConfirmation(task) || !same.All(x => EarlierOnServiceDay(x.Wakturs, time)))
            return "Review";
        return null;
    }

    private static bool AdmissionTimeIsOutOfOrder(SqlConnection db, string booking, int task, long time)
    {
        using (var cmd = Command(db, @"SELECT COUNT(*) FROM dbo.BpjsAntrolTaskQueue
            WHERE Booking=@b AND TaskId BETWEEN 1 AND 7
            AND ((TaskId<@t AND EventMs/1000>=@time/1000) OR (TaskId>@t AND EventMs/1000<=@time/1000))", booking, task))
        {
            cmd.Parameters.Add("@time", System.Data.SqlDbType.BigInt).Value = time;
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    private static bool HasQueuedTaskOne(SqlConnection db, string booking)
    {
        using (var cmd = Command(db, @"SELECT COUNT(*) FROM dbo.BpjsAntrolTaskQueue
            WHERE Booking=@b AND TaskId=@t", booking, 1))
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static string EmptyHistoryIssue(int task, long time, string date, string status)
    {
        if (string.IsNullOrWhiteSpace(date))
            return "Booking belum dapat diverifikasi di BPJS";
        var serviceDate = DateTimeOffset.FromUnixTimeMilliseconds(time).ToOffset(TimeSpan.FromHours(7));
        if (date != serviceDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
            return "Tanggal booking BPJS berbeda dari tanggal pelayanan di queue.";
        if (task >= 4)
            return "Booking ditemukan, tetapi riwayat BPJS kosong. Periksa task " + (task - 1) + ".";
        if (!string.Equals(status, "Belum dilayani", StringComparison.OrdinalIgnoreCase))
            return "Periksa status booking BPJS: " + (status ?? "tidak tersedia");
        return null;
    }

    // Only an earlier Task 3 can coexist with a missing hospital admission start.
    private static bool ValidCheckInGap(string booking, long arrival, long started, long finished,
        System.Collections.Generic.List<BpjsAntrian.List.TaskId.Response.List> rows)
    {
        if (rows == null || rows.Any(x => x == null || x.Kodebooking != booking || (x.Taskid != 1 && x.Taskid != 3))
            || !MatchesEvent(booking, 1, arrival, rows) || started <= 0
            || arrival / 1000 >= started / 1000 || started / 1000 >= finished / 1000
            || RecoveryDate(arrival) != RecoveryDate(finished)) return false;

        return rows.Any(x => x.Taskid == 3) && rows.All(x => EarlierOnServiceDay(x.Wakturs, started));
    }

    private static long CheckInGapStart(SqlConnection db, string booking, long finished,
        System.Collections.Generic.List<BpjsAntrian.List.TaskId.Response.List> rows)
    {
        using (var cmd = Command(db, @"SELECT a.EventMs,c.StartedMs,c.EventMs
            FROM dbo.BpjsAntrolTaskQueue c JOIN dbo.BpjsAntrolTaskQueue a ON a.Booking=c.Booking
            WHERE c.Booking=@b AND c.TaskId=@t AND a.TaskId=1 AND a.Status='Sent'
              AND c.Status IN ('Pending','Sent')", booking, 3))
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read() || r.IsDBNull(1) || (finished != 0 && finished != r.GetInt64(2))) return 0;
            var started = r.GetInt64(1);
            return ValidCheckInGap(booking, r.GetInt64(0), started, r.GetInt64(2), rows) ? started : 0;
        }
    }

    private static bool ProcessOne(SqlConnection db, string bookingFilter, bool hasConfirmationColumn)
    {
        string booking;
        bool alreadyConfirmed, clinicalReview;
        int task, attempts;
        long time;
        var confirmation = hasConfirmationColumn ? "inserted.RsConfirmedUtc" : "CAST(NULL AS datetime2)";
        using (var cmd = new SqlCommand(@";WITH work AS (
            SELECT TOP(1) q.* FROM dbo.BpjsAntrolTaskQueue q
            WHERE Status='Pending' AND DueUtc<=SYSUTCDATETIME() AND (@booking IS NULL OR Booking=@booking)
            AND NOT EXISTS (SELECT 1 FROM dbo.BpjsAntrolTaskQueue p
                WHERE p.Booking=q.Booking AND p.TaskId<q.TaskId AND p.Status NOT IN ('Sent','Skipped')
                  AND NOT (q.TaskId BETWEEN 5 AND 7 AND p.TaskId IN (4,5) AND p.Status='Review'
                    AND EXISTS (SELECT 1 FROM dbo.BpjsAntrolTaskQueue f
                        WHERE f.Booking=q.Booking AND f.TaskId=7 AND f.Status='Pending')))
            ORDER BY DueUtc, Booking, TaskId)
            UPDATE work SET Attempts=Attempts+1, DueUtc=DATEADD(minute,5,SYSUTCDATETIME())
            OUTPUT inserted.Booking,inserted.TaskId,inserted.EventMs,inserted.Attempts," + confirmation + ";", db))
        {
        cmd.Parameters.Add("@booking", System.Data.SqlDbType.NVarChar, 50).Value = (object)bookingFilter ?? DBNull.Value;
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) return false;
            booking=r.GetString(0); task=r.GetInt32(1); time=r.GetInt64(2); attempts=r.GetInt32(3);
            alreadyConfirmed = !r.IsDBNull(4);
        }

        }
        if (alreadyConfirmed)
        {
            Finish(db, booking, task, "Sent", "Pengiriman RS sudah terkonfirmasi sebelumnya.");
            return true;
        }
        bool awaitingConfirmation = false;
        try
        {
            // Reviewed clinical tasks allow a history lookup, never an unconditional POST.
            clinicalReview = false;
            if (task >= 5 && task <= 7)
                using (var cmd = Command(db, @"SELECT COUNT(*) FROM dbo.BpjsAntrolTaskQueue
                    WHERE Booking=@b AND TaskId IN (4,5) AND TaskId<@t AND Status='Review'", booking, task))
                    clinicalReview = (int)cmd.ExecuteScalar() > 0;
            var history = new BpjsAntrian.Service().GetListWaktuTaskId(
                new BpjsAntrian.List.TaskId.Request.Root { Kodebooking=booking }, 10000);
            bool confirmedEmpty = false;
            if (Convert.ToString(history?.Metadata?.Code) == "204"
                && (history.Response == null || !history.Response.Any()))
            {
                var registration = new BpjsAntrian.Service().GetAntreanPerKodeBooking(booking);
                var match = registration?.Metadata?.IsAntrolValid == true
                    ? registration.Response?.List?.FirstOrDefault(row => row != null && row.Kodebooking == booking)
                    : null;
                var issue = EmptyHistoryIssue(task, time, match?.Tanggal, match?.Status);
                if (issue != null)
                {
                    var metadata = registration?.Metadata;
                    if (metadata?.IsAntrolValid != true && !string.IsNullOrWhiteSpace(metadata?.Code))
                    {
                        issue += ", code " + metadata.Code;
                        if (!string.IsNullOrWhiteSpace(metadata.Message))
                            issue += ", " + metadata.Message.Trim();
                    }
                    Finish(db, booking, task, attempts >= 5 ? "Review" : "Pending", issue);
                    return true;
                }
                confirmedEmpty = true;
            }
            if (!confirmedEmpty && (history == null || history.Metadata == null || !history.Metadata.IsAntrolValid || history.Response == null))
                throw new InvalidOperationException("Riwayat BPJS belum dapat dipastikan. Code="
                    + (history == null || history.Metadata == null ? "null" : history.Metadata.Code) + ", Message="
                    + (history == null || history.Metadata == null ? "Respons kosong" : history.Metadata.Message));
            var ids = confirmedEmpty ? new System.Collections.Generic.List<int>()
                : history.Response.Where(x => x != null && x.Kodebooking == booking).Select(x => x.Taskid).ToList();
            if (!confirmedEmpty && history.Response.Any() && ids.Count == 0)
                throw new InvalidOperationException("Riwayat BPJS tidak sesuai dengan kode booking.");
            var historyStatus = HistoryStatus(task, ids);
            if (task == 7 && ids.Contains(6) && (!ids.Contains(4) || !ids.Contains(5)))
                clinicalReview = true;
            if (clinicalReview && !ids.Contains(99))
            {
                if (!ids.Contains(6))
                {
                    Finish(db, booking, task, attempts >= 5 ? "Review" : "Pending",
                        "Task poli masih Review dan Task 6 belum terkonfirmasi di BPJS.");
                    return true;
                }
                var decision = DecideRecovery(booking, task, time, false, history.Response);
                if (decision == "Sent") historyStatus = "Sent";
                else if (task != 7 || decision != "Post" || AdmissionTimeIsOutOfOrder(db, booking, task, time))
                    historyStatus = "Review";
                else
                {
                    var registration = new BpjsAntrian.Service().GetAntreanPerKodeBooking(booking);
                    var match = registration?.Metadata?.IsAntrolValid == true
                        ? registration.Response?.List?.FirstOrDefault(x => x != null && x.Kodebooking == booking)
                        : null;
                    var day = RecoveryDate(time);
                    var today = DateTime.UtcNow.AddHours(7).Date;
                    if (day < today.AddDays(-7) || day > today || match == null || !CanPostRecovery(match.Status, task)
                        || match.Tanggal != day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
                    {
                        Finish(db, booking, task, "Review", "Periksa tanggal pelayanan dan status booking BPJS sebelum Task 7.");
                        return true;
                    }
                }
            }
            if (ClinicalGap(task, ids))
            {
                Finish(db, booking, task, "Review", GapDetail(task, ids));
                return true;
            }
            if (task <= 3 && !confirmedEmpty && !ids.Contains(99)
                && (historyStatus == null || task == 2 && ids.Contains(2)))
                historyStatus = AdmissionHistoryStatus(booking, task, time, history.Response);
            var gap = (task == 2 || task == 3) && ids.Contains(1) && !ids.Contains(2)
                && ids.Contains(3) && !ids.Any(id => id > 3);
            if (gap)
            {
                var started = CheckInGapStart(db, booking, task == 3 ? time : 0, history.Response);
                if (started == 0 || (task == 2 && time != started))
                {
                    if (task == 3 && MatchesEvent(booking, 3, time, history.Response))
                        Finish(db, booking, task, "Sent", "Waktu task sesuai dengan riwayat BPJS.");
                    else
                        Finish(db, booking, task, "Review", "Task 2 belum ada. Periksa waktu mulai check-in dan riwayat BPJS.");
                    return true;
                }
                // The earlier Task 3 must not cause the check-in's Task 2 to be skipped.
                historyStatus = null;
            }
            if (historyStatus == "Sent")
                Finish(db, booking, task, "Sent", "Terkonfirmasi dari riwayat");
            else if (historyStatus == "Review")
                Finish(db, booking, task, "Review", "Periksa waktu Task " + task + " di BPJS dan waktu pelayanan RS.");
            else if (historyStatus == "Skipped")
                Finish(db, booking, task, "Skipped", "Booking batal atau tahap admisi sudah terlewati di BPJS");
            else if (task <= 2 && AdmissionTimeIsOutOfOrder(db, booking, task, time))
                Finish(db, booking, task, "Review", "Urutan waktu admisi tidak sesuai dengan waktu task lain di queue. Periksa waktu kejadian asli.");
            else if (task == 2 && !ids.Contains(1) && HasQueuedTaskOne(db, booking))
                Finish(db, booking, task, attempts >= 5 ? "Review" : "Pending", "Menunggu task 1 terlihat di riwayat BPJS");
            else if (task == 2 && !ids.Contains(1))
                Finish(db, booking, task, "Review", "Task 1 kedatangan belum tercatat di queue atau riwayat BPJS. Periksa waktu kedatangan asli.");
            else if (task >= 4 && !ids.Contains(task - 1))
                Finish(db, booking, task, attempts >= 5 ? "Review" : "Pending", "Menunggu task " + (task - 1));
            else if (task == 3 && ids.Contains(1) && !ids.Contains(2) && (!ids.Contains(3) || gap))
            {
                using (var cmd = Command(db, @"INSERT dbo.BpjsAntrolTaskQueue(Booking,TaskId,EventMs,StartedMs)
                    SELECT Booking,2,StartedMs,StartedMs FROM dbo.BpjsAntrolTaskQueue
                    WHERE Booking=@b AND TaskId=@t AND NOT EXISTS
                    (SELECT 1 FROM dbo.BpjsAntrolTaskQueue WITH (UPDLOCK,HOLDLOCK) WHERE Booking=@b AND TaskId=2);
                    DECLARE @added int = @@ROWCOUNT;
                    IF @added = 1
                        UPDATE dbo.BpjsAntrolTaskQueue SET DueUtc=SYSUTCDATETIME()
                        WHERE Booking=@b AND TaskId=3 AND Status='Pending';
                    SELECT @added;", booking, task))
                    if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        Finish(db, booking, task, attempts >= 5 ? "Review" : "Pending", "Task 2 belum terlihat di riwayat");
            }
            else
            {
                // Persist uncertainty before POST so a crash cannot trigger a blind resend.
                if (RequiresHospitalConfirmation(task) || (task == 2 && gap) || clinicalReview)
                {
                    using (var cmd = Command(db, @"UPDATE dbo.BpjsAntrolTaskQueue
                        SET Status='Review', Detail=N'Pengiriman RS belum terkonfirmasi. Periksa BPJS sebelum mengirim ulang.'
                        WHERE Booking=@b AND TaskId=@t AND EventMs=@time AND Status='Pending'", booking, task))
                    {
                        cmd.Parameters.Add("@time", System.Data.SqlDbType.BigInt).Value = time;
                        if (cmd.ExecuteNonQuery() != 1) return true;
                    }
                    awaitingConfirmation = true;
                }
                var result = new BpjsAntrian.Service().UpdateWaktuAntrianDirect(
                    new BpjsAntrian.Update.WaktuAntrian.Request.Root { Kodebooking=booking, Taskid=task, Waktu=time });
                if (result == null || result.Metadata == null || string.IsNullOrWhiteSpace(result.Metadata.Code))
                    throw new InvalidOperationException("Respons pengiriman kosong");
                var detail = result.Metadata.Message;
                if (IsDuplicateResponse(task, result.Metadata.Code, detail))
                {
                    // A duplicate is not a fresh hospital acknowledgement.
                    awaitingConfirmation = true;
                    var check = new BpjsAntrian.Service().GetListWaktuTaskId(
                        new BpjsAntrian.List.TaskId.Request.Root { Kodebooking = booking }, 10000);
                    bool matched = check?.Metadata?.IsAntrolValid == true
                        && MatchesEvent(booking, task, time, check.Response);
                    Finish(db, booking, task, matched ? "Sent" : "Review", "BPJS 208, " + detail
                        + (matched ? ". Waktu sesuai riwayat BPJS." : ". Waktu belum terverifikasi di riwayat BPJS."));
                    return true;
                }
                if (awaitingConfirmation)
                    detail = "Pengiriman RS [" + result.Metadata.Code + "] " + detail;
                var accepted = result.Metadata.IsAntrolValid;
                Finish(db, booking, task, accepted ? "Sent" : "Review", detail,
                    saveConfirmation: accepted && hasConfirmationColumn);
            }
        }
        catch (SqlException) { throw; }
        catch (Exception ex)
        {
            if (awaitingConfirmation)
                Finish(db, booking, task, "Review", "Hasil pengiriman RS belum pasti. Periksa BPJS sebelum mengirim ulang. " + ex.GetType().Name);
            else
                Finish(db, booking, task, attempts >= 5 ? "Review" : "Pending", ex.GetType().Name + ": " + ex.Message);
        }
        return true;
    }

    public static int Run(string booking = null)
    {
        return WithWorkerLock((db, hasConfirmationColumn) =>
        {
            int count = 0;
            while (count < (booking == null ? 10 : 3) && ProcessOne(db, booking, hasConfirmationColumn)) count++;
            return count;
        }, 0);
    }

    private static T WithWorkerLock<T>(Func<SqlConnection, bool, T> action, T busy)
    {
        var connectionInfo = esConfigSettings.ConnectionInfo;
        using (var db = new SqlConnection(connectionInfo.Connections[connectionInfo.Default].ConnectionString))
        {
            db.Open();
            using (var cmd = new SqlCommand(@"DECLARE @r int; EXEC @r=sys.sp_getapplock
                @Resource='BpjsAntrolTaskQueue.Worker',@LockMode='Exclusive',@LockOwner='Session',@LockTimeout=0; SELECT @r", db))
            {
                int result = Convert.ToInt32(cmd.ExecuteScalar());
                if (result == -1) return busy;
                if (result < 0) throw new InvalidOperationException("Queue lock failed");
            }
            try
            {
                // Check once per run so migration 004 takes effect without restarting IIS.
                bool hasConfirmationColumn;
                using (var column = new SqlCommand("SELECT COL_LENGTH('dbo.BpjsAntrolTaskQueue', 'RsConfirmedUtc')", db))
                    hasConfirmationColumn = column.ExecuteScalar() != DBNull.Value;

                return action(db, hasConfirmationColumn);
            }
            finally
            {
                using (var release = new SqlCommand(@"EXEC sys.sp_releaseapplock
                    @Resource='BpjsAntrolTaskQueue.Worker', @LockOwner='Session';", db))
                    release.ExecuteNonQuery();
            }
        }
    }
}
}

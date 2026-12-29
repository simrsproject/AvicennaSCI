using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.BPJS.Antrian;
using List = Temiang.Avicenna.Common.BPJS.Antrian.List;

namespace Temiang.Avicenna.Tests.Bridging
{
    [TestClass]
    public class AntrolTaskQueueHistoryTests
    {
        [DataTestMethod]
        [DataRow(600, 0, 120)]
        [DataRow(60, 0, 59)]
        [DataRow(1, -1, 0)]
        [DataRow(0, -2, -1)]
        [DataRow(-30, -32, -31)]
        public void EstimatedAdmissionTimesAreDistinctAndBoundedByCompletion(int duration, int firstOffset, int secondOffset)
        {
            var start = new System.DateTimeOffset(2026, 12, 7, 10, 0, 0, System.TimeSpan.FromHours(7));
            var finish = start.AddSeconds(duration);
            var times = AntrolTaskQueueService.EstimateAdmissionTimes(start, finish);
            Assert.AreEqual(start.AddSeconds(firstOffset).ToUnixTimeMilliseconds(), times[0]);
            Assert.AreEqual(start.AddSeconds(secondOffset).ToUnixTimeMilliseconds(), times[1]);
            Assert.AreEqual(finish.ToUnixTimeMilliseconds(), times[2]);
            Assert.IsTrue(times[0] < times[1] && times[1] < times[2]);
        }

        [DataTestMethod]
        [DataRow(1, new int[] { 1, 3 }, "Sent")]
        [DataRow(1, new int[] { 2 }, "Skipped")]
        [DataRow(1, new int[] { 3 }, "Skipped")]
        [DataRow(2, new int[] { 3 }, "Skipped")]
        [DataRow(1, new int[] { 99 }, "Skipped")]
        [DataRow(1, new int[] { 1, 2 }, "Sent")]
        [DataRow(1, new int[] { 1, 99 }, "Skipped")]
        [DataRow(3, new int[] { 3, 99 }, "Skipped")]
        [DataRow(3, new int[] { 3, 4 }, "Sent")]
        [DataRow(3, new int[] { 3, 3, 4 }, "Sent")]
        [DataRow(3, new int[] { 4 }, "Skipped")]
        [DataRow(2, new int[] { 2 }, "Sent")]
        [DataRow(4, new int[] { 4 }, "Sent")]
        [DataRow(5, new int[] { 5 }, "Sent")]
        [DataRow(6, new int[] { 6 }, "Sent")]
        [DataRow(7, new int[] { 7 }, "Sent")]
        public void ExistingOrPassedTaskIsNotSentAgain(int task, int[] history, string expected)
        {
            Assert.AreEqual(expected, Status(task, history));
        }

        [TestMethod]
        public void MobileCheckInDoesNotConfirmHospitalSubmission()
        {
            Assert.IsNull(Status(1, new[] { 1, 1 }));
            Assert.IsNull(Status(3, new[] { 3, 3, 3 }));
            Assert.IsNull(Status(1, new[] { 1 }));
            Assert.IsNull(Status(3, new[] { 3 }));
            Assert.IsNull(Status(3, new[] { 1, 2, 3 }));
            Assert.IsNull(Status(3, new[] { 3, 6 }));
            Assert.IsNull(Status(3, new int[0]));
        }

        [TestMethod]
        public void EmptyHistoryLeavesTheSavedAdmissionTaskEligibleForSending()
        {
            Assert.IsNull(Status(1, new int[0]));
        }

        [TestMethod]
        public void TaskTwoCanProceedAfterTaskOne()
        {
            Assert.IsNull(Status(2, new[] { 1 }));
        }

        [TestMethod]
        public void LaterPharmacyTaskDoesNotConfirmAnEarlierClinicalTask()
        {
            Assert.IsNull(Status(4, new[] { 7 }));
        }

        [DataTestMethod]
        [DataRow(3, "2026-12-22", "Belum dilayani", true)]
        [DataRow(1, "2026-12-22", "Belum dilayani", true)]
        [DataRow(1, "2027-01-02", "Belum dilayani", false)]
        [DataRow(3, null, null, false)]
        [DataRow(3, "2026-12-22", "Batal", false)]
        [DataRow(4, "2026-12-22", "Belum dilayani", false)]
        [DataRow(6, "2026-12-22", "Belum dilayani", false)]
        public void EmptyHistoryRequiresMatchingBookingAndServiceDay(int task, string date, string status, bool allowed)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("EmptyHistoryIssue", BindingFlags.NonPublic | BindingFlags.Static);
            var time = new System.DateTimeOffset(2026, 12, 21, 17, 1, 0, System.TimeSpan.Zero);
            var issue = method.Invoke(null, new object[] { task, time.ToUnixTimeMilliseconds(), date, status });
            Assert.AreEqual(allowed, issue == null);
        }

        [DataTestMethod]
        [DataRow("208", "TaskId=5 sudah ada", true)]
        [DataRow("208", "TaskId=3 sudah ada", false)]
        [DataRow("208", "TaskId=5 belum ada", false)]
        [DataRow("201", "TaskId=5 sudah ada", false)]
        public void DuplicateMustIdentifyRequestedTask(string code, string message, bool expected)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("IsDuplicateResponse", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { 5, code, message }));
        }

        [DataTestMethod]
        [DataRow("TEST", 3, "22-12-2026 13:34:41 WIB", true)]
        [DataRow("TEST", 3, "22-12-2026 12:48:19 WIB", false)]
        [DataRow("OTHER", 3, "22-12-2026 13:34:41 WIB", false)]
        [DataRow("TEST", 4, "22-12-2026 13:34:41 WIB", false)]
        public void ReconciliationChecksBookingTaskAndHospitalTime(string booking, int task, string time, bool expected)
        {
            var rows = new[] {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3, Wakturs = "22-12-2026 12:48:19 WIB" },
                new List.TaskId.Response.List { Kodebooking = booking, Taskid = task, Wakturs = time }
            };
            var method = typeof(AntrolTaskQueueService).GetMethod("MatchesEvent", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { "TEST", 3, 1797921281999L, rows }));
        }

        [DataTestMethod]
        [DataRow(3, "16-12-2026 07:26:20 WIB", false, "Post")]
        [DataRow(3, "16-12-2026 07:26:20 WIB", true, "Sent")]
        [DataRow(3, "16-12-2026 07:26:45 WIB", false, "Sent")]
        [DataRow(3, "15-12-2026 07:26:20 WIB", false, "Review")]
        [DataRow(3, "16-12-2026 07:27:00 WIB", false, "Review")]
        [DataRow(99, "", false, "Review")]
        [DataRow(6, "", false, "Review")]
        public void RecoveryProtectsExistingHospitalEvents(int id, string time, bool confirmed, string expected)
        {
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>
            {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = id, Wakturs = time }
            };
            var method = typeof(AntrolTaskQueueService).GetMethod("DecideRecovery", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { "TEST", 3, 1797380805625L, confirmed, rows }));
        }

        [DataTestMethod]
        [DataRow("Sedang dilayani", 4, false)]
        [DataRow("Sedang dilayani", 5, true)]
        [DataRow("Sedang dilayani", 6, true)]
        [DataRow("Sedang dilayani", 7, true)]
        [DataRow("Belum dilayani", 3, true)]
        [DataRow("Batal", 5, false)]
        [DataRow("Sudah dilayani", 5, false)]
        public void RecoveryChecksBookingStatus(string status, int task, bool expected)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("CanPostRecovery", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { status, task }));
        }

        [DataTestMethod]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404244090L, 0, true)]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404240952L, 0, false)]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404245000L, 0, false)]
        [DataRow("16-12-2026 13:57:25 WIB", 1797404244090L, 0, false)]
        [DataRow("15-12-2026 13:44:28 WIB", 1797404244090L, 0, false)]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404244090L, 2, false)]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404244090L, 4, false)]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404244090L, 99, false)]
        [DataRow("16-12-2026 13:44:28 WIB", 1797404244090L, -1, false)]
        public void CheckInGapRequiresVerifiedArrivalAndEarlierTaskThree(string time, long started, int extra, bool expected)
        {
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>
            {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3, Wakturs = time }
            };
            if (extra != -1)
                rows.Add(new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 1, Wakturs = "16-12-2026 13:57:20 WIB" });
            if (extra > 0)
                rows.Add(new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = extra });
            var method = typeof(AntrolTaskQueueService).GetMethod("ValidCheckInGap", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { "TEST", 1797404240952L, started, 1797404245048L, rows }));
        }

        [DataTestMethod]
        [DataRow(1, "38,41,45,48,50", "Post")]
        [DataRow(1, "38,59,41", "Sent")]
        [DataRow(2, "38,41", "Review")]
        [DataRow(2, "38,59", "Sent")]
        [DataRow(3, "38,41", "Post")]
        [DataRow(3, "38,41,45", "Post")]
        [DataRow(3, "38,41,59", "Sent")]
        [DataRow(3, "38,xx,41", "Review")]
        [DataRow(3, "38,41,later", "Review")]
        [DataRow(3, "38,59,later", "Sent")]
        [DataRow(3, "38,otherDay", "Review")]
        public void AdmissionUsesEveryRecordedTime(int task, string seconds, string expected)
        {
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>();
            foreach (var value in seconds.Split(','))
            {
                var time = value == "later" ? "17-12-2026 10:33:00 WIB"
                    : value == "otherDay" ? "16-12-2026 10:32:38 WIB" : "17-12-2026 10:32:" + value + " WIB";
                rows.Add(new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = task, Wakturs = time });
            }
            var type = typeof(AntrolTaskQueueService);
            var shared = type.GetMethod("AdmissionHistoryStatus", BindingFlags.NonPublic | BindingFlags.Static);
            var recovery = type.GetMethod("DecideRecovery", BindingFlags.NonPublic | BindingFlags.Static);
            var status = shared.Invoke(null, new object[] { "TEST", task, 1797478379794L, rows });
            Assert.AreEqual(expected, status ?? "Post");
            Assert.AreEqual(expected, recovery.Invoke(null, new object[] { "TEST", task, 1797478379794L, false, rows }));
        }

        [DataTestMethod]
        [DataRow("13:56:55", true)]
        [DataRow("13:57:24", false)]
        [DataRow("13:57:26", false)]
        public void MultipleCheckInsMustAllPrecedeAdmission(string last, bool expected)
        {
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>
            {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 1, Wakturs = "16-12-2026 13:55:20 WIB" },
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 1, Wakturs = "16-12-2026 13:57:20 WIB" },
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3, Wakturs = "16-12-2026 13:44:28 WIB" },
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3, Wakturs = "16-12-2026 " + last + " WIB" }
            };
            var method = typeof(AntrolTaskQueueService).GetMethod("ValidCheckInGap", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { "TEST", 1797404240952L, 1797404244090L, 1797404245048L, rows }));
        }

        [DataTestMethod]
        [DataRow(1, "Review")]
        [DataRow(4, "Review")]
        [DataRow(99, "Review")]
        public void EarlierTaskThreesDoNotBypassPrerequisites(int other, string expected)
        {
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>
            {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3, Wakturs = "17-12-2026 10:32:38 WIB" },
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3, Wakturs = "17-12-2026 10:32:41 WIB" },
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = other }
            };
            var method = typeof(AntrolTaskQueueService).GetMethod("DecideRecovery", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { "TEST", 3, 1797478379794L, false, rows }));
        }

        [DataTestMethod]
        [DataRow(4, new int[] { 3, 6 }, true)]
        [DataRow(5, new int[] { 3, 6, 7 }, true)]
        [DataRow(5, new int[] { 3, 5, 6 }, false)]
        [DataRow(4, new int[] { 3, 6, 99 }, false)]
        [DataRow(4, new int[] { 3 }, false)]
        [DataRow(3, new int[] { 6 }, false)]
        public void ClinicalGapOnlyFlagsMissingClinicalEvents(int task, int[] ids, bool expected)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("ClinicalGap", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { task, ids }));
        }

        [DataTestMethod]
        [DataRow(4, 6, "10:00:00", "Review", 0)]
        [DataRow(5, 6, "10:00:00", "Review", 0)]
        [DataRow(7, 6, "10:00:00", "Post", 0)]
        [DataRow(7, 5, "10:00:00", "Review", 0)]
        [DataRow(7, 6, "11:00:00", "Review", 0)]
        [DataRow(7, 6, "11:00:01", "Review", 0)]
        [DataRow(7, 6, "invalid", "Review", 0)]
        [DataRow(7, 6, "10:00:00", "Review", -1)]
        [DataRow(7, 6, "10:00:00", "Review", 99)]
        [DataRow(7, 6, "10:00:00", "Sent", 7)]
        public void PharmacyGapRequiresVerifiedHistory(int task, int prior, string clock, string expected, int extra)
        {
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>
            {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 3 },
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = prior, Wakturs = "17-12-2026 " + clock + " WIB" }
            };
            if (extra == -1) rows[1].Wakturs = "16-12-2026 10:00:00 WIB";
            if (extra > 0)
                rows.Add(new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = extra, Wakturs = "17-12-2026 11:00:00 WIB" });
            var time = new System.DateTimeOffset(2026, 12, 17, 11, 0, 0, System.TimeSpan.FromHours(7));
            var method = typeof(AntrolTaskQueueService).GetMethod("DecideRecovery", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.AreEqual(expected, method.Invoke(null, new object[] { "TEST", task, time.ToUnixTimeMilliseconds(), false, rows }));
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void RecoveryReportsStageWithoutRawExceptionDetails(bool sending)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("RecoveryError", BindingFlags.Static | BindingFlags.NonPublic);
            var error = new System.InvalidOperationException("raw-service-data");
            var message = (string)method.Invoke(null, new object[] { "Pengecekan riwayat", error, sending });
            StringAssert.Contains(message, "Pengecekan riwayat");
            StringAssert.Contains(message, "InvalidOperationException");
            Assert.IsFalse(message.Contains("raw-service-data"));
            Assert.AreEqual(sending, message.Contains("Periksa audit"));
        }

        [DataTestMethod]
        [DataRow("401", true)]
        [DataRow("503", true)]
        [DataRow("unexpected", false)]
        public void RecoveryOnlyDisplaysNumericResponseCodes(string code, bool visible)
        {
            var type = typeof(AntrolTaskQueueService).GetNestedType("RecoveryIssue", BindingFlags.NonPublic);
            var error = (System.Exception)System.Activator.CreateInstance(type, new object[] { "Detail belum tersedia.", code });
            Assert.AreEqual(visible, error.Message.Contains(code));
        }

        [DataTestMethod]
        [DataRow("17-12-2026 10:27:04 WIB", true)]
        [DataRow("17-12-2026 10:27:30 WIB", false)]
        [DataRow("17-12-2026 09:59:59 WIB", true)]
        [DataRow("17-12-2026 10:27:31 WIB", false)]
        [DataRow("17-12-2026 10:28:00 WIB", false)]
        [DataRow("17-12-2026 10:28:01 WIB", false)]
        [DataRow("16-12-2026 10:27:04 WIB", false)]
        [DataRow("invalid", false)]
        public void RecoveryRequiresHospitalArrivalAfterHistoryBeforeService(string recorded, bool expected)
        {
            var start = new System.DateTimeOffset(2026, 12, 17, 10, 0, 0, System.TimeSpan.FromHours(7));
            var service = start.AddMinutes(28).ToUnixTimeMilliseconds();
            var rows = new System.Collections.Generic.List<List.TaskId.Response.List>
            {
                new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 1, Wakturs = recorded }
            };
            var type = typeof(AntrolTaskQueueService);
            var check = type.GetMethod("ValidArrivalEvidence", BindingFlags.NonPublic | BindingFlags.Static);
            var arrival = start.AddMinutes(27).AddSeconds(30).ToUnixTimeMilliseconds();
            var args = new object[] { "TEST", arrival, service, rows };
            Assert.AreEqual(expected, check.Invoke(null, args));
            var decide = type.GetMethod("DecideRecovery", BindingFlags.NonPublic | BindingFlags.Static);
            if (expected)
                Assert.AreEqual("Post", decide.Invoke(null, new object[] { "TEST", 1, arrival, false, rows }));
            Assert.AreEqual(false, check.Invoke(null, new object[] { "TEST", service, service, rows }));
            rows.Add(new List.TaskId.Response.List { Kodebooking = "TEST", Taskid = 99 });
            Assert.AreEqual(false, check.Invoke(null, args));
            Assert.AreEqual("Review", decide.Invoke(null, new object[] { "TEST", 2, service, false, rows }));
        }

        private static object Status(int task, int[] history)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("HistoryStatus", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            return method.Invoke(null, new object[] { task, history });
        }
    }
}

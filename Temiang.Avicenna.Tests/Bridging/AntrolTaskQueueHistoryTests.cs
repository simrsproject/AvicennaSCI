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
        [DataRow(3, new int[] { 3, 3 }, "Review")]
        [DataRow(1, new int[] { 1, 1 }, "Review")]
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

        private static object Status(int task, int[] history)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("HistoryStatus", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            return method.Invoke(null, new object[] { task, history });
        }
    }
}

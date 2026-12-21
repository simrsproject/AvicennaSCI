using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.BPJS.Antrian;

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
        [DataRow(3, new int[] { 3 }, "Sent")]
        public void ExistingOrPassedTaskIsNotSentAgain(int task, int[] history, string expected)
        {
            Assert.AreEqual(expected, Status(task, history));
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

        private static object Status(int task, int[] history)
        {
            var method = typeof(AntrolTaskQueueService).GetMethod("HistoryStatus", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(method);
            return method.Invoke(null, new object[] { task, history });
        }
    }
}

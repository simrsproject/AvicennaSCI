using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.BPJS.Antrian;

namespace Temiang.Avicenna.Tests.Bridging
{
    [TestClass]
    public class AntrolTaskQueueHistoryTests
    {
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

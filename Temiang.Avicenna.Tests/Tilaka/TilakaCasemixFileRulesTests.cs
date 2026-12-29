using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaCasemixFileRulesTests
    {
        [TestMethod]
        public void CanDelete_NoRequest_ReturnsTrue()
        {
            Assert.IsTrue(TilakaCasemixFileRules.CanDelete(false));
        }

        [TestMethod]
        public void CanDelete_HasRequest_ReturnsFalse()
        {
            Assert.IsFalse(TilakaCasemixFileRules.CanDelete(true));
        }

        [TestMethod]
        public void CanProcess_NoRequestAndESignature_ReturnsTrue()
        {
            Assert.IsTrue(TilakaCasemixFileRules.CanProcess(true, null));
            Assert.IsTrue(TilakaCasemixFileRules.CanProcess(true, string.Empty));
        }

        [TestMethod]
        public void CanProcess_NoESignature_ReturnsFalse()
        {
            Assert.IsFalse(TilakaCasemixFileRules.CanProcess(false, null));
            Assert.IsFalse(TilakaCasemixFileRules.CanProcess(false,
                TilakaQuickSignConstant.RequestStatus.Failed));
        }

        [TestMethod]
        public void CanProcess_Failed_ReturnsTrue()
        {
            Assert.IsTrue(TilakaCasemixFileRules.CanProcess(true,
                TilakaQuickSignConstant.RequestStatus.Failed));
        }

        [TestMethod]
        public void CanProcess_RequestedInProgressCompleted_ReturnsFalse()
        {
            Assert.IsFalse(TilakaCasemixFileRules.CanProcess(true,
                TilakaQuickSignConstant.RequestStatus.Requested));
            Assert.IsFalse(TilakaCasemixFileRules.CanProcess(true,
                TilakaQuickSignConstant.RequestStatus.InProgress));
            Assert.IsFalse(TilakaCasemixFileRules.CanProcess(true,
                TilakaQuickSignConstant.RequestStatus.Completed));
        }
    }
}

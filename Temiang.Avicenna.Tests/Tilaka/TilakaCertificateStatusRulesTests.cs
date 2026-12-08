using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaCertificateStatusRulesTests
    {
        [TestMethod]
        public void NullCurrent_AllowsRegisteredStatuses()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(null, TilakaConstant.CertificateStatus.None));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(null, TilakaConstant.CertificateStatus.InVerification));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(null, TilakaConstant.CertificateStatus.Registered));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(null, TilakaConstant.CertificateStatus.Active));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(null, TilakaConstant.CertificateStatus.Rejected));
        }

        [TestMethod]
        public void ZeroCurrent_AllowsAnyRegisteredStatus()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.None, TilakaConstant.CertificateStatus.Active));
        }

        [TestMethod]
        public void InVerificationCurrent_RejectsRegression()
        {
            Assert.IsFalse(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.InVerification, TilakaConstant.CertificateStatus.None));
        }

        [TestMethod]
        public void InVerificationCurrent_AllowsSameAndHigher()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.InVerification, TilakaConstant.CertificateStatus.InVerification));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.InVerification, TilakaConstant.CertificateStatus.Registered));
        }

        [TestMethod]
        public void RegisteredCurrent_AllowsActive()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Registered, TilakaConstant.CertificateStatus.Active));
        }

        [TestMethod]
        public void ActiveCurrent_AllowsSameAndTerminalDowngrade()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Active, TilakaConstant.CertificateStatus.Active));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Active, TilakaConstant.CertificateStatus.None));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Active, TilakaConstant.CertificateStatus.Rejected));
            Assert.IsFalse(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Active, TilakaConstant.CertificateStatus.Registered));
        }

        [TestMethod]
        public void RejectedCurrent_AllowsSameOnly()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Rejected, TilakaConstant.CertificateStatus.Rejected));
            Assert.IsFalse(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Rejected, TilakaConstant.CertificateStatus.Active));
        }

        [TestMethod]
        public void OutOfRangeStatus_IsRejected()
        {
            Assert.IsFalse(TilakaCertificateStatusRules.CanApply(null, -1));
            Assert.IsFalse(TilakaCertificateStatusRules.CanApply(null, 5));
        }

        [TestMethod]
        public void ExpiredCertificate_IsDetected()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.IsExpiredCertificate(Expired()));
            Assert.IsFalse(TilakaCertificateStatusRules.IsExpiredCertificate(
                new CheckCertStatusResponse
                {
                    Success = true,
                    Status = TilakaConstant.CertificateStatus.None,
                    Data = new[] { new TilakaCertificate { Status = "Revoke" } }
                }));
        }

        [TestMethod]
        public void ExpiredCertificate_AllowsApplyFromAnyCurrentStatus()
        {
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(null, Expired()));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.None, Expired()));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.InVerification, Expired()));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Registered, Expired()));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Active, Expired()));
            Assert.IsTrue(TilakaCertificateStatusRules.CanApply(
                TilakaConstant.CertificateStatus.Rejected, Expired()));
        }

        private static CheckCertStatusResponse Expired()
        {
            return new CheckCertStatusResponse
            {
                Success = true,
                Status = TilakaConstant.CertificateStatus.None,
                Data = new[] { new TilakaCertificate { Status = "Expired" } }
            };
        }
    }
}

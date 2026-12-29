using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaReEnrollRulesTests
    {
        private static TilakaRegistrationRecord Record(int? certificateStatus)
        {
            return new TilakaRegistrationRecord
            {
                RequestType = TilakaConstant.RequestType.ReEnroll,
                CertificateStatus = certificateStatus
            };
        }

        [TestMethod]
        public void StaleCertificateStatus_ReEnrollWaitingVerification_IsIgnored()
        {
            Assert.IsTrue(TilakaReEnrollRules.IsStaleCertificateStatus(
                Record(TilakaConstant.CertificateStatus.InVerification),
                TilakaConstant.CertificateStatus.None));
            Assert.IsTrue(TilakaReEnrollRules.IsStaleCertificateStatus(
                Record(null),
                TilakaConstant.CertificateStatus.None));
        }

        [TestMethod]
        public void StaleCertificateStatus_ReEnrollActive_AllowsRevoke()
        {
            Assert.IsFalse(TilakaReEnrollRules.IsStaleCertificateStatus(
                Record(TilakaConstant.CertificateStatus.Active),
                TilakaConstant.CertificateStatus.None));
        }

        [TestMethod]
        public void StaleCertificateStatus_NonReEnroll_IsNotIgnored()
        {
            var record = Record(TilakaConstant.CertificateStatus.InVerification);
            record.RequestType = TilakaConstant.RequestType.Register;

            Assert.IsFalse(TilakaReEnrollRules.IsStaleCertificateStatus(
                record, TilakaConstant.CertificateStatus.None));
        }
    }
}

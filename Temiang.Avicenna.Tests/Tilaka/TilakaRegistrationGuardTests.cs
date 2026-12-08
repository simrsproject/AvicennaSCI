using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaRegistrationGuardTests
    {
        private static TilakaDoctorInput Input()
        {
            return new TilakaDoctorInput
            {
                ParamedicID = "DR001",
                NamaKTP = "Nama Sesuai KTP",
                Ssn = "3273010101900001",
                Email = "dr@rs.example",
                HasKtpFile = true,
                ConsentApproved = true
            };
        }

        [TestMethod]
        public void ValidInput_CanRegister()
        {
            var result = TilakaRegistrationGuard.Check(Input(), null, DateTime.Now);
            Assert.IsTrue(result.CanRegister);
        }

        [TestMethod]
        public void NikNot16Digits_CannotRegister()
        {
            var input = Input();
            input.Ssn = "123";
            Assert.IsFalse(TilakaRegistrationGuard.Check(input, null, DateTime.Now).CanRegister);
        }

        [TestMethod]
        public void DuplicateNik_CannotRegister()
        {
            var input = Input();
            input.NikUsedByOtherParamedic = true;
            Assert.IsFalse(TilakaRegistrationGuard.Check(input, null, DateTime.Now).CanRegister);
        }

        [TestMethod]
        public void MissingConsent_CannotRegister()
        {
            var input = Input();
            input.ConsentApproved = false;
            Assert.IsFalse(TilakaRegistrationGuard.Check(input, null, DateTime.Now).CanRegister);
        }

        [TestMethod]
        public void LiveRegistration_OffersContinue()
        {
            var latest = new TilakaRegistrationRecord
            {
                RegistrationRequestID = "uuid-1",
                DateExpire = DateTime.Now.AddDays(2)
            };

            var result = TilakaRegistrationGuard.Check(Input(), latest, DateTime.Now);
            Assert.IsFalse(result.CanRegister);
            Assert.IsTrue(result.CanContinue);
        }

        [TestMethod]
        public void ActiveCertificate_BlocksRegistration()
        {
            var latest = new TilakaRegistrationRecord
            {
                CertificateStatus = TilakaConstant.CertificateStatus.Active,
                DateExpire = DateTime.Now.AddDays(2)
            };

            var result = TilakaRegistrationGuard.Check(Input(), latest, DateTime.Now);
            Assert.IsFalse(result.CanRegister);
            Assert.IsFalse(result.CanContinue);
            StringAssert.Contains(result.Message, "Aktif");
        }

        [TestMethod]
        public void KycFailedManualInProgress_OffersContinue()
        {
            var now = Now();
            var latest = KycFailedRecord(TilakaConstant.ManualRegistrationStatus.NotStarted,
                now.AddDays(2));

            var result = TilakaRegistrationGuard.Check(Input(), latest, now);

            Assert.IsFalse(result.CanRegister);
            Assert.IsTrue(result.CanContinue);
            StringAssert.Contains(result.Message, "Buka Webview");
        }

        [TestMethod]
        public void KycFailedManualFinal_AllowsRegistration()
        {
            var now = Now();
            var latest = KycFailedRecord(TilakaConstant.ManualRegistrationStatus.Fail,
                now.AddDays(2));

            Assert.IsTrue(TilakaRegistrationGuard.Check(Input(), latest, now).CanRegister);
        }

        [TestMethod]
        public void KycFailedManualExpired_AllowsRegistration()
        {
            var now = Now();
            var latest = KycFailedRecord(TilakaConstant.ManualRegistrationStatus.Expired,
                now.AddDays(2));

            Assert.IsTrue(TilakaRegistrationGuard.Check(Input(), latest, now).CanRegister);
        }

        [TestMethod]
        public void KycFailedExpired_AllowsRegistration()
        {
            var now = Now();
            var latest = KycFailedRecord(TilakaConstant.ManualRegistrationStatus.NotStarted,
                now.AddMinutes(-1));

            Assert.IsTrue(TilakaRegistrationGuard.Check(Input(), latest, now).CanRegister);
        }

        [TestMethod]
        public void CertificateExpiredWithTilakaName_BlocksRegistration()
        {
            var now = Now();
            var latest = new TilakaRegistrationRecord
            {
                CertificateStatus = TilakaConstant.CertificateStatus.None,
                CertificateDataStatus = TilakaConstant.CertificateDataStatus.Expired,
                TilakaName = "anita001",
                DateExpire = now.AddDays(2)
            };

            var result = TilakaRegistrationGuard.Check(Input(), latest, now);

            Assert.IsFalse(result.CanRegister);
            StringAssert.Contains(result.Message, "Re-enroll");
        }

        private static DateTime Now()
        {
            return new DateTime(2026, 12, 1, 13, 0, 0);
        }

        private static TilakaRegistrationRecord KycFailedRecord(string manualStatus, DateTime dateExpire)
        {
            return new TilakaRegistrationRecord
            {
                RegistrationRequestID = "uuid-1",
                RegistrationDateTime = Now().AddMinutes(-5),
                DateExpire = dateExpire,
                KycStatus = TilakaConstant.KycStatus.Fail,
                ManualRegistrationStatus = manualStatus
            };
        }
    }
}

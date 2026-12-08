using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaRegistrationActionRulesTests
    {
        private static TilakaRegistrationRecord Record()
        {
            return new TilakaRegistrationRecord { TilakaName = "anita001" };
        }

        [TestMethod]
        public void ChangeMfa_AllowsActiveWithTilakaName()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanChangeMfa(
                Record(), TilakaRegistrationState.Aktif));
        }

        [TestMethod]
        public void ChangeMfa_RejectsBlankTilakaName()
        {
            var record = Record();
            record.TilakaName = " ";
            Assert.IsFalse(TilakaRegistrationActionRules.CanChangeMfa(
                record, TilakaRegistrationState.Aktif));
        }

        [TestMethod]
        public void ChangeMfa_RejectsNonActiveState()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanChangeMfa(
                Record(), TilakaRegistrationState.SertifikatTerbit));
        }

        [TestMethod]
        public void Revoke_RejectsAlreadySuccessfulRevoke()
        {
            var record = Record();
            record.RevokeStatus = TilakaConstant.RevokeStatus.Success;
            Assert.IsFalse(TilakaRegistrationActionRules.CanRevoke(
                record, TilakaRegistrationState.Aktif));
        }

        [TestMethod]
        public void Revoke_AllowsRequestedRetry()
        {
            var record = Record();
            record.RevokeStatus = TilakaConstant.RevokeStatus.Requested;
            Assert.IsTrue(TilakaRegistrationActionRules.CanRevoke(
                record, TilakaRegistrationState.Aktif));
        }

        [TestMethod]
        public void Revoke_RejectsNonESignatureDoctor()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanRevoke(
                Record(), TilakaRegistrationState.Aktif, false));
            Assert.IsTrue(TilakaRegistrationActionRules.CanRevoke(
                Record(), TilakaRegistrationState.Aktif, true));
        }

        [TestMethod]
        public void StartNewRegistration_BelumTerdaftar_Allows()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                null, TilakaRegistrationState.BelumTerdaftar, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_Kedaluwarsa_Allows()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.NotStarted, Now().AddMinutes(-1)),
                TilakaRegistrationState.Kedaluwarsa, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_Ditolak_Allows()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                Record(), TilakaRegistrationState.Ditolak, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_CertificateExpiredWithTilakaName_Blocks()
        {
            var record = Record();
            record.CertificateStatus = TilakaConstant.CertificateStatus.None;
            record.CertificateDataStatus = TilakaConstant.CertificateDataStatus.Expired;

            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                record, TilakaRegistrationState.Kedaluwarsa, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_CertificateExpiredWithoutTilakaName_Allows()
        {
            var record = Record();
            record.TilakaName = null;
            record.CertificateStatus = TilakaConstant.CertificateStatus.None;
            record.CertificateDataStatus = TilakaConstant.CertificateDataStatus.Expired;

            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                record, TilakaRegistrationState.Kedaluwarsa, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualNotStarted_Blocks()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.NotStarted, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualFillingForm_Blocks()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.FillingForm, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualInVerification_Blocks()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.InVerification, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualSuccess_Blocks()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.Success, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualNotStartedExpired_Allows()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.NotStarted, Now().AddMinutes(-1)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualFailed_Allows()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.Fail, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualExpired_Allows()
        {
            Assert.IsTrue(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(TilakaConstant.ManualRegistrationStatus.Expired, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_KycGagalManualNull_Blocks()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                KycFailedRecord(null, Now().AddDays(2)),
                TilakaRegistrationState.KycGagal, Now()));
        }

        [TestMethod]
        public void StartNewRegistration_MenungguKyc_Blocks()
        {
            Assert.IsFalse(TilakaRegistrationActionRules.CanStartNewRegistration(
                Record(), TilakaRegistrationState.MenungguKyc, Now()));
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

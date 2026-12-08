using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaRegistrationActionRules
    {
        public static bool CanChangeMfa(TilakaRegistrationRecord record, string state)
        {
            return record != null
                   && state == TilakaRegistrationState.Aktif
                   && !string.IsNullOrWhiteSpace(record.TilakaName);
        }

        public static bool CanRevoke(TilakaRegistrationRecord record, string state)
        {
            return CanChangeMfa(record, state)
                   && !string.Equals(record.RevokeStatus,
                       TilakaConstant.RevokeStatus.Success,
                       StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanRevoke(TilakaRegistrationRecord record, string state,
            bool isUsingESignature)
        {
            return isUsingESignature && CanRevoke(record, state);
        }

        public static bool CanStartNewRegistration(TilakaRegistrationRecord record, string state, DateTime now)
        {
            if (state == TilakaRegistrationState.BelumTerdaftar
                || state == TilakaRegistrationState.Ditolak)
                return true;

            if (state == TilakaRegistrationState.Kedaluwarsa)
            {
                if (record == null) return true;
                return !TilakaRegistrationState.IsCertificateExpired(record, now)
                       || string.IsNullOrWhiteSpace(record.TilakaName);
            }

            if (state != TilakaRegistrationState.KycGagal || record == null)
                return false;

            if (record.DateExpire.HasValue && record.DateExpire.Value < now)
                return true;

            // Manual registration masih berjalan (P/I) atau sudah sukses (S):
            // jangan buat UUID baru; lanjutkan melalui webview yang ada.
            return string.Equals(record.ManualRegistrationStatus,
                       TilakaConstant.ManualRegistrationStatus.Fail,
                       StringComparison.OrdinalIgnoreCase)
                   || string.Equals(record.ManualRegistrationStatus,
                       TilakaConstant.ManualRegistrationStatus.Expired,
                       StringComparison.OrdinalIgnoreCase);
        }
    }
}

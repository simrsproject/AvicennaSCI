using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaReEnrollRules
    {
        public static bool IsStaleCertificateStatus(
            TilakaRegistrationRecord record, int nextCertificateStatus)
        {
            if (record == null) return false;

            if (!string.Equals(record.RequestType,
                    TilakaConstant.RequestType.ReEnroll,
                    StringComparison.OrdinalIgnoreCase))
                return false;

            // Saat re-enroll belum aktif, status 0/None berasal dari sertifikat lama.
            if (record.CertificateStatus == TilakaConstant.CertificateStatus.Active)
                return false;

            return nextCertificateStatus == TilakaConstant.CertificateStatus.None;
        }
    }
}

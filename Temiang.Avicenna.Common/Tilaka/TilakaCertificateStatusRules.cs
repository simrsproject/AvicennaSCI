using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaCertificateStatusRules
    {
        public static bool CanApply(int? current, CheckCertStatusResponse next)
        {
            if (IsExpiredCertificate(next)) return true;
            return CanApply(current, next == null
                ? -1
                : next.Status);
        }

        public static bool IsExpiredCertificate(CheckCertStatusResponse certificate)
        {
            if (certificate == null
                || certificate.Status != TilakaConstant.CertificateStatus.None
                || certificate.Data == null) return false;

            foreach (var data in certificate.Data)
            {
                if (string.Equals(data.Status,
                        TilakaConstant.CertificateDataStatus.Expired,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public static bool CanApply(int? current, int next)
        {
            if (next < TilakaConstant.CertificateStatus.None || next > TilakaConstant.CertificateStatus.Rejected) return false;
            if (!current.HasValue || current.Value <= TilakaConstant.CertificateStatus.None) return true;
            if (current.Value == TilakaConstant.CertificateStatus.Active)
                return next == TilakaConstant.CertificateStatus.Active
                    || next == TilakaConstant.CertificateStatus.None
                    || next == TilakaConstant.CertificateStatus.Rejected;

            if (current.Value == TilakaConstant.CertificateStatus.Rejected)
                return next == TilakaConstant.CertificateStatus.Rejected;

            return next >= current.Value;
        }
    }
}

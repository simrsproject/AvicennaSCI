using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaCasemixFileRules
    {
        public static bool CanDelete(bool hasRequest)
        {
            return !hasRequest;
        }

        public static bool CanProcess(bool isUsingESignature, string lastStatus)
        {
            if (!isUsingESignature) return false;
            if (string.IsNullOrWhiteSpace(lastStatus)) return true;

            return string.Equals(lastStatus,
                TilakaQuickSignConstant.RequestStatus.Failed,
                StringComparison.OrdinalIgnoreCase);
        }
    }
}

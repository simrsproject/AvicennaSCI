namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaWebviewRequest
    {
        public static string ResolveRequestId(string requestId, string requestIdAlias, string registerId)
        {
            if (!string.IsNullOrWhiteSpace(requestId)) return requestId;
            if (!string.IsNullOrWhiteSpace(requestIdAlias)) return requestIdAlias;
            return registerId;
        }

        public static string ResolveTilakaName(string tilakaName, string tilakaNameAlias)
        {
            if (!string.IsNullOrWhiteSpace(tilakaName)) return tilakaName.Trim();
            return string.IsNullOrWhiteSpace(tilakaNameAlias) ? null : tilakaNameAlias.Trim();
        }
    }
}

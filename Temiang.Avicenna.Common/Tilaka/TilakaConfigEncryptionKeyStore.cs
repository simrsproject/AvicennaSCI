using System;
using System.Web;
using Temiang.Avicenna.BusinessObject;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaConfigEncryptionKeyStore
    {
        public const string ParameterID = "TilakaConfigEncryptionKey";

        private static string CacheKey
        {
            get { return "par_" + ParameterID; }
        }

        public static string GetValue()
        {
            var cache = HttpRuntime.Cache;
            if (cache != null)
            {
                var cached = cache[CacheKey];
                if (cached != null && !string.IsNullOrWhiteSpace(cached.ToString()))
                    return cached.ToString().Trim();
            }

            var query = new AppParameterQuery("a");
            query.Select(query.ParameterValue);
            query.es.Top = 1;
            query.Where(query.ParameterID == ParameterID);
            var result = query.ExecuteScalar();
            var value = result == null ? string.Empty : result.ToString().Trim();

            if (cache != null && !string.IsNullOrWhiteSpace(value))
                cache[CacheKey] = value;

            return value;
        }
    }
}

using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaWebviewReturnRequest
    {
        public TilakaRegistrationRecord Record { get; set; }
        public string RequestId { get; set; }
        public bool IsReEnroll { get; set; }
    }

    public static class TilakaWebviewReturnResolver
    {
        public static TilakaWebviewReturnRequest Resolve(
            ITilakaRegistrationRepository repository,
            string requestId,
            string tilakaName,
            string tilakaNameAlias,
            string issueId)
        {
            if (repository == null) throw new ArgumentNullException("repository");

            if (!string.IsNullOrWhiteSpace(requestId))
            {
                var explicitRecord = repository.FindByRequestId(requestId);
                if (explicitRecord != null) return FromRecord(explicitRecord);

                return new TilakaWebviewReturnRequest { RequestId = requestId };
            }

            var resolvedTilakaName = TilakaWebviewRequest.ResolveTilakaName(
                tilakaName, tilakaNameAlias);
            if (!string.IsNullOrWhiteSpace(resolvedTilakaName))
            {
                var record = repository.FindLatestByTilakaName(resolvedTilakaName);
                if (record != null) return FromRecord(record);
            }

            if (!string.IsNullOrWhiteSpace(issueId))
            {
                return new TilakaWebviewReturnRequest
                {
                    RequestId = issueId,
                    IsReEnroll = true
                };
            }

            return new TilakaWebviewReturnRequest();
        }

        private static TilakaWebviewReturnRequest FromRecord(TilakaRegistrationRecord record)
        {
            return new TilakaWebviewReturnRequest
            {
                Record = record,
                RequestId = record.RegistrationRequestID,
                IsReEnroll = string.Equals(record.RequestType,
                    TilakaConstant.RequestType.ReEnroll,
                    StringComparison.OrdinalIgnoreCase)
            };
        }
    }
}

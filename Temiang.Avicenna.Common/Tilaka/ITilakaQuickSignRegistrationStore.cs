using System;
using System.Collections.Generic;

namespace Temiang.Avicenna.Common.Tilaka
{
    public interface ITilakaQuickSignRegistrationStore
    {
        IList<TilakaQuickSignCandidate> FindQuickSignCandidates(int max);

        void UpdateQuickSignUser(string relatedType, string relatedId,
            bool isRegistered, DateTime? registeredDateTime,
            string errorMessage, string userID);
    }
}

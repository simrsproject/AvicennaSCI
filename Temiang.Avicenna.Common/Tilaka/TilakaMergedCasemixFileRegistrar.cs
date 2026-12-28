using System;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaMergedCasemixFileRegistration
    {
        public string RegistrationNo { get; set; }
        public string ParamedicID { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string DocumentType { get; set; }
        public string UserID { get; set; }
    }

    public interface ITilakaCasemixFileRegistrationStore
    {
        TilakaCasemixFileRecord FindActiveByRegistrationAndPath(string registrationNo, string filePath);
        void Insert(TilakaCasemixFileRecord record);
        void Update(TilakaCasemixFileRecord record);
    }

    public class TilakaMergedCasemixFileRegistrar
    {
        private readonly ITilakaCasemixFileRegistrationStore _store;
        private readonly string _channelId;
        private readonly Func<DateTime> _clock;

        public TilakaMergedCasemixFileRegistrar(
            ITilakaCasemixFileRegistrationStore store,
            string channelId,
            Func<DateTime> clock = null)
        {
            _store = store;
            _channelId = channelId;
            _clock = clock ?? (() => DateTime.Now);
        }

        public bool Register(TilakaMergedCasemixFileRegistration registration)
        {
            if (string.IsNullOrWhiteSpace(_channelId)) return false;
            if (registration == null) return false;
            if (string.IsNullOrWhiteSpace(registration.RegistrationNo)) return false;
            if (string.IsNullOrWhiteSpace(registration.ParamedicID)) return false;
            if (string.IsNullOrWhiteSpace(registration.FilePath)) return false;

            var existing = _store.FindActiveByRegistrationAndPath(
                registration.RegistrationNo, registration.FilePath);
            var now = _clock();

            if (existing != null)
            {
                existing.FileName = registration.FileName;
                existing.IsVoid = false;
                existing.IsDeleted = false;
                existing.LastUpdateDateTime = now;
                existing.LastUpdateByUserID = registration.UserID;
                _store.Update(existing);
                return true;
            }

            _store.Insert(new TilakaCasemixFileRecord
            {
                RegistrationNo = registration.RegistrationNo,
                ParamedicID = registration.ParamedicID,
                FileName = registration.FileName,
                FilePath = registration.FilePath,
                DocumentType = registration.DocumentType,
                CreatedDateTime = now,
                IsVoid = false,
                IsDeleted = false,
                LastUpdateDateTime = now,
                LastUpdateByUserID = registration.UserID
            });
            return true;
        }
    }
}

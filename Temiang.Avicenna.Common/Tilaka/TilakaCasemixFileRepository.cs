using System;
using System.Collections.Generic;
using Temiang.Avicenna.BusinessObject;
using Temiang.Dal.Interfaces;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaCasemixFileRecord
    {
        public long CasemixFileID { get; set; }
        public string RegistrationNo { get; set; }
        public string ParamedicID { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string DocumentType { get; set; }
        public DateTime? CreatedDateTime { get; set; }
        public bool IsVoid { get; set; }
        public bool IsDeleted { get; set; }
        public long? LastQuickSignRequestID { get; set; }
        public DateTime? LastProcessedDateTime { get; set; }
        public DateTime? LastUpdateDateTime { get; set; }
        public string LastUpdateByUserID { get; set; }
        public string DownloadPath { get; set; }
    }

    public interface ITilakaCasemixFileRepository
    {
        TilakaCasemixFileRecord FindByID(long casemixFileID);
        IList<TilakaCasemixFileRecord> FindAll();
        void UpdateLink(long casemixFileID, long quickSignRequestID, DateTime processedDateTime);
        void UpdateDownloadPath(long casemixFileID, long quickSignRequestID, string downloadPath);
        void SoftDelete(long casemixFileID, string userID);
    }

    public class TilakaCasemixFileRepository : ITilakaCasemixFileRepository, ITilakaCasemixFileRegistrationStore
    {
        public TilakaCasemixFileRecord FindByID(long casemixFileID)
        {
            var entity = new TilakaCasemixFile();
            if (!entity.LoadByPrimaryKey(casemixFileID)) return null;
            if (entity.IsDeleted == true) return null;

            return Map(entity);
        }

        public IList<TilakaCasemixFileRecord> FindAll()
        {
            var collection = new TilakaCasemixFileCollection();
            collection.Query.Where(
                collection.Query.IsVoid == false,
                collection.Query.IsDeleted == false);
            collection.Query.OrderBy(collection.Query.CasemixFileID.Descending);
            collection.Load(collection.Query);

            var result = new List<TilakaCasemixFileRecord>();
            foreach (var entity in collection) result.Add(Map(entity));
            return result;
        }

        public TilakaCasemixFileRecord FindActiveByRegistrationAndPath(string registrationNo, string filePath)
        {
            var entity = new TilakaCasemixFile();
            var query = new TilakaCasemixFileQuery();
            query.Where(
                query.RegistrationNo == registrationNo,
                query.FilePath == filePath,
                query.IsDeleted == false);
            query.es.Top = 1;
            query.OrderBy(query.CasemixFileID.Descending);

            return entity.Load(query) ? Map(entity) : null;
        }

        public void Insert(TilakaCasemixFileRecord record)
        {
            if (record == null) return;

            var entity = new TilakaCasemixFile();
            entity.AddNew();
            entity.RegistrationNo = record.RegistrationNo;
            entity.ParamedicID = record.ParamedicID;
            entity.FileName = record.FileName;
            entity.FilePath = record.FilePath;
            entity.DocumentType = record.DocumentType;
            entity.CreatedDateTime = record.CreatedDateTime;
            entity.IsVoid = record.IsVoid;
            entity.IsDeleted = record.IsDeleted;
            entity.LastUpdateDateTime = record.LastUpdateDateTime;
            entity.LastUpdateByUserID = record.LastUpdateByUserID;

            using (var scope = new esTransactionScope())
            {
                entity.Save();
                scope.Complete();
            }

            record.CasemixFileID = entity.CasemixFileID ?? 0;
        }

        public void Update(TilakaCasemixFileRecord record)
        {
            if (record == null || record.CasemixFileID <= 0) return;

            var entity = new TilakaCasemixFile();
            if (!entity.LoadByPrimaryKey(record.CasemixFileID)) return;

            entity.FileName = record.FileName;
            entity.IsVoid = record.IsVoid;
            entity.IsDeleted = record.IsDeleted;
            entity.LastUpdateDateTime = record.LastUpdateDateTime;
            entity.LastUpdateByUserID = record.LastUpdateByUserID;

            using (var scope = new esTransactionScope())
            {
                entity.Save();
                scope.Complete();
            }
        }

        public void UpdateLink(long casemixFileID, long quickSignRequestID, DateTime processedDateTime)
        {
            var entity = new TilakaCasemixFile();
            if (!entity.LoadByPrimaryKey(casemixFileID)) return;
            if (entity.IsDeleted == true) return;

            entity.LastQuickSignRequestID = quickSignRequestID;
            entity.LastProcessedDateTime = processedDateTime;
            entity.LastUpdateDateTime = DateTime.Now;

            using (var scope = new esTransactionScope())
            {
                entity.Save();
                scope.Complete();
            }
        }

        public void UpdateDownloadPath(long casemixFileID, long quickSignRequestID, string downloadPath)
        {
            if (string.IsNullOrWhiteSpace(downloadPath)) return;

            var entity = new TilakaCasemixFile();
            if (!entity.LoadByPrimaryKey(casemixFileID)) return;
            if (entity.IsDeleted == true) return;

            // Jangan biarkan callback request lama menimpa path request terbaru.
            if (!TilakaSignedFileRules.ShouldUpdateDownloadPath(
                    entity.DownloadPath, entity.LastQuickSignRequestID, quickSignRequestID))
                return;

            entity.DownloadPath = downloadPath;
            entity.LastUpdateDateTime = DateTime.Now;

            using (var scope = new esTransactionScope())
            {
                entity.Save();
                scope.Complete();
            }
        }

        public void SoftDelete(long casemixFileID, string userID)
        {
            var entity = new TilakaCasemixFile();
            if (!entity.LoadByPrimaryKey(casemixFileID)) return;

            entity.IsDeleted = true;
            entity.LastUpdateDateTime = DateTime.Now;
            entity.LastUpdateByUserID = userID;

            using (var scope = new esTransactionScope())
            {
                entity.Save();
                scope.Complete();
            }
        }

        private static TilakaCasemixFileRecord Map(TilakaCasemixFile entity)
        {
            return new TilakaCasemixFileRecord
            {
                CasemixFileID = entity.CasemixFileID ?? 0,
                RegistrationNo = entity.RegistrationNo,
                ParamedicID = entity.ParamedicID,
                FileName = entity.FileName,
                FilePath = entity.FilePath,
                DocumentType = entity.DocumentType,
                CreatedDateTime = entity.CreatedDateTime,
                IsVoid = entity.IsVoid ?? false,
                IsDeleted = entity.IsDeleted ?? false,
                LastQuickSignRequestID = entity.LastQuickSignRequestID,
                LastProcessedDateTime = entity.LastProcessedDateTime,
                LastUpdateDateTime = entity.LastUpdateDateTime,
                LastUpdateByUserID = entity.LastUpdateByUserID,
                DownloadPath = entity.DownloadPath
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaMergedCasemixFileRegistrarTests
    {
        [TestMethod]
        public void Register_NoChannelId_DoesNotWrite()
        {
            var store = new FakeStore();
            var registrar = new TilakaMergedCasemixFileRegistrar(store, string.Empty);

            var result = registrar.Register(CreateRegistration());

            Assert.IsFalse(result);
            Assert.AreEqual(0, store.FindCalls);
            Assert.AreEqual(0, store.InsertCount);
            Assert.AreEqual(0, store.UpdateCount);
        }

        [TestMethod]
        public void Register_NewFile_InsertsMergedRecord()
        {
            var store = new FakeStore();
            var now = new DateTime(2026, 12, 1, 10, 30, 0);
            var registrar = new TilakaMergedCasemixFileRegistrar(store, "channel-1", () => now);

            var result = registrar.Register(CreateRegistration());

            Assert.IsTrue(result);
            Assert.AreEqual(1, store.FindCalls);
            Assert.AreEqual(1, store.InsertCount);
            Assert.AreEqual(0, store.UpdateCount);
            Assert.AreEqual("REG/IP/261026-0001", store.LastRegistrationNo);
            Assert.AreEqual(@"D:\doc\SEP001_20261201_Merged.pdf", store.LastFilePath);

            var record = store.Inserted.Single();
            Assert.AreEqual("REG/IP/261026-0001", record.RegistrationNo);
            Assert.AreEqual("DOC01", record.ParamedicID);
            Assert.AreEqual("SEP001_20261201_Merged.pdf", record.FileName);
            Assert.AreEqual(@"D:\doc\SEP001_20261201_Merged.pdf", record.FilePath);
            Assert.AreEqual("Merged", record.DocumentType);
            Assert.AreEqual(now, record.CreatedDateTime.Value);
            Assert.AreEqual(now, record.LastUpdateDateTime.Value);
            Assert.AreEqual("user-1", record.LastUpdateByUserID);
            Assert.IsFalse(record.IsVoid);
            Assert.IsFalse(record.IsDeleted);
            Assert.IsNull(record.LastQuickSignRequestID);
            Assert.IsNull(record.DownloadPath);
        }

        [TestMethod]
        public void Register_ExistingActiveFile_UpdatesWithoutInsert()
        {
            var store = new FakeStore();
            var existing = new TilakaCasemixFileRecord
            {
                CasemixFileID = 42,
                RegistrationNo = "REG/IP/261026-0001",
                ParamedicID = "DOC01",
                FileName = "old.pdf",
                FilePath = @"D:\doc\SEP001_20261201_Merged.pdf",
                IsVoid = true,
                IsDeleted = false,
                LastQuickSignRequestID = 10,
                DownloadPath = @"D:\signed\old-signed.pdf"
            };
            store.Existing = existing;

            var now = new DateTime(2026, 12, 1, 11, 0, 0);
            var registrar = new TilakaMergedCasemixFileRegistrar(store, "channel-1", () => now);

            var result = registrar.Register(CreateRegistration());

            Assert.IsTrue(result);
            Assert.AreEqual(1, store.FindCalls);
            Assert.AreEqual(0, store.InsertCount);
            Assert.AreEqual(1, store.UpdateCount);
            Assert.AreEqual(42, store.Updated.CasemixFileID);
            Assert.AreEqual("SEP001_20261201_Merged.pdf", store.Updated.FileName);
            Assert.IsFalse(store.Updated.IsVoid);
            Assert.IsFalse(store.Updated.IsDeleted);
            Assert.AreEqual(now, store.Updated.LastUpdateDateTime.Value);
            Assert.AreEqual("user-1", store.Updated.LastUpdateByUserID);
            Assert.AreEqual(10, store.Updated.LastQuickSignRequestID);
            Assert.AreEqual(@"D:\signed\old-signed.pdf", store.Updated.DownloadPath);
        }

        [TestMethod]
        public void Register_SoftDeletedFile_InsertsNewRecord()
        {
            var store = new FakeStore
            {
                Existing = new TilakaCasemixFileRecord
                {
                    CasemixFileID = 42,
                    RegistrationNo = "REG/IP/261026-0001",
                    FilePath = @"D:\doc\SEP001_20261201_Merged.pdf",
                    IsDeleted = true
                }
            };
            var registrar = new TilakaMergedCasemixFileRegistrar(
                store, "channel-1", () => new DateTime(2026, 12, 1, 12, 0, 0));

            var result = registrar.Register(CreateRegistration());

            Assert.IsTrue(result);
            Assert.AreEqual(1, store.InsertCount);
            Assert.AreEqual(0, store.UpdateCount);
        }

        [TestMethod]
        public void Register_WithoutRegistrationNo_DoesNotWrite()
        {
            var store = new FakeStore();
            var registrar = new TilakaMergedCasemixFileRegistrar(store, "channel-1");
            var registration = CreateRegistration();
            registration.RegistrationNo = " ";

            var result = registrar.Register(registration);

            Assert.IsFalse(result);
            Assert.AreEqual(0, store.FindCalls);
            Assert.AreEqual(0, store.InsertCount);
            Assert.AreEqual(0, store.UpdateCount);
        }

        [TestMethod]
        public void Register_WithoutParamedic_DoesNotWrite()
        {
            var store = new FakeStore();
            var registrar = new TilakaMergedCasemixFileRegistrar(store, "channel-1");
            var registration = CreateRegistration();
            registration.ParamedicID = string.Empty;

            var result = registrar.Register(registration);

            Assert.IsFalse(result);
            Assert.AreEqual(0, store.FindCalls);
            Assert.AreEqual(0, store.InsertCount);
            Assert.AreEqual(0, store.UpdateCount);
        }

        [TestMethod]
        public void Register_WithoutFilePath_DoesNotWrite()
        {
            var store = new FakeStore();
            var registrar = new TilakaMergedCasemixFileRegistrar(store, "channel-1");
            var registration = CreateRegistration();
            registration.FilePath = null;

            var result = registrar.Register(registration);

            Assert.IsFalse(result);
            Assert.AreEqual(0, store.FindCalls);
            Assert.AreEqual(0, store.InsertCount);
            Assert.AreEqual(0, store.UpdateCount);
        }

        private static TilakaMergedCasemixFileRegistration CreateRegistration()
        {
            return new TilakaMergedCasemixFileRegistration
            {
                RegistrationNo = "REG/IP/261026-0001",
                ParamedicID = "DOC01",
                FileName = "SEP001_20261201_Merged.pdf",
                FilePath = @"D:\doc\SEP001_20261201_Merged.pdf",
                DocumentType = "Merged",
                UserID = "user-1"
            };
        }

        private class FakeStore : ITilakaCasemixFileRegistrationStore
        {
            public TilakaCasemixFileRecord Existing { get; set; }
            public int FindCalls { get; private set; }
            public int InsertCount { get; private set; }
            public int UpdateCount { get; private set; }
            public string LastRegistrationNo { get; private set; }
            public string LastFilePath { get; private set; }
            public IList<TilakaCasemixFileRecord> Inserted { get; } = new List<TilakaCasemixFileRecord>();
            public TilakaCasemixFileRecord Updated { get; private set; }

            public TilakaCasemixFileRecord FindActiveByRegistrationAndPath(string registrationNo, string filePath)
            {
                FindCalls++;
                LastRegistrationNo = registrationNo;
                LastFilePath = filePath;

                if (Existing == null || Existing.IsDeleted) return null;
                if (Existing.RegistrationNo != registrationNo || Existing.FilePath != filePath) return null;

                return Existing;
            }

            public void Insert(TilakaCasemixFileRecord record)
            {
                InsertCount++;
                Inserted.Add(record);
            }

            public void Update(TilakaCasemixFileRecord record)
            {
                UpdateCount++;
                Updated = record;
            }
        }
    }
}

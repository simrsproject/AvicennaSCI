using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaQuickSignReconcileServiceTests
    {
        private class FakeRepository : ITilakaQuickSignRepository
        {
            public readonly IList<TilakaQuickSignRecord> Records =
                new List<TilakaQuickSignRecord>();
            public readonly IDictionary<long, IList<TilakaQuickSignSignerRecord>> Signers =
                new Dictionary<long, IList<TilakaQuickSignSignerRecord>>();
            public readonly IList<TilakaQuickSignRecord> Saved =
                new List<TilakaQuickSignRecord>();
            public int SaveCalls;

            public TilakaQuickSignRecord FindByRequestId(string requestId)
            {
                foreach (var record in Records)
                    if (record.RequestID == requestId) return record;
                return null;
            }

            public IList<TilakaQuickSignSignerRecord> LoadSigners(long quickSignRequestId)
            {
                IList<TilakaQuickSignSignerRecord> signers;
                return Signers.TryGetValue(quickSignRequestId, out signers)
                    ? signers
                    : new List<TilakaQuickSignSignerRecord>();
            }

            public IList<TilakaQuickSignRecord> FindPending(int max)
            {
                return Records;
            }

            public void Save(TilakaQuickSignRecord record,
                IList<TilakaQuickSignSignerRecord> signers)
            {
                SaveCalls++;
                Saved.Add(record);
            }
        }

        private class FakeTransport : ITilakaTransport
        {
            public Func<string, string> ResponseByBody;

            public TilakaTransportResult PostForm(string url, IDictionary<string, string> form,
                int timeoutSeconds)
            {
                return new TilakaTransportResult
                {
                    StatusCode = 200,
                    Body = "{\"access_token\":\"tok\",\"expires_in\":300}"
                };
            }

            public TilakaTransportResult PostJson(string url, string jsonBody,
                string bearerToken, int timeoutSeconds)
            {
                return new TilakaTransportResult
                {
                    StatusCode = 200,
                    Body = ResponseByBody == null ? "{}" : ResponseByBody(jsonBody)
                };
            }

            public TilakaTransportResult Get(string url, string bearerToken, int timeoutSeconds)
            {
                return new TilakaTransportResult { StatusCode = 200, Body = "{}" };
            }

            public TilakaTransportResult PostMultipart(string url, string formName,
                string fileName, byte[] content, string contentType, string bearerToken,
                int timeoutSeconds)
            {
                return new TilakaTransportResult { StatusCode = 200, Body = "{}" };
            }
        }

        private class FakeDownloader : ITilakaSignedFileDownloader
        {
            public string Result = @"C:\Tilaka\Signed\2026\11\28\file.pdf";
            public Exception Error;
            public string OriginalFilePath;
            public int DownloadCalls;

            public string Download(string requestId, string fileName, string presignedUrl,
                string originalFilePath)
            {
                DownloadCalls++;
                OriginalFilePath = originalFilePath;
                if (Error != null) throw Error;
                return Result;
            }
        }

        private class FakeCasemixRepository : ITilakaCasemixFileRepository
        {
            public TilakaCasemixFileRecord Record;
            public int UpdateDownloadPathCalls;
            public long? UpdatedCasemixFileID;
            public long? UpdatedQuickSignRequestID;
            public string UpdatedDownloadPath;

            public TilakaCasemixFileRecord FindByID(long casemixFileID)
            {
                return Record != null && Record.CasemixFileID == casemixFileID ? Record : null;
            }

            public IList<TilakaCasemixFileRecord> FindAll()
            {
                return new List<TilakaCasemixFileRecord> { Record };
            }

            public void UpdateLink(long casemixFileID, long quickSignRequestID,
                DateTime processedDateTime) { }

            public void UpdateDownloadPath(long casemixFileID, long quickSignRequestID,
                string downloadPath)
            {
                UpdateDownloadPathCalls++;
                UpdatedCasemixFileID = casemixFileID;
                UpdatedQuickSignRequestID = quickSignRequestID;
                UpdatedDownloadPath = downloadPath;
            }

            public void SoftDelete(long casemixFileID, string userID) { }
        }

        private static TilakaQuickSignRecord Record(string requestId)
        {
            return new TilakaQuickSignRecord
            {
                QuickSignRequestID = requestId.GetHashCode(),
                RequestID = requestId,
                FileName = "file.pdf",
                IsActive = true,
                Status = TilakaQuickSignConstant.RequestStatus.InProgress
            };
        }

        private static TilakaQuickSignSignerRecord Signer(string status)
        {
            return new TilakaQuickSignSignerRecord
            {
                QuickSignSignerID = 1,
                QuickSignRequestID = 1,
                Sequence = 1,
                UserIdentifier = "anita001",
                Email = "anita@example.com",
                Status = status
            };
        }

        private static Temiang.Avicenna.Common.Tilaka.Service CreateService(FakeTransport transport)
        {
            return new Temiang.Avicenna.Common.Tilaka.Service(
                new TilakaConfig
                {
                    BaseUrl = "https://cloud",
                    AuthBaseUrl = "https://cloud",
                    CloudBaseUrl = "https://cloud",
                    LiteBaseUrl = "http://lite",
                    AuthPath = "/auth",
                    ChannelId = "chan",
                    ChannelSecret = "secret",
                    TimeoutSeconds = 5,
                    LiteTimeoutSeconds = 5
                },
                transport,
                new NullTilakaLogger());
        }

        private static string DoneJson()
        {
            return "{\"success\":true,\"request_id\":\"req-1\",\"status\":[{\"sequence\":1,\"status\":\"DONE\",\"user_identifier\":\"anita001\",\"num_signatures\":1,\"num_signatures_done\":1}],\"list_pdf\":[{\"filename\":\"file.pdf\",\"presigned_url\":\"https://file\"}]}";
        }

        [TestInitialize]
        public void Init()
        {
            Temiang.Avicenna.Common.Tilaka.Service.ResetTokenCache();
        }

        [TestMethod]
        public void CheckStatusFailure_SavesErrorAndContinues()
        {
            var repository = new FakeRepository();
            repository.Records.Add(Record("req-fail"));
            repository.Records.Add(Record("req-ok"));
            repository.Signers[repository.Records[1].QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };

            var transport = new FakeTransport
            {
                ResponseByBody = body => body.Contains("req-fail")
                    ? "{\"success\":false,\"message\":\"gagal cek\",\"data\":null}"
                    : DoneJson()
            };
            var service = new Temiang.Avicenna.Common.Tilaka.Service(
                new TilakaConfig
                {
                    BaseUrl = "https://cloud",
                    AuthBaseUrl = "https://cloud",
                    CloudBaseUrl = "https://cloud",
                    LiteBaseUrl = "http://lite",
                    AuthPath = "/auth",
                    ChannelId = "chan",
                    ChannelSecret = "secret",
                    TimeoutSeconds = 5,
                    LiteTimeoutSeconds = 5
                },
                transport,
                new NullTilakaLogger());

            var result = new TilakaQuickSignReconcileService(
                repository, service, new FakeDownloader(), "TILAKA-RECONCILE")
                .Reconcile(10);

            Assert.AreEqual(2, result.Checked);
            Assert.AreEqual(1, result.Failed);
            Assert.AreEqual(2, repository.SaveCalls);
            StringAssert.Contains(repository.Records[0].ErrorMessage, "gagal cek");
            Assert.AreEqual(TilakaQuickSignConstant.RequestStatus.Completed,
                repository.Records[1].Status);
        }

        [TestMethod]
        public void CompletedWithoutDownloader_CountsFailedAndKeepsActive()
        {
            var repository = new FakeRepository();
            repository.Records.Add(Record("req-1"));
            repository.Signers[repository.Records[0].QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };
            var transport = new FakeTransport { ResponseByBody = _ => DoneJson() };

            var result = new TilakaQuickSignReconcileService(
                repository, CreateService(transport), null, "TILAKA-RECONCILE")
                .Reconcile(10);

            Assert.AreEqual(1, result.Failed);
            Assert.AreEqual(TilakaQuickSignConstant.RequestStatus.InProgress,
                repository.Records[0].Status);
            Assert.IsTrue(repository.Records[0].IsActive);
            StringAssert.Contains(repository.Records[0].ErrorMessage, "Downloader");
            Assert.AreEqual(1, repository.SaveCalls);
        }

        [TestMethod]
        public void DownloadFailure_CountsFailedAndKeepsActive()
        {
            var repository = new FakeRepository();
            repository.Records.Add(Record("req-1"));
            repository.Signers[repository.Records[0].QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };
            var transport = new FakeTransport { ResponseByBody = _ => DoneJson() };
            var downloader = new FakeDownloader
            {
                Error = new InvalidOperationException("disk penuh")
            };

            var result = new TilakaQuickSignReconcileService(
                repository, CreateService(transport), downloader, "TILAKA-RECONCILE")
                .Reconcile(10);

            Assert.AreEqual(1, result.Failed);
            Assert.AreEqual(TilakaQuickSignConstant.RequestStatus.InProgress,
                repository.Records[0].Status);
            Assert.IsTrue(repository.Records[0].IsActive);
            StringAssert.Contains(repository.Records[0].ErrorMessage, "disk penuh");
        }

        [TestMethod]
        public void CompletedWithDownload_MarksCompleted()
        {
            var repository = new FakeRepository();
            repository.Records.Add(Record("req-1"));
            repository.Signers[repository.Records[0].QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };
            var transport = new FakeTransport { ResponseByBody = _ => DoneJson() };
            var downloader = new FakeDownloader
            {
                Result = @"C:\Tilaka\Signed\2026\11\28\file.pdf"
            };

            var result = new TilakaQuickSignReconcileService(
                repository, CreateService(transport), downloader, "TILAKA-RECONCILE")
                .Reconcile(10);

            Assert.AreEqual(1, result.Changed);
            Assert.AreEqual(TilakaQuickSignConstant.RequestStatus.Completed,
                repository.Records[0].Status);
            Assert.IsFalse(repository.Records[0].IsActive);
            Assert.AreEqual(@"C:\Tilaka\Signed\2026\11\28\file.pdf",
                repository.Records[0].SignedFilePath);
            Assert.AreEqual(1, repository.SaveCalls);
        }

        [TestMethod]
        public void CompletedWithDownload_PassesCasemixFilePath()
        {
            var repository = new FakeRepository();
            var record = Record("req-1");
            record.CasemixFileID = 10;
            repository.Records.Add(record);
            repository.Signers[record.QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };
            var transport = new FakeTransport { ResponseByBody = _ => DoneJson() };
            var downloader = new FakeDownloader();
            var casemix = new FakeCasemixRepository
            {
                Record = new TilakaCasemixFileRecord
                {
                    CasemixFileID = 10,
                    FilePath =
                        @"C:\SepDocument\2026\11\B2252\19\1001R0071126V000012\20261119_1001R0071126V000012_ResumeMedisOutpatient.pdf"
                }
            };

            new TilakaQuickSignReconcileService(
                repository, CreateService(transport), downloader, "TILAKA-RECONCILE", casemix)
                .Reconcile(10);

            Assert.AreEqual(casemix.Record.FilePath, downloader.OriginalFilePath);
        }

        [TestMethod]
        public void CompletedWithDownload_UpdatesCasemixDownloadPath()
        {
            var repository = new FakeRepository();
            var record = Record("req-1");
            record.CasemixFileID = 10;
            repository.Records.Add(record);
            repository.Signers[record.QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };
            var transport = new FakeTransport { ResponseByBody = _ => DoneJson() };
            var downloader = new FakeDownloader
            {
                Result = @"C:\Tilaka\Signed\2026\11\28\file.pdf"
            };
            var casemix = new FakeCasemixRepository
            {
                Record = new TilakaCasemixFileRecord
                {
                    CasemixFileID = 10,
                    FilePath = @"C:\SepDocument\file.pdf"
                }
            };

            new TilakaQuickSignReconcileService(
                repository, CreateService(transport), downloader, "TILAKA-RECONCILE", casemix)
                .Reconcile(10);

            Assert.AreEqual(1, casemix.UpdateDownloadPathCalls);
            Assert.AreEqual(10, casemix.UpdatedCasemixFileID);
            Assert.AreEqual(record.QuickSignRequestID, casemix.UpdatedQuickSignRequestID);
            Assert.AreEqual(@"C:\Tilaka\Signed\2026\11\28\file.pdf",
                casemix.UpdatedDownloadPath);
        }

        [TestMethod]
        public void CompletedWithExistingSignedFile_BackfillsCasemixDownloadPath()
        {
            var repository = new FakeRepository();
            var record = Record("req-1");
            record.CasemixFileID = 10;
            record.SignedFilePath = @"C:\Tilaka\Signed\2026\11\28\file.pdf";
            repository.Records.Add(record);
            repository.Signers[record.QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DONE") };
            var transport = new FakeTransport { ResponseByBody = _ => DoneJson() };
            var downloader = new FakeDownloader();
            var casemix = new FakeCasemixRepository
            {
                Record = new TilakaCasemixFileRecord
                {
                    CasemixFileID = 10,
                    FilePath = @"C:\SepDocument\file.pdf"
                }
            };

            new TilakaQuickSignReconcileService(
                repository, CreateService(transport), downloader, "TILAKA-RECONCILE", casemix)
                .Reconcile(10);

            Assert.AreEqual(0, downloader.DownloadCalls);
            Assert.AreEqual(1, casemix.UpdateDownloadPathCalls);
            Assert.AreEqual(record.QuickSignRequestID, casemix.UpdatedQuickSignRequestID);
            Assert.AreEqual(record.SignedFilePath, casemix.UpdatedDownloadPath);
        }

        [TestMethod]
        public void FailedState_MarksFailed()
        {
            var repository = new FakeRepository();
            repository.Records.Add(Record("req-1"));
            repository.Signers[repository.Records[0].QuickSignRequestID] =
                new List<TilakaQuickSignSignerRecord> { Signer("DENIED") };
            var transport = new FakeTransport
            {
                ResponseByBody = _ => "{\"success\":true,\"request_id\":\"req-1\",\"status\":[{\"sequence\":1,\"status\":\"DENIED\",\"user_identifier\":\"anita001\"}],\"list_pdf\":[]}"
            };

            var result = new TilakaQuickSignReconcileService(
                repository, CreateService(transport), new FakeDownloader(),
                "TILAKA-RECONCILE").Reconcile(10);

            Assert.AreEqual(1, result.Changed);
            Assert.AreEqual(TilakaQuickSignConstant.RequestStatus.Failed,
                repository.Records[0].Status);
            Assert.IsFalse(repository.Records[0].IsActive);
        }
    }
}

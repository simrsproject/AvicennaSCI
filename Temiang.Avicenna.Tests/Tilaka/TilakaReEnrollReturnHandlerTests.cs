using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaReEnrollReturnHandlerTests
    {
        private class FakeRepository : ITilakaRegistrationRepository
        {
            public TilakaRegistrationRecord Record;
            public int SaveCalls;

            public TilakaRegistrationRecord FindByRequestId(string requestId)
            {
                return Record != null && Record.RegistrationRequestID == requestId
                    ? Record
                    : null;
            }

            public TilakaRegistrationRecord FindLatest(string relatedType, string relatedId)
            {
                return Record;
            }

            public TilakaRegistrationRecord FindLatestByTilakaName(string tilakaName)
            {
                return Record;
            }

            public IList<TilakaRegistrationRecord> FindPending(int max)
            {
                return new List<TilakaRegistrationRecord>();
            }

            public void Save(TilakaRegistrationRecord record)
            {
                SaveCalls++;
                Record = record;
            }
        }

        private class FakeTransport : ITilakaTransport
        {
            public string JsonResponse =
                "{\"success\":true,\"message\":\"ok\",\"data\":{\"status\":\"S\",\"reason_code\":\"0\"}}";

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
                return new TilakaTransportResult { StatusCode = 200, Body = JsonResponse };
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

        private static TilakaRegistrationRecord Record()
        {
            return new TilakaRegistrationRecord
            {
                TilakaRegistrationID = 4,
                RelatedType = TilakaConstant.RelatedType.Paramedic,
                RelatedID = "MD-00003",
                IsLatest = true,
                RegistrationRequestID = "issue-1",
                RequestType = TilakaConstant.RequestType.ReEnroll,
                RegistrationDateTime = DateTime.Now.AddHours(-1),
                DateExpire = DateTime.Now.AddDays(2),
                TilakaName = "alvindacosta123",
                CertificateStatus = TilakaConstant.CertificateStatus.InVerification,
                CertificateDataStatus = TilakaConstant.CertificateDataStatus.Revoke,
                CertificateSerialNumber = "OLD-SERIAL",
                CertificateStartDate = DateTime.Now.AddYears(-1),
                CertificateExpiryDate = DateTime.Now.AddYears(1)
            };
        }

        private static Temiang.Avicenna.Common.Tilaka.Service CreateService(FakeTransport transport)
        {
            return new Temiang.Avicenna.Common.Tilaka.Service(
                new TilakaConfig
                {
                    BaseUrl = "https://sb-api.tilaka.id",
                    AuthPath = "/auth",
                    ChannelId = "chan",
                    ChannelSecret = "secret",
                    TimeoutSeconds = 5
                },
                transport,
                new NullTilakaLogger());
        }

        [TestInitialize]
        public void Init()
        {
            Temiang.Avicenna.Common.Tilaka.Service.ResetTokenCache();
        }

        [TestMethod]
        public void SuccessReEnroll_ClearsStaleRevokeAndWaitsForVerification()
        {
            var repository = new FakeRepository { Record = Record() };
            var handler = new TilakaReEnrollReturnHandler(
                repository, CreateService(new FakeTransport()));

            var result = handler.Process("issue-1");

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(TilakaConstant.KycStatus.Success, repository.Record.KycStatus);
            Assert.IsNull(repository.Record.CertificateDataStatus);
            Assert.IsNull(repository.Record.CertificateSerialNumber);
            Assert.AreEqual(TilakaRegistrationState.MenungguVerifikasi,
                repository.Record.RegistrationState);
            Assert.AreEqual(1, repository.SaveCalls);
        }
    }
}

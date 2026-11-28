using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaQuickSignRegistrationServiceTests
    {
        private class FakeStore : ITilakaQuickSignRegistrationStore
        {
            public readonly IList<TilakaQuickSignCandidate> Candidates =
                new List<TilakaQuickSignCandidate>();
            public readonly IList<string> Updates = new List<string>();

            public IList<TilakaQuickSignCandidate> FindQuickSignCandidates(int max)
            {
                return Candidates;
            }

            public void UpdateQuickSignUser(string relatedType, string relatedId,
                bool isRegistered, DateTime? registeredDateTime,
                string errorMessage, string userID)
            {
                Updates.Add(relatedId + "|" + isRegistered + "|" + errorMessage);
            }
        }

        private class FakeTransport : ITilakaTransport
        {
            public string JsonResponse;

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

        private static TilakaQuickSignCandidate Candidate(string id)
        {
            return new TilakaQuickSignCandidate
            {
                ParamedicID = id,
                ParamedicName = "dr. " + id,
                Email = id + "@example.com",
                TilakaName = id
            };
        }

        private static Temiang.Avicenna.Common.Tilaka.Service CreateService(
            FakeTransport transport)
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

        [TestInitialize]
        public void Init()
        {
            Temiang.Avicenna.Common.Tilaka.Service.ResetTokenCache();
        }

        [TestMethod]
        public void Register_Success_UpdatesRecordAndCounts()
        {
            var store = new FakeStore();
            store.Candidates.Add(Candidate("DR001"));
            var transport = new FakeTransport
            {
                JsonResponse = "{\"success\":true,\"message\":\"ok\",\"data\":[{\"email\":\"DR001@example.com\",\"status\":\"success\",\"error\":null}]}"
            };

            var result = new TilakaQuickSignRegistrationService(
                store, CreateService(transport), "TILAKA-REGISTER").Register(10);

            Assert.AreEqual(1, result.Checked);
            Assert.AreEqual(1, result.Registered);
            Assert.AreEqual(0, result.Failed);
            Assert.AreEqual("DR001|True|", store.Updates[0]);
        }

        [TestMethod]
        public void Register_AlreadyRegistered_TreatsAsSuccess()
        {
            var store = new FakeStore();
            store.Candidates.Add(Candidate("DR001"));
            var transport = new FakeTransport
            {
                JsonResponse = "{\"success\":true,\"message\":\"ok\",\"data\":[{\"email\":\"DR001@example.com\",\"status\":\"error\",\"error\":\"user already registered\"}]}"
            };

            var result = new TilakaQuickSignRegistrationService(
                store, CreateService(transport), "TILAKA-REGISTER").Register(10);

            Assert.AreEqual(1, result.Registered);
            Assert.AreEqual(0, result.Failed);
            Assert.AreEqual("DR001|True|", store.Updates[0]);
        }

        [TestMethod]
        public void Register_ApiFailure_MarksErrorAndCountsFailed()
        {
            var store = new FakeStore();
            store.Candidates.Add(Candidate("DR001"));
            var transport = new FakeTransport
            {
                JsonResponse = "{\"success\":true,\"message\":\"ok\",\"data\":[{\"email\":\"DR001@example.com\",\"status\":\"error\",\"error\":\"invalid email domain\"}]}"
            };

            var result = new TilakaQuickSignRegistrationService(
                store, CreateService(transport), "TILAKA-REGISTER").Register(10);

            Assert.AreEqual(0, result.Registered);
            Assert.AreEqual(1, result.Failed);
            StringAssert.Contains(store.Updates[0], "False");
            StringAssert.Contains(store.Updates[0], "invalid email domain");
        }

        [TestMethod]
        public void Register_ContinuesAfterFailure()
        {
            var store = new FakeStore();
            store.Candidates.Add(Candidate("DR001"));
            store.Candidates.Add(Candidate("DR002"));

            var transport = new FakeTransport();
            transport.JsonResponse = "{\"success\":false,\"message\":\"gagal\",\"data\":null}";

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

            var result = new TilakaQuickSignRegistrationService(
                store, service, "TILAKA-REGISTER").Register(10);

            Assert.AreEqual(2, result.Checked);
            Assert.AreEqual(2, result.Failed);
            Assert.AreEqual(2, store.Updates.Count);
        }
    }
}

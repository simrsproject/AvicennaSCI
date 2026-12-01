using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaWebviewReturnResolverTests
    {
        [TestMethod]
        public void Resolve_EmptyRequestId_UsesLatestByTilakaName()
        {
            var record = ReEnrollRecord("issue-36da5e67-8050-48f9-80e5-afeb81c6c3e3",
                "alvindacosta123");
            var repository = new FakeRepository { LatestByTilakaName = record };

            var result = TilakaWebviewReturnResolver.Resolve(
                repository, null, "alvindacosta123", null,
                "issue-77688f14-98b5-427c-9f31-ff8be9c502cd");

            Assert.AreSame(record, result.Record);
            Assert.AreEqual(record.RegistrationRequestID, result.RequestId);
            Assert.IsTrue(result.IsReEnroll);
            Assert.AreEqual("alvindacosta123", repository.LastTilakaName);
            Assert.AreEqual(1, repository.FindLatestByTilakaNameCalls);
        }

        [TestMethod]
        public void Resolve_EmptyRequestId_UsesTilakaNameAlias()
        {
            var record = ReEnrollRecord("issue-1", "alvindacosta123");
            var repository = new FakeRepository { LatestByTilakaName = record };

            var result = TilakaWebviewReturnResolver.Resolve(
                repository, null, null, " alvindacosta123 ", null);

            Assert.AreSame(record, result.Record);
            Assert.AreEqual("issue-1", result.RequestId);
            Assert.IsTrue(result.IsReEnroll);
            Assert.AreEqual("alvindacosta123", repository.LastTilakaName);
        }

        [TestMethod]
        public void Resolve_EmptyRequestId_NoRecord_FallsBackToIssueId()
        {
            var repository = new FakeRepository();

            var result = TilakaWebviewReturnResolver.Resolve(
                repository, null, "unknown", null,
                "issue-77688f14-98b5-427c-9f31-ff8be9c502cd");

            Assert.IsNull(result.Record);
            Assert.AreEqual("issue-77688f14-98b5-427c-9f31-ff8be9c502cd", result.RequestId);
            Assert.IsTrue(result.IsReEnroll);
        }

        [TestMethod]
        public void Resolve_ExplicitRequestId_UsesRecordAndRoutesReEnroll()
        {
            var record = ReEnrollRecord("issue-1", "alvindacosta123");
            var repository = new FakeRepository { ByRequestId = record };

            var result = TilakaWebviewReturnResolver.Resolve(
                repository, "issue-1", "alvindacosta123", null, "issue-other");

            Assert.AreSame(record, result.Record);
            Assert.AreEqual("issue-1", result.RequestId);
            Assert.IsTrue(result.IsReEnroll);
            Assert.AreEqual(0, repository.FindLatestByTilakaNameCalls);
        }

        [TestMethod]
        public void Resolve_ExplicitUnknownRequestId_DoesNotFallbackByTilakaName()
        {
            var record = ReEnrollRecord("issue-1", "alvindacosta123");
            var repository = new FakeRepository { LatestByTilakaName = record };

            var result = TilakaWebviewReturnResolver.Resolve(
                repository, "unknown", "alvindacosta123", null, "issue-other");

            Assert.IsNull(result.Record);
            Assert.AreEqual("unknown", result.RequestId);
            Assert.IsFalse(result.IsReEnroll);
            Assert.AreEqual(0, repository.FindLatestByTilakaNameCalls);
        }

        [TestMethod]
        public void Resolve_EmptyRequestIdWithoutNameOrIssue_ReturnsEmpty()
        {
            var repository = new FakeRepository();

            var result = TilakaWebviewReturnResolver.Resolve(
                repository, null, null, null, null);

            Assert.IsNull(result.Record);
            Assert.IsNull(result.RequestId);
            Assert.IsFalse(result.IsReEnroll);
        }

        private static TilakaRegistrationRecord ReEnrollRecord(string requestId, string tilakaName)
        {
            return new TilakaRegistrationRecord
            {
                TilakaRegistrationID = 1,
                RegistrationRequestID = requestId,
                RequestType = TilakaConstant.RequestType.ReEnroll,
                TilakaName = tilakaName,
                IsLatest = true
            };
        }

        private class FakeRepository : ITilakaRegistrationRepository
        {
            public TilakaRegistrationRecord ByRequestId { get; set; }
            public TilakaRegistrationRecord LatestByTilakaName { get; set; }
            public string LastTilakaName { get; private set; }
            public int FindLatestByTilakaNameCalls { get; private set; }

            public TilakaRegistrationRecord FindByRequestId(string requestId)
            {
                return ByRequestId != null && ByRequestId.RegistrationRequestID == requestId
                    ? ByRequestId
                    : null;
            }

            public TilakaRegistrationRecord FindLatest(string relatedType, string relatedId)
            {
                return null;
            }

            public TilakaRegistrationRecord FindLatestByTilakaName(string tilakaName)
            {
                FindLatestByTilakaNameCalls++;
                LastTilakaName = tilakaName;
                return LatestByTilakaName;
            }

            public IList<TilakaRegistrationRecord> FindPending(int max)
            {
                return new List<TilakaRegistrationRecord>();
            }

            public void Save(TilakaRegistrationRecord record)
            {
            }
        }
    }
}

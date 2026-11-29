using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaSignedFileRulesTests
    {
        [TestMethod]
        public void BuildRelativePath_UsesYearMonthRequestAndFile()
        {
            var path = TilakaSignedFileRules.BuildRelativePath(
                "req-1", "doc.pdf", new DateTime(2026, 11, 24, 10, 30, 0));

            Assert.AreEqual("2026/11/req-1/doc.pdf", path);
        }

        [TestMethod]
        public void BuildRelativePath_SanitizesInvalidCharacters()
        {
            var path = TilakaSignedFileRules.BuildRelativePath(
                "req/1", "..\\doc.pdf", new DateTime(2026, 1, 2));

            Assert.AreEqual("2026/01/req_1/doc.pdf", path);
        }

        [TestMethod]
        public void BuildFullPath_WithSignedFolder_ReturnsAbsolutePath()
        {
            var path = TilakaSignedFileRules.BuildFullPath(
                @"C:\Tilaka\Signed", null, "req-1", "doc.pdf",
                new DateTime(2026, 11, 24, 10, 30, 0));

            Assert.AreEqual(@"C:\Tilaka\Signed\2026\11\req-1\doc.pdf", path);
        }

        [TestMethod]
        public void BuildFullPath_WithoutSignedFolder_ReturnsPathBesideOriginalFile()
        {
            const string original =
                @"C:\SepDocument\2026\11\B2252\19\1001R0071126V000012\20261119_1001R0071126V000012_ResumeMedisOutpatient.pdf";
            const string signed =
                "66d59e1aa8e14b10a600_20261119_1001R0071126V000012_ResumeMedisOutpatient.pdf";

            var path = TilakaSignedFileRules.BuildFullPath(
                string.Empty, original, "req-1", signed, new DateTime(2026, 11, 24));

            Assert.AreEqual(
                @"C:\SepDocument\2026\11\B2252\19\1001R0071126V000012\" + signed,
                path);
        }

        [TestMethod]
        public void BuildFullPath_WithoutSignedFolder_RejectsRelativeFilePath()
        {
            Assert.ThrowsException<InvalidOperationException>(() =>
                TilakaSignedFileRules.BuildFullPath(
                    null, @"2026\11\file.pdf", "req-1", "doc.pdf", DateTime.Now));
        }

        [TestMethod]
        public void BuildFullPath_WithoutSignedFolder_RejectsEmptyFilePath()
        {
            Assert.ThrowsException<InvalidOperationException>(() =>
                TilakaSignedFileRules.BuildFullPath(
                    null, null, "req-1", "doc.pdf", DateTime.Now));
        }

        [TestMethod]
        public void ShouldUpdateDownloadPath_EmptyExistingPath_ReturnsTrue()
        {
            Assert.IsTrue(TilakaSignedFileRules.ShouldUpdateDownloadPath(null, 2, 1));
        }

        [TestMethod]
        public void ShouldUpdateDownloadPath_LatestRequest_ReturnsTrue()
        {
            Assert.IsTrue(TilakaSignedFileRules.ShouldUpdateDownloadPath("old", 2, 2));
        }

        [TestMethod]
        public void ShouldUpdateDownloadPath_OlderRequest_ReturnsFalse()
        {
            Assert.IsFalse(TilakaSignedFileRules.ShouldUpdateDownloadPath("old", 2, 1));
        }
    }
}

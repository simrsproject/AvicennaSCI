using System;
using System.IO;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaSignedFileRules
    {
        public static string BuildRelativePath(string requestId, string fileName, DateTime now)
        {
            var safeRequest = SafeName(requestId);
            var safeFile = SafeName(Path.GetFileName(fileName ?? string.Empty));

            return string.Format("{0:yyyy}/{0:MM}/{1}/{2}", now, safeRequest, safeFile);
        }

        public static string BuildFullPath(string signedFolder, string originalFilePath,
            string requestId, string fileName, DateTime now)
        {
            if (!string.IsNullOrWhiteSpace(signedFolder))
            {
                return Path.GetFullPath(Path.Combine(
                    signedFolder, BuildRelativePath(requestId, fileName, now)));
            }

            if (string.IsNullOrWhiteSpace(originalFilePath))
                throw new InvalidOperationException("FilePath dokumen Casemix kosong.");

            if (!Path.IsPathRooted(originalFilePath))
                throw new InvalidOperationException(
                    "FilePath dokumen Casemix harus berupa path absolut.");

            var directory = Path.GetDirectoryName(originalFilePath);
            if (string.IsNullOrWhiteSpace(directory))
                throw new InvalidOperationException("Folder FilePath dokumen Casemix tidak valid.");

            var safeFile = SafeName(Path.GetFileName(fileName ?? string.Empty));
            return Path.GetFullPath(Path.Combine(directory, safeFile));
        }

        public static bool ShouldUpdateDownloadPath(string existingPath,
            long? lastQuickSignRequestID, long quickSignRequestID)
        {
            return string.IsNullOrWhiteSpace(existingPath)
                   || !lastQuickSignRequestID.HasValue
                   || lastQuickSignRequestID.Value == quickSignRequestID;
        }

        private static string SafeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "UNKNOWN";

            foreach (var ch in Path.GetInvalidFileNameChars())
                value = value.Replace(ch, '_');

            value = value.Replace("..", "_").Trim().Trim('.');
            return string.IsNullOrWhiteSpace(value) ? "UNKNOWN" : value;
        }
    }
}

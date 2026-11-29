using System;
using System.IO;
using System.Net;
using System.Text;

namespace Temiang.Avicenna.Common.Tilaka
{
    public interface ITilakaSignedFileDownloader
    {
        string Download(string requestId, string fileName, string presignedUrl,
            string originalFilePath);
    }

    public class TilakaSignedFileDownloader : ITilakaSignedFileDownloader
    {
        private readonly string _rootPath;
        private readonly Service _service;

        public TilakaSignedFileDownloader(string rootPath, Service service)
        {
            _rootPath = string.IsNullOrWhiteSpace(rootPath)
                ? null
                : Path.GetFullPath(rootPath);
            _service = service;
        }

        public string Download(string requestId, string fileName, string presignedUrl,
            string originalFilePath)
        {
            if (string.IsNullOrWhiteSpace(presignedUrl))
                throw new InvalidOperationException("Presigned URL kosong.");

            var fullPath = TilakaSignedFileRules.BuildFullPath(
                _rootPath, originalFilePath, requestId, fileName, DateTime.Now);
            if (!string.IsNullOrWhiteSpace(_rootPath))
                EnsureWithinRoot(fullPath);

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            try
            {
                DownloadToFile(presignedUrl, fullPath);
            }
            catch (Exception)
            {
                if (_service == null) throw;
                var refreshed = _service.GetPresignedUrl(fileName);
                DownloadToFile(refreshed, fullPath);
            }

            return fullPath;
        }

        private static void DownloadToFile(string url, string fullPath)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Timeout = 120000;
            request.ReadWriteTimeout = 120000;
            request.AllowAutoRedirect = true;

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var file = File.Create(fullPath))
            {
                if (stream == null) throw new InvalidOperationException("Respons unduhan kosong.");
                stream.CopyTo(file);
            }
        }

        private void EnsureWithinRoot(string fullPath)
        {
            var rootWithSeparator = _rootPath
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Path dokumen bertanda tangan tidak valid.");
        }

    }
}

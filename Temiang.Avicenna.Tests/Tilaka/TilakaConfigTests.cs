using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaConfigTests
    {
        [TestMethod]
        public void ConsentText_CanBeConfigured()
        {
            var config = new TilakaConfig
            {
                ConsentText = "saya setuju dengan syarat dan ketentuan dari tilaka"
            };

            Assert.AreEqual("saya setuju dengan syarat dan ketentuan dari tilaka",
                config.ConsentText);
        }

        [TestMethod]
        public void ReadTncPreview_Empty_ReturnsNull()
        {
            Assert.IsNull(new TilakaConfig { TncPreview = " " }.ReadTncPreview());
        }

        [TestMethod]
        public void ReadTncPreview_NonHttp_ReturnsNull()
        {
            Assert.IsNull(new TilakaConfig
            {
                TncPreview = @"C:\Tilaka\TncTilaka.html"
            }.ReadTncPreview());
        }

        [TestMethod]
        public void ReadTncPreview_HttpUrl_ReturnsHtml()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();

            try
            {
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                var server = Task.Run(() => ServeOnce(listener, "<html>TnC</html>"));
                var config = new TilakaConfig
                {
                    TncPreview = "http://127.0.0.1:" + port + "/TncTilaka.html"
                };

                var html = config.ReadTncPreview();

                Assert.AreEqual("<html>TnC</html>", html);
                Assert.IsTrue(server.Wait(5000), "Server uji tidak selesai.");
            }
            finally
            {
                listener.Stop();
            }
        }

        private static void ServeOnce(TcpListener listener, string body)
        {
            using (var client = listener.AcceptTcpClient())
            using (var stream = client.GetStream())
            {
                var reader = new StreamReader(stream, Encoding.ASCII);
                string line;
                while (!string.IsNullOrEmpty(line = reader.ReadLine()))
                {
                }

                var content = Encoding.UTF8.GetBytes(body);
                var header = "HTTP/1.1 200 OK\r\n" +
                             "Content-Type: text/plain; charset=utf-8\r\n" +
                             "Content-Length: " + content.Length + "\r\n" +
                             "Connection: close\r\n\r\n";
                var headerBytes = Encoding.ASCII.GetBytes(header);
                stream.Write(headerBytes, 0, headerBytes.Length);
                stream.Write(content, 0, content.Length);
            }
        }

        [TestMethod]
        public void IsCompanyChannel_TrueWhenCompany()
        {
            var config = new TilakaConfig { ChannelType = "Company" };
            Assert.IsTrue(config.IsCompanyChannel);
        }

        [TestMethod]
        public void RegistrationExpireMinutes_ThreeMinutes_IsAllowed()
        {
            Assert.AreEqual(3, TilakaConfig.NormalizeRegistrationExpireMinutes(3));
        }

        [TestMethod]
        public void RegistrationExpireMinutes_NonPositive_UsesDefault()
        {
            Assert.AreEqual(TilakaConfig.DefaultRegistrationExpireMinutes,
                TilakaConfig.NormalizeRegistrationExpireMinutes(0));
            Assert.AreEqual(TilakaConfig.DefaultRegistrationExpireMinutes,
                TilakaConfig.NormalizeRegistrationExpireMinutes(-5));
        }

        [TestMethod]
        public void RegistrationExpireMinutes_AboveMax_CapsToMax()
        {
            Assert.AreEqual(TilakaConfig.MaxRegistrationExpireMinutes,
                TilakaConfig.NormalizeRegistrationExpireMinutes(
                    TilakaConfig.MaxRegistrationExpireMinutes + 1));
        }

        [TestMethod]
        public void ChannelValues_EncryptedInAppSettings_AreDecrypted()
        {
            const string key = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=";
            var encryptedId = TilakaConfigProtector.Protect("channel-id-123", key);
            var encryptedSecret = TilakaConfigProtector.Protect("channel-secret-123", key);

            var config = CreateConfig(new Dictionary<string, string>
            {
                { "TilakaChannelId", encryptedId },
                { "TilakaChannelSecret", encryptedSecret }
            }, () => key);

            Assert.AreEqual("channel-id-123", config.ChannelId);
            Assert.AreEqual("channel-secret-123", config.ChannelSecret);
        }

        [TestMethod]
        public void ChannelValues_PlaintextInAppSettings_AreReadAsIs()
        {
            var config = CreateConfig(new Dictionary<string, string>
            {
                { "TilakaChannelId", "plain-channel-id" },
                { "TilakaChannelSecret", "plain-channel-secret" }
            }, () => string.Empty);

            Assert.AreEqual("plain-channel-id", config.ChannelId);
            Assert.AreEqual("plain-channel-secret", config.ChannelSecret);
        }

        [TestMethod]
        public void PlaintextConfig_DoesNotLoadEncryptionKey()
        {
            var keyLoaded = false;
            var config = CreateConfig(new Dictionary<string, string>
            {
                { "TilakaChannelId", "plain-channel-id" },
                { "TilakaChannelSecret", "plain-channel-secret" }
            }, () =>
            {
                keyLoaded = true;
                return "unused-key";
            });

            Assert.AreEqual("plain-channel-id", config.ChannelId);
            Assert.AreEqual("plain-channel-secret", config.ChannelSecret);
            Assert.IsFalse(keyLoaded);
        }

        [TestMethod]
        public void EncryptedChannelValues_LoadEncryptionKeyOnce()
        {
            const string key = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=";
            var encryptedId = TilakaConfigProtector.Protect("channel-id-123", key);
            var encryptedSecret = TilakaConfigProtector.Protect("channel-secret-123", key);
            var loadedCount = 0;

            var config = CreateConfig(new Dictionary<string, string>
            {
                { "TilakaChannelId", encryptedId },
                { "TilakaChannelSecret", encryptedSecret }
            }, () =>
            {
                loadedCount++;
                return key;
            });

            Assert.AreEqual("channel-id-123", config.ChannelId);
            Assert.AreEqual("channel-secret-123", config.ChannelSecret);
            Assert.AreEqual(1, loadedCount);
        }

        [TestMethod]
        public void EncryptedChannelValue_WithoutEncryptionKey_Throws()
        {
            const string key = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=";
            var encryptedId = TilakaConfigProtector.Protect("channel-id-123", key);

            Assert.ThrowsException<InvalidOperationException>(() => CreateConfig(new Dictionary<string, string>
            {
                { "TilakaChannelId", encryptedId }
            }, () => string.Empty));
        }

        private static TilakaConfig CreateConfig(IDictionary<string, string> values, Func<string> getEncryptionKey)
        {
            return new TilakaConfig(key =>
            {
                string value;
                return values.TryGetValue(key, out value) ? value : null;
            }, getEncryptionKey);
        }
    }
}

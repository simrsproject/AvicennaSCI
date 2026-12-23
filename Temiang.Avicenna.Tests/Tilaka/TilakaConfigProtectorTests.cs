using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaConfigProtectorTests
    {
        // Base64 dari 32 byte bernilai 0..31.
        private const string TestKey = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=";

        // Base64 dari 32 byte bernilai 0.
        private const string OtherKey = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

        [TestMethod]
        public void Protect_RoundTripsPlaintext()
        {
            var encrypted = TilakaConfigProtector.Protect("channel-secret-123", TestKey);

            Assert.IsTrue(encrypted.StartsWith("ENC:v1:", StringComparison.Ordinal));
            Assert.AreNotEqual("channel-secret-123", encrypted);
            Assert.AreEqual("channel-secret-123", TilakaConfigProtector.Unprotect(encrypted, TestKey));
        }

        [TestMethod]
        public void Protect_SamePlaintext_ProducesDifferentCiphertext()
        {
            var first = TilakaConfigProtector.Protect("channel-secret-123", TestKey);
            var second = TilakaConfigProtector.Protect("channel-secret-123", TestKey);

            Assert.AreNotEqual(first, second);
            Assert.AreEqual("channel-secret-123", TilakaConfigProtector.Unprotect(first, TestKey));
            Assert.AreEqual("channel-secret-123", TilakaConfigProtector.Unprotect(second, TestKey));
        }

        [TestMethod]
        public void Unprotect_TamperedCiphertext_Throws()
        {
            var encrypted = TilakaConfigProtector.Protect("channel-secret-123", TestKey);
            var payload = Convert.FromBase64String(encrypted.Substring("ENC:v1:".Length));
            payload[payload.Length - 1] ^= 1;
            var tampered = "ENC:v1:" + Convert.ToBase64String(payload);

            Assert.ThrowsException<InvalidOperationException>(
                () => TilakaConfigProtector.Unprotect(tampered, TestKey));
        }

        [TestMethod]
        public void Unprotect_WrongKey_Throws()
        {
            var encrypted = TilakaConfigProtector.Protect("channel-secret-123", TestKey);

            Assert.ThrowsException<InvalidOperationException>(
                () => TilakaConfigProtector.Unprotect(encrypted, OtherKey));
        }

        [TestMethod]
        public void Unprotect_UnknownVersion_Throws()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => TilakaConfigProtector.Unprotect("ENC:v2:abc", TestKey));
        }

        [TestMethod]
        public void Protect_InvalidKey_Throws()
        {
            Assert.ThrowsException<InvalidOperationException>(
                () => TilakaConfigProtector.Protect("channel-secret-123", string.Empty));
            Assert.ThrowsException<InvalidOperationException>(
                () => TilakaConfigProtector.Protect("channel-secret-123", "not-base64!"));
            Assert.ThrowsException<InvalidOperationException>(
                () => TilakaConfigProtector.Protect("channel-secret-123",
                    Convert.ToBase64String(new byte[16])));
        }

        [TestMethod]
        public void IsProtected_DetectsEncryptedMarker()
        {
            Assert.IsTrue(TilakaConfigProtector.IsProtected("ENC:v1:abc"));
            Assert.IsTrue(TilakaConfigProtector.IsProtected("ENC:v2:abc"));
            Assert.IsFalse(TilakaConfigProtector.IsProtected("plain-text"));
            Assert.IsFalse(TilakaConfigProtector.IsProtected(null));
            Assert.IsFalse(TilakaConfigProtector.IsProtected(" "));
        }
    }
}

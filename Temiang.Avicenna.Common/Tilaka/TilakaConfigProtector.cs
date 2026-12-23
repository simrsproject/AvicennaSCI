using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Temiang.Avicenna.Common.Tilaka
{
    public static class TilakaConfigProtector
    {
        public const string Prefix = "ENC:v1:";

        private const int KeySize = 32;
        private const int IvSize = 16;
        private const int HmacSize = 32;
        private static readonly byte[] EncryptionKeyLabel = Encoding.UTF8.GetBytes("tilaka-config-enc");
        private static readonly byte[] MacKeyLabel = Encoding.UTF8.GetBytes("tilaka-config-mac");

        public static bool IsProtected(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                   && value.StartsWith("ENC:", StringComparison.Ordinal);
        }

        public static string Protect(string plainText, string base64Key)
        {
            if (string.IsNullOrEmpty(plainText))
                throw new ArgumentException("Value yang akan dienkripsi tidak boleh kosong.", "plainText");

            var key = DecodeKey(base64Key);
            var encryptionKey = DeriveKey(key, EncryptionKeyLabel);
            var macKey = DeriveKey(key, MacKeyLabel);

            var iv = new byte[IvSize];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(iv);

            byte[] cipherText;
            using (var aes = new AesCryptoServiceProvider
            {
                KeySize = KeySize * 8,
                BlockSize = 128,
                Mode = CipherMode.CBC,
                Padding = PaddingMode.PKCS7,
                Key = encryptionKey,
                IV = iv
            })
            using (var output = new MemoryStream())
            {
                using (var crypto = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    var plainBytes = Encoding.UTF8.GetBytes(plainText);
                    crypto.Write(plainBytes, 0, plainBytes.Length);
                    crypto.FlushFinalBlock();
                }

                cipherText = output.ToArray();
            }

            var ivAndCipher = new byte[iv.Length + cipherText.Length];
            Buffer.BlockCopy(iv, 0, ivAndCipher, 0, iv.Length);
            Buffer.BlockCopy(cipherText, 0, ivAndCipher, iv.Length, cipherText.Length);

            var mac = ComputeHmac(macKey, ivAndCipher);
            var payload = new byte[ivAndCipher.Length + mac.Length];
            Buffer.BlockCopy(ivAndCipher, 0, payload, 0, ivAndCipher.Length);
            Buffer.BlockCopy(mac, 0, payload, ivAndCipher.Length, mac.Length);

            return Prefix + Convert.ToBase64String(payload);
        }

        public static string Unprotect(string value, string base64Key)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException("Nilai terenkripsi Tilaka kosong.");

            if (!value.StartsWith(Prefix, StringComparison.Ordinal))
            {
                if (value.StartsWith("ENC:", StringComparison.Ordinal))
                    throw new InvalidOperationException("Versi enkripsi nilai Tilaka tidak didukung.");
                throw new InvalidOperationException("Format nilai terenkripsi Tilaka tidak dikenali.");
            }

            byte[] payload;
            try
            {
                payload = Convert.FromBase64String(value.Substring(Prefix.Length));
            }
            catch (FormatException)
            {
                throw new InvalidOperationException("Nilai terenkripsi Tilaka bukan base64 yang valid.");
            }

            if (payload.Length < IvSize + HmacSize)
                throw new InvalidOperationException("Nilai terenkripsi Tilaka tidak lengkap.");

            var key = DecodeKey(base64Key);
            var encryptionKey = DeriveKey(key, EncryptionKeyLabel);
            var macKey = DeriveKey(key, MacKeyLabel);

            var ivAndCipherLength = payload.Length - HmacSize;
            var ivAndCipher = new byte[ivAndCipherLength];
            Buffer.BlockCopy(payload, 0, ivAndCipher, 0, ivAndCipherLength);

            var expectedMac = ComputeHmac(macKey, ivAndCipher);
            var actualMac = new byte[HmacSize];
            Buffer.BlockCopy(payload, ivAndCipherLength, actualMac, 0, HmacSize);
            if (!FixedTimeEquals(expectedMac, actualMac))
                throw new InvalidOperationException(
                    "Nilai terenkripsi Tilaka gagal diverifikasi. Periksa TilakaConfigEncryptionKey atau data config.");

            var iv = new byte[IvSize];
            var cipherText = new byte[ivAndCipherLength - IvSize];
            Buffer.BlockCopy(ivAndCipher, 0, iv, 0, IvSize);
            Buffer.BlockCopy(ivAndCipher, IvSize, cipherText, 0, cipherText.Length);

            try
            {
                using (var aes = new AesCryptoServiceProvider
                {
                    KeySize = KeySize * 8,
                    BlockSize = 128,
                    Mode = CipherMode.CBC,
                    Padding = PaddingMode.PKCS7,
                    Key = encryptionKey,
                    IV = iv
                })
                using (var input = new MemoryStream(cipherText))
                using (var crypto = new CryptoStream(input, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (var reader = new StreamReader(crypto, Encoding.UTF8))
                    return reader.ReadToEnd();
            }
            catch (CryptographicException)
            {
                throw new InvalidOperationException(
                    "Nilai terenkripsi Tilaka gagal didekripsi. Periksa TilakaConfigEncryptionKey atau data config.");
            }
        }

        private static byte[] DecodeKey(string base64Key)
        {
            if (string.IsNullOrWhiteSpace(base64Key))
                throw new InvalidOperationException("TilakaConfigEncryptionKey belum diisi di AppParameter.");

            byte[] key;
            try
            {
                key = Convert.FromBase64String(base64Key.Trim());
            }
            catch (FormatException)
            {
                throw new InvalidOperationException(
                    "TilakaConfigEncryptionKey tidak valid. Gunakan base64 dari 32 byte key.");
            }

            if (key.Length != KeySize)
                throw new InvalidOperationException(
                    "TilakaConfigEncryptionKey harus berupa base64 dari 32 byte key.");

            return key;
        }

        private static byte[] DeriveKey(byte[] key, byte[] label)
        {
            using (var sha = SHA256.Create())
            {
                var input = new byte[key.Length + label.Length];
                Buffer.BlockCopy(key, 0, input, 0, key.Length);
                Buffer.BlockCopy(label, 0, input, key.Length, label.Length);
                return sha.ComputeHash(input);
            }
        }

        private static byte[] ComputeHmac(byte[] key, byte[] data)
        {
            using (var hmac = new HMACSHA256(key))
                return hmac.ComputeHash(data);
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;

            var diff = 0;
            for (var i = 0; i < left.Length; i++)
                diff |= left[i] ^ right[i];

            return diff == 0;
        }
    }
}

using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaConfig
    {
        public const string DefaultBaseUrl = "https://sb-api.tilaka.id";
        public const string DefaultConsentText =
            "saya setuju dengan syarat dan ketentuan dari tilaka";
        public const int DefaultRegistrationExpireMinutes = 7 * 24 * 60;
        public const int MaxRegistrationExpireMinutes = 7 * 24 * 60;

        public string BaseUrl { get; set; }
        public string AuthBaseUrl { get; set; }
        public string CloudBaseUrl { get; set; }
        public string AuthPath { get; set; }
        public string ChannelId { get; set; }
        public string ChannelSecret { get; set; }
        public string ChannelType { get; set; }
        public int TimeoutSeconds { get; set; }
        public bool IsLogEnabled { get; set; }
        public int CallbackToleranceMinutes { get; set; }
        public int RegistrationExpireMinutes { get; set; }
        public string ConsentText { get; set; }
        public string ConsentVersion { get; set; }
        public string TncPreview { get; set; }
        public string UploadKtpPath { get; set; }
        public int MaxKtpSizeKb { get; set; }
        public string WebviewRedirectUrl { get; set; }
        public string ClientCertificatePath { get; set; }
        public string ClientCertificatePassword { get; set; }

        private string _configEncryptionKey;
        public string ConfigEncryptionKey
        {
            get
            {
                if (_configEncryptionKey == null)
                {
                    var key = _getEncryptionKey == null ? string.Empty : _getEncryptionKey();
                    _configEncryptionKey = (key ?? string.Empty).Trim();
                }

                return _configEncryptionKey;
            }
            set { _configEncryptionKey = value; }
        }

        public string LiteBaseUrl { get; set; }
        public int LiteTimeoutSeconds { get; set; }
        public bool LiteIsLogEnabled { get; set; }
        public bool QuickSignAllowUnsignedCallback { get; set; }
        public string QuickSignSignedFolder { get; set; }
        public string TemplateSignFolder { get; set; }
        public string QuickSignDefaultTemplateNo { get; set; }

        public bool IsQuickSignConfigured
        {
            get { return !string.IsNullOrWhiteSpace(LiteBaseUrl); }
        }

        public bool IsCompanyChannel
        {
            get { return string.Equals(ChannelType, "Company", StringComparison.OrdinalIgnoreCase); }
        }

        public static int NormalizeRegistrationExpireMinutes(int value)
        {
            if (value <= 0) return DefaultRegistrationExpireMinutes;
            return value > MaxRegistrationExpireMinutes
                ? MaxRegistrationExpireMinutes
                : value;
        }

        private readonly Func<string, string> _getSetting;
        private readonly Func<string> _getEncryptionKey;

        public TilakaConfig()
            : this(key => ConfigurationManager.AppSettings[key],
                () => TilakaConfigEncryptionKeyStore.GetValue())
        {
        }

        public TilakaConfig(Func<string, string> getSetting, Func<string> getEncryptionKey)
        {
            _getSetting = getSetting ?? (key => ConfigurationManager.AppSettings[key]);
            _getEncryptionKey = getEncryptionKey;

            BaseUrl = GetString("TilakaBaseUrl", DefaultBaseUrl).TrimEnd('/');
            AuthBaseUrl = BaseUrl;
            CloudBaseUrl = BaseUrl;
            AuthPath = GetString("TilakaAuthPath", "/auth");
            ChannelId = GetString("TilakaChannelId", string.Empty);
            ChannelSecret = GetString("TilakaChannelSecret", string.Empty);
            ChannelType = GetString("TilakaChannelType", "Personal");
            TimeoutSeconds = GetInt("TilakaTimeoutSeconds", 60);
            IsLogEnabled = GetBool("TilakaIsLogEnabled", true);
            CallbackToleranceMinutes = GetInt("TilakaCallbackToleranceMinutes", 5);
            RegistrationExpireMinutes = NormalizeRegistrationExpireMinutes(
                GetInt("TilakaRegistrationExpireMinutes", DefaultRegistrationExpireMinutes));
            ConsentText = GetString("TilakaConsentText", DefaultConsentText);
            ConsentVersion = GetString("TilakaConsentVersion", string.Empty);
            TncPreview = GetString("TilakaTncPreview", string.Empty);
            UploadKtpPath = GetString("TilakaUploadKTPImage", string.Empty);
            MaxKtpSizeKb = GetInt("TilakaMaxKtpSizeKb", 1024);
            WebviewRedirectUrl = GetString("TilakaWebviewRedirectUrl", string.Empty);
            ClientCertificatePath = GetString("TilakaClientCertificatePath", string.Empty);
            ClientCertificatePassword = GetString("TilakaClientCertificatePassword", string.Empty);

            LiteBaseUrl = GetString("TilakaLiteBaseUrl", string.Empty).TrimEnd('/');
            LiteTimeoutSeconds = GetInt("TilakaLiteTimeoutSeconds", 120);
            LiteIsLogEnabled = GetBool("TilakaLiteIsLogEnabled", true);
            QuickSignAllowUnsignedCallback = GetBool("TilakaQuickSignAllowUnsignedCallback", false);
            QuickSignSignedFolder = GetString("TilakaQuickSignSignedFolder", string.Empty);
            TemplateSignFolder = GetString("TilakaUploadTemplateSignFilePath", string.Empty);
            QuickSignDefaultTemplateNo = GetString("TilakaQuickSignDefaultTemplateNo", string.Empty);
        }

        public string ReadTncPreview()
        {
            if (string.IsNullOrWhiteSpace(TncPreview)) return null;
            if (!IsHttpUrl(TncPreview)) return null;
            return ReadTncPreviewFromUrl(TncPreview);
        }

        public static string ResolveFilePath(string configured, Func<string, string> mapPath)
        {
            if (string.IsNullOrWhiteSpace(configured)) return null;
            if (configured.StartsWith("~/", StringComparison.Ordinal))
                return mapPath == null ? null : mapPath(configured);

            Uri uri;
            if (Uri.TryCreate(configured, UriKind.Absolute, out uri) && !uri.IsFile)
                return null;

            return Path.IsPathRooted(configured) ? configured : Path.GetFullPath(configured);
        }

        private static bool IsHttpUrl(string value)
        {
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static string ReadTncPreviewFromUrl(string url)
        {
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.Timeout = 10000;
                request.ReadWriteTimeout = 10000;

                using (var response = (HttpWebResponse)request.GetResponse())
                using (var stream = response.GetResponseStream())
                {
                    var encoding = Encoding.UTF8;
                    if (!string.IsNullOrWhiteSpace(response.CharacterSet))
                    {
                        try
                        {
                            encoding = Encoding.GetEncoding(response.CharacterSet);
                        }
                        catch (ArgumentException)
                        {
                            // Gunakan UTF-8 bila charset dari server tidak dikenal.
                        }
                        catch (NotSupportedException)
                        {
                            // Gunakan UTF-8 bila charset dari server tidak didukung.
                        }
                    }

                    using (var reader = new StreamReader(stream, encoding, true))
                        return reader.ReadToEnd();
                }
            }
            catch
            {
                return null;
            }
        }

        private string GetString(string key, string fallback)
        {
            var value = GetRawString(key, fallback);
            if (TilakaConfigProtector.IsProtected(value))
                return TilakaConfigProtector.Unprotect(value, ConfigEncryptionKey);
            return value;
        }

        private string GetRawString(string key, string fallback)
        {
            var value = _getSetting(key);
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        private int GetInt(string key, int fallback)
        {
            int value;
            return int.TryParse(_getSetting(key), out value) && value > 0 ? value : fallback;
        }

        private bool GetBool(string key, bool fallback)
        {
            bool value;
            return bool.TryParse(_getSetting(key), out value) ? value : fallback;
        }
    }
}

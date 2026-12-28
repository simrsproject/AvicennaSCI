using System;
using System.Text;
using System.Web;
using Temiang.Avicenna.Common.Tilaka;

namespace Temiang.Avicenna.Module.RADT.Tilaka
{
    public class TilakaTncContent : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "text/html";
            context.Response.ContentEncoding = Encoding.UTF8;
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);

            var config = new TilakaConfig();
            var html = config.ReadTncPreview();
            if (string.IsNullOrWhiteSpace(html))
            {
                context.Response.Write("<!DOCTYPE html><html><head><meta charset=\"utf-8\" />");
                context.Response.Write("<style>body{font-family:'Segoe UI',Arial,sans-serif;color:#1f2d3d;");
                context.Response.Write("background:#fff;margin:0;padding:20px;}");
                context.Response.Write(".warn{background:#fdf1e7;border-left:4px solid #a0522d;");
                context.Response.Write("padding:12px 16px;border-radius:6px;}</style></head><body>");
                context.Response.Write("<div class=\"warn\">Preview TnC tidak dapat dimuat. ");
                context.Response.Write("Periksa konfigurasi TilakaTncPreview.</div>");
                context.Response.Write("</body></html>");
                return;
            }

            context.Response.Write(InjectBase(html, config.TncPreview));
        }

        private static string InjectBase(string html, string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return html;

            var baseHref = new Uri(uri, ".").AbsoluteUri;
            var baseTag = "<base href=\"" + HttpUtility.HtmlAttributeEncode(baseHref) + "\">";

            var headIndex = html.IndexOf("<head", StringComparison.OrdinalIgnoreCase);
            if (headIndex >= 0)
            {
                var headEnd = html.IndexOf('>', headIndex);
                if (headEnd >= 0) return html.Insert(headEnd + 1, baseTag);
            }

            var htmlIndex = html.IndexOf("<html", StringComparison.OrdinalIgnoreCase);
            if (htmlIndex >= 0)
            {
                var htmlEnd = html.IndexOf('>', htmlIndex);
                if (htmlEnd >= 0) return html.Insert(htmlEnd + 1, "<head>" + baseTag + "</head>");
            }

            return "<head>" + baseTag + "</head>" + html;
        }

        public bool IsReusable
        {
            get { return false; }
        }
    }
}

using System.Text;
using System.Web;

namespace Temiang.Avicenna.Module.RADT.Tilaka
{
    public class TilakaConsentHandler : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "text/html";
            context.Response.ContentEncoding = Encoding.UTF8;
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);

            context.Response.Write(@"<!DOCTYPE html>
<html>
<head>
<meta charset=""utf-8"" />
<title>Persetujuan Tilaka</title>
<style>
html, body { height: 100%; margin: 0; }
body { font-family: 'Segoe UI', Arial, sans-serif; background: #f5f6f8; }
#tncFrame { display: block; width: 100%; height: calc(100% - 64px); border: 0; background: #fff; }
.actions { position: fixed; left: 0; right: 0; bottom: 0; height: 64px; box-sizing: border-box; padding: 14px 20px; text-align: right; background: #f5f6f8; border-top: 1px solid #d8dee6; }
.actions button { padding: 7px 18px; border: 1px solid #0b5cab; border-radius: 4px; background: #0b5cab; color: #fff; cursor: pointer; }
#btnClose { display: none; }
</style>
</head>
<body>
<iframe id=""tncFrame"" src=""TilakaTncContent.ashx""></iframe>
<div class=""actions"">
    <button id=""btnScroll"" type=""button"">Scroll ke Bawah</button>
    <button id=""btnClose"" type=""button"">Close</button>
</div>
<script>
var frame = document.getElementById('tncFrame');
var btnScroll = document.getElementById('btnScroll');
var btnClose = document.getElementById('btnClose');

function getDoc() {
    return frame.contentDocument || frame.contentWindow.document;
}

function pageHeight(d) {
    return Math.max(d.documentElement.scrollHeight, d.body ? d.body.scrollHeight : 0);
}

function atBottom() {
    try {
        var d = getDoc();
        var w = frame.contentWindow;
        return w.innerHeight + w.scrollY >= pageHeight(d) - 2;
    } catch (e) {
        return true;
    }
}

function updateButtons() {
    var bottom = atBottom();
    btnScroll.style.display = bottom ? 'none' : 'inline-block';
    btnClose.style.display = bottom ? 'inline-block' : 'none';
}

btnScroll.onclick = function () {
    try {
        var d = getDoc();
        frame.contentWindow.scrollTo(0, pageHeight(d));
    } catch (e) {
        updateButtons();
    }
};

btnClose.onclick = function () {
    var oWindow = window.radWindow || (window.frameElement && window.frameElement.radWindow);
    if (oWindow) {
        oWindow.close();
        return;
    }
    window.close();
};

frame.addEventListener('load', function () {
    try {
        frame.contentWindow.addEventListener('scroll', updateButtons);
    } catch (e) {
    }
    updateButtons();
});

window.addEventListener('resize', updateButtons);
setInterval(updateButtons, 500);
updateButtons();
</script>
</body>
</html>");
        }

        public bool IsReusable
        {
            get { return false; }
        }
    }
}

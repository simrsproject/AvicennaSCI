<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReportViewer.aspx.cs" Inherits="Temiang.Avicenna.Module.Reports.ReportViewer" %>

<%@ Register Assembly="Telerik.ReportViewer.WebForms, Version=17.0.23.118, Culture=neutral, PublicKeyToken=a9d7983dfcc261be" Namespace="Telerik.ReportViewer.WebForms" TagPrefix="telerik" %>
<!DOCTYPE html PUBLIC "-//W3C//DTD XHTML 1.0 Transitional//EN" "http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd">
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
</head>
<body>
    <style>
        #cssLiteral {
            height: calc(100vh - 28px);
            width: 100%;
        }
        .mds-compare-container {
            display: flex;
            width: 100%;
            height: calc(100vh - 78px);
            gap: 8px;
            box-sizing: border-box;
        }

        .mds-compare-panel {
            flex: 1;
            width: 50%;
            min-width: 0;
            height: 100%;
            overflow: hidden;
            border: 1px solid #ccc;
            box-sizing: border-box;
        }

        .mds-compare-title {
            height: 32px;
            line-height: 32px;
            text-align: center;
            font-weight: bold;
            background: #e9ecef;
            border-bottom: 1px solid #ccc;
        }

        .mds-compare-viewer {
            width: 100%;
            height: calc(100% - 32px);
        }

        .btn-mds-approve {
            background-image: url('<%= ResolveUrl("~/Images/ok16.png") %>');
            background-repeat: no-repeat;
            background-position: 6px center;
            padding: 4px 8px 4px 26px;
            cursor: pointer;
        }

        .btn-mds-not-approve {
            background-image: url('<%= ResolveUrl("~/Images/Toolbar/cancel16.png") %>');
            background-repeat: no-repeat;
            background-position: 6px center;
            padding: 4px 8px 4px 26px;
            cursor: pointer;
        }
    </style>
    <script type="text/javascript">
        function GetRadWindow() {
            var oWindow = null;
            if (window.radWindow) oWindow = window.radWindow;
            else if (window.frameElement && window.frameElement.radWindow) oWindow = window.frameElement.radWindow;
            return oWindow;
        }
        function close() {
            var oWindow = GetRadWindow();
            if (oWindow) {
                oWindow.close();
            }
            else {
                window.close();
            }
        }

        function openInfo() {
            var oWnd = $find("<%= winDialog.ClientID %>");
            oWnd.setUrl("ReportInfo.aspx");
            oWnd.setSize(600, 500);
            oWnd.center();
            oWnd.show();
        }

        function ESignLogin() {
            var oWnd = $find("<%= winAction.ClientID %>");
            oWnd.setUrl("ESign/ESignLogin.aspx");
            oWnd.show();

            return false;
        }

        function winAction_OnClientClose(oWnd, args) {
            if (oWnd.argument) {
                if (oWnd.argument.esignkey != null) {
                    __doPostBack("<%= btnEsign.ClientID %>", "esign_" + oWnd.argument.esignkey);
                }
                else if (oWnd.argument.refresh != null) {
                    __doPostBack("<%= btnEsign.ClientID %>", "refresh");
                }
            }
        }

        function winDialog_OnClientClose(sender, args) {

            // Ambil instance Telerik ReportViewer
            var viewerAwal = <%= rptViewerMdsAwal.ClientID %>;
            var viewerCasemix = <%= rptViewerMdsCasemix.ClientID %>;

            // Refresh report MDS Awal
            if (viewerAwal && typeof viewerAwal.RefreshReport === "function") {
                viewerAwal.RefreshReport();
            }

            // Refresh report MDS Casemix
            if (viewerCasemix && typeof viewerCasemix.RefreshReport === "function") {
                viewerCasemix.RefreshReport();
            }
        }

        function entryResumeMedisNotApprove(regno, fregno, parid, regType, patid) {
            var url = "";

            if (regType == "IPR") {
                url = '<%= ResolveUrl("~/Module/RADT/EmrIp/EmrIpCommon/ResumeMedis/ResumeMedisRichTextInPatientEntry.aspx") %>';
        }
        else if (regType == "OPR" || regType == "EMR") {
                    url = '<%= ResolveUrl("~/Module/RADT/EmrIp/EmrIpCommon/ResumeMedis/ResumeMedisRichTextOutPatientEntry.aspx") %>';
                }

                if (!url) {
                    alert("Registration Type tidak dikenali: " + regType);
                    return;
                }

                url += "?mod=view"
                    + "&regno=" + encodeURIComponent(regno)
                    + "&fregno=" + encodeURIComponent(fregno)
                    + "&patid=" + encodeURIComponent(patid)
                    + "&parid=" + encodeURIComponent(parid)
                    + "&csmix=1"
                    + "&dpjpNotApprove=1";

                function openWindow() {
                    var oWnd = $find("winDialog");

                    if (oWnd) {
                        oWnd.setUrl(url);
                        oWnd.show();
                        oWnd.maximize();
                    }
                    else {
                        alert("Objek RadWindow masih belum tersedia.");
                    }
                }

                if (window.Sys && Sys.Application) {
                    Sys.Application.add_load(openWindow);
                }
                else {
                    openWindow();
                }
        }

        function refreshMdsReportViewer() {
            var viewerAwal = <%= rptViewerMdsAwal.ClientID %>;
            var viewerCasemix = <%= rptViewerMdsCasemix.ClientID %>;

            if (viewerAwal && typeof viewerAwal.RefreshReport === "function") {
                viewerAwal.RefreshReport();
            }

            if (viewerCasemix && typeof viewerCasemix.RefreshReport === "function") {
                viewerCasemix.RefreshReport();
            }
        }
    </script>

    <form id="form1" runat="server" style="width: 100%; height: 100%;">
        <telerik:RadScriptManager ID="fw_RadScriptManager" runat="server">
        </telerik:RadScriptManager>
       <telerik:RadWindow ID="winDialog" Width="900px" Height="600px" runat="server" VisibleStatusbar="false"
            ShowContentDuringLoad="false" Behaviors="Maximize, Close,Move" Modal="True"
            ShowOnTopWhenMaximized="true"
            OnClientClose="winDialog_OnClientClose">
        </telerik:RadWindow>
        <telerik:RadWindow ID="winAction" Animation="None" Width="400px" Height="350px"
            runat="server" Behavior="Close,Move" ShowContentDuringLoad="false" VisibleStatusbar="false" ReloadOnShow="True"
            Modal="true" OnClientClose="winAction_OnClientClose" Title="">
        </telerik:RadWindow>
        <table width="100%">
            <tr>
                <td style="width: 1%; white-space: nowrap;">
                    <asp:Button
                        ID="btnApprove"
                        runat="server"
                        Text="Approve"
                        Visible="false"
                        OnClick="btnApprove_Click"
                        CausesValidation="false"
                        CssClass="btn-mds-approve" />
                </td>

                <td style="width: 1%; white-space: nowrap;">
                    <asp:Button
                        ID="btnNotApprove"
                        runat="server"
                        Text="Not Approve"
                        Visible="false"
                        OnClick="btnNotApprove_Click"
                        CausesValidation="false"
                        CssClass="btn-mds-not-approve" />
                </td>
                <td style="width: 15%">
                    <asp:Button ID="btnDirectPrint" runat="server" Width="100%" Text="Print in Service Unit Printer" OnClick="btnDirectPrint_Click" />
                </td>
                <td style="width: 15%">
                    <asp:Button ID="btnSaveToGuarantorDoc" runat="server" Width="100%" Text="Save To Guarantor Document" OnClick="btnSaveToGuarantorDoc_Click" />
                </td>
                <td style="width: 15%">
                    <asp:Button ID="btnEsign" runat="server" Width="100%" Text="Esign Document" OnClientClick="return ESignLogin()" CausesValidation="false" />
                </td>
                <td style="width: 15%">
                    <asp:Button ID="btnSendToEmail" runat="server" Width="100%" Text="Send to Email" OnClick="btnSendToEmail_Click" />
                </td>
                <td style="width: 15%">
                    <asp:Button ID="btnFilter" runat="server" Width="100%" Text="Report Filter" OnClientClick="return OpenReportOption()" CausesValidation="false" />
                </td>
                <td>
                    <table cellpadding="0" cellspacing="0" width="100%">
                        <tr>
                            <td align="right">Viewer Type&nbsp;
                            </td>
                            <td align="right">
                                <telerik:RadComboBox runat="server" ID="cboViewerType" Width="100%" AutoPostBack="true"
                                    OnSelectedIndexChanged="cboViewerType_SelectedIndexChanged">
                                    <Items>
                                        <telerik:RadComboBoxItem Text="Default" Value="1" />
                                        <telerik:RadComboBoxItem Text="PDF" Value="2" />
                                    </Items>
                                </telerik:RadComboBox>
                            </td>
                        </tr>
                    </table>
                </td>
                <td style="width: 20px">
                    <a href="#" onclick="javascript:openInfo(); return false;">
                        <img src="../../Images/infogreen16.png" border="0" alt="Info" title="Report Information" /></a>
                </td>
            </tr>
        </table>
       <%-- Viewer khusus MDS --%>
    <asp:Panel ID="pnlMdsCompare" runat="server" Visible="false">

        <div class="mds-compare-container">

            <%-- MDS Awal DPJP --%>
            <div class="mds-compare-panel">

                <div class="mds-compare-title">
                    MDS Awal (DPJP)
                </div>

                <div class="mds-compare-viewer">
                    <telerik:ReportViewer
                        ID="rptViewerMdsAwal"
                        runat="server"
                        Width="100%"
                        Height="100%"
                        AsyncRendering="False"
                        SizeToReportContent="True">
                    </telerik:ReportViewer>
                </div>

            </div>

            <%-- MDS Revisi Casemix --%>
            <div class="mds-compare-panel">

                <div class="mds-compare-title">
                    MDS Revisi Casemix
                </div>

                <div class="mds-compare-viewer">
                    <telerik:ReportViewer
                        ID="rptViewerMdsCasemix"
                        runat="server"
                        Width="100%"
                        Height="100%"
                        AsyncRendering="False"
                        SizeToReportContent="True">
                    </telerik:ReportViewer>
                </div>

            </div>

        </div>

    </asp:Panel>

    <%-- Viewer normal untuk report lainnya --%>
    <asp:Panel ID="pnlStandardViewer" runat="server">

        <telerik:ReportViewer
            ID="rptViewer"
            runat="server"
            Width="100%"
            Height="100%"
            AsyncRendering="False"
            SizeToReportContent="True">
        </telerik:ReportViewer>

    </asp:Panel>

    <asp:Literal ID="ltEmbed" runat="server" />
    </form>

    <script language="javascript" type="text/javascript">
        ResizeReport();

        function ResizeReport() {
            var htmlheight = document.documentElement.clientHeight;

            var viewer = document.getElementById("<%= rptViewer.ClientID %>");
            var viewerMdsAwal = document.getElementById("<%= rptViewerMdsAwal.ClientID %>");
            var viewerMdsCasemix = document.getElementById("<%= rptViewerMdsCasemix.ClientID %>");

            if (viewer)
                viewer.style.height = (htmlheight - 50) + "px";

            if (viewerMdsAwal)
                viewerMdsAwal.style.height = (htmlheight - 110) + "px";

            if (viewerMdsCasemix)
                viewerMdsCasemix.style.height = (htmlheight - 110) + "px";
        }

        window.onresize = function resize() { ResizeReport(); }

        function OpenReportOption() {
            var oWnd = $find("<%= winAction.ClientID %>");
            var url = "ReportOption.aspx?id=<%= Temiang.Avicenna.Common.AppSession.PrintJobReportID %>&tp=&mode=cfvw";
            oWnd.setUrl(url);

            oWnd.setSize(500, 425);
            oWnd.center();
            oWnd.show();

            return false;
        }

        if ("<%= IsParameterRequiredComplete().ToString().ToLower() %>" == "false") {
            window.onload = function openReportOption() { OpenReportOption(); }
        }

    </script>

</body>
</html>

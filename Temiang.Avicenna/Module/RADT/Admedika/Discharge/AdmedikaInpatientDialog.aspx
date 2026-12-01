<%@ Page Title="Discharge InPatient" Language="C#" MasterPageFile="~/MasterPage/MasterDialog.Master"
    AutoEventWireup="true" CodeBehind="AdmedikaInpatientDialog.aspx.cs"
    Inherits="Temiang.Avicenna.Module.RADT.Admedika.AdmedikaInpatientDialog" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <telerik:RadCodeBlock ID="scripts" runat="server">
        <script type="text/javascript">
            function closeInpatient() {
                var wnd = GetRadWindow();
                wnd.argument = { mode: 'rebind' };
                wnd.close();
            }
        </script>
    </telerik:RadCodeBlock>
    <telerik:RadAjaxManagerProxy ID="ajax" runat="server">
        <AjaxSettings>
            <telerik:AjaxSetting AjaxControlID="btnRefresh"><UpdatedControls><telerik:AjaxUpdatedControl ControlID="pnlContent" LoadingPanelID="fw_ajxLoadingPanel" /></UpdatedControls></telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnInterim"><UpdatedControls><telerik:AjaxUpdatedControl ControlID="pnlContent" LoadingPanelID="fw_ajxLoadingPanel" /></UpdatedControls></telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnFinal"><UpdatedControls><telerik:AjaxUpdatedControl ControlID="pnlContent" LoadingPanelID="fw_ajxLoadingPanel" /></UpdatedControls></telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnAssessment"><UpdatedControls><telerik:AjaxUpdatedControl ControlID="pnlContent" LoadingPanelID="fw_ajxLoadingPanel" /></UpdatedControls></telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnDischarge"><UpdatedControls><telerik:AjaxUpdatedControl ControlID="pnlContent" LoadingPanelID="fw_ajxLoadingPanel" /></UpdatedControls></telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="grdHistory"><UpdatedControls><telerik:AjaxUpdatedControl ControlID="pnlContent" LoadingPanelID="fw_ajxLoadingPanel" /></UpdatedControls></telerik:AjaxSetting>
        </AjaxSettings>
    </telerik:RadAjaxManagerProxy>
    <asp:Panel ID="pnlContent" runat="server">
    <asp:Label ID="lblMessage" runat="server" EnableViewState="false" ForeColor="DarkRed" />
    <fieldset>
        <legend>Patient &amp; Claim</legend>
        <asp:Label ID="lblClaim" runat="server" />
    </fieldset>
    <fieldset>
        <legend>Medical &amp; Billing Information</legend>
        <table width="100%">
            <tr><td class="label">ICD-10</td><td><telerik:RadTextBox ID="txtDiagnosis" runat="server" Width="450px" /></td></tr>
            <tr><td class="label">Admission Date / Time</td><td><telerik:RadDateTimePicker ID="dtAdmission" runat="server" /></td></tr>
            <tr><td class="label">Discharge Date / Time</td><td><telerik:RadDateTimePicker ID="dtDischarge" runat="server" /></td></tr>
            <tr><td class="label">Invoice No / Date</td><td><telerik:RadTextBox ID="txtInvoice" runat="server" MaxLength="40" /> <telerik:RadDatePicker ID="dtInvoice" runat="server" /></td></tr>
            <tr><td class="label">Remarks</td><td><telerik:RadTextBox ID="txtRemarks" runat="server" TextMode="MultiLine" MaxLength="500" Width="600px" /></td></tr>
        </table>
    </fieldset>
    <fieldset>
        <legend>Billing Items</legend>
        <asp:Button ID="btnRefresh" runat="server" Text="Refresh Billing" OnClick="Refresh_Click" />
        <telerik:RadGrid ID="grdBilling" runat="server" AutoGenerateColumns="false" OnNeedDataSource="Billing_NeedDataSource">
            <MasterTableView DataKeyNames="SourceType,TransactionNo,SequenceNo">
                <Columns>
                    <telerik:GridBoundColumn DataField="GroupName" HeaderText="Group" />
                    <telerik:GridBoundColumn DataField="ItemID" HeaderText="Item ID" />
                    <telerik:GridBoundColumn DataField="ItemName" HeaderText="Item Name" />
                    <telerik:GridBoundColumn DataField="Quantity" HeaderText="Qty" />
                    <telerik:GridBoundColumn DataField="GrossAmount" HeaderText="Gross" DataFormatString="{0:N2}" />
                    <telerik:GridBoundColumn DataField="DiscountAmount" HeaderText="Discount" DataFormatString="{0:N2}" />
                    <telerik:GridBoundColumn DataField="NetAmount" HeaderText="Net" DataFormatString="{0:N2}" />
                    <telerik:GridTemplateColumn HeaderText="Non Medical">
                        <ItemTemplate><asp:CheckBox ID="chkNonMedical" runat="server" Checked='<%# IsNonMedical(Container.DataItem) %>' /></ItemTemplate>
                    </telerik:GridTemplateColumn>
                </Columns>
            </MasterTableView>
        </telerik:RadGrid>
        <asp:Label ID="lblTotal" runat="server" />
        <div style="margin-top:10px">
            <asp:Button ID="btnInterim" runat="server" Text="Kirim Tagihan Sementara" OnClick="Interim_Click"
                OnClientClick="return confirm('Kirim seluruh rincian tagihan sementara ke AdMedika?');" />
            <asp:Button ID="btnFinal" runat="server" Text="Kirim Tagihan Final" OnClick="Final_Click"
                OnClientClick="return confirm('Kirim tagihan final? Pastikan billing dan dokumen sudah lengkap serta pasien siap pulang.');" />
        </div>
    </fieldset>
    <fieldset>
        <legend>Assessment</legend>
        <asp:HyperLink ID="lnkMonitoring" runat="server" Text="Daily Monitoring" Target="_blank" rel="noopener noreferrer" />
        <asp:HyperLink ID="lnkDocuments" runat="server" Text="e-Docs" Target="_blank" rel="noopener noreferrer" />
        <asp:Button ID="btnAssessment" runat="server" Text="Cek Assessment" OnClick="Assessment_Click" />
        <asp:Button ID="btnDischarge" runat="server" Text="Periksa Hasil Discharge" OnClick="Discharge_Click"
            OnClientClick="return confirm('Periksa hasil discharge klaim ini di AdMedika?');" />
        <asp:HyperLink ID="lnkFormF" runat="server" Visible="false" Text="Form F" Target="_blank" rel="noopener noreferrer" />
    </fieldset>
    <fieldset>
        <legend>Submission History</legend>
        <telerik:RadGrid ID="grdHistory" runat="server" AutoGenerateColumns="false" OnNeedDataSource="History_NeedDataSource" OnItemCommand="History_ItemCommand">
            <MasterTableView DataKeyNames="AdmedikaInpatientSubmissionID,ServiceID"><Columns>
                <telerik:GridButtonColumn CommandName="ViewBill" Text="View" HeaderText="Action" />
                <telerik:GridBoundColumn DataField="CreatedDateTime" HeaderText="Date / Time" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                <telerik:GridBoundColumn DataField="ServiceID" HeaderText="Service" />
                <telerik:GridBoundColumn DataField="FinalFlag" HeaderText="Final" />
                <telerik:GridBoundColumn DataField="SubmissionStatus" HeaderText="Result" />
                <telerik:GridBoundColumn DataField="ReferenceID" HeaderText="Reference ID" />
                <telerik:GridBoundColumn DataField="CreatedByUserID" HeaderText="User" />
            </Columns></MasterTableView>
        </telerik:RadGrid>
    </fieldset>
    </asp:Panel>
</asp:Content>

<%@ Page Title="Discharge InPatient" Language="C#" MasterPageFile="~/MasterPage/MasterDialog.Master"
    AutoEventWireup="true" CodeBehind="AdmedikaInpatientDialog.aspx.cs"
    Inherits="Temiang.Avicenna.Module.RADT.Admedika.AdmedikaInpatientDialog" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <telerik:RadCodeBlock ID="scripts" runat="server">
        <style type="text/css">
            .admedika-inpatient-content > fieldset {
                margin: 8px 0 0;
                padding: 8px;
            }
            .admedika-inpatient-content > fieldset:first-of-type {
                margin-top: 0;
            }
            .admedika-inpatient-content .inpatient-medical-table {
                border-spacing: 2px 4px;
            }
            .admedika-inpatient-content .inpatient-billing-toolbar {
                padding: 4px 0 8px;
            }
            .admedika-inpatient-content .inpatient-actions {
                padding: 10px 0 4px;
                text-align: right;
            }
            .admedika-inpatient-content .inpatient-assessment-actions {
                padding: 4px 0;
                line-height: 28px;
            }
            .admedika-inpatient-content .inpatient-assessment-actions a {
                display: inline-block;
                margin-right: 12px;
            }
            .admedika-inpatient-content .inpatient-actions input,
            .admedika-inpatient-content .inpatient-assessment-actions input {
                margin-left: 4px;
            }
        </style>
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
    <asp:Panel ID="pnlContent" runat="server" CssClass="admedika-inpatient-content">
    <asp:Label ID="lblMessage" runat="server" EnableViewState="false" Style="display:block;padding:10px;margin-bottom:8px;" />
    <fieldset>
        <legend>Patient &amp; Claim</legend>
        <asp:Label ID="lblClaim" runat="server" />
    </fieldset>
    <asp:Label ID="lblHistoryInfo" runat="server" Visible="false"
        Style="display:block;margin-top:8px;padding:8px 10px;border:1px solid #b8cbdc;background:#eef4f8;color:#36556f;" />
    <fieldset>
        <legend>Medical &amp; Billing Information</legend>
        <table width="100%" class="inpatient-medical-table">
            <tr><td class="label">ICD-10 <span style="color:red;" title="Required for final bill">*</span></td><td><telerik:RadTextBox ID="txtDiagnosis" runat="server" Width="450px" /></td></tr>
            <tr><td class="label">Admission Date / Time <span style="color:red;">*</span></td><td><telerik:RadDateTimePicker ID="dtAdmission" runat="server" /></td></tr>
            <tr><td class="label">Discharge Date / Time <span style="color:red;" title="Required for final bill">*</span></td><td><telerik:RadDateTimePicker ID="dtDischarge" runat="server" /></td></tr>
            <tr><td class="label">Invoice No / Date</td><td><telerik:RadTextBox ID="txtInvoice" runat="server" MaxLength="40" /> <telerik:RadDatePicker ID="dtInvoice" runat="server" /></td></tr>
            <tr><td class="label">Notes</td><td><telerik:RadTextBox ID="txtRemarks" runat="server" TextMode="MultiLine" MaxLength="500" Width="600px" /></td></tr>
        </table>
    </fieldset>
    <fieldset>
        <legend>Billing Items <span style="color:red;" title="At least one billing item is required">*</span></legend>
        <div class="inpatient-billing-toolbar">
            <asp:Button ID="btnRefresh" runat="server" CausesValidation="false" Text="Refresh Billing" OnClick="Refresh_Click" />
        </div>
        <telerik:RadGrid ID="grdBilling" runat="server" AutoGenerateColumns="false" ShowFooter="true" OnNeedDataSource="Billing_NeedDataSource">
            <MasterTableView DataKeyNames="SourceType,TransactionNo,SequenceNo">
                <Columns>
                    <telerik:GridBoundColumn DataField="GroupName" HeaderText="Group" />
                    <telerik:GridBoundColumn DataField="ItemID" HeaderText="Item ID" />
                    <telerik:GridBoundColumn DataField="ItemName" HeaderText="Item Name" />
                    <telerik:GridBoundColumn DataField="Quantity" HeaderText="Qty" />
                    <telerik:GridBoundColumn DataField="UnitPrice" HeaderText="Price" FooterText="Total:" FooterStyle-HorizontalAlign="Right" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right" />
                    <telerik:GridNumericColumn DataField="GrossAmount"  HeaderText="Subtotal" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right"  Aggregate="Sum" FooterAggregateFormatString="{0:N2}" FooterStyle-HorizontalAlign="Right" />
                    <telerik:GridNumericColumn DataField="DiscountAmount"  HeaderText="Discount" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right"  Aggregate="Sum" FooterAggregateFormatString="{0:N2}" FooterStyle-HorizontalAlign="Right" />
                    <telerik:GridNumericColumn DataField="NetAmount"  HeaderText="Total" DataFormatString="{0:N2}" ItemStyle-HorizontalAlign="Right"  Aggregate="Sum" FooterAggregateFormatString="{0:N2}" FooterStyle-HorizontalAlign="Right" />
                    <telerik:GridTemplateColumn HeaderText="Non Medical">
                        <ItemTemplate><asp:CheckBox ID="chkNonMedical" runat="server" Checked='<%# IsNonMedical(Container.DataItem) %>' /></ItemTemplate>
                    </telerik:GridTemplateColumn>
                </Columns>
            </MasterTableView>
        </telerik:RadGrid>
        <div class="inpatient-actions">
            <asp:Button ID="btnInterim" runat="server" CausesValidation="false" Text="Send Interim Bill" OnClick="Interim_Click"
                OnClientClick="if (!confirm('Send the complete interim bill to AdMedika?')) return false;" />
            <asp:Button ID="btnFinal" runat="server" CausesValidation="false" Text="Send Final Bill" OnClick="Final_Click"
                OnClientClick="if (!confirm('Submit the final bill? Confirm that billing and documents are complete and the patient is ready for discharge.')) return false;" />
        </div>
    </fieldset>
    <fieldset>
        <legend>Assessment</legend>
        <div class="inpatient-assessment-actions">
        <asp:HyperLink ID="lnkMonitoring" runat="server" Text="Daily Monitoring" Target="_blank" rel="noopener noreferrer" />
        <asp:HyperLink ID="lnkDocuments" runat="server" Text="e-Docs" Target="_blank" rel="noopener noreferrer" />
        <asp:Button ID="btnAssessment" runat="server" CausesValidation="false" Text="Check Assessment" OnClick="Assessment_Click" />
        <asp:Button ID="btnDischarge" runat="server" CausesValidation="false" Text="Check Discharge Result" OnClick="Discharge_Click"
            OnClientClick="if (!confirm('Check the discharge result for this claim with AdMedika?')) return false;" />
        <asp:HyperLink ID="lnkFormF" runat="server" Visible="false" Text="View Assessment" ToolTip="Open AdMedika Form F" Target="_blank" rel="noopener noreferrer" />
        </div>
    </fieldset>
    <fieldset>
        <legend>Submission History</legend>
        <telerik:RadGrid ID="grdHistory" runat="server" AutoGenerateColumns="false" OnNeedDataSource="History_NeedDataSource" OnItemCommand="History_ItemCommand">
            <MasterTableView DataKeyNames="AdmedikaInpatientSubmissionID,ServiceID"><Columns>
                <telerik:GridButtonColumn CommandName="ViewBill" Text="Submission Details" HeaderText="Action" />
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

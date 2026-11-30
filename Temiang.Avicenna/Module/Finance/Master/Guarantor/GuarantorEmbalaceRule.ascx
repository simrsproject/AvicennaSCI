<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="GuarantorEmbalaceRule.ascx.cs" Inherits="Temiang.Avicenna.Module.Finance.Master.GuarantorEmbalaceRule" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Label ID="lblStatus" runat="server" />
<asp:Panel ID="pnlSettings" runat="server">
    <table cellpadding="1" cellspacing="2" style="border-collapse: separate; border-spacing: 2px; background-color: #fff;">
        <tr><td class="label">Guarantor Embalace</td><td class="entry"><asp:CheckBox ID="chkActive" runat="server" Text="Use Guarantor Embalace Amount" /></td></tr>
        <tr><td class="label">Effective From</td><td class="entry"><telerik:RadDatePicker ID="dtEffective" runat="server" Width="100px" /></td></tr>
        <tr><td class="label">Non Compound Amount</td><td class="entry"><telerik:RadNumericTextBox ID="txtAmount" runat="server" Width="100px" MinValue="0" MaxValue="999999999999.99" NumberFormat-DecimalDigits="2" /></td></tr>
        <tr><td class="label">Compound Embalace</td><td class="entry"><asp:CheckBox ID="chkCompound" runat="server" Text="Use Additional Amount per Compound" /></td></tr>
        <tr><td class="label">Compound Additional Amount</td><td class="entry"><telerik:RadNumericTextBox ID="txtCompoundAmount" runat="server" Width="100px" MinValue="0" MaxValue="999999999999.99" NumberFormat-DecimalDigits="2" /></td></tr>
    </table>
</asp:Panel>

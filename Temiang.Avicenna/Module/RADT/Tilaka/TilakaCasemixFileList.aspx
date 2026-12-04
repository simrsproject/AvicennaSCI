<%@ Page Language="C#" MasterPageFile="~/MasterPage/MasterList.Master" AutoEventWireup="true"
    CodeBehind="TilakaCasemixFileList.aspx.cs"
    Inherits="Temiang.Avicenna.Module.RADT.Tilaka.TilakaCasemixFileList" %>
<%@ Register TagPrefix="telerik" Namespace="Telerik.Web.UI" Assembly="Telerik.Web.UI" %>
<%@ Register TagPrefix="cc" Namespace="Temiang.Avicenna.CustomControl" Assembly="Temiang.Avicenna" %>

<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <telerik:RadAjaxManagerProxy ID="RadAjaxManagerProxy1" runat="server">
        <AjaxSettings>
            <telerik:AjaxSetting AjaxControlID="btnFilterRegistrationNo">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="grdList" LoadingPanelID="fw_ajxLoadingPanel" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnFilterParamedic">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="grdList" LoadingPanelID="fw_ajxLoadingPanel" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnFilterFileName">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="grdList" LoadingPanelID="fw_ajxLoadingPanel" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnFilterStatus">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="grdList" LoadingPanelID="fw_ajxLoadingPanel" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="grdList">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="grdList" LoadingPanelID="fw_ajxLoadingPanel" />
                    <telerik:AjaxUpdatedControl ControlID="lblMessage" />
                </UpdatedControls>
            </telerik:AjaxSetting>
        </AjaxSettings>
    </telerik:RadAjaxManagerProxy>

    <cc:CollapsePanel ID="CollapsePanel1" runat="server" Title="Search Filter">
        <table width="100%" cellpadding="0" cellspacing="0">
            <tr>
                <td width="50%" style="vertical-align: top">
                    <table width="100%">
                        <tr>
                            <td class="label">Registration No</td>
                            <td class="entry">
                                <telerik:RadTextBox ID="txtRegistrationNo" runat="server" Width="300px" />
                            </td>
                            <td style="text-align: left">
                                <asp:ImageButton ID="btnFilterRegistrationNo" runat="server"
                                    ImageUrl="~/Images/Toolbar/search16.png"
                                    OnClick="btnFilter_Click" ToolTip="Search" />
                            </td>
                        </tr>
                        <tr>
                            <td class="label">File Name</td>
                            <td class="entry">
                                <telerik:RadTextBox ID="txtFileName" runat="server" Width="300px" />
                            </td>
                            <td style="text-align: left">
                                <asp:ImageButton ID="btnFilterFileName" runat="server"
                                    ImageUrl="~/Images/Toolbar/search16.png"
                                    OnClick="btnFilter_Click" ToolTip="Search" />
                            </td>
                        </tr>
                    </table>
                </td>
                <td width="50%" style="vertical-align: top">
                    <table width="100%">
                        <tr>
                            <td class="label">Dokter (ID/Nama)</td>
                            <td class="entry">
                                <telerik:RadTextBox ID="txtParamedicID" runat="server" Width="300px" />
                            </td>
                            <td style="text-align: left">
                                <asp:ImageButton ID="btnFilterParamedic" runat="server"
                                    ImageUrl="~/Images/Toolbar/search16.png"
                                    OnClick="btnFilter_Click" ToolTip="Search" />
                            </td>
                        </tr>
                        <tr>
                            <td class="label">Status</td>
                            <td class="entry">
                                <telerik:RadComboBox ID="cboStatus" runat="server" Width="300px">
                                    <Items>
                                        <telerik:RadComboBoxItem Text="Semua" Value="" />
                                        <telerik:RadComboBoxItem Text="Belum diproses" Value="Belum diproses" />
                                        <telerik:RadComboBoxItem Text="Requested" Value="Requested" />
                                        <telerik:RadComboBoxItem Text="InProgress" Value="InProgress" />
                                        <telerik:RadComboBoxItem Text="Completed" Value="Completed" />
                                        <telerik:RadComboBoxItem Text="Failed" Value="Failed" />
                                    </Items>
                                </telerik:RadComboBox>
                            </td>
                            <td style="text-align: left">
                                <asp:ImageButton ID="btnFilterStatus" runat="server"
                                    ImageUrl="~/Images/Toolbar/search16.png"
                                    OnClick="btnFilter_Click" ToolTip="Search" />
                            </td>
                        </tr>
                    </table>
                </td>
            </tr>
        </table>
    </cc:CollapsePanel>

    <div style="text-align: right;">
        <asp:Literal ID="lblMessage" runat="server" EnableViewState="false" />
    </div>

    <telerik:RadGrid ID="grdList" runat="server" AllowPaging="True" PageSize="20"
        OnNeedDataSource="grdList_NeedDataSource" OnItemCommand="grdList_ItemCommand">
        <MasterTableView DataKeyNames="CasemixFileID" ClientDataKeyNames="CasemixFileID" AutoGenerateColumns="false">
            <Columns>
                <telerik:GridTemplateColumn HeaderText="Registration No" UniqueName="RegistrationNo">
                    <ItemTemplate>
                        <asp:HyperLink ID="lnkRegistrationNo" runat="server"
                            Text='<%# Eval("RegistrationNo") %>'
                            NavigateUrl='<%# GetCasemixDetailUrl(Eval("RegistrationNo")) %>'
                            Target="_blank"
                            Visible='<%# !string.IsNullOrWhiteSpace(Convert.ToString(Eval("RegistrationNo"))) %>' />
                    </ItemTemplate>
                </telerik:GridTemplateColumn>
                <telerik:GridTemplateColumn HeaderText="Dokter (ID/Nama)" UniqueName="Paramedic">
                    <ItemTemplate>
                        <asp:Label ID="lblParamedic" runat="server"
                            Text='<%# GetParamedicDisplay(Eval("ParamedicID"), Eval("ParamedicName")) %>' />
                    </ItemTemplate>
                </telerik:GridTemplateColumn>
                <telerik:GridBoundColumn DataField="FileName" HeaderText="File Name" UniqueName="FileName" />
                <telerik:GridBoundColumn DataField="FilePath" HeaderText="File Path" UniqueName="FilePath" />
                <telerik:GridBoundColumn DataField="DownloadPath" HeaderText="Signed File Path" UniqueName="DownloadPath" />
                <telerik:GridBoundColumn DataField="RequestStatus" HeaderText="Status" UniqueName="RequestStatus" />
                <telerik:GridTemplateColumn HeaderText="Action" UniqueName="Action">
                    <ItemTemplate>
                        <asp:LinkButton ID="btnProcess" runat="server" Text="Process Signature"
                            CommandName="process" CommandArgument='<%# Eval("CasemixFileID") %>'
                            Visible='<%# Eval("CanProcess") %>'
                            OnClientClick="return confirm('Proses tanda tangan untuk file ini? Pastikan dokter dan template sudah benar.');" />
                        <asp:LinkButton ID="btnStatus" runat="server" Text="Status"
                            CommandName="status" CommandArgument='<%# Eval("RequestID") %>'
                            Visible='<%# !string.IsNullOrEmpty(Convert.ToString(Eval("RequestID"))) %>' />
                        <asp:HyperLink ID="lnkAuth" runat="server" Text="Buka Auth"
                            Target="_blank"
                            NavigateUrl='<%# Eval("AuthUrl") %>'
                            Visible='<%# Eval("CanOpenAuth") %>'
                            Style="margin-left: 12px;" />
                        <asp:HyperLink ID="lnkDownload" runat="server" Text="Unduh PDF"
                            Target="_blank"
                            NavigateUrl='<%# GetSignedFileUrl(Eval("RequestID")) %>'
                            Visible='<%# HasSignedFile(Eval("DownloadPath"), Eval("RequestID")) %>'
                            Style="margin-left: 12px;" />
                        <asp:ImageButton ID="btnDelete" runat="server"
                            ImageUrl="~/Images/Toolbar/delete16.png"
                            CommandName="delete"
                            CommandArgument='<%# Eval("CasemixFileID") %>'
                            Visible='<%# Eval("CanDelete") %>'
                            OnClientClick="return confirm('Hapus file Casemix ini?');"
                            ToolTip="Delete"
                            Style="margin-left: 20px; vertical-align: middle;" />
                    </ItemTemplate>
                </telerik:GridTemplateColumn>
            </Columns>
        </MasterTableView>
    </telerik:RadGrid>
</asp:Content>

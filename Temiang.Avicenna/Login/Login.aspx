<%@ Page Language="C#" MasterPageFile="~/MasterPage/MasterBasePage.Master" AutoEventWireup="true"
    CodeBehind="Login.aspx.cs" Inherits="Temiang.Avicenna.Login" %>

<asp:Content ID="Content1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <link rel="stylesheet" href="<%=Page.ResolveClientUrl("~/Login/LoginTheme.css") %>" />
    <script type="text/javascript">
        function checkShowPasswordVisibility() {
            var $revealEye = $telerik.$(this).parent().find(".reveal-eye");
            if (this.value) {
                $revealEye.addClass("is-visible");
            } else {
                $revealEye.removeClass("is-visible");
            }
        }
        function txtPassword_OnLoad(sender, args) {
            var $revealEye = $telerik.$('<span class="reveal-eye"></span>')

            $telerik.$(sender.get_element()).parent().append($revealEye);
            $telerik.$(sender.get_element()).on("keyup", checkShowPasswordVisibility)

            $revealEye.on({
                mousedown: function () { sender.get_element().setAttribute("type", "text") },
                mouseup: function () { sender.get_element().setAttribute("type", "password") },
                mouseout: function () { sender.get_element().setAttribute("type", "password") }
            });
        }
    </script>
    <telerik:RadFormDecorator ID="fw_RadFormDecorator" runat="server" DecoratedControls="All" />

    <div class="login-page">
        <div class="login-card">
            <div class="login-card__header">
                <img class="login-card__logo" src="<%=Page.ResolveClientUrl("~/Images/LogoRS.jpg") %>" alt="" />
                <h1 class="login-card__title"><%=_brand.Name %></h1>
                <p class="login-card__subtitle">Sign in to your account</p>
            </div>

            <div runat="server" id="rowUserHostName" class="login-field">
                <asp:Label ID="Label1" runat="server" Text="Computer ID" CssClass="login-label"></asp:Label>
                <div class="login-input">
                    <telerik:RadComboBox runat="server" ID="cboUserHostName" Width="100%"
                        EnableLoadOnDemand="True" HighlightTemplatedItems="True" MarkFirstMatch="False"
                        OnItemsRequested="cboUserHostName_ItemsRequested" OnItemDataBound="cboUserHostName_ItemDataBound">
                    </telerik:RadComboBox>
                </div>
                <asp:RequiredFieldValidator ID="RequiredFieldValidator1" runat="server" ValidationGroup="entry"
                    ErrorMessage="Computer ID required." ControlToValidate="cboUserHostName" SetFocusOnError="True"
                    CssClass="login-error">
                    <asp:Image ID="Image3" runat="server" SkinID="rfvImage" />
                </asp:RequiredFieldValidator>
            </div>

            <div class="login-field">
                <asp:Label ID="lblUserID" runat="server" Text="User ID" CssClass="login-label"></asp:Label>
                <div class="login-input">
                    <telerik:RadTextBox ID="txtUserID" runat="server" Width="100%" AutoCompleteType="Disabled" />
                </div>
                <asp:RequiredFieldValidator ID="rfvUserID" runat="server" ValidationGroup="entry"
                    ErrorMessage="User ID required." ControlToValidate="txtUserID" SetFocusOnError="True"
                    CssClass="login-error">
                    <asp:Image ID="Image1" runat="server" SkinID="rfvImage" />
                </asp:RequiredFieldValidator>
            </div>

            <div class="login-field">
                <asp:Label ID="lblPassword" runat="server" Text="Password" CssClass="login-label"></asp:Label>
                <div class="login-input">
                    <telerik:RadTextBox ID="txtPassword" runat="server" Width="100%" TextMode="Password" AutoCompleteType="Disabled">
                        <ClientEvents OnLoad="txtPassword_OnLoad" />
                    </telerik:RadTextBox>
                </div>
                <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ValidationGroup="entry"
                    ErrorMessage="Password required." ControlToValidate="txtPassword" SetFocusOnError="True"
                    CssClass="login-error">
                    <asp:Image ID="Image2" runat="server" SkinID="rfvImage" />
                </asp:RequiredFieldValidator>
            </div>

            <asp:ValidationSummary ID="validationSummary" runat="server" ValidationGroup="entry" CssClass="login-summary" />

            <div class="login-actions">
                <telerik:RadButton ID="btnLogin" runat="server" Width="100%" Height="46px" Font-Size="15px" Font-Bold="True"
                    Text="Login" OnClick="btnLogin_Click" ValidationGroup="entry" CssClass="login-btn-primary" /><div class="login-actions__debug"><telerik:RadButton ID="btnSci" runat="server" Width="70px" Text="sci" OnClick="btnSci_Click"
                    ValidationGroup="bypass" CssClass="login-btn-secondary" /><telerik:RadButton ID="btnSciD" runat="server" Width="80px" Text="dokter (scid)" OnClick="btnSciD_Click"
                    ValidationGroup="bypass" CssClass="login-btn-secondary" /></div>
            </div>

            <asp:CustomValidator ID="customValidator" runat="server" ValidationGroup="entry"
                ErrorMessage="" OnServerValidate="customValidator_ServerValidate" CssClass="login-error">&nbsp;</asp:CustomValidator>

            <div class="login-card__footer">
                Powered by <%=_brand.VendorName %><br />
                Built Date: <%= ApplicationLastBuildTime() %>
            </div>
        </div>
    </div>
</asp:Content>

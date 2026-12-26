<%@ Page Language="C#" MasterPageFile="~/MasterPage/MasterDialog.Master" AutoEventWireup="true"
    CodeBehind="LoginPopup.aspx.cs" Inherits="Temiang.Avicenna.LoginPopup" %>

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

    <div class="login-page">
        <div class="login-card login-card--compact">
            <div class="login-card__header">
                <img class="login-card__logo" src="<%=Page.ResolveClientUrl("~/Images/LogoRS.jpg") %>" alt="" />
                <h1 class="login-card__title"><%=_brand.Name %></h1>
                <p class="login-card__subtitle">Sign in to continue</p>
            </div>

            <div class="login-field">
                <asp:Label ID="lblUserID" runat="server" Text="User ID" CssClass="login-label"></asp:Label>
                <div class="login-input">
                    <telerik:RadTextBox ID="txtUserID" runat="server" Width="100%" AutoCompleteType="Disabled" />
                </div>
                <asp:RequiredFieldValidator ID="rfvUserID" runat="server" ValidationGroup="login"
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
                <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ValidationGroup="login"
                    ErrorMessage="Password required." ControlToValidate="txtPassword" SetFocusOnError="True"
                    CssClass="login-error">
                    <asp:Image ID="Image2" runat="server" SkinID="rfvImage" />
                </asp:RequiredFieldValidator>
            </div>

            <asp:ValidationSummary ID="validationSummary" runat="server" ValidationGroup="login" CssClass="login-summary" />

            <asp:CustomValidator ID="customValidator" runat="server" ValidationGroup="login"
                ErrorMessage="" OnServerValidate="customValidator_ServerValidate" CssClass="login-error">&nbsp;</asp:CustomValidator>
        </div>
    </div>
</asp:Content>

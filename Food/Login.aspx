<%@ Page Title="Entrar" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Login.aspx.vb" Inherits="TESTOPENCLAUDE.FoodLoginPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-login">
    <div class="ft-login-hero">
        <span class="ft-login-mascot" aria-hidden="true">
            <span class="ft-steam"><i></i><i></i><i></i></span>
            <img class="ft-login-logo" src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Content/Images/logo-food-truck.png") %>" alt="" width="132" height="132" />
        </span>
        <h1><span>MA'S</span> FOOD TRACKER</h1>
        <p>Apunta lo que comes, controla tus macros y suma tus entrenamientos.</p>
    </div>

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="ft-message" role="status">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <asp:Panel runat="server" CssClass="ft-card ft-login-card" DefaultButton="btnLogin">
        <label class="ft-field">
            <span>Email</span>
            <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" MaxLength="256" autocomplete="username" placeholder="tu@email.com" />
        </label>
        <label class="ft-field">
            <span>Contraseña</span>
            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" autocomplete="current-password" />
        </label>
        <label class="ft-switch ft-login-remember">
            <asp:CheckBox ID="chkRemember" runat="server" />
            <span><strong>Recordarme</strong><br />Seguir con la sesión iniciada en este móvil.</span>
        </label>
        <asp:Button ID="btnLogin" runat="server" Text="Entrar" CssClass="ft-btn ft-btn-primary ft-btn-block" OnClick="btnLogin_Click" />
        <p class="ft-login-note">Es la misma cuenta y la misma contraseña que en <strong>BST Training</strong>.</p>
        <p class="ft-login-links">
            <a href="<%: ResolveUrl("~/ForgotPassword.aspx") %>">¿Has olvidado tu contraseña?</a>
            <a href="<%: ResolveUrl("~/Register.aspx") %>">Crear una cuenta</a>
        </p>
    </asp:Panel>
</div>
</asp:Content>

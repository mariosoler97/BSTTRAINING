<%@ Page Title="Crear cuenta" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Register.aspx.vb" Inherits="TESTOPENCLAUDE.Register" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="auth-shell">
        <section class="auth-intro">
            <img class="auth-logo logo-on-light" src="<%: ResolveUrl("~/Content/Images/logo-bst-training-dark.png") %>" alt="BST Training · Bakio Surf Taldea" width="343" height="180" />
            <img class="auth-logo logo-on-dark" src="<%: ResolveUrl("~/Content/Images/logo-bst-training.png") %>" alt="BST Training · Bakio Surf Taldea" width="343" height="180" />
            <span class="eyebrow">Nueva cuenta</span>
            <h1>Prepárate para la próxima sesión.</h1>
            <p>Crea tu cuenta con tu email. Después te pediremos unos datos básicos para ajustar tus entrenamientos.</p>
            <ol class="auth-steps">
                <li class="is-current"><span>1</span> Email y contraseña</li>
                <li><span>2</span> Datos básicos</li>
                <li><span>3</span> Tu primera semana</li>
            </ol>
        </section>

        <asp:Panel ID="pnlForm" runat="server" CssClass="panel auth-card" DefaultButton="btnRegister">
            <h2>Crear cuenta</h2>

            <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
                <asp:Literal ID="litMessage" runat="server" />
            </asp:Panel>

            <div class="field">
                <label for="<%= txtEmail.ClientID %>">Email</label>
                <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" CssClass="form-control" MaxLength="256" autocomplete="email" placeholder="tu@email.com" />
            </div>
            <div class="field">
                <label for="<%= txtPassword.ClientID %>">Contraseña</label>
                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="new-password" />
                <p class="fine-print field-hint">Mínimo <%= TESTOPENCLAUDE.PasswordHasher.MinLength %> caracteres.</p>
            </div>
            <div class="field">
                <label for="<%= txtConfirm.ClientID %>">Repite la contraseña</label>
                <asp:TextBox ID="txtConfirm" runat="server" TextMode="Password" CssClass="form-control" autocomplete="new-password" />
            </div>

            <asp:Button ID="btnRegister" runat="server" Text="Crear cuenta" CssClass="btn btn-accent btn-lg btn-block auth-submit" OnClick="btnRegister_Click" />

            <p class="auth-switch">¿Ya tienes cuenta? <a href="<%: ResolveUrl("~/Login.aspx") %>">Iniciar sesión</a></p>
        </asp:Panel>
    </div>

</asp:Content>

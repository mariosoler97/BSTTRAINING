<%@ Page Title="Iniciar sesión" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.vb" Inherits="TESTOPENCLAUDE.Login" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="auth-shell auth-login">
        <section class="auth-intro">
            <img class="auth-logo logo-on-light" src="<%: ResolveUrl("~/Content/Images/logo-bst-training-dark.png") %>" alt="BST Training · Bakio Surf Taldea" width="343" height="180" />
            <img class="auth-logo logo-on-dark" src="<%: ResolveUrl("~/Content/Images/logo-bst-training.png") %>" alt="BST Training · Bakio Surf Taldea" width="343" height="180" />
            <span class="eyebrow">Bienvenido de nuevo</span>
            <h1>Entrena fuera del agua.</h1>
            <p>Inicia sesión para ver tu semana, continuar tus sesiones y seguir el progreso de la comunidad.</p>
            <ul class="auth-points">
                <li>Planes semanales según tu material</li>
                <li>Temporizador guiado por series y descansos</li>
                <li>Historial y progreso compartido</li>
            </ul>
        </section>

        <asp:Panel ID="pnlForm" runat="server" CssClass="panel auth-card" DefaultButton="btnLogin">
            <%-- Solo en modo proyector: remote-link.js rellena el código. --%>
            <div class="remote-login-card" aria-live="polite">
                <span class="eyebrow">Desde el móvil</span>
                <strong class="remote-login-code" data-remote-code>· · · ·</strong>
                <p>En el móvil abre <strong>Mando del proyector</strong> (en esta misma pantalla de inicio), escribe este código e inicia sesión: se abrirá aquí tu cuenta.</p>
            </div>

            <h2>Iniciar sesión</h2>

            <asp:Panel ID="pnlInfo" runat="server" Visible="false" CssClass="form-message is-visible is-info">
                <asp:Literal ID="litInfo" runat="server" />
            </asp:Panel>
            <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
                <asp:Literal ID="litMessage" runat="server" />
            </asp:Panel>

            <div class="field">
                <label for="<%= txtEmail.ClientID %>">Email</label>
                <asp:TextBox ID="txtEmail" runat="server" TextMode="Email" CssClass="form-control" MaxLength="256" autocomplete="email" placeholder="tu@email.com" />
            </div>
            <div class="field">
                <label for="<%= txtPassword.ClientID %>">Contraseña</label>
                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="current-password" />
            </div>

            <p class="auth-forgot"><a href="<%: ResolveUrl("~/ForgotPassword.aspx") %>">¿Has olvidado tu contraseña?</a></p>

            <label class="switch-row auth-remember">
                <asp:CheckBox ID="chkRemember" runat="server" />
                <span class="switch-copy">
                    <strong>Recordarme</strong>
                    <span>Mantener la sesión iniciada en este dispositivo.</span>
                </span>
            </label>

            <asp:Button ID="btnLogin" runat="server" Text="Entrar" CssClass="btn btn-accent btn-lg btn-block auth-submit" OnClick="btnLogin_Click" />

            <p class="auth-switch">¿Aún no tienes cuenta? <a href="<%: ResolveUrl("~/Register.aspx") %>">Crear cuenta</a></p>

            <div class="guest-entry">
                <span class="guest-divider">o entra como invitado</span>
                <div class="guest-entry-actions">
                    <a class="btn btn-ghost" id="lnkGuestWorkout" href="<%: ResolveUrl("~/Guest.aspx") %>">Entrenamiento de prueba</a>
                    <a class="btn btn-ghost" id="lnkGuestTimer" href="<%: ResolveUrl("~/Timer.aspx") %>">Temporizador</a>
                    <a class="btn btn-ghost guest-entry-remote remote-entry" id="lnkRemote" href="<%: ResolveUrl("~/Remote.aspx") %>">
                        <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="6.5" y="2.5" width="11" height="19" rx="2.5"></rect><path d="M11 18h2"></path></svg>
                        Mando del proyector (código de 4 cifras)
                    </a>
                </div>
                <p class="guest-entry-note">Sin cuenta no se guarda nada.</p>
            </div>
        </asp:Panel>
    </div>

</asp:Content>

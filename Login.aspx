<%@ Page Title="Iniciar sesión" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Login.aspx.vb" Inherits="TESTOPENCLAUDE.Login" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="auth-shell auth-login">
        <%-- 0.104.1: en el móvil la guía va en la esquina superior izquierda (sin la barra superior). --%>
        <a class="login-help-corner" href="<%: ResolveUrl("~/Help.aspx#movil") %>" title="Cómo usar la app" aria-label="Cómo usar la app">
            <svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M12 11v5.5"></path><circle cx="12" cy="7.6" r=".6" fill="currentColor"></circle></svg>
        </a>
        <section class="auth-intro">
            <%-- Solo en modo proyector: entrar sin cuenta, arriba y a la vista junto al código (0.90.0). --%>
            <nav class="projector-guest" aria-label="Sin cuenta">
                <%-- 0.104.2: guía de uso, arriba del todo y como una tarjeta más. --%>
                <a class="projector-guest-btn projector-help" href="<%: ResolveUrl("~/Help.aspx#proyector") %>">
                    <span class="projector-guest-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="28" height="28" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"></circle><path d="M12 11v5.5"></path><circle cx="12" cy="7.6" r=".6" fill="currentColor"></circle></svg></span>
                    <span class="projector-guest-text"><strong>Cómo usar la app</strong><small>Guía con capturas: móvil, proyector y escritorio</small></span>
                </a>
                <a class="projector-guest-btn" href="<%: ResolveUrl("~/Guest.aspx") %>">
                    <span class="projector-guest-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="28" height="28" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11"></path></svg></span>
                    <span class="projector-guest-text"><strong>Entrenamiento de prueba</strong><small>Elige duración, personas y grupo</small></span>
                </a>
                <a class="projector-guest-btn" href="<%: ResolveUrl("~/Timer.aspx") %>">
                    <span class="projector-guest-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="28" height="28" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="13.5" r="7.5"></circle><path d="M12 9.5v4l2.5 2M9.5 2.5h5M12 2.5v3.5"></path></svg></span>
                    <span class="projector-guest-text"><strong>Temporizador</strong><small>Por intervalos: trabajo y descanso</small></span>
                </a>
                <p class="projector-guest-note">Sin cuenta · no se guarda nada</p>
            </nav>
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
                <asp:CheckBox ID="chkRemember" runat="server" Checked="true" />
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
                    <span class="guest-entry-pair">
                        <a class="btn btn-ghost" id="lnkGuestWorkout" href="<%: ResolveUrl("~/Guest.aspx") %>">Entrenamiento de prueba</a>
                        <%-- 0.104: guía de uso --%>
                        <a class="btn btn-ghost help-entry" href="<%: ResolveUrl("~/Help.aspx") %>" title="Cómo usar la app" aria-label="Cómo usar la app">
                            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M12 11v5.5"></path><circle cx="12" cy="7.6" r=".6" fill="currentColor"></circle></svg>
                        </a>
                    </span>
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

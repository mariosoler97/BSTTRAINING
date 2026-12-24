<%@ Page Title="Mando del proyector" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Remote.aspx.vb" Inherits="TESTOPENCLAUDE.RemotePage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="remote-page" id="remoteApp" data-endpoint="<%: ResolveUrl("~/Remote.aspx") %>"
         data-user="<%: SignedInName %>" data-login-url="<%: LoginUrl %>">

        <%-- Paso 1: código --%>
        <section class="remote-connect" id="remoteConnect">
            <div class="page-head">
                <div>
                    <span class="eyebrow">Modo proyector</span>
                    <h1>Mando del proyector</h1>
                    <p>Controla desde el móvil el entrenamiento o el temporizador que se ve en el proyector.</p>
                </div>
            </div>

            <div class="panel remote-code-panel">
                <ol class="remote-steps">
                    <li>En el ordenador del proyector, activa el <strong>modo proyector</strong> (icono del proyector o pie de página).</li>
                    <li>Verás un <strong>código de 4 cifras</strong> en la pantalla.</li>
                    <li>Escríbelo aquí.</li>
                </ol>
                <label class="remote-code-label" for="remoteCode">Código</label>
                <input type="text" id="remoteCode" class="remote-code-input" inputmode="numeric" pattern="[0-9]*" maxlength="4"
                       autocomplete="one-time-code" placeholder="····" aria-describedby="remoteError" />
                <p class="remote-error" id="remoteError" role="alert" aria-live="polite"></p>
                <button type="button" class="btn btn-accent btn-lg btn-block" id="remoteConnectBtn">Conectar</button>
            </div>
        </section>

        <%-- Paso 2: mando --%>
        <section class="remote-control" id="remoteControl" hidden>
            <div class="remote-bar">
                <span class="remote-link-state" id="remoteLinkState"><span class="remote-dot"></span><span id="remoteLinkText">Conectando…</span></span>
                <button type="button" class="link-btn" id="remoteDisconnect">Cambiar código</button>
            </div>

            <div class="remote-screen" id="remoteScreen">
                <span class="remote-phase" id="remotePhase">—</span>
                <h1 class="remote-title" id="remoteTitle">Esperando al proyector…</h1>
                <p class="wp-pair remote-pair" id="remotePair" hidden></p>
                <div class="remote-timer" id="remoteTimer"></div>
                <div class="remote-round" id="remoteRound"></div>
                <p class="remote-next" id="remoteNext"></p>
            </div>

            <%-- Valorar desde el móvil lo que se acaba de hacer en el proyector (0.148) --%>
            <div class="wp-feedback remote-feedback" id="remoteFeedback" hidden>
                <p class="wp-feedback-title" id="remoteFeedbackTitle">¿Cómo de duro ha sido?</p>
                <div class="wp-effort" id="remoteEffort" role="radiogroup" aria-labelledby="remoteFeedbackTitle"></div>
                <div class="wp-effort-scale"><span>Muy suave</span><span>Al máximo</span></div>
                <label class="visually-hidden" for="remoteNotes">Nota de la sesión</label>
                <textarea class="wp-notes" id="remoteNotes" maxlength="300" rows="3" placeholder="Nota (opcional): cómo te has sentido, cargas, molestias…"></textarea>
                <button type="button" class="btn btn-accent btn-lg btn-block" id="remoteFeedbackSave" disabled>Guardar valoración</button>
                <p class="wp-feedback-state" id="remoteFeedbackState" aria-live="polite"></p>
            </div>

            <%-- Entrenamientos del móvil para empezar en el proyector (0.101) --%>
            <div class="remote-workouts" id="remoteWorkouts" hidden>
                <button type="button" class="remote-btn is-primary remote-today" id="remoteToday" hidden></button>
                <details class="remote-pick" id="remotePick">
                    <summary id="remotePickLabel">Elegir otro entrenamiento</summary>
                    <div class="remote-pick-list" id="remotePickList"></div>
                </details>
            </div>

            <div class="remote-buttons" id="remoteButtons"></div>
            <p class="remote-hint" id="remoteHint"></p>

            <%-- Cuenta en el proyector --%>
            <div class="remote-account" id="remoteAccount">
                <div class="remote-account-copy">
                    <strong id="remoteAccountTitle">Tu cuenta en el proyector</strong>
                    <span id="remoteAccountText"></span>
                </div>
                <button type="button" class="btn btn-accent" id="remoteLoginBtn" hidden>Iniciar sesión en el proyector</button>
                <a class="btn btn-accent" id="remoteLoginLink" href="<%: LoginUrl %>" hidden>Iniciar sesión</a>
                <button type="button" class="btn btn-ghost" id="remoteLogoutBtn" hidden>Cerrar sesión en el proyector</button>
            </div>
        </section>
    </div>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/remote-control.js") %>"></script>

</asp:Content>

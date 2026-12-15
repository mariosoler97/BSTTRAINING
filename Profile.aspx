<%@ Page Title="Mi perfil" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Profile.aspx.vb" Inherits="TESTOPENCLAUDE.ProfilePage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow"><asp:Literal ID="litEyebrow" runat="server" /></span>
            <h1><asp:Literal ID="litTitle" runat="server" /></h1>
            <p><asp:Literal ID="litLead" runat="server" /></p>
        </div>
        <div class="head-actions">
            <asp:HyperLink ID="lnkAdmin" runat="server" NavigateUrl="~/AdminUsers.aspx" CssClass="btn btn-ghost" Visible="false">Administración</asp:HyperLink>
            <asp:LinkButton ID="lnkWelcomeLogout" runat="server" CssClass="btn btn-ghost" CausesValidation="false" OnClick="lnkWelcomeLogout_Click" Visible="false">Salir</asp:LinkButton>
        </div>
    </div>

    <asp:Panel ID="pnlSaved" runat="server" Visible="false" CssClass="form-message is-visible is-success">
        Perfil guardado.
    </asp:Panel>

    <div class="profile-grid">
        <asp:Panel ID="pnlProfile" runat="server" CssClass="panel" DefaultButton="btnSave">
            <div class="panel-head">
                <div>
                    <h2>Datos básicos</h2>
                    <p>Los campos marcados con * son obligatorios. Peso, altura y fecha de nacimiento nunca se muestran a otros usuarios.</p>
                </div>
            </div>

            <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
                <asp:Literal ID="litMessage" runat="server" />
            </asp:Panel>

            <div class="field">
                <label>Email</label>
                <div class="form-control is-readonly"><asp:Literal ID="litEmail" runat="server" /></div>
            </div>

            <div class="field">
                <label for="<%= txtDisplayName.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtDisplayName" runat="server" CssClass="form-control" MaxLength="80" autocomplete="given-name" placeholder="Cómo quieres que te vean" />
            </div>

            <div class="form-row">
                <div class="field">
                    <label for="<%= ddlLevel.ClientID %>">Nivel *</label>
                    <asp:DropDownList ID="ddlLevel" runat="server" CssClass="form-select" />
                </div>
                <div class="field">
                    <label for="<%= ddlGoal.ClientID %>">Objetivo principal *</label>
                    <asp:DropDownList ID="ddlGoal" runat="server" CssClass="form-select" />
                </div>
            </div>

            <div class="form-row">
                <div class="field">
                    <label for="<%= txtBirthDate.ClientID %>">Fecha de nacimiento</label>
                    <asp:TextBox ID="txtBirthDate" runat="server" TextMode="Date" CssClass="form-control" autocomplete="bday" />
                </div>
                <div class="field">
                    <label for="<%= ddlSex.ClientID %>">Sexo</label>
                    <asp:DropDownList ID="ddlSex" runat="server" CssClass="form-select" />
                </div>
            </div>

            <div class="form-row">
                <div class="field">
                    <label for="<%= txtHeight.ClientID %>">Altura (cm)</label>
                    <asp:TextBox ID="txtHeight" runat="server" TextMode="Number" CssClass="form-control" min="100" max="250" step="1" inputmode="numeric" />
                </div>
                <div class="field">
                    <label for="<%= txtWeight.ClientID %>">Peso (kg)</label>
                    <asp:TextBox ID="txtWeight" runat="server" TextMode="Number" CssClass="form-control" min="30" max="300" step="0.1" inputmode="decimal" />
                </div>
            </div>

            <label class="switch-row">
                <asp:CheckBox ID="chkShare" runat="server" />
                <span class="switch-copy">
                    <strong>Compartir mi progreso con la comunidad</strong>
                    <span>Otros usuarios verán tu nombre, nivel, objetivo, sesiones completadas, minutos y racha. Tus planes siguen siendo privados.</span>
                </span>
            </label>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" CssClass="btn btn-accent btn-lg" OnClick="btnSave_Click" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlPassword" runat="server" CssClass="panel" DefaultButton="btnChangePassword">
            <div class="panel-head">
                <div>
                    <h2>Cambiar contraseña</h2>
                    <p><asp:Literal ID="litPasswordHint" runat="server" Text="Necesitas tu contraseña actual." /></p>
                </div>
            </div>

            <asp:Panel ID="pnlPasswordMessage" runat="server" Visible="false" CssClass="form-message is-visible">
                <asp:Literal ID="litPasswordMessage" runat="server" />
            </asp:Panel>

            <div class="field">
                <label for="<%= txtCurrentPassword.ClientID %>">Contraseña actual</label>
                <asp:TextBox ID="txtCurrentPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="current-password" />
            </div>
            <div class="field">
                <label for="<%= txtNewPassword.ClientID %>">Nueva contraseña</label>
                <asp:TextBox ID="txtNewPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="new-password" />
            </div>
            <div class="field">
                <label for="<%= txtConfirmPassword.ClientID %>">Repite la nueva contraseña</label>
                <asp:TextBox ID="txtConfirmPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="new-password" />
            </div>
            <asp:Button ID="btnChangePassword" runat="server" Text="Cambiar contraseña" CssClass="btn btn-ghost" OnClick="btnChangePassword_Click" />
        </asp:Panel>
    </div>

    <asp:Panel ID="pnlApi" runat="server" CssClass="panel api-panel" Visible="false">
        <div class="panel-head">
            <div>
                <h2>Acceso a la API</h2>
                <p>Para leer tus entrenamientos y sesiones de surf (título, duración y calorías) desde otra aplicación. Solo tus datos, con tu correo y un token personal.</p>
            </div>
        </div>

        <p class="api-status"><asp:Literal ID="litApiStatus" runat="server" /></p>

        <asp:Panel ID="pnlApiToken" runat="server" Visible="false" CssClass="api-token-box">
            <label for="apiTokenValue">Tu token (cópialo ahora: no se volverá a mostrar)</label>
            <div class="api-token-row">
                <input type="text" id="apiTokenValue" class="form-control" readonly value="<%: NewToken %>" />
                <button type="button" class="btn btn-ghost btn-sm" onclick="var i=document.getElementById('apiTokenValue');i.select();if(navigator.clipboard){navigator.clipboard.writeText(i.value);}if(window.forjaToast){window.forjaToast('Token copiado.');}">Copiar</button>
            </div>
        </asp:Panel>

        <div class="api-actions">
            <asp:Button ID="btnApiGenerate" runat="server" CssClass="btn btn-accent" OnClick="btnApiGenerate_Click" />
            <asp:Button ID="btnApiRevoke" runat="server" Text="Revocar token" CssClass="btn btn-ghost" OnClick="btnApiRevoke_Click"
                        OnClientClick="return confirm('¿Revocar el token? Las aplicaciones que lo usen dejarán de tener acceso.');" />
        </div>

        <details class="api-help">
            <summary>Cómo usar la API</summary>
            <p><code>GET <%: ApiUrl %></code></p>
            <ul>
                <li>Cabeceras: <code>X-User-Email: tu correo</code> y <code>Authorization: Bearer tu-token</code>.</li>
                <li>Opcional: <code>?from=2026-01-01&amp;to=2026-03-31</code> (por defecto, los últimos 90 días; máximo 366) y <code>&amp;type=workout</code> o <code>surf</code>.</li>
                <li>Devuelve cada sesión con <code>type</code>, <code>date</code>, <code>title</code>, <code>durationMinutes</code> y <code>calories</code>, y los totales.</li>
            </ul>
            <pre class="api-example">curl -H "X-User-Email: tu@correo.com" -H "Authorization: Bearer bst_..." "<%: ApiUrl %>?from=2026-12-01"</pre>
        </details>
    </asp:Panel>

    <asp:Panel ID="pnlBadges" runat="server" CssClass="panel badges-panel" Visible="false">
        <div class="panel-head">
            <div>
                <h2>Mis insignias</h2>
                <p><asp:Literal ID="litBadgesSummary" runat="server" /></p>
            </div>
        </div>
        <div class="badge-grid">
            <asp:Repeater ID="rptBadges" runat="server">
                <ItemTemplate>
                    <article class="<%#: Eval("CssClass") %>" title="<%#: Eval("Description") %>">
                        <span class="badge-medal" aria-hidden="true"><%#: Eval("Mark") %></span>
                        <div class="badge-body">
                            <strong><%#: Eval("Title") %></strong>
                            <span><%#: Eval("Description") %></span>
                            <span class="badge-progress"><span class="badge-progress-fill" style="width:<%# Eval("ProgressPercent") %>%"></span></span>
                            <span class="badge-state"><%#: Eval("ProgressText") %></span>
                        </div>
                    </article>
                </ItemTemplate>
            </asp:Repeater>
        </div>
    </asp:Panel>

</asp:Content>

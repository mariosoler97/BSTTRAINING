<%@ Page Title="API · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminApi.aspx.vb" Inherits="TESTOPENCLAUDE.AdminApi" %>
<%@ Register TagPrefix="bst" TagName="AdminMenu" Src="~/Controls/AdminMenu.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1 class="visually-hidden">API de sesiones</h1>

    <bst:AdminMenu ID="ucAdminMenu" runat="server" />

    <asp:Panel ID="pnlApi" runat="server" CssClass="panel api-panel">
        <div class="panel-head">
            <div>
                <h2>Tu token de administrador</h2>
                <p>Con él, otra aplicación puede leer los entrenamientos y sesiones de surf (título, duración y calorías) de cualquier usuario, indicando su correo. Guárdalo como una contraseña.</p>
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
                <li>Cabeceras: <code>Authorization: Bearer tu-token</code> y <code>X-User-Email: correo del usuario</code> que quieres consultar.</li>
                <li>Opcional: <code>?from=2026-01-01&amp;to=2026-03-31</code> (por defecto, los últimos 90 días; máximo 366) y <code>&amp;type=workout</code> o <code>surf</code>.</li>
                <li>Devuelve cada sesión con <code>type</code>, <code>date</code>, <code>title</code>, <code>durationMinutes</code> y <code>calories</code>, y los totales.</li>
            </ul>
            <pre class="api-example">curl -H "X-User-Email: usuario@correo.com" -H "Authorization: Bearer bst_..." "<%: ApiUrl %>?from=2026-12-01"</pre>
        </details>
    </asp:Panel>

</asp:Content>

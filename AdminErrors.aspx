<%@ Page Title="Errores · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminErrors.aspx.vb" Inherits="TESTOPENCLAUDE.AdminErrors" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Registro de errores</h1>
            <p>Errores que ha tenido la aplicación (los usuarios ven una página de error amable). Se guardan 90 días; no incluyen contraseñas, datos de formularios ni direcciones IP.</p>
        </div>
        <div class="head-actions">
            <asp:Button ID="btnClear" runat="server" CssClass="btn btn-ghost btn-danger-ghost" Text="Borrar todo" OnClick="btnClear_Click" CausesValidation="false"
                OnClientClick="return confirm('¿Borrar todos los errores registrados?');" />
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>">Material</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminClubWorkouts.aspx") %>">Entrenos del club</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminFavorites.aspx") %>">Favoritos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminChallenges.aspx") %>">Retos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminAnnouncements.aspx") %>">Avisos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEvents.aspx") %>">Eventos</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminErrors.aspx") %>" aria-current="page">Errores</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminApi.aspx") %>">API</a>
        <a class="admin-tab admin-tab-food" href="<%: ResolveUrl("~/Food/Default.aspx") %>"><img src="<%: ResolveUrl("~/Content/Images/icon-food-64.png") %>" alt="" width="18" height="18" /> MA'S FOOD TRACKER</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/Stats.aspx") %>">Estadísticas</a>
    </nav>

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible is-success">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <section class="panel">
        <div class="panel-head">
            <div>
                <h2>Últimos 30 días</h2>
                <p><asp:Literal ID="litSummary" runat="server" /></p>
            </div>
        </div>

        <asp:Repeater ID="rptErrors" runat="server">
            <HeaderTemplate><div class="error-list"></HeaderTemplate>
            <ItemTemplate>
                <details class="error-row">
                    <summary>
                        <span class="error-status"><%# Eval("StatusCode") %></span>
                        <span class="error-main">
                            <strong><%#: Eval("Message") %></strong>
                            <span class="small muted"><%#: Eval("WhenText") %> · <%#: Eval("HttpMethod") %> <%#: Eval("Url") %> · <%#: Eval("UserText") %></span>
                        </span>
                    </summary>
                    <p class="small muted"><%#: Eval("ExceptionType") %></p>
                    <pre class="error-details"><%#: Eval("Details") %></pre>
                </details>
            </ItemTemplate>
            <FooterTemplate></div></FooterTemplate>
        </asp:Repeater>
        <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
            <p class="muted">Sin errores en los últimos 30 días. 🎉</p>
        </asp:Panel>
    </section>

</asp:Content>

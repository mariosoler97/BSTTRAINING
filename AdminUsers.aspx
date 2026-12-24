<%@ Page Title="Usuarios · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminUsers.aspx.vb" Inherits="TESTOPENCLAUDE.AdminUsers" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Usuarios</h1>
            <p>Da o quita permisos de administrador, desactiva cuentas, desbloquea accesos y restablece contraseñas.</p>
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminUsers.aspx") %>" aria-current="page">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>">Material</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminClubWorkouts.aspx") %>">Entrenos del club</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminFavorites.aspx") %>">Favoritos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminChallenges.aspx") %>">Retos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminAnnouncements.aspx") %>">Avisos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEvents.aspx") %>">Eventos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminErrors.aspx") %>">Errores</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminApi.aspx") %>">API</a>
        <a class="admin-tab admin-tab-food" href="<%: ResolveUrl("~/Food/Default.aspx") %>"><img src="<%: ResolveUrl("~/Content/Images/icon-food-64.png") %>" alt="" width="18" height="18" /> MA'S FOOD TRACKER</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/Stats.aspx") %>">Estadísticas</a>
    </nav>

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <asp:Panel ID="pnlSearch" runat="server" CssClass="admin-toolbar" DefaultButton="btnSearch">
        <div class="admin-search">
            <label class="visually-hidden" for="<%= txtSearch.ClientID %>">Buscar usuario</label>
            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" MaxLength="100" placeholder="Buscar por nombre o email" />
            <asp:Button ID="btnSearch" runat="server" Text="Buscar" CssClass="btn btn-ghost" OnClick="btnSearch_Click" CausesValidation="false" />
        </div>
        <span class="admin-count small muted"><asp:Literal ID="litCount" runat="server" /></span>
    </asp:Panel>

    <asp:Repeater ID="rptUsers" runat="server" OnItemCommand="rptUsers_ItemCommand">
        <HeaderTemplate><div class="admin-list"></HeaderTemplate>
        <ItemTemplate>
            <article class="<%#: Eval("RowCss") %>">
                <div class="admin-row-main">
                    <span class="user-avatar"><%#: Eval("Initials") %></span>
                    <div class="admin-row-id">
                        <strong>
                            <%#: Eval("NameText") %>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsCurrentUser")) %>'><span class="tag">Tú</span></asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsAdmin")) %>'><span class="tag tag-admin">Admin</span></asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsDisabled")) %>'><span class="tag tag-danger">Desactivada</span></asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsLockedOut")) %>'><span class="tag tag-warning">Bloqueada</span></asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("ProfileCompleted")) %>'><span class="tag ghost">Perfil sin completar</span></asp:PlaceHolder>
                        </strong>
                        <span class="small muted admin-email"><%#: Eval("Email") %></span>
                    </div>
                </div>
                <dl class="admin-row-meta">
                    <div><dt>Alta</dt><dd><%#: Eval("CreatedText") %></dd></div>
                    <div><dt>Último acceso</dt><dd><%#: Eval("LastLoginText") %></dd></div>
                    <div><dt>Sesiones</dt><dd><%#: Eval("TotalSessions") %> <span class="muted small"><%#: Eval("LastSessionText") %></span></dd></div>
                </dl>
                <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsCurrentUser")) %>'>
                <div class="admin-row-actions">
                    <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CausesValidation="false"
                        CommandName='<%# If(CBool(Eval("IsAdmin")), "RevokeAdmin", "GrantAdmin") %>' CommandArgument='<%# Eval("UserId") %>'
                        OnClientClick='<%# If(CBool(Eval("IsAdmin")), "return confirm(""¿Quitar el permiso de administrador?"");", "return confirm(""¿Hacer administrador a este usuario? Podrá gestionar usuarios, ejercicios y material."");") %>'
                        Text='<%# If(CBool(Eval("IsAdmin")), "Quitar admin", "Hacer admin") %>' />
                    <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CausesValidation="false" Visible='<%# CBool(Eval("IsLockedOut")) %>'
                        CommandName="Unlock" CommandArgument='<%# Eval("UserId") %>' Text="Desbloquear" />
                    <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CausesValidation="false"
                        CommandName="ResetPassword" CommandArgument='<%# Eval("UserId") %>'
                        OnClientClick="return confirm('¿Generar una contraseña temporal? La actual dejará de funcionar.');" Text="Nueva contraseña" />
                    <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsDisabled")), "btn btn-ghost btn-sm", "btn btn-ghost btn-sm btn-danger-ghost") %>' CausesValidation="false"
                        CommandName='<%# If(CBool(Eval("IsDisabled")), "Enable", "Disable") %>' CommandArgument='<%# Eval("UserId") %>'
                        OnClientClick='<%# If(CBool(Eval("IsDisabled")), "", "return confirm(""¿Desactivar esta cuenta? No podrá entrar hasta que la reactives. Sus datos se conservan."");") %>'
                        Text='<%# If(CBool(Eval("IsDisabled")), "Reactivar", "Desactivar") %>' />
                </div>
                </asp:PlaceHolder>
                <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsCurrentUser")) %>'>
                <div class="admin-row-actions">
                    <span class="small muted">Tu cuenta: cámbiala desde <a href="<%# ResolveUrl("~/Profile.aspx") %>">tu perfil</a></span>
                </div>
                </asp:PlaceHolder>
            </article>
        </ItemTemplate>
        <FooterTemplate></div></FooterTemplate>
    </asp:Repeater>

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
        <div class="empty-state">
            <h2>No hay usuarios que coincidan</h2>
            <p>Prueba con otra búsqueda.</p>
        </div>
    </asp:Panel>

</asp:Content>

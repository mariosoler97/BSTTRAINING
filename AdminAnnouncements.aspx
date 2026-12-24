<%@ Page Title="Avisos · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminAnnouncements.aspx.vb" Inherits="TESTOPENCLAUDE.AdminAnnouncements" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Avisos del club</h1>
            <p>Mensajes para todos («quedada el sábado», «el gimnasio cierra en Navidad»). Cada usuario los ve una vez al entrar, en la ventana de novedades, y mientras estén vigentes también en <a href="<%: ResolveUrl("~/News.aspx") %>">Novedades</a>.</p>
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>">Material</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminClubWorkouts.aspx") %>">Entrenos del club</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminFavorites.aspx") %>">Favoritos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminChallenges.aspx") %>">Retos</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminAnnouncements.aspx") %>" aria-current="page">Avisos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEvents.aspx") %>">Eventos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminErrors.aspx") %>">Errores</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminApi.aspx") %>">API</a>
        <a class="admin-tab admin-tab-food" href="<%: ResolveUrl("~/Food/Default.aspx") %>"><img src="<%: ResolveUrl("~/Content/Images/icon-food-64.png") %>" alt="" width="18" height="18" /> MA'S FOOD TRACKER</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/Stats.aspx") %>">Estadísticas</a>
    </nav>

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <div class="admin-split">
        <asp:Panel ID="pnlForm" runat="server" CssClass="panel admin-form" DefaultButton="btnSave">
            <div class="panel-head">
                <div>
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="Nuevo aviso" /></h2>
                    <p>Al editar un aviso, quien ya lo vio no lo vuelve a recibir en la ventana (pero sí lo ve en Novedades).</p>
                </div>
            </div>

            <div class="field">
                <label for="<%= txtTitle.ClientID %>">Título *</label>
                <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="120" placeholder="Ej.: Quedada el sábado en la playa" />
            </div>
            <div class="field">
                <label for="<%= txtBody.ClientID %>">Texto *</label>
                <asp:TextBox ID="txtBody" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="5" MaxLength="1000" placeholder="Hora, lugar, qué traer…" />
            </div>
            <div class="form-row">
                <div class="field">
                    <label for="<%= txtStart.ClientID %>">Se publica *</label>
                    <asp:TextBox ID="txtStart" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="field">
                    <label for="<%= txtEnd.ClientID %>">Visible hasta</label>
                    <asp:TextBox ID="txtEnd" runat="server" CssClass="form-control" TextMode="Date" />
                    <span class="field-hint">Opcional: después de ese día deja de verse.</span>
                </div>
            </div>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" Text="Publicar aviso" CssClass="btn btn-accent" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" Visible="false" />
            </div>
        </asp:Panel>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Avisos</h2>
                    <p><asp:Literal ID="litCount" runat="server" /></p>
                </div>
            </div>

            <asp:Repeater ID="rptAnnouncements" runat="server" OnItemCommand="rptAnnouncements_ItemCommand">
                <HeaderTemplate><div class="equip-admin-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="equip-admin-row<%# If(CBool(Eval("IsCurrent")), "", " is-disabled") %>">
                        <div class="equip-admin-copy">
                            <strong><%#: Eval("Title") %></strong>
                            <span class="small muted announcement-body-preview"><%#: Eval("Body") %></span>
                            <span class="small muted"><%#: Eval("StatusText") %> · <%#: Eval("ReadText") %></span>
                        </div>
                        <div class="admin-row-actions">
                            <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("AnnouncementId") %>' CausesValidation="false" Text="Editar" />
                            <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsActive")), "btn btn-ghost btn-sm btn-danger-ghost", "btn btn-ghost btn-sm") %>' CausesValidation="false"
                                CommandName='<%# If(CBool(Eval("IsActive")), "Deactivate", "Activate") %>' CommandArgument='<%# Eval("AnnouncementId") %>'
                                Text='<%# If(CBool(Eval("IsActive")), "Retirar", "Volver a publicar") %>' />
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
            <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
                <p class="muted">Todavía no hay avisos.</p>
            </asp:Panel>
        </section>
    </div>

</asp:Content>

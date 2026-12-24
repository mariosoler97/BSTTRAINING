<%@ Page Title="Eventos · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminEvents.aspx.vb" Inherits="TESTOPENCLAUDE.AdminEvents" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Eventos del club</h1>
            <p>Días especiales en el calendario de todos, por ejemplo cuando el local está reservado. Se avisa al crear la semana, aparecen en el calendario, la semana y el día, y si quieres se notifica a todos al entrar en la app el día que elijas.</p>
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
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminEvents.aspx") %>" aria-current="page">Eventos</a>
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
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="Nuevo evento" /></h2>
                    <p>Desactivar un evento lo quita del calendario y retira su aviso.</p>
                </div>
            </div>

            <div class="field">
                <label for="<%= txtTitle.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="120" placeholder="Ej.: Campeonato de judo en el local" />
            </div>
            <div class="field">
                <label for="<%= txtDescription.ClientID %>">Descripción</label>
                <asp:TextBox ID="txtDescription" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="500" placeholder="Horario, alternativas para entrenar…" />
            </div>
            <div class="form-row">
                <div class="field">
                    <label for="<%= txtStart.ClientID %>">Desde *</label>
                    <asp:TextBox ID="txtStart" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="field">
                    <label for="<%= txtEnd.ClientID %>">Hasta *</label>
                    <asp:TextBox ID="txtEnd" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
            </div>
            <label class="switch-row">
                <asp:CheckBox ID="chkReserved" runat="server" Checked="true" />
                <span class="switch-copy">
                    <strong>Local reservado</strong>
                    <span>No se puede entrenar en el local esos días. Al crear la semana se avisa a cada usuario.</span>
                </span>
            </label>
            <label class="switch-row">
                <asp:CheckBox ID="chkNotify" runat="server" Checked="true" />
                <span class="switch-copy">
                    <strong>Avisar a todos</strong>
                    <span>Sale una vez a cada usuario al entrar en la app, a partir del día indicado.</span>
                </span>
            </label>
            <div class="field">
                <label for="<%= txtNotify.ClientID %>">Avisar el día</label>
                <asp:TextBox ID="txtNotify" runat="server" CssClass="form-control" TextMode="Date" />
            </div>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" Text="Añadir evento" CssClass="btn btn-accent" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" Visible="false" />
            </div>
        </asp:Panel>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Eventos</h2>
                    <p><asp:Literal ID="litCount" runat="server" /></p>
                </div>
            </div>

            <asp:Repeater ID="rptEvents" runat="server" OnItemCommand="rptEvents_ItemCommand">
                <HeaderTemplate><div class="equip-admin-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="equip-admin-row<%# If(CBool(Eval("IsActive")), "", " is-disabled") %>">
                        <div class="equip-admin-copy">
                            <strong><%#: Eval("Title") %> <span class="club-event-tag <%#: Eval("CssClass") %>"><%#: Eval("KindLabel") %></span>
                                <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsActive")) %>'><span class="tag tag-danger">Inactivo</span></asp:PlaceHolder></strong>
                            <span class="small muted"><%#: Eval("DatesText") %> · <%#: Eval("NotifyText") %></span>
                        </div>
                        <div class="admin-row-actions">
                            <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("EventId") %>' CausesValidation="false" Text="Editar" />
                            <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsActive")), "btn btn-ghost btn-sm btn-danger-ghost", "btn btn-ghost btn-sm") %>' CausesValidation="false"
                                CommandName='<%# If(CBool(Eval("IsActive")), "Deactivate", "Activate") %>' CommandArgument='<%# Eval("EventId") %>'
                                Text='<%# If(CBool(Eval("IsActive")), "Desactivar", "Activar") %>' />
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
            <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
                <p class="muted">Todavía no hay eventos.</p>
            </asp:Panel>
        </section>
    </div>

</asp:Content>

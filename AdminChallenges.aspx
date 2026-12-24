<%@ Page Title="Retos · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminChallenges.aspx.vb" Inherits="TESTOPENCLAUDE.AdminChallenges" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Retos del club</h1>
            <p>Objetivos comunes que suman la actividad de todos, por ejemplo «100 sesiones entre todos en diciembre». Se ven en <a href="<%: ResolveUrl("~/Community.aspx") %>">Comunidad</a>.</p>
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>">Material</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminClubWorkouts.aspx") %>">Entrenos del club</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminFavorites.aspx") %>">Favoritos</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminChallenges.aspx") %>" aria-current="page">Retos</a>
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

    <div class="admin-split">
        <asp:Panel ID="pnlForm" runat="server" CssClass="panel admin-form" DefaultButton="btnSave">
            <div class="panel-head">
                <div>
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="Nuevo reto" /></h2>
                    <p>Cuentan las sesiones completadas por cualquier usuario entre las dos fechas (incluidas).</p>
                </div>
            </div>

            <div class="field">
                <label for="<%= txtTitle.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="100" placeholder="Ej.: 100 sesiones en diciembre" />
            </div>
            <div class="field">
                <label for="<%= txtDescription.ClientID %>">Descripción</label>
                <asp:TextBox ID="txtDescription" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="300" placeholder="Para animar al club (opcional)" />
            </div>
            <div class="form-row">
                <div class="field">
                    <label for="<%= ddlMetric.ClientID %>">Qué se cuenta *</label>
                    <asp:DropDownList ID="ddlMetric" runat="server" CssClass="form-select">
                        <asp:ListItem Value="sessions" Text="Sesiones" />
                        <asp:ListItem Value="minutes" Text="Minutos" />
                        <asp:ListItem Value="activedays" Text="Días activos" />
                    </asp:DropDownList>
                </div>
                <div class="field">
                    <label for="<%= txtTarget.ClientID %>">Objetivo *</label>
                    <asp:TextBox ID="txtTarget" runat="server" CssClass="form-control" TextMode="Number" min="1" max="1000000" step="1" />
                    <span class="field-hint">Total del club. «Días activos» cuenta los días que entrena cada persona.</span>
                </div>
            </div>
            <div class="form-row">
                <div class="field">
                    <label for="<%= txtStart.ClientID %>">Empieza *</label>
                    <asp:TextBox ID="txtStart" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="field">
                    <label for="<%= txtEnd.ClientID %>">Termina *</label>
                    <asp:TextBox ID="txtEnd" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
            </div>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" Text="Crear reto" CssClass="btn btn-accent" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" Visible="false" />
            </div>
        </asp:Panel>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Retos</h2>
                    <p><asp:Literal ID="litCount" runat="server" /></p>
                </div>
            </div>

            <asp:Repeater ID="rptChallenges" runat="server" OnItemCommand="rptChallenges_ItemCommand">
                <HeaderTemplate><div class="equip-admin-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="equip-admin-row<%# If(CBool(Eval("IsActive")), "", " is-disabled") %>">
                        <div class="equip-admin-copy">
                            <strong><%#: Eval("Title") %> <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsActive")) %>'><span class="tag tag-danger">Inactivo</span></asp:PlaceHolder></strong>
                            <span class="small muted"><%#: Eval("DatesText") %> · <%#: Eval("StatusText") %></span>
                            <span class="small muted"><%#: Eval("ProgressText") %> (<%# Eval("Percent") %> %)</span>
                        </div>
                        <div class="admin-row-actions">
                            <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("ChallengeId") %>' CausesValidation="false" Text="Editar" />
                            <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsActive")), "btn btn-ghost btn-sm btn-danger-ghost", "btn btn-ghost btn-sm") %>' CausesValidation="false"
                                CommandName='<%# If(CBool(Eval("IsActive")), "Deactivate", "Activate") %>' CommandArgument='<%# Eval("ChallengeId") %>'
                                Text='<%# If(CBool(Eval("IsActive")), "Desactivar", "Activar") %>' />
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
            <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
                <p class="muted">Todavía no hay retos. Crea el primero con el formulario.</p>
            </asp:Panel>
        </section>
    </div>

</asp:Content>

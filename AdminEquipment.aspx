<%@ Page Title="Material · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminEquipment.aspx.vb" Inherits="TESTOPENCLAUDE.AdminEquipment" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Material</h1>
            <p>Tipos de material que se ofrecen al crear una semana. Después, en <a href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>, indica qué ejercicios lo necesitan.</p>
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>" aria-current="page">Material</a>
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

    <div class="admin-split">
        <asp:Panel ID="pnlForm" runat="server" CssClass="panel admin-form" DefaultButton="btnSave">
            <div class="panel-head">
                <div>
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="Nuevo material" /></h2>
                    <p>Un material inactivo deja de ofrecerse y sus ejercicios no entran en los planes nuevos. Los planes ya creados no cambian.</p>
                </div>
            </div>

            <div class="field">
                <label for="<%= txtName.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="60" placeholder="Ej.: Kettlebell" />
            </div>
            <div class="field">
                <label for="<%= txtDescription.ClientID %>">Descripción</label>
                <asp:TextBox ID="txtDescription" runat="server" CssClass="form-control" MaxLength="200" placeholder="Para qué se usa (solo se ve en esta página)" />
            </div>
            <asp:Panel ID="pnlSortOrder" runat="server" CssClass="field" Visible="false">
                <label for="<%= txtSortOrder.ClientID %>">Orden</label>
                <asp:TextBox ID="txtSortOrder" runat="server" CssClass="form-control" TextMode="Number" min="0" max="9999" step="1" />
                <span class="field-hint">Los números bajos aparecen primero.</span>
            </asp:Panel>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" Text="Añadir material" CssClass="btn btn-accent" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" Visible="false" />
            </div>
        </asp:Panel>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Material del club</h2>
                    <p><asp:Literal ID="litCount" runat="server" /></p>
                </div>
            </div>

            <asp:Repeater ID="rptEquipment" runat="server" OnItemCommand="rptEquipment_ItemCommand">
                <HeaderTemplate><div class="equip-admin-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="equip-admin-row<%# If(CBool(Eval("IsActive")), "", " is-disabled") %>">
                        <span class="equip-icon"><%# Eval("IconSvg") %></span>
                        <div class="equip-admin-copy">
                            <strong><%#: Eval("Name") %> <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsActive")) %>'><span class="tag tag-danger">Inactivo</span></asp:PlaceHolder></strong>
                            <span class="small muted"><%#: Eval("Description") %></span>
                            <span class="small muted"><%#: Eval("UsageText") %></span>
                        </div>
                        <div class="admin-row-actions">
                            <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("EquipmentId") %>' CausesValidation="false" Text="Editar" />
                            <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsActive")), "btn btn-ghost btn-sm btn-danger-ghost", "btn btn-ghost btn-sm") %>' CausesValidation="false"
                                CommandName='<%# If(CBool(Eval("IsActive")), "Deactivate", "Activate") %>' CommandArgument='<%# Eval("EquipmentId") %>'
                                OnClientClick='<%# If(CBool(Eval("IsActive")), "return confirm(""¿Desactivar este material? Sus ejercicios no entrarán en los planes nuevos."");", "") %>'
                                Text='<%# If(CBool(Eval("IsActive")), "Desactivar", "Activar") %>' />
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
        </section>
    </div>

</asp:Content>

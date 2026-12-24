<%@ Page Title="Entrenamientos del club · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminClubWorkouts.aspx.vb" Inherits="TESTOPENCLAUDE.AdminClubWorkouts" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Entrenamientos del club</h1>
            <p>Propón el entrenamiento de un día: ese día les sale a todos en el inicio y, si lo aceptan, se añade a su semana y lo hacen con el temporizador guiado (cuenta en su historial, insignias y retos).</p>
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>">Material</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminClubWorkouts.aspx") %>" aria-current="page">Entrenos del club</a>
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

    <div class="admin-split club-workout-admin">
        <asp:Panel ID="pnlForm" runat="server" CssClass="panel admin-form" DefaultButton="btnSave">
            <div class="panel-head">
                <div>
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="Nuevo entrenamiento" /></h2>
                    <p>Los cambios no afectan a quien ya lo añadió a su semana.</p>
                </div>
            </div>

            <div class="form-row">
                <div class="field">
                    <label for="<%= txtDate.ClientID %>">Día *</label>
                    <asp:TextBox ID="txtDate" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="field">
                    <label for="<%= ddlSets.ClientID %>">Series por ejercicio *</label>
                    <asp:DropDownList ID="ddlSets" runat="server" CssClass="form-select">
                        <asp:ListItem Value="1" Text="1" />
                        <asp:ListItem Value="2" Text="2" />
                        <asp:ListItem Value="3" Text="3" Selected="True" />
                        <asp:ListItem Value="4" Text="4" />
                        <asp:ListItem Value="5" Text="5" />
                    </asp:DropDownList>
                    <span class="field-hint">El calentamiento siempre 1.</span>
                </div>
                <div class="field">
                    <label for="<%= ddlRest.ClientID %>">Descanso entre series</label>
                    <asp:DropDownList ID="ddlRest" runat="server" CssClass="form-select">
                        <asp:ListItem Value="" Text="El de cada ejercicio (catálogo)" Selected="True" />
                        <asp:ListItem Value="0" Text="Sin descanso" />
                        <asp:ListItem Value="10" Text="10 s" />
                        <asp:ListItem Value="15" Text="15 s" />
                        <asp:ListItem Value="20" Text="20 s" />
                        <asp:ListItem Value="30" Text="30 s" />
                        <asp:ListItem Value="45" Text="45 s" />
                        <asp:ListItem Value="60" Text="1 min" />
                    </asp:DropDownList>
                    <span class="field-hint">Para todos sus ejercicios; máximo 1 minuto.</span>
                </div>
            </div>
            <div class="field">
                <label for="<%= txtTitle.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="120" placeholder="Ej.: Circuito de remada" />
            </div>
            <div class="field">
                <label for="<%= txtDescription.ClientID %>">Descripción</label>
                <asp:TextBox ID="txtDescription" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Objetivo, consejos…" />
            </div>

            <div class="field">
                <span class="field-label">Ejercicios *</span>
                <span class="field-hint">Repeticiones y segundos salen del catálogo (el descanso también, salvo que elijas uno arriba). Se agrupan por tipo en el orden de la sesión.</span>
            </div>
            <div class="club-exercise-picker">
                <asp:Repeater ID="rptGroups" runat="server" OnItemDataBound="rptGroups_ItemDataBound">
                    <ItemTemplate>
                        <details class="club-exercise-group" <%# If(CBool(Eval("Open")), "open", "") %>>
                            <summary><%#: Eval("Label") %> <span class="small muted"><%#: Eval("CountText") %></span></summary>
                            <asp:CheckBoxList ID="cblExercises" runat="server" RepeatLayout="UnorderedList" CssClass="check-list" />
                        </details>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" Text="Proponer entrenamiento" CssClass="btn btn-accent" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" Visible="false" />
            </div>
        </asp:Panel>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Propuestos</h2>
                    <p><asp:Literal ID="litCount" runat="server" /></p>
                </div>
            </div>

            <asp:Repeater ID="rptWorkouts" runat="server" OnItemCommand="rptWorkouts_ItemCommand">
                <HeaderTemplate><div class="equip-admin-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="equip-admin-row<%# If(CBool(Eval("IsActive")), "", " is-disabled") %>">
                        <div class="equip-admin-copy">
                            <strong><%#: Eval("Title") %> <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsActive")) %>'><span class="tag tag-danger">Inactivo</span></asp:PlaceHolder></strong>
                            <span class="small muted"><%#: Eval("DateText") %> · <%#: Eval("SummaryText") %></span>
                            <span class="small muted"><%#: Eval("DoneText") %></span>
                        </div>
                        <div class="admin-row-actions">
                            <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("ClubWorkoutId") %>' CausesValidation="false" Text="Editar" />
                            <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsActive")), "btn btn-ghost btn-sm btn-danger-ghost", "btn btn-ghost btn-sm") %>' CausesValidation="false"
                                CommandName='<%# If(CBool(Eval("IsActive")), "Deactivate", "Activate") %>' CommandArgument='<%# Eval("ClubWorkoutId") %>'
                                Text='<%# If(CBool(Eval("IsActive")), "Retirar", "Volver a proponer") %>' />
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
            <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
                <p class="muted">Todavía no hay entrenamientos propuestos.</p>
            </asp:Panel>
        </section>
    </div>

</asp:Content>

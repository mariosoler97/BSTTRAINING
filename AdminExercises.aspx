<%@ Page Title="Ejercicios · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminExercises.aspx.vb" Inherits="TESTOPENCLAUDE.AdminExercises" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Ejercicios</h1>
            <p>Catálogo que usa el generador de planes. Añade ejercicios nuevos, corrige los existentes o desactiva los que no quieras que salgan.</p>
        </div>
        <div class="head-actions">
            <asp:Button ID="btnNew" runat="server" Text="+ Nuevo ejercicio" CssClass="btn btn-accent" OnClick="btnNew_Click" CausesValidation="false" />
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminExercises.aspx") %>" aria-current="page">Ejercicios</a>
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

    <asp:Panel ID="pnlForm" runat="server" CssClass="panel admin-form exercise-form" Visible="false" DefaultButton="btnSave">
        <div class="panel-head">
            <div>
                <h2><asp:Literal ID="litFormTitle" runat="server" /></h2>
                <p><asp:Literal ID="litFormNote" runat="server" /></p>
            </div>
        </div>

        <asp:Panel ID="pnlFormMessage" runat="server" Visible="false" CssClass="form-message is-visible is-warning">
            <asp:Literal ID="litFormMessage" runat="server" />
        </asp:Panel>

        <div class="form-row">
            <div class="field">
                <label for="<%= txtName.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="120" />
            </div>
            <div class="field">
                <label for="<%= ddlType.ClientID %>">Tipo *</label>
                <asp:DropDownList ID="ddlType" runat="server" CssClass="form-select" />
            </div>
        </div>

        <div class="field">
            <span class="field-label">Material necesario</span>
            <span class="field-hint">Sin marcar nada es un ejercicio de peso corporal. Si marcas varios, hacen falta todos.</span>
            <asp:CheckBoxList ID="cblEquipment" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" CssClass="chip-checks" />
        </div>

        <div class="form-row form-row-4">
            <div class="field">
                <label for="<%= ddlMetric.ClientID %>">Medida *</label>
                <asp:DropDownList ID="ddlMetric" runat="server" CssClass="form-select js-metric">
                    <asp:ListItem Value="reps" Text="Repeticiones" />
                    <asp:ListItem Value="time" Text="Tiempo" />
                </asp:DropDownList>
            </div>
            <div class="field">
                <label for="<%= txtSets.ClientID %>">Series *</label>
                <asp:TextBox ID="txtSets" runat="server" CssClass="form-control" TextMode="Number" min="1" max="10" step="1" inputmode="numeric" />
            </div>
            <div class="field js-metric-reps">
                <label for="<%= txtReps.ClientID %>">Repeticiones *</label>
                <asp:TextBox ID="txtReps" runat="server" CssClass="form-control" TextMode="Number" min="1" max="200" step="1" inputmode="numeric" />
            </div>
            <div class="field js-metric-time">
                <label for="<%= txtSeconds.ClientID %>">Segundos *</label>
                <asp:TextBox ID="txtSeconds" runat="server" CssClass="form-control" TextMode="Number" min="5" max="1800" step="5" inputmode="numeric" />
            </div>
            <div class="field">
                <label for="<%= txtRest.ClientID %>">Descanso (s) *</label>
                <asp:TextBox ID="txtRest" runat="server" CssClass="form-control" TextMode="Number" min="0" max="60" step="5" inputmode="numeric" />
            </div>
            <div class="field">
                <label for="<%= ddlDifficulty.ClientID %>">Dificultad</label>
                <asp:DropDownList ID="ddlDifficulty" runat="server" CssClass="form-select">
                    <asp:ListItem Value="1" Text="Fácil" />
                    <asp:ListItem Value="2" Text="Media" Selected="True" />
                    <asp:ListItem Value="3" Text="Difícil" />
                </asp:DropDownList>
            </div>
        </div>

        <div class="field">
            <label for="<%= txtInstructions.ClientID %>">Cómo se hace *</label>
            <asp:TextBox ID="txtInstructions" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="1000" />
            <span class="field-hint">Se muestra durante la sesión. Una o dos frases con la clave técnica.</span>
        </div>

        <div class="field">
            <label for="<%= txtMediaUrl.ClientID %>">Vídeo o imagen (opcional)</label>
            <asp:TextBox ID="txtMediaUrl" runat="server" CssClass="form-control" TextMode="Url" MaxLength="400" placeholder="https://…" />
            <span class="field-hint">Enlace a un vídeo (YouTube, Instagram…) o a una imagen o GIF (.gif, .jpg, .png, .webp). Las imágenes se ven en el detalle del día; los vídeos, como enlace.</span>
        </div>

        <label class="switch-row">
            <asp:CheckBox ID="chkActive" runat="server" Checked="true" />
            <span class="switch-copy">
                <strong>Activo</strong>
                <span>Solo los ejercicios activos entran en los planes nuevos.</span>
            </span>
        </label>

        <div class="form-actions">
            <asp:Button ID="btnSave" runat="server" CssClass="btn btn-accent" OnClick="btnSave_Click" />
            <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" />
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlFilters" runat="server" CssClass="admin-toolbar">
        <div class="admin-search">
            <label class="visually-hidden" for="<%= txtSearch.ClientID %>">Buscar ejercicio</label>
            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" MaxLength="100" placeholder="Buscar por nombre" TextMode="Search" data-ex-filter="search" autocomplete="off" />
            <label class="visually-hidden" for="<%= ddlFilterType.ClientID %>">Tipo</label>
            <asp:DropDownList ID="ddlFilterType" runat="server" CssClass="form-select" data-ex-filter="type" />
            <label class="visually-hidden" for="<%= ddlFilterEquipment.ClientID %>">Material</label>
            <asp:DropDownList ID="ddlFilterEquipment" runat="server" CssClass="form-select" data-ex-filter="equipment" />
            <label class="visually-hidden" for="<%= ddlFilterStatus.ClientID %>">Estado</label>
            <asp:DropDownList ID="ddlFilterStatus" runat="server" CssClass="form-select" data-ex-filter="status">
                <asp:ListItem Value="" Text="Todos los estados" />
                <asp:ListItem Value="active" Text="Activos" />
                <asp:ListItem Value="inactive" Text="Inactivos" />
            </asp:DropDownList>
        </div>
        <span class="admin-count small muted" data-ex-count><asp:Literal ID="litCount" runat="server" /></span>
    </asp:Panel>

    <asp:Repeater ID="rptExercises" runat="server" OnItemCommand="rptExercises_ItemCommand">
        <HeaderTemplate><div class="admin-list"></HeaderTemplate>
        <ItemTemplate>
            <article class="admin-row exercise-admin-row<%# If(CBool(Eval("IsActive")), "", " is-disabled") %>" data-ex-row="<%# Eval("ExerciseId") %>"
                data-name="<%#: Eval("Name") %>" data-type="<%#: TypeKey(Container.DataItem) %>" data-mask="<%# Eval("EquipmentMask") %>">
                <div class="admin-row-id">
                    <strong>
                        <%#: Eval("Name") %>
                        <span class="tag tag-danger" data-ex-inactive-tag<%# If(CBool(Eval("IsActive")), " hidden", "") %>>Inactivo</span>
                    </strong>
                    <span class="small muted"><%#: Eval("TypeLabel") %> · <%#: Eval("EquipmentText") %> · <%#: Eval("Prescription") %></span>
                    <span class="small muted"><%#: Eval("OriginText") %> · <%#: Eval("UsageText") %></span>
                </div>
                <div class="admin-row-actions">
                    <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("ExerciseId") %>' CausesValidation="false" Text="Editar" />
                    <button type="button" class="btn btn-ghost btn-sm<%# If(CBool(Eval("IsActive")), " btn-danger-ghost", "") %>" data-ex-toggle
                        data-id="<%# Eval("ExerciseId") %>" data-active="<%# If(CBool(Eval("IsActive")), "1", "0") %>"><%# If(CBool(Eval("IsActive")), "Desactivar", "Activar") %></button>
                    <button type="button" class="btn btn-ghost btn-sm btn-danger-ghost" data-ex-delete data-id="<%# Eval("ExerciseId") %>"
                        data-name="<%#: Eval("Name") %>" data-used="<%# Eval("TimesUsed") %>">Eliminar</button>
                </div>
            </article>
        </ItemTemplate>
        <FooterTemplate></div></FooterTemplate>
    </asp:Repeater>

    <div class="empty-state" data-ex-empty hidden>
        <h2>Ningún ejercicio coincide</h2>
        <p>Cambia la búsqueda o los filtros.</p>
    </div>

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
        <div class="empty-state">
            <h2>Todavía no hay ejercicios</h2>
            <p>Crea el primero con «Nuevo ejercicio».</p>
        </div>
    </asp:Panel>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/admin-exercises.js") %>"></script>
    <script>
        (function () {
            var metric = document.querySelector('.js-metric');
            if (!metric) return;
            function sync() {
                var timed = metric.value === 'time';
                document.querySelectorAll('.js-metric-reps').forEach(function (el) { el.hidden = timed; });
                document.querySelectorAll('.js-metric-time').forEach(function (el) { el.hidden = !timed; });
            }
            metric.addEventListener('change', sync);
            sync();
        })();
    </script>

</asp:Content>

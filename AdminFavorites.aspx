<%@ Page Title="Favoritos · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminFavorites.aspx.vb" Inherits="TESTOPENCLAUDE.AdminFavorites" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Administración</span>
            <h1>Bloques favoritos</h1>
            <p>Los bloques que has guardado con la estrella y los que crees aquí. Cambia su nombre, su material o sus ejercicios, o quítalos. Solo los ves tú, y los entrenamientos que ya los llevan no cambian.</p>
        </div>
        <div class="head-actions">
            <button type="button" class="btn btn-accent" data-fav-new>+ Nuevo favorito</button>
        </div>
    </div>

    <nav class="admin-tabs" aria-label="Secciones de administración">
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminUsers.aspx") %>">Usuarios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminExercises.aspx") %>">Ejercicios</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEquipment.aspx") %>">Material</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminClubWorkouts.aspx") %>">Entrenos del club</a>
        <a class="admin-tab is-active" href="<%: ResolveUrl("~/AdminFavorites.aspx") %>" aria-current="page">Favoritos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminChallenges.aspx") %>">Retos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminAnnouncements.aspx") %>">Avisos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminEvents.aspx") %>">Eventos</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminErrors.aspx") %>">Errores</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/AdminApi.aspx") %>">API</a>
        <a class="admin-tab admin-tab-food" href="<%: ResolveUrl("~/Food/Default.aspx") %>"><img src="<%: ResolveUrl("~/Content/Images/icon-food-64.png") %>" alt="" width="18" height="18" /> MA'S FOOD TRACKER</a>
        <a class="admin-tab" href="<%: ResolveUrl("~/Stats.aspx") %>">Estadísticas</a>
    </nav>

    <%-- La lista y la ventana de editar son las de «Añadir bloque» (day-edit.js, PageMethods de Day.aspx). --%>
    <section class="panel fav-manage" data-fav-manage data-equipment="<%: EquipmentJson %>" aria-label="Tus bloques favoritos">
        <label class="visually-hidden" for="favManageSearch">Buscar favorito</label>
        <input type="search" id="favManageSearch" class="form-control ex-add-search" placeholder="Nombre, material o ejercicio" autocomplete="off" data-fav-search hidden />
        <p class="swap-state" data-fav-state aria-live="polite"></p>
        <ul class="fav-list" data-fav-list></ul>
    </section>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-edit.js") %>"></script>

</asp:Content>

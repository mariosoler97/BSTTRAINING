<%@ Page Title="Favoritos · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminFavorites.aspx.vb" Inherits="TESTOPENCLAUDE.AdminFavorites" %>
<%@ Register TagPrefix="bst" TagName="AdminMenu" Src="~/Controls/AdminMenu.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1 class="visually-hidden">Bloques favoritos</h1>

    <bst:AdminMenu ID="ucAdminMenu" runat="server" />

    <%-- La lista y la ventana de editar son las de «Añadir bloque» (day-edit.js, PageMethods de Day.aspx). --%>
    <section class="panel fav-manage" data-fav-manage data-equipment="<%: EquipmentJson %>" aria-label="Tus bloques favoritos">
        <div class="fav-manage-bar">
            <label class="visually-hidden" for="favManageSearch">Buscar favorito</label>
            <input type="search" id="favManageSearch" class="form-control ex-add-search" placeholder="Nombre, material o ejercicio" autocomplete="off" data-fav-search />
            <button type="button" class="btn btn-accent fav-new" data-fav-new aria-label="Nuevo favorito" title="Nuevo favorito">
                <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg>
            </button>
        </div>
        <p class="swap-state" data-fav-state aria-live="polite"></p>
        <ul class="fav-list" data-fav-list></ul>
    </section>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-edit.js") %>"></script>

</asp:Content>

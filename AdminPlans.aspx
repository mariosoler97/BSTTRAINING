<%@ Page Title="Planes · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminPlans.aspx.vb" Inherits="TESTOPENCLAUDE.AdminPlans" %>
<%@ Register TagPrefix="bst" TagName="AdminMenu" Src="~/Controls/AdminMenu.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1 class="visually-hidden">Planes por defecto</h1>

    <bst:AdminMenu ID="ucAdminMenu" runat="server" />

    <%-- Lista y editor: Scripts/admin-plans.js con los PageMethods de esta página. --%>
    <div class="fav-tabs fav-sections" role="group" aria-label="Qué planes ver">
        <button type="button" class="fav-tab" data-plan-kind="session" aria-pressed="true">Semana</button>
        <button type="button" class="fav-tab" data-plan-kind="guest" aria-pressed="false">De prueba</button>
    </div>

    <section class="panel plan-manage" data-plan-manage aria-label="Planes por defecto">
        <p class="plan-intro" data-plan-intro></p>
        <p class="swap-state" data-plan-state aria-live="polite">Cargando planes…</p>
        <div data-plan-list></div>
    </section>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/admin-plans.js") %>"></script>

</asp:Content>

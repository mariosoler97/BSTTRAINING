<%@ Page Title="Colección de gatos" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Cats.aspx.vb" Inherits="TESTOPENCLAUDE.FoodCatsPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-cats" data-ft-cats data-unlocked="<%= UnlockedCount %>">
    <div class="ft-daybar">
        <a class="ft-round-btn" href="<%: ResolveUrl("~/Food/Calendar.aspx") %>" aria-label="Volver al calendario"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5"></path></svg></a>
        <div class="ft-daybar-title"><strong>Colección de gatos</strong><span><%: UnlockedCount %> de <%: Cats.Count %> conseguidos</span></div>
        <span class="ft-round-btn is-disabled"></span>
    </div>

    <div class="ft-cats-progress ft-card">
        <div class="ft-bar"><span style="width:<%= CInt(Math.Round(UnlockedCount * 100.0 / Math.Max(1, Cats.Count))) %>%"></span></div>
        <p class="ft-hint">Se consiguen apuntando lo que comes, surfeando y entrenando con BST Training. Los que faltan salen en sombra con lo que te queda.</p>
    </div>

    <% For Each group In TESTOPENCLAUDE.FoodCats.Groups %>
    <% Dim groupCats = Cats.Where(Function(c) c.Group = group).ToList() %>
    <h2 class="ft-cat-group"><%: TESTOPENCLAUDE.FoodCats.GroupTitle(group) %> <span><%: groupCats.Where(Function(c) c.Unlocked).Count() %> / <%: groupCats.Count %></span></h2>
    <ul class="ft-cat-grid">
        <% For Each cat In groupCats %>
        <li class="ft-cat-card<%= If(cat.Unlocked, " is-unlocked", " is-locked") %>">
            <span class="ft-cat-pic">
                <img src="<%: TESTOPENCLAUDE.AppAssets.Url(cat.Image) %>" alt="" width="96" height="96" loading="lazy" />
                <span class="ft-cat-badge" aria-hidden="true"><%: If(cat.Unlocked, cat.Badge, "?") %></span>
            </span>
            <strong><%: cat.Name %></strong>
            <span class="ft-cat-desc"><%: cat.Description %></span>
            <% If cat.Unlocked Then %>
            <span class="ft-cat-state">¡Conseguido!</span>
            <% Else %>
            <span class="ft-bar" role="img" aria-label="<%: cat.ProgressText %>"><span style="width:<%= cat.Percent %>%"></span></span>
            <span class="ft-cat-state"><%: cat.ProgressText %></span>
            <% End If %>
        </li>
        <% Next %>
    </ul>
    <% Next %>
</div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="PageScripts" runat="server">
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-cats.js") %>"></script>
</asp:Content>

<%@ Page Title="Ajustes" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Settings.aspx.vb" Inherits="TESTOPENCLAUDE.FoodSettingsPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-settings">
    <div class="ft-page-head">
        <h1>Ajustes</h1>
    </div>

    <%-- Aspecto: se guarda en este dispositivo (ft_theme y ft_motion, Scripts/food-app.js). --%>
    <section class="ft-card" aria-labelledby="ftLookTitle">
        <h2 id="ftLookTitle">Aspecto</h2>
        <div class="ft-segment has-three" role="group" aria-label="Tema">
            <button type="button" class="ft-segment-btn" data-ft-theme-set="auto" aria-pressed="false">Automático</button>
            <button type="button" class="ft-segment-btn" data-ft-theme-set="light" aria-pressed="false">Claro</button>
            <button type="button" class="ft-segment-btn" data-ft-theme-set="dark" aria-pressed="false">Oscuro</button>
        </div>
        <p class="ft-hint">«Automático» sigue el tema de tu dispositivo.</p>
        <label class="ft-switch">
            <input type="checkbox" data-ft-motion />
            <span><strong>Animaciones</strong><br />Los gatos se mueven.</span>
        </label>
    </section>

    <section class="ft-card ft-install-card" data-ft-install hidden aria-labelledby="ftInstallTitle">
        <h2 id="ftInstallTitle">Instalar la app</h2>
        <p class="ft-hint" data-ft-install-ios hidden>En iPhone: pulsa <strong>Compartir</strong> y luego <strong>«Añadir a pantalla de inicio»</strong> para tenerla como app.</p>
        <button type="button" class="ft-btn ft-btn-soft ft-btn-block" data-ft-install-button hidden>Instalar la app</button>
    </section>

    <section class="ft-card ft-account" aria-labelledby="ftAccountTitle">
        <div>
            <h2 id="ftAccountTitle">Tu cuenta</h2>
            <p class="ft-hint"><%: FoodMasterPage.UserName %></p>
        </div>
        <asp:Button ID="btnLogout" runat="server" Text="Cerrar sesión" CssClass="ft-btn ft-btn-soft" CausesValidation="false" UseSubmitBehavior="false" OnClick="btnLogout_Click" />
    </section>

    <section class="ft-card" aria-labelledby="ftAboutTitle">
        <h2 id="ftAboutTitle">Sobre los datos</h2>
        <p class="ft-hint">Los productos salen de <a href="https://world.openfoodfacts.org" target="_blank" rel="noopener">Open Food Facts</a> (licencia ODbL) y sus valores son orientativos. Los logotipos son marcas de sus titulares y solo identifican el producto.</p>
        <% If FoodMasterPage.CatalogStatus.Length > 0 Then %><p class="ft-hint"><%: FoodMasterPage.CatalogStatus %></p><% End If %>
        <p class="ft-hint"><%: TESTOPENCLAUDE.FoodAccess.AppName %> · BST Training v<%: TESTOPENCLAUDE.AppVersion.Display %></p>
    </section>
</div>
</asp:Content>

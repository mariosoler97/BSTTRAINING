<%@ Page Title="Objetivos" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Goals.aspx.vb" Inherits="TESTOPENCLAUDE.FoodGoalsPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-goals" data-ft-goals data-bmr="<%: If(HasProfileData, BmrText, "") %>">
    <div class="ft-page-head">
        <h1>Tu objetivo</h1>
        <p>Calorías que quieres comer cada día y cómo repartirlas entre proteínas, hidratos y grasas.</p>
    </div>

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="ft-message" role="status">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <asp:Panel runat="server" CssClass="ft-card ft-goal-card" DefaultButton="btnSave">
        <label class="ft-field ft-kcal-field">
            <span>Calorías al día</span>
            <span class="ft-input-unit">
                <asp:TextBox ID="txtKcal" runat="server" TextMode="Number" min="1000" max="6000" step="10" inputmode="numeric" data-ft-goal-kcal="" />
                <em>kcal</em>
            </span>
        </label>

        <h2 class="ft-subtitle">Reparto de macros</h2>
        <div class="ft-presets" role="group" aria-label="Repartos habituales">
            <button type="button" class="ft-chip" data-ft-preset="25,50,25">Equilibrado</button>
            <button type="button" class="ft-chip" data-ft-preset="30,40,30">Más proteína</button>
            <button type="button" class="ft-chip" data-ft-preset="35,35,30">Alto en proteína</button>
            <button type="button" class="ft-chip" data-ft-preset="30,25,45">Bajo en hidratos</button>
        </div>
        <div class="ft-macro-inputs">
            <label class="ft-field is-p"><span>Proteínas</span><span class="ft-input-unit"><asp:TextBox ID="txtProtein" runat="server" TextMode="Number" min="5" max="70" inputmode="numeric" data-ft-goal-pct="p" /><em>%</em></span><small data-ft-goal-grams="p"></small></label>
            <label class="ft-field is-c"><span>Hidratos</span><span class="ft-input-unit"><asp:TextBox ID="txtCarbs" runat="server" TextMode="Number" min="5" max="80" inputmode="numeric" data-ft-goal-pct="c" /><em>%</em></span><small data-ft-goal-grams="c"></small></label>
            <label class="ft-field is-f"><span>Grasas</span><span class="ft-input-unit"><asp:TextBox ID="txtFat" runat="server" TextMode="Number" min="5" max="70" inputmode="numeric" data-ft-goal-pct="f" /><em>%</em></span><small data-ft-goal-grams="f"></small></label>
        </div>
        <div class="ft-split" aria-hidden="true"><span class="is-p" data-ft-split="p"></span><span class="is-c" data-ft-split="c"></span><span class="is-f" data-ft-split="f"></span></div>
        <p class="ft-status" data-ft-goal-sum></p>

        <label class="ft-switch">
            <asp:CheckBox ID="chkSubtract" runat="server" />
            <span><strong>Sumar el ejercicio de BST Training</strong><br />Las calorías de tus entrenamientos y del surf se añaden a lo que puedes comer ese día (comida − ejercicio).</span>
        </label>

        <asp:Button ID="btnSave" runat="server" Text="Guardar objetivo" CssClass="ft-btn ft-btn-primary ft-btn-block" OnClick="btnSave_Click" />
    </asp:Panel>

    <section class="ft-card ft-calculator" aria-labelledby="ftCalcTitle">
        <h2 id="ftCalcTitle">Calcúlalo con tu perfil</h2>
        <% If HasProfileData Then %>
        <p class="ft-status">Con tus datos (<%: ProfileSummary %>). El ejercicio no cuenta aquí: se suma cada día desde BST Training. <a href="<%: ResolveUrl("~/Food/Weight.aspx") %>">Apunta tu peso</a> y se actualiza solo.</p>
        <label class="ft-field"><span>Tu día a día</span>
            <select data-ft-calc-activity>
                <% For Each item In TESTOPENCLAUDE.FoodGoalCalculator.Activities %>
                <option value="<%: Inv(item.Value.Item2) %>"<%= If(item.Key = TESTOPENCLAUDE.FoodGoalCalculator.DefaultActivity, " selected", "") %>><%: item.Value.Item1 %></option>
                <% Next %>
            </select>
        </label>
        <label class="ft-field"><span>Quieres…</span>
            <select data-ft-calc-plan>
                <% For Each item In TESTOPENCLAUDE.FoodGoalCalculator.Plans %>
                <option value="<%: item.Value.Item2 %>"<%= If(item.Key = TESTOPENCLAUDE.FoodGoalCalculator.DefaultPlan, " selected", "") %>><%: item.Value.Item1 %></option>
                <% Next %>
            </select>
        </label>
        <div class="ft-calc-result">
            <strong data-ft-calc-result>—</strong><span>kcal al día</span>
            <button type="button" class="ft-btn ft-btn-soft" data-ft-calc-use>Usar este objetivo</button>
        </div>
        <p class="ft-hint">Estimación orientativa (fórmula de Mifflin-St Jeor). Si tienes una pauta de un profesional, usa la suya.</p>
        <% Else %>
        <p class="ft-empty">Para calcularlo necesitamos tu peso, tu altura y tu fecha de nacimiento. <a href="<%: ResolveUrl("~/Profile.aspx") %>">Complétalos en tu perfil</a>.</p>
        <% End If %>
    </section>
</div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="PageScripts" runat="server">
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-goals.js") %>"></script>
</asp:Content>

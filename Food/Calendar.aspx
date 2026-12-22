<%@ Page Title="Calendario" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Calendar.aspx.vb" Inherits="TESTOPENCLAUDE.FoodCalendarPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-calendar">
    <div class="ft-daybar">
        <% If MonthUrl(-1).Length > 0 Then %><a class="ft-round-btn" href="<%: MonthUrl(-1) %>" aria-label="Mes anterior"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5"></path></svg></a><% Else %><span class="ft-round-btn is-disabled"></span><% End If %>
        <div class="ft-daybar-title"><strong><%: MonthTitle %></strong><span><%: If(LoggedDays = 1, "1 día apuntado", LoggedDays.ToString() & " días apuntados") %></span></div>
        <% If MonthUrl(1).Length > 0 Then %><a class="ft-round-btn" href="<%: MonthUrl(1) %>" aria-label="Mes siguiente"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9.5 5.5 16 12l-6.5 6.5"></path></svg></a><% Else %><span class="ft-round-btn is-disabled"></span><% End If %>
    </div>

    <%-- Resumen de la semana (0.107): un gato según cómo ha ido y la comparación con la anterior. --%>
    <section class="ft-card ft-week is-<%: ThisWeek.Mood %>" aria-label="Esta semana">
        <div class="ft-week-head">
            <img class="ft-week-cat" src="<%: WeekCatUrl(ThisWeek) %>" alt="" width="84" height="84" />
            <div class="ft-week-text">
                <h2>Esta semana</h2>
                <span class="ft-week-range"><%: ThisWeekTitle %></span>
                <strong><%: WeekHeadline(ThisWeek) %></strong>
            </div>
        </div>
        <% If ThisWeek.LoggedDays > 0 Then %>
        <div class="ft-stat-grid has-four">
            <div><strong><%: Kcal(ThisWeek.AverageKcal) %></strong><span>kcal al día</span></div>
            <div><strong><%: ThisWeek.DaysOnTarget %> / <%: ThisWeek.LoggedDays %></strong><span>en tu objetivo</span></div>
            <div><strong><%: ThisWeek.CheatDays %></strong><span><%: If(ThisWeek.CheatDays = 1, "cheat day", "cheat days") %></span></div>
            <div><strong><%: Kcal(ThisWeek.ExerciseKcal) %></strong><span>kcal de ejercicio</span></div>
        </div>
        <% If ThisWeek.MacroDays > 0 Then %>
        <div class="ft-amount-macros">
            <div class="is-p"><strong><%: Macro(ThisWeek.AverageProtein) %> g</strong><span>Proteínas/día</span></div>
            <div class="is-c"><strong><%: Macro(ThisWeek.AverageCarbs) %> g</strong><span>Hidratos/día</span></div>
            <div class="is-f"><strong><%: Macro(ThisWeek.AverageFat) %> g</strong><span>Grasas/día</span></div>
        </div>
        <% End If %>
        <% End If %>
        <p class="ft-week-prev"><span>La semana pasada:</span> <%: WeekLine(LastWeek) %></p>
    </section>

    <%-- El mes, justo debajo de la semana (0.131.2); en el ordenador, a la derecha. --%>
    <div class="ft-calendar-main">
    <section class="ft-card ft-cal" aria-label="Calendario de comidas">
        <div class="ft-cal-head" aria-hidden="true"><span>L</span><span>M</span><span>X</span><span>J</span><span>V</span><span>S</span><span>D</span></div>
        <div class="ft-cal-grid">
            <% For Each cell In Cells %>
            <% Dim url = DayUrl(cell) %>
            <% If url.Length > 0 Then %><a class="<%: CellCss(cell) %>" href="<%: url %>" aria-label="<%: CellLabel(cell) %>"><% Else %><span class="<%: CellCss(cell) %>"><% End If %>
                <span class="ft-cal-num"><%: cell.CellDate.Day %></span>
                <% If cell.IsCheat Then %><img class="ft-cal-cheat" src="<%: CheatCatUrl %>" alt="" width="26" height="26" /><% Else %><span class="ft-cal-ring" style="--fill:<%= Fill(cell) %>" aria-hidden="true"></span><% End If %>
                <% If cell.HasEntries Then %><span class="ft-cal-kcal"><%: Kcal(cell.Kcal) %></span><% End If %>
                <% If cell.ExerciseKcal > 0 Then %><span class="ft-cal-ex" aria-hidden="true">+<%: Kcal(cell.ExerciseKcal) %></span><% End If %>
            <% If url.Length > 0 Then %></a><% Else %></span><% End If %>
            <% Next %>
        </div>
        <ul class="ft-legend">
            <li><span class="ft-dot is-ok"></span>En tu objetivo</li>
            <li><span class="ft-dot is-high"></span>Por encima</li>
            <li><span class="ft-dot is-low"></span>Muy por debajo</li>
            <li><span class="ft-legend-ex">+kcal</span>Ejercicio de BST Training</li>
            <li><img class="ft-legend-cheat" src="<%: CheatCatUrl %>" alt="" width="16" height="16" />Cheat day (cuenta como <%: Kcal(TESTOPENCLAUDE.FoodService.CheatDayKcal) %> kcal)</li>
        </ul>
    </section>

    <section class="ft-card ft-month-stats" aria-label="Medias del mes">
        <h2>Este mes</h2>
        <% If LoggedDays = 0 Then %>
        <p class="ft-empty">Aún no hay comidas apuntadas este mes.</p>
        <% Else %>
        <div class="ft-stat-grid<%= If(CheatDayCount > 0, " has-four", "") %>">
            <div><strong><%: Kcal(AverageKcal) %></strong><span>kcal al día</span></div>
            <div><strong><%: DaysOnTarget %> / <%: LoggedDays %></strong><span>en tu objetivo</span></div>
            <% If CheatDayCount > 0 Then %><div><strong><%: CheatDayCount %></strong><span><%: If(CheatDayCount = 1, "cheat day", "cheat days") %></span></div><% End If %>
            <div><strong><%: Kcal(TotalExerciseKcal) %></strong><span>kcal de ejercicio</span></div>
        </div>
        <% If MacroDayCount > 0 Then %>
        <div class="ft-amount-macros">
            <div class="is-p"><strong><%: Macro(AverageProtein) %> g</strong><span>Proteínas/día</span></div>
            <div class="is-c"><strong><%: Macro(AverageCarbs) %> g</strong><span>Hidratos/día</span></div>
            <div class="is-f"><strong><%: Macro(AverageFat) %> g</strong><span>Grasas/día</span></div>
        </div>
        <% End If %>
        <% End If %>
    </section>
    </div>

    <% If WeekTips.Count > 0 Then %>
    <%-- Consejos (0.127): lo que más ha fallado y una idea con lo que ya sueles comer. --%>
    <section class="ft-card ft-tips" aria-labelledby="ftTipsTitle">
        <h2 id="ftTipsTitle"><%: WeekTipsTitle %></h2>
        <ul class="ft-tips-list">
            <% For Each tip In WeekTips %>
            <li class="ft-tip is-<%: tip.Kind %>"><span class="ft-tip-icon" aria-hidden="true"><%: tip.Icon %></span><span><%: tip.Text %><% If tip.Idea <> "" Then %> <em><%: tip.Idea %></em><% End If %></span></li>
            <% Next %>
        </ul>
    </section>
    <% End If %>

    <%-- Peso (0.128): la última pesada y cómo ha cambiado en un mes; abre Food/Weight.aspx. --%>
    <a class="ft-card ft-cats-card ft-weight-card" href="<%: ResolveUrl("~/Food/Weight.aspx") %>">
        <span class="ft-weight-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M5 4h14l-1.5 16h-11z"></path><path d="M9 9a3 3 0 0 1 6 0"></path><path d="M12 9l1.5-2"></path></svg></span>
        <span class="ft-cats-text">
            <strong>Peso</strong>
            <span><%: WeightLine %></span>
        </span>
        <svg class="ft-cats-go" viewBox="0 0 24 24" aria-hidden="true"><path d="M9.5 5.5 16 12l-6.5 6.5"></path></svg>
    </a>

    <%-- Colección de gatos (0.113): cuántos llevas y los últimos conseguidos; «¡Nuevo!» lo pone Scripts/food-cats.js. --%>
    <a class="ft-card ft-cats-card" href="<%: ResolveUrl("~/Food/Cats.aspx") %>" data-ft-cats-card data-unlocked="<%= TESTOPENCLAUDE.FoodCats.Score(AllCats) %>">
        <span class="ft-cats-thumbs" aria-hidden="true">
            <% For Each cat In CatsPreview %><img class="<%= If(cat.Unlocked, "", "is-locked") %>" src="<%: TESTOPENCLAUDE.AppAssets.Url(cat.Image) %>" alt="" width="40" height="40" /><% Next %>
        </span>
        <span class="ft-cats-text">
            <strong>Colección de gatos <em class="ft-cats-new" data-ft-cats-new hidden>¡Nuevo!</em></strong>
            <span><%: CatsUnlocked.Count %> de <%: AllCats.Count %> conseguidos</span>
        </span>
        <svg class="ft-cats-go" viewBox="0 0 24 24" aria-hidden="true"><path d="M9.5 5.5 16 12l-6.5 6.5"></path></svg>
    </a>

</div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="PageScripts" runat="server">
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-cats.js") %>"></script>
</asp:Content>

<%@ Page Title="Calendario" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Calendar.aspx.vb" Inherits="TESTOPENCLAUDE.FoodCalendarPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-calendar">
    <div class="ft-daybar">
        <% If MonthUrl(-1).Length > 0 Then %><a class="ft-round-btn" href="<%: MonthUrl(-1) %>" aria-label="Mes anterior"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5"></path></svg></a><% Else %><span class="ft-round-btn is-disabled"></span><% End If %>
        <div class="ft-daybar-title"><strong><%: MonthTitle %></strong><span><%: If(LoggedDays = 1, "1 día apuntado", LoggedDays.ToString() & " días apuntados") %></span></div>
        <% If MonthUrl(1).Length > 0 Then %><a class="ft-round-btn" href="<%: MonthUrl(1) %>" aria-label="Mes siguiente"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9.5 5.5 16 12l-6.5 6.5"></path></svg></a><% Else %><span class="ft-round-btn is-disabled"></span><% End If %>
    </div>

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
            <div><strong><%: Kcal(AverageKcal) %></strong><span>kcal de media al día</span></div>
            <div><strong><%: DaysOnTarget %> / <%: LoggedDays %></strong><span>días en tu objetivo</span></div>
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
</asp:Content>

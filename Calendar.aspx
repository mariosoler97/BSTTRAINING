<%@ Page Title="Calendario" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Calendar.aspx.vb" Inherits="TESTOPENCLAUDE.Calendar" %>
<%@ Register TagPrefix="bst" TagName="AddWorkoutDialog" Src="~/Controls/AddWorkoutDialog.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="visually-hidden">Calendario de entrenamientos</h1>

    <div class="cal-toolbar">
        <nav class="cal-tabs" aria-label="Apartados del calendario">
            <a class="cal-tab is-active" href="<%: ResolveUrl("~/Calendar.aspx") %>" aria-current="page">Entrenamientos</a>
            <a class="cal-tab" href="<%: ResolveUrl("~/Surf.aspx") %>">Surf</a>
        </nav>
        <div class="cal-toolbar-actions">
            <button type="button" class="btn btn-ghost btn-sm cal-move-btn" data-cal-move-mode aria-pressed="false" title="Toca un entrenamiento y después el día nuevo. En el ordenador también puedes arrastrarlo.">Mover</button>
            <a class="btn btn-ghost btn-sm cal-toolbar-btn" href="<%: ResolveUrl("~/Calendar.aspx") %>">Hoy</a>
        </div>
    </div>

    <section class="calendar-shell">
        <div class="calendar-head">
            <div>
                <h2><asp:Literal ID="litMonthTitle" runat="server" /></h2>
                <p class="small muted" style="margin:4px 0 0;"><asp:Literal ID="litMonthSummary" runat="server" /></p>
            </div>
            <div class="calendar-nav">
                <asp:HyperLink ID="lnkPrevMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="←" ToolTip="Mes anterior" aria-label="Mes anterior" />
                <asp:HyperLink ID="lnkNextMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="→" ToolTip="Mes siguiente" aria-label="Mes siguiente" />
            </div>
        </div>

        <div class="cal-move-banner" data-cal-move-banner hidden role="status">
            <span data-cal-move-text>Toca el entrenamiento que quieres mover.</span>
            <button type="button" class="link-btn" data-cal-move-cancel>Cancelar</button>
        </div>

        <div class="calendar-grid" data-cal-grid>
            <div class="cal-dow">Lun</div>
            <div class="cal-dow">Mar</div>
            <div class="cal-dow">Mié</div>
            <div class="cal-dow">Jue</div>
            <div class="cal-dow">Vie</div>
            <div class="cal-dow">Sáb</div>
            <div class="cal-dow">Dom</div>

            <asp:Repeater ID="rptCells" runat="server">
                <ItemTemplate>
                    <div class="<%#: Eval("CssClass") %>"<%# If(CBool(Eval("IsBlank")), "", " data-cal-date=""" & CStr(Eval("DateParam")) & """") %>>
                        <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsBlank")) %>'>
                            <span class="cal-day"><%# Eval("DayNumber") %></span>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasEvent")) %>'>
                                <span class="cal-club-event <%#: Eval("EventCss") %>" title="<%#: Eval("EventText") %>"><%#: Eval("EventText") %></span>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasTraining")) %>'>
                                <span class="cal-events">
                                <asp:Repeater runat="server" DataSource='<%# Eval("Workouts") %>'>
                                    <ItemTemplate>
                                        <a class="cal-event cal-event-icon<%# If(CBool(Eval("IsSuspended")) AndAlso Not CBool(Eval("IsCompleted")), " is-suspended", "") %><%# If(CBool(Eval("IsCompleted")), " is-done", "") %>" href="<%# Eval("DayUrl") %>"<%# If(CBool(Eval("IsCompleted")), " data-day-summary=""" & CStr(Eval("TrainingDayId")) & """", "") %> title="<%#: Eval("Title") & " · " & Eval("StatusLabel") %>" aria-label="<%#: Eval("Title") & " (" & Eval("StatusLabel") & ")" %>" data-day-title="<%#: Eval("Title") %>" data-day-date="<%#: Eval("TrainingDateParam") %>"<%# If(CBool(Eval("CanReschedule")), " draggable=""true"" data-cal-day=""" & CStr(Eval("TrainingDayId")) & """", "") %>><svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11"></path></svg></a>
                                    </ItemTemplate>
                                </asp:Repeater>
                                </span>
                                <span class="cal-status"><%#: Eval("StatusText") %></span>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsRestDay")) %>'>
                                <span class="cal-status">Descanso</span>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("CanAdd")) %>'>
                                <button type="button" class="cal-add" data-cal-add="<%#: Eval("DateParam") %>" title="Añadir un entrenamiento este día" aria-label="Añadir un entrenamiento el día <%# Eval("DayNumber") %>">
                                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg>
                                </button>
                            </asp:PlaceHolder>
                        </asp:PlaceHolder>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <%-- 0.99: el resumen de un entrenamiento hecho ([data-day-summary-dialog]) lo crea Scripts/calendar-day.js (0.103). --%>

        <bst:AddWorkoutDialog ID="ucAddWorkout" runat="server" />

        <div class="calendar-legend">
            <span class="legend-item"><span class="legend-dot"></span> Completado</span>
            <span class="legend-item"><span class="legend-dot planned"></span> Planificado</span>
            <span class="legend-item"><span class="legend-dot today"></span> Hoy</span>
            <span class="legend-item"><span class="legend-dot club"></span> Evento del club</span>
            <span class="legend-item"><span class="legend-dot suspended"></span> Suspendido</span>
        </div>
    </section>

    <section class="panel" id="historial" style="margin-top:22px;">
        <div class="panel-head">
            <div>
                <h2>Historial de sesiones</h2>
                <p>Tus últimos entrenamientos completados. Las calorías son una estimación según tu peso y el tipo de sesión.</p>
                <asp:PlaceHolder ID="phWeightHint" runat="server" Visible="false">
                    <p class="kcal-hint">Sin peso en tu perfil se calcula con 70 kg. <a href="<%: ResolveUrl("~/Profile.aspx") %>">Añadir mi peso</a></p>
                </asp:PlaceHolder>
            </div>
        </div>

        <asp:Repeater ID="rptHistory" runat="server">
            <HeaderTemplate><div class="history-list"></HeaderTemplate>
            <ItemTemplate>
                <a class="history-row" href="<%# Eval("DayUrl") %>" data-day-summary="<%# Eval("TrainingDayId") %>">
                    <span class="history-date">
                        <span class="num"><%# Eval("DateNumber") %></span>
                        <%#: Eval("MonthShort") %>
                    </span>
                    <span class="history-main">
                        <h3><%#: Eval("Title") %></h3>
                        <p><span class="history-focus"><%#: Eval("Focus") %> · </span><%#: Eval("DurationText") %> · <%#: Eval("SetsText") %><%# If(CBool(Eval("HasCalories")), " · <span class=""kcal-text"">" & HttpUtility.HtmlEncode(CStr(Eval("CaloriesText"))) & "</span>", "") %></p>
                        <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasEffort")) OrElse CBool(Eval("HasNotes")) %>'>
                            <p class="history-feedback">
                                <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasEffort")) %>'><span class="effort-pill <%#: Eval("EffortCss") %>"><span class="history-effort-word">Esfuerzo </span><%# Eval("Effort") %>/10</span></asp:PlaceHolder>
                                <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasNotes")) %>'><span class="history-note">«<%#: Eval("Notes") %>»</span></asp:PlaceHolder>
                            </p>
                        </asp:PlaceHolder>
                    </span>
                    <span class="history-meta small muted"><%#: Eval("CompletedTimeText") %></span>
                    <span class="history-status">Completado</span>
                </a>
            </ItemTemplate>
            <FooterTemplate></div></FooterTemplate>
        </asp:Repeater>

        <asp:Panel ID="pnlNoHistory" runat="server" Visible="false">
            <div class="empty-state">
                <div class="empty-icon">
                    <svg viewBox="0 0 24 24" width="30" height="30" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="8.5"></circle><path d="M12 7.5V12l3 2"></path></svg>
                </div>
                <h2>Todavía no hay sesiones completadas</h2>
                <p>Cuando termines un entrenamiento, quedará registrado aquí y en el día correspondiente del calendario.</p>
                <a class="btn btn-accent" href="<%: ResolveUrl("~/Week.aspx") %>">Ir a mi semana</a>
            </div>
        </asp:Panel>
    </section>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-actions.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/calendar-day.js") %>"></script>

</asp:Content>

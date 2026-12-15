<%@ Page Title="Calendario" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Calendar.aspx.vb" Inherits="TESTOPENCLAUDE.Calendar" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Historial</span>
            <h1>Calendario</h1>
            <p>Todo lo que has entrenado, lo que tienes planificado y los días de descanso. Tu progreso, de un vistazo.</p>
        </div>
        <div class="head-actions">
            <a class="btn btn-ghost" href="<%: ResolveUrl("~/Calendar.aspx") %>">Hoy</a>
            <a class="btn btn-accent" href="<%: ResolveUrl("~/CreatePlan.aspx") %>">Nueva semana</a>
        </div>
    </div>

    <section class="calendar-shell">
        <div class="calendar-head">
            <div>
                <h2><asp:Literal ID="litMonthTitle" runat="server" /></h2>
                <p class="small muted" style="margin:4px 0 0;"><asp:Literal ID="litMonthSummary" runat="server" /></p>
            </div>
            <div class="calendar-nav">
                <button type="button" class="btn btn-ghost btn-sm cal-move-btn" data-cal-move-mode aria-pressed="false" title="Toca un entrenamiento y después el día nuevo. En el ordenador también puedes arrastrarlo.">Mover</button>
                <asp:HyperLink ID="lnkPrevMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="←" ToolTip="Mes anterior" />
                <asp:HyperLink ID="lnkNextMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="→" ToolTip="Mes siguiente" />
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
                                <asp:Repeater runat="server" DataSource='<%# Eval("Workouts") %>'>
                                    <ItemTemplate>
                                        <a class="cal-event<%# If(CBool(Eval("IsSuspended")) AndAlso Not CBool(Eval("IsCompleted")), " is-suspended", "") %>" href="<%# Eval("DayUrl") %>" data-day-title="<%#: Eval("Title") %>" data-day-date="<%#: Eval("TrainingDateParam") %>"<%# If(CBool(Eval("CanReschedule")), " draggable=""true"" data-cal-day=""" & CStr(Eval("TrainingDayId")) & """", "") %>><%#: Eval("Title") %></a>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <span class="cal-status"><%#: Eval("StatusText") %></span>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsRestDay")) %>'>
                                <span class="cal-status">Descanso</span>
                            </asp:PlaceHolder>
                        </asp:PlaceHolder>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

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
                <p>Tus últimos entrenamientos completados.</p>
            </div>
        </div>

        <asp:Repeater ID="rptHistory" runat="server">
            <HeaderTemplate><div class="history-list"></HeaderTemplate>
            <ItemTemplate>
                <a class="history-row" href="<%# Eval("DayUrl") %>">
                    <span class="history-date">
                        <span class="num"><%# Eval("DateNumber") %></span>
                        <%#: Eval("MonthShort") %>
                    </span>
                    <span class="history-main">
                        <h3><%#: Eval("Title") %></h3>
                        <p><%#: Eval("Focus") %> · <%#: Eval("DurationText") %> · <%#: Eval("SetsText") %></p>
                        <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasEffort")) OrElse CBool(Eval("HasNotes")) %>'>
                            <p class="history-feedback">
                                <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasEffort")) %>'><span class="effort-pill <%#: Eval("EffortCss") %>"><%#: Eval("EffortText") %></span></asp:PlaceHolder>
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

</asp:Content>

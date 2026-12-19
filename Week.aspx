<%@ Page Title="Mi semana" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Week.aspx.vb" Inherits="TESTOPENCLAUDE.Week" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
        <div class="empty-state">
            <div class="empty-icon">
                <svg viewBox="0 0 24 24" width="30" height="30" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3.5" y="5" width="17" height="15" rx="2.5"></rect><path d="M3.5 9h17M8 3v4M16 3v4"></path><path d="M8 13h2M14 13h2M8 16.5h2M14 16.5h2"></path></svg>
            </div>
            <h1>No hay ningún plan todavía</h1>
            <p>Crea la próxima semana y tendrás aquí cada día con su calentamiento, sus bloques y su temporizador.</p>
            <a class="btn btn-accent btn-lg" href="<%: ResolveUrl("~/CreatePlan.aspx") %>">Crear entrenamientos</a>
            <p class="fine-print" style="margin-top:16px;">También puedes consultar lo que ya has hecho en el calendario.</p>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlWeek" runat="server" Visible="false">
        <div class="week-hero">
            <div>
                <span class="eyebrow"><asp:Literal ID="litWeekEyebrow" runat="server" /></span>
                <h1><asp:Literal ID="litWeekTitle" runat="server" /></h1>
                <p><asp:Literal ID="litWeekSubtitle" runat="server" /></p>
                <div class="week-summary">
                    <span class="meta-pill"><strong><asp:Literal ID="litTrainingDays" runat="server" /></strong> días de entreno</span>
                    <span class="meta-pill"><strong><asp:Literal ID="litCompletedDays" runat="server" /></strong> completados</span>
                    <span class="meta-pill"><strong><asp:Literal ID="litTotalMinutes" runat="server" /></strong> min estimados</span>
                    <span class="meta-pill"><asp:Literal ID="litWeekEquipment" runat="server" /></span>
                    <asp:Panel ID="pnlBoxingPill" runat="server" Visible="false" CssClass="meta-pill">
                        <strong>Boxeo</strong> <asp:Literal ID="litBoxingPillText" runat="server" />
                    </asp:Panel>
                </div>
            </div>
            <div class="head-actions">
                <asp:HyperLink ID="lnkPrevWeek" runat="server" CssClass="btn btn-ghost btn-sm" Text="← Semana anterior" Visible="false" />
                <asp:HyperLink ID="lnkNextWeek" runat="server" CssClass="btn btn-ghost btn-sm" Text="Semana siguiente →" Visible="false" />
                <asp:HiddenField ID="hfWeekStart" runat="server" />
                <asp:Button ID="btnRepeat" runat="server" CssClass="btn btn-ghost" Text="Repetir la semana siguiente" OnClick="btnRepeat_Click" CausesValidation="false" Visible="false" />
                <a class="btn btn-accent" href="<%: ResolveUrl("~/CreatePlan.aspx") %>">Crear otra semana</a>
            </div>
        </div>

        <div class="progress-line">
            <div class="progress-caption">
                <span><asp:Literal ID="litWeekProgressText" runat="server" /></span>
                <span><asp:Literal ID="litWeekProgressPercent" runat="server" /> completado</span>
            </div>
            <div class="progress" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="<%= WeekProgress %>">
                <div class="progress-bar" style="width: <%= WeekProgress %>%"></div>
            </div>
        </div>

        <asp:Panel ID="pnlWeekEvents" runat="server" Visible="false" CssClass="form-message is-visible is-warning club-event-warning">
            <strong>Evento del club:</strong> <asp:Literal ID="litWeekEvents" runat="server" />
        </asp:Panel>

        <div class="week-days">
            <asp:Repeater ID="rptDays" runat="server">
                <ItemTemplate>
                    <div class="day-card-wrap<%# If(CBool(Eval("CanReschedule")), " has-tools", "") %>">
                    <a class="<%#: Eval("CardCss") %>" id="day-<%# Eval("TrainingDayId") %>" href="<%# Eval("DayUrl") %>">
                        <div class="day-date">
                            <span class="dow"><%#: Eval("DayShort") %></span>
                            <span class="num"><%# Eval("DateNumber") %></span>
                        </div>
                        <div class="day-body">
                            <div class="day-top">
                                <span class="badge"><%#: Eval("StatusLabel") %></span>
                                <span class="day-focus"><%#: Eval("Focus") %></span>
                            </div>
                            <h2><%#: Eval("Title") %></h2>
                            <p><%#: Eval("SummaryText") %></p>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasClubEvent")) %>'>
                                <span class="club-event-tag <%#: Eval("ClubEventCss") %>"><%#: Eval("ClubEventText") %></span>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsCompleted")) %>'>
                                <p class="small" style="margin-top:6px;color:var(--accent);"><%#: Eval("CompletedText") %></p>
                            </asp:PlaceHolder>
                        </div>
                        <div class="day-side">
                            <span class="day-time"><%#: Eval("DurationText") %></span>
                            <span class="btn btn-ghost btn-sm">Ver día</span>
                        </div>
                    </a>
                    <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("CanReschedule")) %>'>
                        <div class="day-card-tools">
                            <button type="button" class="day-tool" data-day-move data-day-id="<%# Eval("TrainingDayId") %>" data-day-date="<%#: Eval("TrainingDateParam") %>" data-day-title="<%#: Eval("Title") %>">
                                <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3.5" y="5" width="17" height="15" rx="2.5"></rect><path d="M3.5 9.5h17M8 3v4M16 3v4"></path></svg>
                                Mover
                            </button>
                            <button type="button" class="day-tool" data-day-suspend='<%# If(CBool(Eval("IsSuspended")), "0", "1") %>' data-day-id="<%# Eval("TrainingDayId") %>" data-day-title="<%#: Eval("Title") %>">
                                <%# If(CBool(Eval("IsSuspended")), "Reactivar", "Suspender") %>
                            </button>
                            <button type="button" class="day-tool day-tool-danger" data-day-delete data-day-id="<%# Eval("TrainingDayId") %>" data-day-title="<%#: Eval("Title") %>">
                                Eliminar
                            </button>
                        </div>
                    </asp:PlaceHolder>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>
    </asp:Panel>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/day-actions.js") %>"></script>

</asp:Content>

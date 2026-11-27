<%@ Page Title="Progreso" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="UserProgress.aspx.vb" Inherits="TESTOPENCLAUDE.UserProgress" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <a class="back-link" href="<%: ResolveUrl("~/Community.aspx") %>">← Comunidad</a>

    <asp:Panel ID="pnlNotFound" runat="server" Visible="false">
        <div class="empty-state">
            <h2>Este progreso no está disponible</h2>
            <p>El usuario no existe o ha decidido no compartir su progreso.</p>
            <a class="btn btn-accent" href="<%: ResolveUrl("~/Community.aspx") %>">Volver a la comunidad</a>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlProgress" runat="server">
        <div class="page-head">
            <div class="member-head">
                <span class="user-avatar xl"><asp:Literal ID="litInitials" runat="server" /></span>
                <span>
                    <span class="eyebrow"><asp:Literal ID="litEyebrow" runat="server" /></span>
                    <h1><asp:Literal ID="litName" runat="server" /></h1>
                    <p><asp:Literal ID="litSubtitle" runat="server" /></p>
                </span>
            </div>
        </div>

        <section class="stats-grid" aria-label="Resumen de actividad">
            <article class="stat-card">
                <span class="stat-value"><asp:Literal ID="litTotalSessions" runat="server" /></span>
                <span class="stat-label">Sesiones completadas</span>
            </article>
            <article class="stat-card">
                <span class="stat-value"><asp:Literal ID="litTotalMinutes" runat="server" /></span>
                <span class="stat-label">Minutos acumulados</span>
            </article>
            <article class="stat-card">
                <span class="stat-value"><asp:Literal ID="litLast30" runat="server" /></span>
                <span class="stat-label">Sesiones últimos 30 días</span>
            </article>
            <article class="stat-card">
                <span class="stat-value"><asp:Literal ID="litStreak" runat="server" /></span>
                <span class="stat-label">Días de racha</span>
            </article>
        </section>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Últimas 8 semanas</h2>
                    <p>Sesiones completadas por semana.</p>
                </div>
            </div>
            <div class="week-bars" role="img" aria-label="Sesiones completadas por semana">
                <asp:Repeater ID="rptWeeks" runat="server">
                    <ItemTemplate>
                        <div class="week-bar" title="<%#: Eval("Sessions") %> sesiones · <%#: Eval("Minutes") %> min">
                            <span class="week-bar-value"><%# Eval("Sessions") %></span>
                            <span class="week-bar-track"><span class="week-bar-fill" style="height:<%# Eval("HeightPercent") %>%"></span></span>
                            <span class="week-bar-label"><%#: Eval("Label") %></span>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </section>

        <section class="panel" style="margin-top:22px;">
            <div class="panel-head">
                <div>
                    <h2>Sesiones recientes</h2>
                    <p>Los entrenamientos completados más recientes.</p>
                </div>
            </div>

            <asp:Repeater ID="rptSessions" runat="server">
                <HeaderTemplate><div class="history-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="history-row">
                        <span class="history-date">
                            <span class="num"><%# Eval("DateNumber") %></span>
                            <%#: Eval("MonthShort") %>
                        </span>
                        <span class="history-main">
                            <h3><%#: Eval("Title") %></h3>
                            <p><%#: Eval("Focus") %> · <%#: Eval("DurationText") %> · <%#: Eval("SetsText") %></p>
                        </span>
                        <span class="history-meta small muted"><%#: Eval("CompletedTimeText") %></span>
                        <span class="history-status">Completado</span>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNoSessions" runat="server" Visible="false">
                <p class="muted">Todavía no hay sesiones completadas.</p>
            </asp:Panel>
        </section>

        <asp:Panel ID="pnlBadges" runat="server" CssClass="panel badges-panel" Visible="false">
            <div class="panel-head">
                <div>
                    <h2>Insignias</h2>
                    <p><asp:Literal ID="litBadgesSummary" runat="server" /></p>
                </div>
            </div>
            <div class="badge-grid">
                <asp:Repeater ID="rptBadges" runat="server">
                    <ItemTemplate>
                        <article class="<%#: Eval("CssClass") %>" title="<%#: Eval("Description") %>">
                            <span class="badge-medal" aria-hidden="true"><%#: Eval("Mark") %></span>
                            <div class="badge-body">
                                <strong><%#: Eval("Title") %></strong>
                                <span><%#: Eval("Description") %></span>
                            </div>
                        </article>
                    </ItemTemplate>
                </asp:Repeater>
            </div>
        </asp:Panel>
    </asp:Panel>

</asp:Content>

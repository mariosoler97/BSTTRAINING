<%@ Page Title="Comunidad" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Community.aspx.vb" Inherits="TESTOPENCLAUDE.Community" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Comunidad</span>
            <h1>Progreso de la comunidad</h1>
            <p>Sesiones, minutos y rachas de quienes comparten su progreso. Ordenado por actividad de los últimos 30 días.</p>
        </div>
        <div class="head-actions">
            <a class="btn btn-ghost" href="<%: ResolveUrl("~/Stats.aspx") %>">Estadísticas</a>
            <a class="btn btn-ghost" href="<%: ResolveUrl("~/Profile.aspx") %>">Privacidad</a>
        </div>
    </div>

    <asp:Panel ID="pnlNotSharing" runat="server" Visible="false" CssClass="form-message is-visible is-warning">
        No estás compartiendo tu progreso: tú ves a los demás, pero ellos no te ven a ti. Puedes activarlo en <a href="<%: ResolveUrl("~/Profile.aspx") %>">tu perfil</a>.
    </asp:Panel>

    <asp:Panel ID="pnlChallenges" runat="server" Visible="false" CssClass="challenges">
        <h2 class="section-title">Retos del club</h2>
        <div class="challenge-grid">
            <asp:Repeater ID="rptChallenges" runat="server">
                <ItemTemplate>
                    <article class="<%#: Eval("CssClass") %>">
                        <div class="challenge-head">
                            <span class="eyebrow"><%#: Eval("StatusText") %></span>
                            <span class="challenge-dates"><%#: Eval("DatesText") %></span>
                        </div>
                        <h3><%#: Eval("Title") %></h3>
                        <asp:PlaceHolder runat="server" Visible='<%# Not String.IsNullOrWhiteSpace(CStr(Eval("Description"))) %>'>
                            <p class="challenge-desc"><%#: Eval("Description") %></p>
                        </asp:PlaceHolder>
                        <div class="challenge-bar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="<%# Eval("Percent") %>" aria-label="Progreso del reto">
                            <span class="challenge-bar-fill" style="width:<%# Eval("Percent") %>%"></span>
                        </div>
                        <div class="challenge-numbers">
                            <strong><%#: Eval("ProgressText") %></strong>
                            <span><%# Eval("Percent") %> %</span>
                        </div>
                        <p class="challenge-mine"><%#: Eval("MyContributionText") %></p>
                        <asp:Repeater runat="server" DataSource='<%# Eval("TopContributors") %>'>
                            <HeaderTemplate><ol class="challenge-top" aria-label="Quién aporta más"></HeaderTemplate>
                            <ItemTemplate><li class="<%# If(CBool(Eval("IsCurrentUser")), "is-me", "") %>"><span><%#: Eval("DisplayName") %></span><strong><%#: Eval("Value") %></strong></li></ItemTemplate>
                            <FooterTemplate></ol></FooterTemplate>
                        </asp:Repeater>
                    </article>
                </ItemTemplate>
            </asp:Repeater>
        </div>
        <h2 class="section-title">Ranking de actividad</h2>
    </asp:Panel>

    <asp:Repeater ID="rptMembers" runat="server">
        <HeaderTemplate><div class="member-grid"></HeaderTemplate>
        <ItemTemplate>
            <a class="<%#: Eval("CssClass") %>" href="<%#: Eval("ProfileUrl") %>">
                <span class="member-rank">#<%# Container.ItemIndex + 1 %></span>
                <span class="member-head">
                    <span class="user-avatar lg"><%#: Eval("Initials") %></span>
                    <span class="member-id">
                        <strong><%#: Eval("DisplayName") %><asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("IsCurrentUser")) %>'> <span class="tag">Tú</span></asp:PlaceHolder></strong>
                        <span class="small muted"><%#: Eval("SubtitleText") %></span>
                    </span>
                </span>
                <span class="member-stats">
                    <span><strong><%# Eval("Last30Sessions") %></strong><em>sesiones 30 d</em></span>
                    <span><strong><%# Eval("MonthMinutes") %></strong><em>min este mes</em></span>
                    <span><strong><%# Eval("StreakDays") %></strong><em>días de racha</em></span>
                    <span><strong><%# Eval("TotalSessions") %></strong><em>sesiones total</em></span>
                </span>
                <span class="member-foot small muted"><%#: Eval("LastSessionText") %></span>
            </a>
        </ItemTemplate>
        <FooterTemplate></div></FooterTemplate>
    </asp:Repeater>

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
        <div class="empty-state">
            <h2>Todavía no hay nadie más por aquí</h2>
            <p>Cuando otros usuarios se registren y compartan su progreso, aparecerán en esta lista.</p>
        </div>
    </asp:Panel>

</asp:Content>

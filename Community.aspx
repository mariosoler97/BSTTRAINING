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

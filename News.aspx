<%@ Page Title="Novedades" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="News.aspx.vb" Inherits="TESTOPENCLAUDE.NewsPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="news-page">
        <div class="page-head">
            <div>
                <span class="eyebrow">Versión <%: TESTOPENCLAUDE.AppVersion.Display %></span>
                <h1>Novedades</h1>
                <p>Todo lo que ha ido cambiando en BST Training, de lo más nuevo a lo más antiguo.</p>
            </div>
        </div>

        <asp:Panel ID="pnlAnnouncements" runat="server" Visible="false" CssClass="news-announcements">
            <h2 class="section-title">Avisos del club</h2>
            <asp:Repeater ID="rptAnnouncements" runat="server">
                <ItemTemplate>
                    <section class="news-item announcement-item">
                        <div class="news-item-meta">
                            <span class="announcement-badge">Aviso del club</span>
                            <span class="news-date"><%#: Eval("DateText") %></span>
                        </div>
                        <h3><%#: Eval("Title") %></h3>
                        <p class="announcement-body"><%#: Eval("Body") %></p>
                    </section>
                </ItemTemplate>
            </asp:Repeater>
            <h2 class="section-title">Novedades de la app</h2>
        </asp:Panel>
        <% If Not pnlAnnouncements.Visible Then %><h2 class="visually-hidden">Novedades de la app</h2><% End If %>

        <asp:Repeater ID="rptNotes" runat="server">
            <ItemTemplate>
                <section class="news-item<%# If(IsCurrent(Container.DataItem), " is-new", "") %>">
                    <div class="news-item-meta">
                        <span class="news-version"><%#: Eval("VersionLabel") %></span>
                        <span class="news-date"><%#: Eval("DateText") %></span>
                        <%# If(IsCurrent(Container.DataItem), "<span class=""news-new-badge"">Versión actual</span>", "") %>
                    </div>
                    <h3><%#: Eval("Title") %></h3>
                    <ul>
                        <asp:Repeater ID="rptItems" runat="server" DataSource='<%# Eval("Items") %>'>
                            <ItemTemplate><li><%#: Container.DataItem %></li></ItemTemplate>
                        </asp:Repeater>
                    </ul>
                </section>
            </ItemTemplate>
        </asp:Repeater>
    </div>

</asp:Content>

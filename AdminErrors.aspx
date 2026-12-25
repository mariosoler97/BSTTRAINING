<%@ Page Title="Errores · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminErrors.aspx.vb" Inherits="TESTOPENCLAUDE.AdminErrors" %>
<%@ Register TagPrefix="bst" TagName="AdminMenu" Src="~/Controls/AdminMenu.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1 class="visually-hidden">Registro de errores</h1>

    <bst:AdminMenu ID="ucAdminMenu" runat="server" />

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible is-success">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <section class="panel">
        <div class="panel-head">
            <div>
                <h2>Últimos 30 días</h2>
                <p><asp:Literal ID="litSummary" runat="server" /></p>
            </div>
            <asp:Button ID="btnClear" runat="server" CssClass="btn btn-ghost btn-danger-ghost" Text="Borrar todo" OnClick="btnClear_Click" CausesValidation="false"
                OnClientClick="return confirm('¿Borrar todos los errores registrados?');" />
        </div>

        <asp:Repeater ID="rptErrors" runat="server">
            <HeaderTemplate><div class="error-list"></HeaderTemplate>
            <ItemTemplate>
                <details class="error-row">
                    <summary>
                        <span class="error-status"><%# Eval("StatusCode") %></span>
                        <span class="error-main">
                            <strong><%#: Eval("Message") %></strong>
                            <span class="small muted"><%#: Eval("WhenText") %> · <%#: Eval("HttpMethod") %> <%#: Eval("Url") %> · <%#: Eval("UserText") %></span>
                        </span>
                    </summary>
                    <p class="small muted"><%#: Eval("ExceptionType") %></p>
                    <pre class="error-details"><%#: Eval("Details") %></pre>
                </details>
            </ItemTemplate>
            <FooterTemplate></div></FooterTemplate>
        </asp:Repeater>
        <asp:Panel ID="pnlEmpty" runat="server" Visible="false">
            <p class="muted">Sin errores en los últimos 30 días. 🎉</p>
        </asp:Panel>
    </section>

</asp:Content>

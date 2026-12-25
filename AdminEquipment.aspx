<%@ Page Title="Material · Admin" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="AdminEquipment.aspx.vb" Inherits="TESTOPENCLAUDE.AdminEquipment" %>
<%@ Register TagPrefix="bst" TagName="AdminMenu" Src="~/Controls/AdminMenu.ascx" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1 class="visually-hidden">Material</h1>

    <bst:AdminMenu ID="ucAdminMenu" runat="server" />

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="form-message is-visible">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <div class="admin-split">
        <asp:Panel ID="pnlForm" runat="server" CssClass="panel admin-form" DefaultButton="btnSave">
            <div class="panel-head">
                <div>
                    <h2><asp:Literal ID="litFormTitle" runat="server" Text="Nuevo material" /></h2>
                    <p>Un material inactivo deja de ofrecerse y sus ejercicios no entran en los planes nuevos. Los planes ya creados no cambian.</p>
                </div>
            </div>

            <div class="field">
                <label for="<%= txtName.ClientID %>">Nombre *</label>
                <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="60" placeholder="Ej.: Kettlebell" />
            </div>
            <div class="field">
                <label for="<%= txtDescription.ClientID %>">Descripción</label>
                <asp:TextBox ID="txtDescription" runat="server" CssClass="form-control" MaxLength="200" placeholder="Para qué se usa (solo se ve en esta página)" />
            </div>
            <asp:Panel ID="pnlSortOrder" runat="server" CssClass="field" Visible="false">
                <label for="<%= txtSortOrder.ClientID %>">Orden</label>
                <asp:TextBox ID="txtSortOrder" runat="server" CssClass="form-control" TextMode="Number" min="0" max="9999" step="1" />
                <span class="field-hint">Los números bajos aparecen primero.</span>
            </asp:Panel>

            <div class="form-actions">
                <asp:Button ID="btnSave" runat="server" Text="Añadir material" CssClass="btn btn-accent" OnClick="btnSave_Click" />
                <asp:Button ID="btnCancel" runat="server" Text="Cancelar" CssClass="btn btn-ghost" OnClick="btnCancel_Click" CausesValidation="false" Visible="false" />
            </div>
        </asp:Panel>

        <section class="panel">
            <div class="panel-head">
                <div>
                    <h2>Material del club</h2>
                    <p><asp:Literal ID="litCount" runat="server" /></p>
                </div>
            </div>

            <asp:Repeater ID="rptEquipment" runat="server" OnItemCommand="rptEquipment_ItemCommand">
                <HeaderTemplate><div class="equip-admin-list"></HeaderTemplate>
                <ItemTemplate>
                    <div class="equip-admin-row<%# If(CBool(Eval("IsActive")), "", " is-disabled") %>">
                        <span class="equip-icon"><%# Eval("IconSvg") %></span>
                        <div class="equip-admin-copy">
                            <strong><%#: Eval("Name") %> <asp:PlaceHolder runat="server" Visible='<%# Not CBool(Eval("IsActive")) %>'><span class="tag tag-danger">Inactivo</span></asp:PlaceHolder></strong>
                            <span class="small muted"><%#: Eval("Description") %></span>
                            <span class="small muted"><%#: Eval("UsageText") %></span>
                        </div>
                        <div class="admin-row-actions">
                            <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm" CommandName="Edit" CommandArgument='<%# Eval("EquipmentId") %>' CausesValidation="false" Text="Editar" />
                            <asp:LinkButton runat="server" CssClass='<%# If(CBool(Eval("IsActive")), "btn btn-ghost btn-sm btn-danger-ghost", "btn btn-ghost btn-sm") %>' CausesValidation="false"
                                CommandName='<%# If(CBool(Eval("IsActive")), "Deactivate", "Activate") %>' CommandArgument='<%# Eval("EquipmentId") %>'
                                OnClientClick='<%# If(CBool(Eval("IsActive")), "return confirm(""¿Desactivar este material? Sus ejercicios no entrarán en los planes nuevos."");", "") %>'
                                Text='<%# If(CBool(Eval("IsActive")), "Desactivar", "Activar") %>' />
                        </div>
                    </div>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
        </section>
    </div>

</asp:Content>

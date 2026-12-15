<%@ Page Title="Surf" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Surf.aspx.vb" Inherits="TESTOPENCLAUDE.Surf" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <div class="page-head">
        <div>
            <span class="eyebrow">Calendario</span>
            <h1>Surf</h1>
            <p>Apunta las sesiones de surf que haces en el agua. Verás cuánto tiempo surfeas cada mes y las calorías aproximadas.</p>
        </div>
    </div>

    <nav class="cal-tabs" aria-label="Apartados del calendario">
        <a class="cal-tab" href="<%: ResolveUrl("~/Calendar.aspx") %>">Entrenamientos</a>
        <a class="cal-tab is-active" href="<%: ResolveUrl("~/Surf.aspx") %>" aria-current="page">Surf</a>
    </nav>

    <div class="surf-layout">
        <section class="panel surf-form">
            <div class="panel-head">
                <div>
                    <h2>Nueva sesión de surf</h2>
                    <p>Solo sesiones ya hechas (hasta un año atrás).</p>
                </div>
            </div>

            <asp:Panel ID="pnlFormError" runat="server" Visible="false" CssClass="alert alert-warning" role="alert">
                <asp:Literal ID="litFormError" runat="server" />
            </asp:Panel>

            <div class="surf-fields">
                <div class="field">
                    <label for="<%= txtDate.ClientID %>">Fecha</label>
                    <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="form-control" />
                </div>
                <div class="field">
                    <label for="<%= txtMinutes.ClientID %>">Duración (minutos)</label>
                    <asp:TextBox ID="txtMinutes" runat="server" TextMode="Number" CssClass="form-control" Text="90" min="5" max="600" step="5" />
                </div>
            </div>

            <div class="field">
                <label>Intensidad</label>
                <asp:RadioButtonList ID="rblIntensity" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" CssClass="chip-checks surf-intensity">
                    <asp:ListItem Value="1" Text="Suave (pocas olas, remada tranquila)" />
                    <asp:ListItem Value="2" Text="Normal" Selected="True" />
                    <asp:ListItem Value="3" Text="Intensa (mucha remada, corriente)" />
                </asp:RadioButtonList>
            </div>

            <div class="field">
                <label for="<%= txtSpot.ClientID %>">Spot <span class="muted">(opcional)</span></label>
                <asp:TextBox ID="txtSpot" runat="server" CssClass="form-control" MaxLength="80" placeholder="Bakio, Mundaka…" />
            </div>

            <div class="field">
                <label for="<%= txtNotes.ClientID %>">Nota <span class="muted">(opcional)</span></label>
                <asp:TextBox ID="txtNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="300" placeholder="Olas, viento, sensaciones…" />
            </div>

            <asp:Button ID="btnSave" runat="server" Text="Guardar sesión" CssClass="btn btn-accent" OnClick="btnSave_Click" />
        </section>

        <section class="panel surf-month">
            <div class="calendar-head">
                <div>
                    <h2><asp:Literal ID="litMonthTitle" runat="server" /></h2>
                    <p class="small muted" style="margin:4px 0 0;"><asp:Literal ID="litMonthSummary" runat="server" /></p>
                </div>
                <div class="calendar-nav">
                    <asp:HyperLink ID="lnkPrevMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="←" ToolTip="Mes anterior" />
                    <asp:HyperLink ID="lnkNextMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="→" ToolTip="Mes siguiente" />
                </div>
            </div>

            <div class="calendar-grid surf-grid">
                <div class="cal-dow">Lun</div>
                <div class="cal-dow">Mar</div>
                <div class="cal-dow">Mié</div>
                <div class="cal-dow">Jue</div>
                <div class="cal-dow">Vie</div>
                <div class="cal-dow">Sáb</div>
                <div class="cal-dow">Dom</div>
                <asp:Repeater ID="rptCells" runat="server">
                    <ItemTemplate>
                        <div class="<%#: Eval("CssClass") %>">
                            <span class="cal-day"><%# Eval("DayNumber") %></span>
                            <asp:PlaceHolder runat="server" Visible='<%# CInt(Eval("Minutes")) > 0 %>'>
                                <span class="surf-mark" title="<%#: Eval("Tooltip") %>">
                                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M2 15c2.5 0 2.5-2 5-2s2.5 2 5 2 2.5-2 5-2 2.5 2 5 2"></path><path d="M2 19c2.5 0 2.5-2 5-2s2.5 2 5 2 2.5-2 5-2 2.5 2 5 2"></path><path d="M7 11c0-3.5 2.5-6 6-6 2 0 3.5 1 4 2.5-1.5-.5-4 0-4 3"></path></svg>
                                    <%#: Eval("MinutesText") %>
                                </span>
                            </asp:PlaceHolder>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <h3 class="surf-list-title">Sesiones del mes</h3>
            <asp:Repeater ID="rptSessions" runat="server" OnItemCommand="rptSessions_ItemCommand">
                <HeaderTemplate><div class="surf-list"></HeaderTemplate>
                <ItemTemplate>
                    <article class="surf-row">
                        <div class="surf-row-main">
                            <h4><%#: Eval("Title") %></h4>
                            <p><span class="surf-date"><%#: Eval("DateText") %></span> · <%#: Eval("DurationText") %> · <span class="effort-pill <%#: Eval("IntensityCss") %>"><%#: Eval("IntensityText") %></span> · <span class="kcal-text"><%#: Eval("CaloriesText") %></span></p>
                            <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasNotes")) %>'><p class="history-note">«<%#: Eval("Notes") %>»</p></asp:PlaceHolder>
                        </div>
                        <asp:LinkButton runat="server" CssClass="btn btn-ghost btn-sm surf-delete" CommandName="Delete" CommandArgument='<%# Eval("SurfSessionId") %>'
                                        OnClientClick="return confirm('¿Borrar esta sesión de surf?');" ToolTip="Borrar esta sesión">Borrar</asp:LinkButton>
                    </article>
                </ItemTemplate>
                <FooterTemplate></div></FooterTemplate>
            </asp:Repeater>
            <asp:PlaceHolder ID="phEmpty" runat="server" Visible="false">
                <p class="muted surf-empty">Este mes todavía no has apuntado ninguna sesión de surf.</p>
            </asp:PlaceHolder>
            <asp:PlaceHolder ID="phWeightHint" runat="server" Visible="false">
                <p class="kcal-hint">Sin peso en tu perfil, las calorías se calculan con 70 kg. <a href="<%: ResolveUrl("~/Profile.aspx") %>">Añadir mi peso</a></p>
            </asp:PlaceHolder>
        </section>
    </div>

</asp:Content>

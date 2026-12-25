<%@ Page Title="Peso" Language="VB" MasterPageFile="~/Food/Food.Master" AutoEventWireup="true" CodeBehind="Weight.aspx.vb" Inherits="TESTOPENCLAUDE.FoodWeightPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
<div class="ft-weight" data-ft-weight>
    <div class="ft-daybar">
        <a class="ft-round-btn" href="<%: ResolveUrl("~/Food/Calendar.aspx") %>" aria-label="Volver al calendario"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5"></path></svg></a>
        <div class="ft-daybar-title"><h1>Peso</h1><span><%: If(Latest Is Nothing, "Aún sin pesadas", "Último: " & KgText(Latest.WeightKg) & " kg, " & DateText(Latest.WeighDate)) %></span></div>
        <span class="ft-round-btn is-disabled"></span>
    </div>

    <asp:Panel ID="pnlMessage" runat="server" Visible="false" CssClass="ft-message" role="status">
        <asp:Literal ID="litMessage" runat="server" />
    </asp:Panel>

    <%-- Apuntar el peso (0.128): uno por día; el más reciente también pasa al perfil. --%>
    <asp:Panel runat="server" CssClass="ft-card ft-weight-form" DefaultButton="btnSave">
        <div class="ft-amount-row">
            <label class="ft-field"><span>Peso</span><span class="ft-input-unit"><asp:TextBox ID="txtKg" runat="server" inputmode="decimal" autocomplete="off" placeholder="72,5" /><em>kg</em></span></label>
            <label class="ft-field"><span>Día</span><asp:TextBox ID="txtDate" runat="server" TextMode="Date" /></label>
        </div>
        <asp:Button ID="btnSave" runat="server" Text="Guardar peso" CssClass="ft-btn ft-btn-primary ft-btn-block" OnClick="btnSave_Click" />
        <p class="ft-status">Si es tu pesada más reciente, también se actualiza el peso de tu perfil (lo usan tu objetivo y las calorías de los entrenos).</p>
    </asp:Panel>

    <% If Points.Count > 0 Then %>
    <section class="ft-card ft-weight-chart" aria-labelledby="ftWeightChartTitle">
        <div class="ft-weight-chart-head">
            <h2 id="ftWeightChartTitle">Cómo va</h2>
            <nav class="ft-segment has-three" aria-label="Periodo">
                <% For Each range In RangeOptions %>
                <a class="ft-segment-btn" href="<%: ResolveUrl("~/Food/Weight.aspx?r=" & range) %>" aria-current="<%= If(range = RangeMonths, "page", "false") %>"><%: range %> meses</a>
                <% Next %>
            </nav>
        </div>
        <% If Points.Count > 1 Then %>
        <p class="ft-weight-change"><strong class="<%: ChangeClass %>"><%: ChangeText %></strong> <span>en <%: RangeMonths %> meses (<%: Points.Count %> pesadas)</span></p>
        <% End If %>
        <div class="ft-wchart-wrap">
            <%= ChartSvg %>
            <span class="ft-wchart-tip" data-ft-wtip hidden></span>
        </div>
    </section>

    <%-- Mes a mes (0.128): el peso junto a lo comido frente a lo que tocaba, en tabla (no en un segundo eje). --%>
    <section class="ft-card ft-weight-months" aria-labelledby="ftWeightMonthsTitle">
        <h2 id="ftWeightMonthsTitle">Peso y kcal, mes a mes</h2>
        <p class="ft-status">«Balance» es lo que comiste de media cada día apuntado frente a lo que te tocaba (con el ejercicio si lo sumas): por debajo de 0, el peso suele bajar.</p>
        <div class="ft-table-wrap">
            <table class="ft-table">
                <thead><tr><th scope="col">Mes</th><th scope="col">Peso</th><th scope="col">Cambio</th><th scope="col">Kcal/día</th><th scope="col">Balance</th></tr></thead>
                <tbody>
                    <% For Each m In Months %>
                    <tr>
                        <th scope="row"><%: MonthText(m.Month) %></th>
                        <td><%: If(m.LastKg.HasValue, KgText(m.LastKg.Value) & " kg", "—") %></td>
                        <td class="<%: ChangeCss(m.ChangeKg) %>"><%: SignedKg(m.ChangeKg) %></td>
                        <td><%: If(m.LoggedDays > 0, Kcal(m.AverageKcal), "—") %></td>
                        <td class="<%: If(m.LoggedDays = 0, "", If(m.AverageBalance <= 0, "is-down", "is-up")) %>"><%: If(m.LoggedDays > 0, SignedKcal(m.AverageBalance), "—") %></td>
                    </tr>
                    <% Next %>
                </tbody>
            </table>
        </div>
    </section>
    <% Else %>
    <p class="ft-card ft-empty">Apunta tu peso de vez en cuando (por ejemplo, una vez a la semana, en ayunas) y aquí verás cómo cambia junto a lo que comes.</p>
    <% End If %>

    <% If Recent.Count > 0 Then %>
    <section class="ft-card ft-weight-list" aria-labelledby="ftWeightListTitle">
        <h2 id="ftWeightListTitle">Tus pesadas</h2>
        <ul>
            <asp:Repeater ID="rptRecent" runat="server" OnItemCommand="rptRecent_ItemCommand">
                <ItemTemplate>
                    <li>
                        <span><%#: DateText(CType(Eval("WeighDate"), Date)) %></span>
                        <strong><%#: KgText(CType(Eval("WeightKg"), Decimal)) %> kg</strong>
                        <asp:Button runat="server" CssClass="ft-btn ft-btn-link ft-btn-sm" Text="Borrar" CommandName="delete"
                            CommandArgument='<%# CType(Eval("WeighDate"), Date).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) %>'
                            OnClientClick="return window.confirm('¿Borrar esta pesada?');" />
                    </li>
                </ItemTemplate>
            </asp:Repeater>
        </ul>
    </section>
    <% End If %>
</div>
</asp:Content>

<asp:Content ID="ScriptsContent" ContentPlaceHolderID="PageScripts" runat="server">
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/food-weight.js") %>"></script>
</asp:Content>

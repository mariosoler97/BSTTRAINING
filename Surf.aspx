<%@ Page Title="Surf" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Surf.aspx.vb" Inherits="TESTOPENCLAUDE.Surf" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="visually-hidden">Calendario de surf</h1>

    <div class="cal-toolbar">
        <nav class="cal-tabs" aria-label="Apartados del calendario">
            <a class="cal-tab" href="<%: ResolveUrl("~/Calendar.aspx") %>">Entrenamientos</a>
            <a class="cal-tab is-active" href="<%: ResolveUrl("~/Surf.aspx") %>" aria-current="page">Surf</a>
        </nav>
        <button type="button" class="btn btn-accent cal-toolbar-add" data-surf-add="<%: TodayIso %>" title="Nueva sesión de surf" aria-label="Nueva sesión de surf">
            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg>
        </button>
    </div>

    <section class="panel surf-month">
        <div class="calendar-head">
            <div>
                <h2><asp:Literal ID="litMonthTitle" runat="server" /></h2>
                <p class="small muted" style="margin:4px 0 0;"><asp:Literal ID="litMonthSummary" runat="server" /></p>
            </div>
            <div class="calendar-nav">
                <asp:HyperLink ID="lnkPrevMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="←" ToolTip="Mes anterior" aria-label="Mes anterior" />
                <asp:HyperLink ID="lnkNextMonth" runat="server" CssClass="btn btn-ghost btn-sm" Text="→" ToolTip="Mes siguiente" aria-label="Mes siguiente" />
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
                    <div class="<%#: Eval("CssClass") %>" data-surf-date="<%#: Eval("DateIso") %>">
                        <span class="cal-day"><%# Eval("DayNumber") %></span>
                        <asp:PlaceHolder runat="server" Visible='<%# CInt(Eval("Minutes")) > 0 %>'>
                            <span class="surf-drops"><%# Eval("DropsHtml") %></span>
                        </asp:PlaceHolder>
                        <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("CanAdd")) %>'>
                            <button type="button" class="cal-add" data-surf-add="<%#: Eval("DateIso") %>" aria-label="<%#: "Añadir sesión de surf el " & Eval("LongDate") %>" title="Añadir sesión">
                                <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg>
                            </button>
                        </asp:PlaceHolder>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <h3 class="surf-list-title">Sesiones del mes</h3>
        <asp:Repeater ID="rptSessions" runat="server">
            <HeaderTemplate><div class="surf-list"></HeaderTemplate>
            <ItemTemplate>
                <article class="surf-row" data-surf-day="<%#: Eval("DateIso") %>">
                    <div class="surf-row-main">
                        <h4><%#: Eval("Title") %></h4>
                        <p><span class="surf-date"><%#: Eval("DateText") %></span> · <%#: Eval("DurationText") %> · <span class="kcal-text"><%#: Eval("CaloriesText") %></span></p>
                        <%# TESTOPENCLAUDE.SurfDayHtml.Chips(CType(Container.DataItem, TESTOPENCLAUDE.SurfSession)) %>
                        <asp:PlaceHolder runat="server" Visible='<%# CBool(Eval("HasNotes")) %>'><p class="history-note">«<%#: Eval("Notes") %>»</p></asp:PlaceHolder>
                    </div>
                    <button type="button" class="btn btn-ghost btn-sm" data-surf-day="<%#: Eval("DateIso") %>">Ver</button>
                </article>
            </ItemTemplate>
            <FooterTemplate></div></FooterTemplate>
        </asp:Repeater>
        <asp:PlaceHolder ID="phEmpty" runat="server" Visible="false">
            <p class="muted surf-empty">Este mes todavía no has apuntado ninguna sesión de surf. Pulsa <strong>+</strong> en un día para añadirla.</p>
        </asp:PlaceHolder>
        <asp:PlaceHolder ID="phConditionsCredit" runat="server" Visible="false">
            <p class="kcal-hint">Pulsa un día o «Ver» para ver las condiciones. Datos del mar y del viento: <a href="https://open-meteo.com/" target="_blank" rel="noopener">Open-Meteo</a> (CC BY 4.0).</p>
        </asp:PlaceHolder>
        <asp:PlaceHolder ID="phEnergyCredit" runat="server" Visible="false">
            <p class="kcal-hint">Energía de las olas (kJ): previsión de <a href="https://www.surf-forecast.com/" target="_blank" rel="noopener">Surf-Forecast</a>.</p>
        </asp:PlaceHolder>
        <asp:PlaceHolder ID="phWeightHint" runat="server" Visible="false">
            <p class="kcal-hint">Sin peso en tu perfil, las calorías se calculan con 70 kg. <a href="<%: ResolveUrl("~/Profile.aspx") %>">Añadir mi peso</a></p>
        </asp:PlaceHolder>
    </section>

    <%-- Nueva sesión: ventana dentro del formulario de la página (no se anidan formularios). --%>
    <dialog class="day-move-dialog surf-add-dialog" data-surf-add-dialog aria-labelledby="surfAddTitle"<%= If(OpenAddDialog, " data-open=""1""", "") %>>
        <div class="day-move-form surf-form">
            <div class="surf-add-head">
                <div>
                    <span class="eyebrow">Nueva sesión de surf</span>
                    <h2 class="day-move-title" id="surfAddTitle" data-surf-add-title>Nueva sesión</h2>
                    <p class="day-move-current">Solo sesiones ya hechas (hasta un año atrás).</p>
                </div>
                <button type="button" class="btn btn-ghost btn-sm surf-add-close" data-surf-add-cancel aria-label="Cerrar">✕</button>
            </div>

            <asp:Panel ID="pnlFormError" runat="server" Visible="false" CssClass="alert alert-warning" role="alert">
                <asp:Literal ID="litFormError" runat="server" />
            </asp:Panel>

            <div class="surf-fields">
                <div class="field">
                    <label for="<%= txtDate.ClientID %>">Fecha</label>
                    <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="form-control" data-surf-date-input="1" />
                </div>
                <div class="field">
                    <label for="<%= txtMinutes.ClientID %>">Duración (minutos)</label>
                    <asp:TextBox ID="txtMinutes" runat="server" TextMode="Number" CssClass="form-control" Text="90" min="5" max="600" step="5" />
                </div>
            </div>

            <%-- Parte del día (solo si la sesión es de hoy): la energía de Surf-Forecast cambia de la mañana a la noche. --%>
            <fieldset class="field surf-slots" data-surf-slots data-today="<%: TodayIso %>" hidden>
                <legend>¿Cuándo has surfeado?</legend>
                <div class="surf-slot-row">
                    <label><input type="radio" name="surfSlot" value="AM"<%= SlotChecked("AM") %> /><span>Mañana</span></label>
                    <label><input type="radio" name="surfSlot" value="PM"<%= SlotChecked("PM") %> /><span>Tarde</span></label>
                    <label><input type="radio" name="surfSlot" value="Night"<%= SlotChecked("Night") %> /><span>Noche</span></label>
                </div>
            </fieldset>

            <div class="field surf-spot-field" data-surf-spot>
                <label for="surfSpot">Spot</label>
                <div class="surf-spot-row">
                    <select id="surfSpot" name="surfSpot" class="form-select" data-surf-spot-select>
                        <asp:Literal ID="litSpotOptions" runat="server" />
                    </select>
                    <button type="button" class="btn btn-ghost surf-map-btn" data-surf-map-open title="Elegir en el mapa" aria-label="Elegir el spot en el mapa">
                        <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M9 4 3 6v14l6-2 6 2 6-2V4l-6 2-6-2z"></path><path d="M9 4v14M15 6v14"></path></svg>
                    </button>
                </div>
                <div class="surf-custom" data-surf-custom hidden>
                    <label for="<%= txtSpot.ClientID %>">Nombre del sitio</label>
                    <asp:TextBox ID="txtSpot" runat="server" CssClass="form-control" MaxLength="80" placeholder="Nombre de la playa o el pico" />
                    <p class="small muted" data-surf-custom-status>Si quieres, márcalo en el mapa con el botón del mapa (opcional).</p>
                </div>
                <input type="hidden" name="surfSpotLat" id="surfSpotLat" value="<%: PostedLat %>" data-surf-lat />
                <input type="hidden" name="surfSpotLon" id="surfSpotLon" value="<%: PostedLon %>" data-surf-lon />
                <script type="application/json" id="surfSpotsData"><%= SpotsJson %></script>
            </div>

            <div class="field">
                <label for="<%= txtNotes.ClientID %>">Nota <span class="muted">(opcional)</span></label>
                <asp:TextBox ID="txtNotes" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" MaxLength="300" placeholder="Olas, viento, sensaciones…" />
            </div>

            <div class="day-move-actions">
                <button type="button" class="btn btn-ghost" data-surf-add-cancel>Cancelar</button>
                <asp:Button ID="btnSave" runat="server" Text="Guardar sesión" CssClass="btn btn-accent" OnClick="btnSave_Click" />
            </div>
        </div>
    </dialog>

    <%-- Mapa de spots en una ventana aparte (se abre con el botón del mapa del formulario). --%>
    <dialog class="day-move-dialog surf-map-dialog" data-surf-map-dialog aria-labelledby="surfMapTitle">
        <div class="surf-map-inner">
            <div class="surf-add-head">
                <div>
                    <span class="eyebrow">Spot</span>
                    <h2 class="day-move-title" id="surfMapTitle">Elige el spot en el mapa</h2>
                </div>
                <button type="button" class="btn btn-ghost btn-sm surf-add-close" data-surf-map-close aria-label="Cerrar">✕</button>
            </div>
            <div class="surf-map" id="surfMap" data-surf-map role="application" aria-label="Mapa de spots de surf: toca un punto para elegirlo"></div>
            <p class="small muted surf-map-hint">Toca un punto para elegir el spot. Si el tuyo no está, toca donde surfeaste.</p>
            <div class="surf-map-foot">
                <p class="surf-map-selected" data-surf-map-selected aria-live="polite"></p>
                <button type="button" class="btn btn-accent" data-surf-map-done>Listo</button>
            </div>
        </div>
    </dialog>

    <%-- Detalle de un día: tarjetas por sesión con sus condiciones (SurfDayHtml), una plantilla por día. --%>
    <dialog class="day-move-dialog surf-day-dialog" data-surf-day-dialog aria-labelledby="surfDayTitle">
        <div class="surf-day-inner">
            <div class="surf-add-head surf-day-head">
                <div>
                    <span class="eyebrow">Surf</span>
                    <h2 class="day-move-title" id="surfDayTitle" data-surf-day-title>Día</h2>
                </div>
                <div class="surf-day-actions">
                    <button type="button" class="btn btn-ghost btn-sm" data-surf-day-add>+ Añadir</button>
                    <button type="button" class="btn btn-ghost btn-sm surf-add-close" data-surf-day-close aria-label="Cerrar">✕</button>
                </div>
            </div>
            <div class="surf-day-body" data-surf-day-body></div>
        </div>
    </dialog>
    <%-- Energía de las olas a mano (0.169): se abre sola si no se pudo copiar de Surf-Forecast, o desde la tarjeta de la sesión. --%>
    <dialog class="day-move-dialog surf-energy-dialog" data-surf-energy-dialog aria-labelledby="surfEnergyTitle" aria-describedby="surfEnergyReason"
        data-alert="<%: If(EnergyAlertText.Length > 0, "1", "0") %>" data-session="<%: SavedSessionId %>" data-suggested="<%: EnergySuggested %>">
        <div class="day-move-form">
            <div class="surf-add-head">
                <div>
                    <span class="eyebrow" data-surf-energy-eyebrow>Sesión guardada</span>
                    <h2 class="day-move-title" id="surfEnergyTitle" data-surf-energy-title>No se ha podido registrar la energía</h2>
                </div>
                <button type="button" class="btn btn-ghost btn-sm surf-add-close" data-surf-energy-close aria-label="Cerrar">✕</button>
            </div>
            <p class="surf-energy-reason" id="surfEnergyReason" data-surf-energy-reason><%: EnergyAlertText %></p>
            <div class="field">
                <label for="surfEnergyInput">Energía de las olas (kJ)</label>
                <input type="text" id="surfEnergyInput" class="form-control" inputmode="numeric" autocomplete="off" maxlength="10" placeholder="Por ejemplo, 850" aria-describedby="surfEnergyError" />
                <p class="surf-energy-error" id="surfEnergyError" role="alert" data-surf-energy-error hidden></p>
            </div>
            <div class="day-move-actions">
                <button type="button" class="btn btn-ghost" data-surf-energy-close data-surf-energy-later>Ahora no</button>
                <button type="button" class="btn btn-accent" data-surf-energy-save>Guardar energía</button>
            </div>
        </div>
    </dialog>
    <asp:Literal ID="litDayTemplates" runat="server" />
    <input type="hidden" name="surfDeleteId" id="surfDeleteId" data-surf-delete-id />
    <asp:Button ID="btnDelete" runat="server" OnClick="btnDelete_Click" CssClass="d-none" Text="Borrar" UseSubmitBehavior="true" data-surf-delete-submit="1" TabIndex="-1" aria-hidden="true" />

    <link rel="stylesheet" href="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/leaflet/leaflet.css") %>" />
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/leaflet/leaflet.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/surf-spots.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/surf-calendar.js") %>"></script>

</asp:Content>

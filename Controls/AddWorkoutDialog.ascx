<%@ Control Language="VB" %>
<%@ Import Namespace="System.Globalization" %>
<%-- Ventana «Añadir entrenamiento» (0.162: común al calendario, el inicio y la semana). La abren [data-cal-add="yyyy-MM-dd"]
     (día ya elegido) y [data-cal-add-pick] (se elige aquí); calendar-add.js llama a los PageMethods de Calendar.aspx. --%>
<script runat="server">
    ''' <summary>Lunes de la semana que se está viendo: sus días libres salen los primeros.</summary>
    Public Property WeekStart As Date?

    Private _defaultMask As Integer

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        rptAddTypes.DataSource = TESTOPENCLAUDE.WorkoutGenerator.SessionTypes()
        rptAddTypes.DataBind()
        ' El material del último plan sale marcado.
        Dim latest = TESTOPENCLAUDE.TrainingService.GetLatestTraining(TESTOPENCLAUDE.CurrentUser.Id)
        _defaultMask = If(latest IsNot Nothing, latest.EquipmentMask, 0)
        rptAddEquipment.DataSource = TESTOPENCLAUDE.EquipmentInfo.Active()
        rptAddEquipment.DataBind()
    End Sub

    Protected Function IsDefaultEquipment(mask As Object) As Boolean
        Dim value = Convert.ToInt32(mask, CultureInfo.InvariantCulture)
        Return value <> 0 AndAlso (_defaultMask And value) = value
    End Function

    Protected Function DurationOptionsHtml() As String
        Return String.Concat(TESTOPENCLAUDE.WorkoutGenerator.DurationOptions.Select(Function(m) "<option value=""" & m.ToString(CultureInfo.InvariantCulture) & """" &
            If(m = 45, " selected", "") & ">" & HttpUtility.HtmlEncode(TESTOPENCLAUDE.WorkoutGenerator.DurationLabel(m)) & "</option>"))
    End Function

    ''' <summary>Los primeros días sin entrenamiento, desde hoy o desde la semana que se ve (el servidor lo vuelve a comprobar).</summary>
    Protected Function FreeDays() As List(Of Date)
        Dim first = Date.Today
        If WeekStart.HasValue AndAlso WeekStart.Value > first AndAlso (WeekStart.Value - first).TotalDays <= TESTOPENCLAUDE.TrainingService.MoveRangeDays - 7 Then first = WeekStart.Value
        Dim busy = New HashSet(Of Date)(TESTOPENCLAUDE.TrainingService.GetTrainingDaysBetween(TESTOPENCLAUDE.CurrentUser.Id, first, first.AddDays(14)).
            Where(Function(d) Not d.IsRestDay).Select(Function(d) d.TrainingDate.Date))
        Return Enumerable.Range(0, 14).Select(Function(n) first.AddDays(n)).Where(Function(d) Not busy.Contains(d)).Take(5).ToList()
    End Function

    Protected Function DayLabel(day As Date) As String
        If day = Date.Today Then Return "Hoy"
        If day = Date.Today.AddDays(1) Then Return "Mañana"
        Return day.ToString("dddd", CultureInfo.GetCultureInfo("es-ES")).Substring(0, 3) & " " & day.Day.ToString(CultureInfo.InvariantCulture)
    End Function

    Protected Function DateLimit(sign As Integer) As String
        Return Date.Today.AddDays(sign * TESTOPENCLAUDE.TrainingService.MoveRangeDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function
</script>
<dialog class="day-move-dialog cal-add-dialog" data-cal-add-dialog>
    <div class="day-move-form" data-cal-add-form>
        <span class="eyebrow">Añadir entrenamiento</span>
        <h2 class="day-move-title" data-cal-add-title>Nuevo entrenamiento</h2>
        <%-- 0.160 y 0.161: generado, vacío (solo el material) o un día de favoritos (calendar-add.js). --%>
        <%-- 0.162: el día se elige aquí si se abre con [data-cal-add-pick]; en el calendario ya viene dado. --%>
        <div data-cal-when hidden>
            <span class="day-move-label" id="calWhenLabel">¿Qué día?</span>
            <div class="day-move-quick" role="group" aria-labelledby="calWhenLabel">
                <% For Each freeDay In FreeDays() %>
                <button type="button" class="day-move-chip" data-cal-when-day="<%= freeDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) %>" aria-pressed="false"><%: DayLabel(freeDay) %></button>
                <% Next %>
            </div>
            <div class="cal-when-other">
            <label class="day-move-label" for="calAddDate">Otro día</label>
            <input type="date" id="calAddDate" class="form-control" min="<%= DateLimit(-1) %>" max="<%= DateLimit(1) %>" />
            </div>
            <span class="day-move-label">¿Cómo?</span>
        </div>
        <div class="fav-tabs" role="group" aria-label="Cómo añadirlo">
            <button type="button" class="fav-tab" data-cal-tab="generate" aria-pressed="true">Generar</button>
            <button type="button" class="fav-tab" data-cal-tab="empty" aria-pressed="false">Desde cero</button>
            <button type="button" class="fav-tab" data-cal-tab="favorites" aria-pressed="false">Favoritos</button>
        </div>
        <p class="day-move-current" data-cal-hint></p>

        <div data-cal-panel="generate">
        <span class="day-move-label">Tipo de sesión</span>
        <div class="cal-add-types">
            <asp:Repeater ID="rptAddTypes" runat="server">
                <ItemTemplate>
                    <label class="cal-add-type">
                        <input type="radio" name="calAddType" value="<%#: Eval("Key") %>"<%# If(Container.ItemIndex = 0, " checked", "") %> />
                        <span><%#: Eval("Value") %></span>
                    </label>
                </ItemTemplate>
            </asp:Repeater>
        </div>

        <label class="day-move-label" for="calAddMinutes">Duración</label>
        <select class="form-select" id="calAddMinutes" name="minutes">
            <%= DurationOptionsHtml() %>
        </select>
        </div>

        <div data-cal-panel="generate empty">
        <span class="day-move-label">Material</span>
        <div class="cal-add-equipment">
            <asp:Repeater ID="rptAddEquipment" runat="server">
                <ItemTemplate>
                    <label class="cal-add-check">
                        <input type="checkbox" name="calAddEquipment" value="<%# Eval("Mask") %>"<%# If(IsDefaultEquipment(Eval("Mask")), " checked", "") %> />
                        <span><%#: Eval("Name") %></span>
                    </label>
                </ItemTemplate>
            </asp:Repeater>
        </div>
        <p class="day-move-hint">Sin material marcado, solo ejercicios con el peso corporal.</p>
        </div>

        <div data-cal-panel="favorites" hidden>
            <p class="swap-state" data-fd-state aria-live="polite"></p>
            <ul class="fav-list" data-fd-list></ul>
        </div>
        <p class="ex-edit-error" role="alert" data-cal-add-error></p>

        <div class="day-move-actions">
            <button type="button" class="btn btn-ghost" data-cal-add-cancel>Cancelar</button>
            <button type="button" class="btn btn-accent" data-cal-add-submit>Añadir</button>
        </div>
    </div>
</dialog>

<script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/favorite-days.js") %>"></script>
<script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/calendar-add.js") %>"></script>

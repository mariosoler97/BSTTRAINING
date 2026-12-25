Imports System.Globalization
Imports System.Web

''' <summary>Sesiones de surf del usuario: apuntar, ver el mes y borrar (SurfService).</summary>
Public Class Surf
    Inherits Page

    ''' <summary>Casilla del mes con los minutos de surf de ese día.</summary>
    Public Class SurfCell
        Public Property DayNumber As Integer
        Public Property CssClass As String
        Public Property Minutes As Integer
        Public Property Tooltip As String
        Public Property DateIso As String
        Public Property LongDate As String
        ''' <summary>Se puede apuntar una sesión ese día (hoy o hasta un año atrás).</summary>
        Public Property CanAdd As Boolean
        ''' <summary>HTML ya codificado: una gota por sesión.</summary>
        Public Property DropsHtml As String

        Public ReadOnly Property MinutesText As String
            Get
                Return Minutes.ToString(CultureInfo.InvariantCulture) & " min"
            End Get
        End Property
    End Class

    Protected ReadOnly Property TodayIso As String
        Get
            Return Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    ''' <summary>Al volver con un error, la ventana de nueva sesión se abre sola.</summary>
    Protected ReadOnly Property OpenAddDialog As Boolean
        Get
            Return pnlFormError.Visible
        End Get
    End Property

    ''' <summary>Lista de spots en JSON para el mapa (surf-spots.js).</summary>
    Protected ReadOnly Property SpotsJson As String
        Get
            Return SurfSpots.ToJson().Replace("</", "<\/")
        End Get
    End Property

    ''' <summary>Punto marcado en el mapa para «Otro sitio» (se conserva si hay un error).</summary>
    Protected ReadOnly Property PostedLat As String
        Get
            Return If(IsPostBack, ReadCoordinate("surfSpotLat", 90), Nothing)
        End Get
    End Property

    Protected ReadOnly Property PostedLon As String
        Get
            Return If(IsPostBack, ReadCoordinate("surfSpotLon", 180), Nothing)
        End Get
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        BindSpotOptions()
        If Not IsPostBack Then
            txtDate.Text = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            txtDate.Attributes("max") = txtDate.Text
            txtDate.Attributes("min") = Date.Today.AddDays(-SurfService.MaxDaysBack).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            LoadMonth()
        End If
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim parsedDate As Date
        Dim minutes As Integer
        Dim problem As String = ""
        If Not Date.TryParseExact(txtDate.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsedDate) Then
            problem = "Elige la fecha de la sesión."
        ElseIf Not Integer.TryParse(txtMinutes.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, minutes) Then
            problem = "Escribe la duración en minutos."
        Else
            Dim newId As Integer
            Dim energy As SurfEnergyResult = Nothing
            problem = SurfService.Add(CurrentUser.Id, parsedDate, minutes,
                                      Request.Form("surfSpot"), txtSpot.Text,
                                      ParseCoordinate(PostedLat), ParseCoordinate(PostedLon), txtNotes.Text,
                                      Request.Form("surfSlot"), newId, energy)
            If problem.Length = 0 Then
                ' Post/Redirect/Get: al recargar no se vuelve a enviar. Se abre el mes de la sesión y, si no se pudo
                ' copiar la energía, el aviso para escribirla (0.169).
                Dim url = "~/Surf.aspx?month=" & parsedDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) & "&saved=1&session=" & newId.ToString(CultureInfo.InvariantCulture)
                If energy IsNot Nothing AndAlso Not energy.Energy.HasValue Then
                    url &= "&energy=" & energy.Reason
                    If energy.Suggested.HasValue Then url &= "&near=" & energy.Suggested.Value.ToString(CultureInfo.InvariantCulture) & "&nearSlot=" & energy.SuggestedSlot
                End If
                Response.Redirect(url, False)
                Context.ApplicationInstance.CompleteRequest()
                Return
            End If
        End If

        If problem.Length > 0 Then
            pnlFormError.Visible = True
            litFormError.Text = HttpUtility.HtmlEncode(problem)
            LoadMonth()
        End If
    End Sub

    ''' <summary>Energía escrita a mano (0.169). Vacía, la quita. Devuelve { ok, message }.</summary>
    <System.Web.Services.WebMethod(EnableSession:=False)>
    <System.Web.Script.Services.ScriptMethod(ResponseFormat:=System.Web.Script.Services.ResponseFormat.Json)>
    Public Shared Function SaveEnergy(surfSessionId As Integer, energy As String) As Object
        Dim userId = CurrentUser.RequireId()
        ' «2.061», «2 061» o «2061 kJ» valen igual; los decimales no.
        Dim clean = System.Text.RegularExpressions.Regex.Replace(If(energy, ""), "(?i)kj|[\s.]", "")
        Dim value As Integer? = Nothing
        If clean.Length > 0 Then
            Dim parsed As Integer
            If Not Integer.TryParse(clean, NumberStyles.None, CultureInfo.InvariantCulture, parsed) Then
                Return New With {.ok = False, .message = "Escribe solo el número, sin decimales. Por ejemplo, 850."}
            End If
            value = parsed
        End If
        Dim problem = SurfService.SetEnergy(userId, surfSessionId, value)
        Return New With {.ok = problem.Length = 0, .message = problem}
    End Function

    ''' <summary>Por qué no se copió la energía al guardar (vacío = no hay aviso que mostrar).</summary>
    Protected ReadOnly Property EnergyAlertText As String
        Get
            If IsPostBack Then Return ""
            Select Case Request.QueryString("energy")
                Case SurfEnergyService.ReasonPast
                    Return "La sesión no es de hoy y Surf-Forecast solo publica la previsión de hoy en adelante, no la de días pasados."
                Case SurfEnergyService.ReasonSpot
                    Return "Este sitio no lo tenemos localizado en Surf-Forecast."
                Case SurfEnergyService.ReasonSlotGone
                    Return "Surf-Forecast ya ha quitado esa parte del día de su previsión." &
                           If(EnergySuggested.Length > 0, " Te proponemos la más cercana que sigue publicada (" & SurfEnergyService.SlotText(Request.QueryString("nearSlot")) & "); cámbiala si sabes la tuya.", "")
                Case SurfEnergyService.ReasonFailed
                    Return "Surf-Forecast no ha respondido o ha cambiado su página."
                Case Else
                    Return ""
            End Select
        End Get
    End Property

    ''' <summary>Energía propuesta en el aviso si la franja pedida ya no estaba.</summary>
    Protected ReadOnly Property EnergySuggested As String
        Get
            Dim value As Integer
            If Request.QueryString("energy") <> SurfEnergyService.ReasonSlotGone OrElse SurfEnergyService.SlotText(Request.QueryString("nearSlot")).Length = 0 Then Return ""
            If Not Integer.TryParse(Request.QueryString("near"), NumberStyles.None, CultureInfo.InvariantCulture, value) OrElse value > SurfEnergyService.MaxEnergy Then Return ""
            Return value.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    ''' <summary>Sesión recién guardada (0 = ninguna). SurfService comprueba que es del usuario.</summary>
    Protected ReadOnly Property SavedSessionId As Integer
        Get
            Dim id As Integer
            Return If(Integer.TryParse(Request.QueryString("session"), NumberStyles.None, CultureInfo.InvariantCulture, id), id, 0)
        End Get
    End Property

    ''' <summary>Marca la franja enviada si el formulario vuelve con un error (si no, la elige surf-calendar.js).</summary>
    Protected Function SlotChecked(slot As String) As String
        Return If(IsPostBack AndAlso Request.Form("surfSlot") = slot, " checked", "")
    End Function

    ''' <summary>«Borrar sesión» del detalle del día (surf-calendar.js rellena surfDeleteId).</summary>
    Protected Sub btnDelete_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Integer.TryParse(Request.Form("surfDeleteId"), NumberStyles.Integer, CultureInfo.InvariantCulture, id) Then
            SurfService.Delete(CurrentUser.Id, id)
        End If
        Response.Redirect("~/Surf.aspx?month=" & ReadMonth().ToString("yyyy-MM", CultureInfo.InvariantCulture), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub LoadMonth()
        Dim monthStart = ReadMonth()
        Dim gridStart = AppDates.GetMondayOfWeek(monthStart)
        Dim nextMonth = monthStart.AddMonths(1)
        ' Sesiones que se quedaron sin condiciones (Open-Meteo no respondió): se completa una por visita.
        If Not IsPostBack Then SurfConditionsService.FillMissing(CurrentUser.Id, gridStart, gridStart.AddDays(42), 1)
        Dim sessions = SurfService.GetBetween(CurrentUser.Id, gridStart, gridStart.AddDays(42))

        Dim cells As New List(Of SurfCell)
        For offset = 0 To 41
            Dim dateValue = gridStart.AddDays(offset)
            Dim sameDay = sessions.Where(Function(s) s.SessionDate.Date = dateValue).ToList()
            Dim classes As New List(Of String) From {"cal-cell"}
            If dateValue.Month <> monthStart.Month Then classes.Add("is-outside")
            If dateValue = Date.Today Then classes.Add("is-today")
            If sameDay.Count > 0 Then classes.Add("has-surf")
            cells.Add(New SurfCell With {
                .DayNumber = dateValue.Day,
                .CssClass = String.Join(" ", classes),
                .Minutes = sameDay.Sum(Function(s) s.DurationMinutes),
                .Tooltip = String.Join(" · ", sameDay.Select(Function(s) s.Title & " (" & s.DurationText & ")")),
                .DateIso = dateValue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                .LongDate = AppDates.FormatLongDate(dateValue),
                .CanAdd = dateValue <= Date.Today AndAlso dateValue >= Date.Today.AddDays(-SurfService.MaxDaysBack),
                .DropsHtml = BuildDropsHtml(sameDay, dateValue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), AppDates.FormatLongDate(dateValue))
            })
        Next
        rptCells.DataSource = cells
        rptCells.DataBind()

        ' Detalle de cada día con sesiones (se muestra en la ventana del día).
        Dim templates As New System.Text.StringBuilder()
        For Each grp In sessions.GroupBy(Function(s) s.SessionDate.Date).OrderBy(Function(g) g.Key)
            Dim title = AppDates.FormatLongDate(grp.Key)
            templates.AppendFormat(CultureInfo.InvariantCulture, "<template data-surf-day-template=""{0}"" data-title=""{1}"" data-can-add=""{2}"">",
                                   grp.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                                   HttpUtility.HtmlAttributeEncode(If(title.Length > 0, Char.ToUpper(title(0), CultureInfo.GetCultureInfo("es-ES")) & title.Substring(1), title)),
                                   If(grp.Key <= Date.Today AndAlso grp.Key >= Date.Today.AddDays(-SurfService.MaxDaysBack), "1", "0"))
            For Each surfSession In grp.OrderBy(Function(s) s.SurfSessionId)
                templates.Append(SurfDayHtml.SessionCard(surfSession))
            Next
            templates.Append("</template>")
        Next
        litDayTemplates.Text = templates.ToString()

        Dim monthSessions = sessions.Where(Function(s) s.SessionDate >= monthStart AndAlso s.SessionDate < nextMonth).ToList()
        rptSessions.DataSource = monthSessions
        rptSessions.DataBind()
        rptSessions.Visible = monthSessions.Count > 0
        phEmpty.Visible = monthSessions.Count = 0
        phConditionsCredit.Visible = monthSessions.Any(Function(s) s.HasConditions)
        phEnergyCredit.Visible = monthSessions.Any(Function(s) SurfEnergyService.SlotText(s.WaveEnergySource).Length > 0)

        litMonthTitle.Text = HttpUtility.HtmlEncode(AppDates.MonthName(monthStart.Month) & " " & monthStart.Year.ToString(CultureInfo.InvariantCulture))
        ' Resumen del mes: solo el número de sesiones (0.68.0, sin tiempo ni calorías).
        litMonthSummary.Text = HttpUtility.HtmlEncode(
            If(monthSessions.Count = 1, "1 sesión", monthSessions.Count.ToString(CultureInfo.InvariantCulture) & " sesiones"))

        lnkPrevMonth.NavigateUrl = "~/Surf.aspx?month=" & monthStart.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture)
        lnkNextMonth.NavigateUrl = "~/Surf.aspx?month=" & nextMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)

        Dim user = UserService.GetById(CurrentUser.Id)
        phWeightHint.Visible = monthSessions.Count > 0 AndAlso (user Is Nothing OrElse Not user.WeightKg.HasValue)

        ' Con el aviso de la energía no hace falta: ya dice que la sesión está guardada.
        If Not IsPostBack AndAlso EnergyAlertText.Length = 0 Then
            Dim message = ""
            If Request.QueryString("saved") = "1" Then
                Dim saved = sessions.FirstOrDefault(Function(s) s.SurfSessionId = SavedSessionId)
                message = "Sesión de surf guardada." & If(saved IsNot Nothing AndAlso saved.WaveEnergy.HasValue, " Energía: " & saved.WaveEnergyText & ".", "")
            ElseIf Request.QueryString("saved") = "energy" Then
                message = "Energía guardada."
            End If
            If message.Length > 0 Then
                ClientScript.RegisterStartupScript(Me.GetType(), "surfSaved",
                    "document.addEventListener('DOMContentLoaded',function(){if(window.forjaToast){window.forjaToast(" & HttpUtility.JavaScriptStringEncode(message, True) & ");}});", True)
            End If
        End If
    End Sub

    ''' <summary>Opciones del selector de spots, agrupadas por país o región. Por defecto, Bakio.</summary>
    Private Sub BindSpotOptions()
        Dim selected = If(IsPostBack, Request.Form("surfSpot"), Nothing)
        If String.IsNullOrWhiteSpace(selected) OrElse
           (SurfSpots.Find(selected) Is Nothing AndAlso Not IsCustom(selected)) Then
            selected = SurfSpots.DefaultKey
        End If
        Dim html As New System.Text.StringBuilder()
        For Each grp In SurfSpots.All.GroupBy(Function(sp) sp.Group)
            html.AppendFormat(CultureInfo.InvariantCulture, "<optgroup label=""{0}"">", HttpUtility.HtmlAttributeEncode(grp.Key))
            For Each spot In grp
                AppendOption(html, spot.Key, spot.Name, String.Equals(spot.Key, selected, StringComparison.OrdinalIgnoreCase))
            Next
            html.Append("</optgroup>")
        Next
        html.Append("<optgroup label=""Otro"">")
        AppendOption(html, SurfSpots.CustomKey, "Otro sitio…", IsCustom(selected))
        html.Append("</optgroup>")
        litSpotOptions.Text = html.ToString()
    End Sub

    Private Shared Sub AppendOption(html As System.Text.StringBuilder, value As String, text As String, isSelected As Boolean)
        html.AppendFormat(CultureInfo.InvariantCulture, "<option value=""{0}""{1}>{2}</option>",
                          HttpUtility.HtmlAttributeEncode(value), If(isSelected, " selected", ""), HttpUtility.HtmlEncode(text))
    End Sub

    Private Shared Function IsCustom(value As String) As Boolean
        Return String.Equals(value, SurfSpots.CustomKey, StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Una gota por sesión del día (como mucho 4 y «+N»); cada gota abre el detalle del día.</summary>
    Private Shared Function BuildDropsHtml(sameDay As List(Of SurfSession), iso As String, longDate As String) As String
        If sameDay.Count = 0 Then Return ""
        Const MaxDrops As Integer = 4
        Dim html As New System.Text.StringBuilder()
        For Each s In sameDay.Take(MaxDrops)
            Dim label = s.Title & " (" & s.DurationText & ")"
            html.Append("<button type=""button"" class=""surf-drop"" data-surf-day=""").Append(HttpUtility.HtmlAttributeEncode(iso)).Append("""")
            html.Append(" title=""").Append(HttpUtility.HtmlAttributeEncode(label)).Append("""")
            html.Append(" aria-label=""").Append(HttpUtility.HtmlAttributeEncode(label & ", " & longDate)).Append(""">")
            html.Append("<svg viewBox=""0 0 24 24"" width=""14"" height=""14"" aria-hidden=""true""><path d=""M12 2.5c-.4 0-.7.2-.9.5C9.4 5.6 5.5 11 5.5 14.5a6.5 6.5 0 0 0 13 0C18.5 11 14.6 5.6 12.9 3c-.2-.3-.5-.5-.9-.5z"" fill=""currentColor""></path></svg>")
            html.Append("</button>")
        Next
        If sameDay.Count > MaxDrops Then
            html.Append("<span class=""surf-drops-more"">+").Append((sameDay.Count - MaxDrops).ToString(CultureInfo.InvariantCulture)).Append("</span>")
        End If
        Return html.ToString()
    End Function

    Private Function ReadCoordinate(field As String, limit As Double) As String
        Dim value = ParseCoordinate(Request.Form(field))
        If Not value.HasValue OrElse Math.Abs(value.Value) > limit Then Return Nothing
        Return value.Value.ToString("0.#####", CultureInfo.InvariantCulture)
    End Function

    Private Shared Function ParseCoordinate(text As String) As Double?
        Dim value As Double
        If String.IsNullOrWhiteSpace(text) Then Return Nothing
        If Not Double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, value) Then Return Nothing
        If Double.IsNaN(value) OrElse Double.IsInfinity(value) Then Return Nothing
        Return value
    End Function

    Private Function ReadMonth() As Date
        Dim value = Request.QueryString("month")
        Dim parsed As Date
        If Not String.IsNullOrWhiteSpace(value) AndAlso Date.TryParseExact(value & "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
            Return parsed
        End If
        Return AppDates.StartOfMonth(Date.Today)
    End Function

End Class

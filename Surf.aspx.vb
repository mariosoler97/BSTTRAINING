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
            problem = SurfService.Add(CurrentUser.Id, parsedDate, minutes,
                                      Request.Form("surfSpot"), txtSpot.Text,
                                      ParseCoordinate(PostedLat), ParseCoordinate(PostedLon), txtNotes.Text)
        End If

        If problem.Length > 0 Then
            pnlFormError.Visible = True
            litFormError.Text = HttpUtility.HtmlEncode(problem)
            LoadMonth()
            Return
        End If
        ' Post/Redirect/Get: al recargar no se vuelve a enviar. Se abre el mes de la sesión.
        Response.Redirect("~/Surf.aspx?month=" & parsedDate.ToString("yyyy-MM", CultureInfo.InvariantCulture) & "&saved=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    ''' <summary>«Borrar sesión» del detalle del día (surf-calendar.js rellena surfDeleteId).</summary>
    Protected Sub btnDelete_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Integer.TryParse(Request.Form("surfDeleteId"), NumberStyles.Integer, CultureInfo.InvariantCulture, id) Then
            SurfService.Delete(CurrentUser.Id, id)
        End If
        Response.Redirect(Request.RawUrl.Replace("&saved=1", "").Replace("?saved=1", ""), False)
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

        litMonthTitle.Text = HttpUtility.HtmlEncode(AppDates.MonthName(monthStart.Month) & " " & monthStart.Year.ToString(CultureInfo.InvariantCulture))
        Dim totalMinutes = monthSessions.Sum(Function(s) s.DurationMinutes)
        Dim kcal = monthSessions.Sum(Function(s) s.Calories)
        litMonthSummary.Text = HttpUtility.HtmlEncode(
            If(monthSessions.Count = 1, "1 sesión", monthSessions.Count.ToString(CultureInfo.InvariantCulture) & " sesiones") &
            If(totalMinutes > 0, " · " & AppDates.FormatDuration(totalMinutes * 60) & " en el agua", "") &
            If(kcal > 0, " · " & CalorieEstimator.Text(kcal), ""))

        lnkPrevMonth.NavigateUrl = "~/Surf.aspx?month=" & monthStart.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture)
        lnkNextMonth.NavigateUrl = "~/Surf.aspx?month=" & nextMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)

        Dim user = UserService.GetById(CurrentUser.Id)
        phWeightHint.Visible = monthSessions.Count > 0 AndAlso (user Is Nothing OrElse Not user.WeightKg.HasValue)

        If Request.QueryString("saved") = "1" AndAlso Not IsPostBack Then
            ClientScript.RegisterStartupScript(Me.GetType(), "surfSaved",
                "document.addEventListener('DOMContentLoaded',function(){if(window.forjaToast){window.forjaToast('Sesión de surf guardada.');}});", True)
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

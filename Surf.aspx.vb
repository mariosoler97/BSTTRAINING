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

        Public ReadOnly Property MinutesText As String
            Get
                Return Minutes.ToString(CultureInfo.InvariantCulture) & " min"
            End Get
        End Property
    End Class

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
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
        Dim intensity As Integer
        Dim problem As String = ""
        If Not Date.TryParseExact(txtDate.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsedDate) Then
            problem = "Elige la fecha de la sesión."
        ElseIf Not Integer.TryParse(txtMinutes.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, minutes) Then
            problem = "Escribe la duración en minutos."
        ElseIf Not Integer.TryParse(rblIntensity.SelectedValue, intensity) Then
            problem = "Elige la intensidad."
        Else
            problem = SurfService.Add(CurrentUser.Id, parsedDate, minutes, intensity, txtSpot.Text, txtNotes.Text)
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

    Protected Sub rptSessions_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        If e.CommandName <> "Delete" Then Return
        Dim id As Integer
        If Integer.TryParse(CStr(e.CommandArgument), id) Then SurfService.Delete(CurrentUser.Id, id)
        Response.Redirect(Request.RawUrl.Replace("&saved=1", "").Replace("?saved=1", ""), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub LoadMonth()
        Dim monthStart = ReadMonth()
        Dim gridStart = AppDates.GetMondayOfWeek(monthStart)
        Dim nextMonth = monthStart.AddMonths(1)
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
                .Tooltip = String.Join(" · ", sameDay.Select(Function(s) s.Title & " (" & s.DurationText & ")"))
            })
        Next
        rptCells.DataSource = cells
        rptCells.DataBind()

        Dim monthSessions = sessions.Where(Function(s) s.SessionDate >= monthStart AndAlso s.SessionDate < nextMonth).ToList()
        rptSessions.DataSource = monthSessions
        rptSessions.DataBind()
        rptSessions.Visible = monthSessions.Count > 0
        phEmpty.Visible = monthSessions.Count = 0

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

    Private Function ReadMonth() As Date
        Dim value = Request.QueryString("month")
        Dim parsed As Date
        If Not String.IsNullOrWhiteSpace(value) AndAlso Date.TryParseExact(value & "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
            Return parsed
        End If
        Return AppDates.StartOfMonth(Date.Today)
    End Function

End Class

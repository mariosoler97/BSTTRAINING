Imports System.Globalization
Imports System.Text
Imports System.Web

Public Class StatsPage
    Inherits Page

    Private Shared ReadOnly Spanish As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Private Shared ReadOnly Periods As New List(Of KeyValuePair(Of String, String)) From {
        New KeyValuePair(Of String, String)("30", "30 días"),
        New KeyValuePair(Of String, String)("90", "90 días"),
        New KeyValuePair(Of String, String)("365", "12 meses"),
        New KeyValuePair(Of String, String)("all", "Todo")
    }

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim layout = TryCast(Master, SiteMaster)
        Dim viewer = If(layout Is Nothing, Nothing, layout.CurrentAppUser)
        If viewer Is Nothing Then Return

        Dim period = ReadPeriod()
        Dim onlyMe = String.Equals(Request.QueryString("scope"), "me", StringComparison.OrdinalIgnoreCase)
        Dim filter As New StatsFilter With {
            .FromDate = PeriodStart(period),
            .OnlyUserId = If(onlyMe, CType(viewer.UserId, Integer?), Nothing)
        }

        litTitle.Text = If(onlyMe, "Mis estadísticas", "Estadísticas del club")
        litLead.Text = If(onlyMe,
            "Tu actividad: sesiones, ejercicios que más repites y los días en los que más entrenas.",
            "Actividad de todo el club: quién entrena más, qué ejercicios se hacen más y cuándo.")
        litScopeLinks.Text = BuildLinks({New KeyValuePair(Of String, String)("club", "Club"), New KeyValuePair(Of String, String)("me", "Solo yo")},
                                        If(onlyMe, "me", "club"), Function(key) BuildUrl(period, key))
        litPeriodLinks.Text = BuildLinks(Periods, period, Function(key) BuildUrl(key, If(onlyMe, "me", "club")))

        Dim summary = StatsService.GetSummary(filter)
        litSessions.Text = summary.Sessions.ToString("N0", Spanish)
        litHours.Text = (summary.Minutes / 60.0).ToString(If(summary.Minutes < 600, "N1", "N0"), Spanish)
        litAverage.Text = summary.AverageMinutes.ToString("N0", Spanish)
        If onlyMe Then
            Dim weeks = StatsService.GetWeeklySessions(viewer.UserId, 12)
            litThird.Text = weeks.Where(Function(w) w.Value > 0).Count().ToString(CultureInfo.InvariantCulture) & "/12"
            litThirdLabel.Text = "Semanas activas (últimas 12)"
        Else
            litThird.Text = summary.ActiveUsers.ToString("N0", Spanish)
            litThirdLabel.Text = "Usuarios activos"
        End If

        pnlUsers.Visible = Not onlyMe
        If Not onlyMe Then
            litUsersNote.Text = HttpUtility.HtmlEncode(If(viewer.IsAdmin,
                "Sesiones completadas en el periodo. Como administrador ves a todos los usuarios.",
                "Sesiones completadas en el periodo. Solo aparecen quienes comparten su progreso."))
            Dim users = StatsService.GetTopUsers(filter, viewer.UserId, viewer.IsAdmin, 10)
            litTopUsers.Text = OrEmpty(users, ChartHtml.HorizontalBars(users, True, "Usuarios más activos"))
        End If

        Dim exercises = StatsService.GetTopExercises(filter, 10)
        litTopExercises.Text = OrEmpty(exercises, ChartHtml.HorizontalBars(exercises, True, "Ejercicios más realizados"))

        Dim weekly = StatsService.GetWeeklySessions(filter.OnlyUserId, 12)
        litWeekly.Text = ChartHtml.Columns(weekly, "Sesiones por semana")

        Dim weekdays = StatsService.GetSessionsByWeekday(filter)
        litWeekdays.Text = If(weekdays.All(Function(d) d.Value = 0), EmptyChart(), ChartHtml.Columns(weekdays, "Sesiones por día de la semana"))

        Dim categories = StatsService.GetWorkByCategory(filter)
        litCategories.Text = OrEmpty(categories, ChartHtml.HorizontalBars(categories, False, "Series por tipo de trabajo"))
    End Sub

    Private Function ReadPeriod() As String
        Dim value = Request.QueryString("p")
        For Each item In Periods
            If String.Equals(item.Key, value, StringComparison.OrdinalIgnoreCase) Then Return item.Key
        Next
        Return "90"
    End Function

    Private Shared Function PeriodStart(period As String) As DateTime
        Dim days As Integer
        If Integer.TryParse(period, NumberStyles.None, CultureInfo.InvariantCulture, days) Then Return Date.Today.AddDays(-(days - 1))
        Return New DateTime(2000, 1, 1)
    End Function

    Private Function BuildUrl(period As String, scope As String) As String
        Dim url = ResolveUrl("~/Stats.aspx") & "?p=" & HttpUtility.UrlEncode(period)
        If scope = "me" Then url &= "&scope=me"
        Return url
    End Function

    Private Shared Function BuildLinks(items As IEnumerable(Of KeyValuePair(Of String, String)), current As String, urlFor As Func(Of String, String)) As String
        Dim html As New StringBuilder()
        For Each item In items
            Dim active = String.Equals(item.Key, current, StringComparison.OrdinalIgnoreCase)
            html.Append("<a class=""segmented-item").Append(If(active, " is-active", "")).Append(""" href=""").Append(HttpUtility.HtmlAttributeEncode(urlFor(item.Key))).Append("""")
            If active Then html.Append(" aria-current=""true""")
            html.Append(">").Append(HttpUtility.HtmlEncode(item.Value)).Append("</a>")
        Next
        Return html.ToString()
    End Function

    Private Shared Function OrEmpty(bars As List(Of ChartBar), html As String) As String
        Return If(bars.Count = 0, EmptyChart(), html)
    End Function

    Private Shared Function EmptyChart() As String
        Return "<p class=""chart-empty"">Todavía no hay sesiones completadas en este periodo.</p>"
    End Function

End Class

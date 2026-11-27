Imports System.Globalization
Imports System.Web

Public Class Calendar
    Inherits Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            LoadCalendar()
        End If
    End Sub

    Private Sub LoadCalendar()
        Dim monthStart = ReadMonth()
        Dim gridStart = AppDates.GetMondayOfWeek(monthStart)
        Dim gridEnd = gridStart.AddDays(42)

        Dim days = TrainingService.GetTrainingDaysBetween(CurrentUser.Id, gridStart, gridEnd)
        Dim byDate As New Dictionary(Of Date, TrainingDay)
        For Each day In days
            byDate(day.TrainingDate.Date) = day
        Next

        Dim events = ClubEventService.GetBetween(gridStart, gridEnd.AddDays(-1))
        Dim cells As New List(Of CalendarCell)
        For offset = 0 To 41
            Dim dateValue = gridStart.AddDays(offset)
            Dim cell As New CalendarCell With {
                .CellDate = dateValue,
                .DayNumber = dateValue.Day,
                .IsCurrentMonth = dateValue.Month = monthStart.Month AndAlso dateValue.Year = monthStart.Year,
                .IsToday = dateValue.Date = Date.Today
            }

            Dim day As TrainingDay = Nothing
            If byDate.TryGetValue(dateValue.Date, day) Then
                cell.IsRestDay = day.IsRestDay
                cell.HasTraining = Not day.IsRestDay
                cell.IsCompleted = day.IsCompleted
                cell.Title = day.Title
                cell.Url = "Day.aspx?id=" & day.TrainingDayId.ToString(CultureInfo.InvariantCulture)
                cell.StatusText = If(day.IsRestDay, "Descanso", If(day.IsCompleted, "Completado", "Planificado"))
            End If

            Dim dayEvents = events.Where(Function(ev) ev.Covers(dateValue)).ToList()
            If dayEvents.Count > 0 Then
                cell.EventText = String.Join(" · ", dayEvents.Select(Function(ev) ev.ShortText))
                cell.EventCss = If(dayEvents.Any(Function(ev) ev.VenueReserved), "is-reserved", "is-club")
            End If

            cells.Add(cell)
        Next

        rptCells.DataSource = cells
        rptCells.DataBind()

        litMonthTitle.Text = HttpUtility.HtmlEncode(AppDates.MonthName(monthStart.Month) & " " & monthStart.Year.ToString(CultureInfo.InvariantCulture))
        Dim monthDays = days.Where(Function(d) d.TrainingDate.Month = monthStart.Month AndAlso d.TrainingDate.Year = monthStart.Year AndAlso Not d.IsRestDay).ToList()
        litMonthSummary.Text = monthDays.Count.ToString(CultureInfo.InvariantCulture) & " entrenamientos · " &
            monthDays.Where(Function(d) d.IsCompleted).Count().ToString(CultureInfo.InvariantCulture) & " completados"

        lnkPrevMonth.NavigateUrl = "~/Calendar.aspx?month=" & monthStart.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture)
        lnkNextMonth.NavigateUrl = "~/Calendar.aspx?month=" & monthStart.AddMonths(1).ToString("yyyy-MM", CultureInfo.InvariantCulture)

        LoadHistory()
    End Sub

    Private Function ReadMonth() As Date
        Dim value = Request.QueryString("month")
        If Not String.IsNullOrWhiteSpace(value) Then
            Dim parsed As Date
            If Date.TryParseExact(value & "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
                Return parsed
            End If
        End If
        Return AppDates.StartOfMonth(Date.Today)
    End Function

    Private Sub LoadHistory()
        Dim sessions = TrainingService.GetRecentSessions(CurrentUser.Id, 20)
        rptHistory.Visible = sessions.Count > 0
        pnlNoHistory.Visible = sessions.Count = 0
        If sessions.Count > 0 Then
            rptHistory.DataSource = sessions
            rptHistory.DataBind()
        End If
    End Sub

End Class

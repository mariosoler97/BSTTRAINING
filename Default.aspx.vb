Imports System.Web

Public Class _Default
    Inherits Page

    Private _planProgressPercent As Integer = 0

    Public ReadOnly Property PlanProgressPercent As Integer
        Get
            Return _planProgressPercent
        End Get
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            LoadDashboard()
        End If
    End Sub

    Private Sub LoadDashboard()
        Dim nextWeek = AppDates.GetNextWeekStart()
        Dim plan = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, nextWeek)
        Dim isNextWeek = plan IsNot Nothing

        If plan Is Nothing Then
            plan = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, AppDates.GetMondayOfWeek(Date.Today))
            isNextWeek = False
        End If

        pnlNoPlan.Visible = plan Is Nothing
        pnlPlan.Visible = plan IsNot Nothing

        If plan IsNot Nothing Then
            _planProgressPercent = plan.ProgressPercent
            litPlanKicker.Text = If(isNextWeek, "Próxima semana", "Semana en curso")
            litPlanTitle.Text = HttpUtility.HtmlEncode(plan.Title)
            litPlanRange.Text = HttpUtility.HtmlEncode(plan.WeekRangeText)
            litPlanEquipment.Text = HttpUtility.HtmlEncode(plan.EquipmentText)
            litPlanProgressLabel.Text = plan.CompletedDayCount.ToString() & " de " & plan.TrainingDayCount.ToString() & " días entrenados"
            litPlanProgressPercent.Text = plan.ProgressPercent.ToString() & "%"
            lnkPlan.NavigateUrl = "~/Week.aspx?week=" & plan.WeekParam

            rptWeekStrip.DataSource = plan.Days
            rptWeekStrip.DataBind()

            Dim continueDay = FindContinueDay(plan)
            If continueDay IsNot Nothing Then
                lnkContinue.Visible = True
                lnkContinue.Text = "Continuar · " & continueDay.DayName
                lnkContinue.NavigateUrl = "~/Day.aspx?id=" & continueDay.TrainingDayId.ToString()
            Else
                lnkContinue.Visible = False
            End If
        End If

        LoadStats()
        LoadRecentSessions()
    End Sub

    Private Function FindContinueDay(plan As Training) As TrainingDay
        Dim pending = plan.Days.Where(Function(d) Not d.IsRestDay AndAlso Not d.IsCompleted).ToList()
        If pending.Count = 0 Then
            Return plan.Days.FirstOrDefault(Function(d) Not d.IsRestDay)
        End If

        Dim upcoming = pending.FirstOrDefault(Function(d) d.TrainingDate.Date >= Date.Today)
        If upcoming IsNot Nothing Then Return upcoming
        Return pending(0)
    End Function

    Private Sub LoadStats()
        Dim stats = TrainingService.GetDashboardStats(CurrentUser.Id)
        litStatSessions.Text = stats.TotalSessions.ToString()
        litStatMinutes.Text = stats.TotalMinutes.ToString()
        litStatMonth.Text = stats.MonthSessions.ToString()
        litStatStreak.Text = stats.StreakDays.ToString()
    End Sub

    Private Sub LoadRecentSessions()
        Dim sessions = TrainingService.GetRecentSessions(CurrentUser.Id, 5)
        rptRecent.Visible = sessions.Count > 0
        pnlNoRecent.Visible = sessions.Count = 0
        If sessions.Count > 0 Then
            rptRecent.DataSource = sessions
            rptRecent.DataBind()
        End If
    End Sub

End Class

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

    ''' <summary>Entrenamientos que el club propone para hoy (ClubWorkouts), con el estado de este usuario.</summary>
    Private Sub LoadClubToday()
        Dim userId = CurrentUser.Id
        Dim items = ClubWorkoutService.GetForDate(Date.Today).Select(Function(w)
                                                                         Dim dayId = TrainingService.GetClubWorkoutDayId(userId, w.ClubWorkoutId)
                                                                         Dim day = If(dayId > 0, TrainingService.GetTrainingDay(userId, dayId), Nothing)
                                                                         Return New With {
                                                                             .Workout = w,
                                                                             .DayId = dayId,
                                                                             .Done = day IsNot Nothing AndAlso day.IsCompleted,
                                                                             .Minutes = ClubWorkoutService.EstimateMinutes(ClubWorkoutService.BuildBlocks(w))
                                                                         }
                                                                     End Function).ToList()
        pnlClubToday.Visible = items.Count > 0
        rptClubToday.DataSource = items
        rptClubToday.DataBind()
    End Sub

    Protected Sub rptClubToday_ItemCommand(source As Object, e As System.Web.UI.WebControls.RepeaterCommandEventArgs)
        If e.CommandName <> "Take" Then Return
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, System.Globalization.CultureInfo.InvariantCulture), id) Then Return
        Dim workout = ClubWorkoutService.GetById(id)
        If workout Is Nothing OrElse Not workout.IsActive OrElse workout.WorkoutDate.Date <> Date.Today Then
            Response.Redirect("~/Default.aspx", False)
            Context.ApplicationInstance.CompleteRequest()
            Return
        End If
        Dim dayId = TrainingService.AddClubWorkoutToPlan(CurrentUser.Id, workout)
        Response.Redirect("~/Day.aspx?id=" & dayId.ToString(System.Globalization.CultureInfo.InvariantCulture), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub LoadDashboard()
        LoadClubToday()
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
        Dim pending = plan.Days.Where(Function(d) Not d.IsRestDay AndAlso Not d.IsSuspended AndAlso Not d.IsCompleted).ToList()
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

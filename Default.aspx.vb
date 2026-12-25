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
        ' La semana en curso; la próxima solo si esta no tiene plan o ya está entera (0.130).
        Dim current = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, AppDates.GetMondayOfWeek(Date.Today))
        Dim upcoming = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, AppDates.GetNextWeekStart())
        Dim plan = current
        If upcoming IsNot Nothing AndAlso (current Is Nothing OrElse current.CompletedDayCount >= current.TrainingDayCount) Then plan = upcoming

        pnlNoPlan.Visible = plan Is Nothing
        pnlPlan.Visible = plan IsNot Nothing

        If plan IsNot Nothing Then
            _planProgressPercent = plan.ProgressPercent
            litPlanKicker.Text = If(plan Is upcoming, "Próxima semana", "Semana en curso")
            litPlanTitle.Text = HttpUtility.HtmlEncode(plan.WeekRangeText)
            litPlanEquipment.Text = HttpUtility.HtmlEncode(plan.EquipmentText)
            litPlanProgressLabel.Text = plan.CompletedDayCount.ToString() & " de " & plan.TrainingDayCount.ToString() & " días entrenados"
            litPlanProgressPercent.Text = plan.ProgressPercent.ToString() & "%"
            lnkPlan.NavigateUrl = "~/Week.aspx?week=" & plan.WeekParam
            lnkContinue.NavigateUrl = lnkPlan.NavigateUrl

            rptWeekStrip.DataSource = plan.Days
            rptWeekStrip.DataBind()
        End If

        LoadFocus(plan IsNot Nothing, upcoming)
        LoadSteps()
        LoadStats()
        LoadRecentSessions()
    End Sub

    ''' <summary>Primeros pasos (0.165): crear la semana, hacer un entrenamiento y valorarlo. Solo el siguiente lleva botón.</summary>
    Private Sub LoadSteps()
        Dim steps = TrainingService.GetFirstSteps(CurrentUser.Id)
        pnlSteps.Visible = steps.IsVisible
        If Not steps.IsVisible Then Return
        Dim done = {steps.HasWorkout, steps.HasSession, steps.HasRating}
        Dim current = Array.IndexOf(done, False)
        Dim state = Function(index As Integer) If(done(index), "is-done", If(index = current, "is-next", "is-later"))
        Dim dayUrl = If(steps.NextDayId > 0, "~/Day.aspx?id=" & steps.NextDayId.ToString(System.Globalization.CultureInfo.InvariantCulture), "~/CreatePlan.aspx")
        litStepsText.Text = done.Where(Function(d) d).Count().ToString() & " de 3 hechos"
        rptSteps.DataSource = {
            New With {.State = state(0), .Title = "Crea tu semana", .Text = "Elige tu material y los días que entrenas.", .Url = "~/CreatePlan.aspx", .Action = "Crear"},
            New With {.State = state(1), .Title = "Haz tu primer entrenamiento", .Text = "El temporizador te guía serie a serie.", .Url = dayUrl, .Action = If(steps.NextDayId > 0, "Abrir", "Crear")},
            New With {.State = state(2), .Title = "Valora cómo ha ido", .Text = "Con el esfuerzo ajustamos tu próxima semana.", .Url = "~/Day.aspx?id=" & steps.LastDoneDayId.ToString(System.Globalization.CultureInfo.InvariantCulture), .Action = "Valorar"}
        }
        rptSteps.DataBind()
    End Sub

    ''' <summary>
    ''' Lo primero del inicio (0.130): el entrenamiento de hoy; si ya está hecho, la enhorabuena y el siguiente;
    ''' si hoy no toca, el próximo; y si no queda ninguno por delante, el que se quedó pendiente esta semana.
    ''' </summary>
    Private Sub LoadFocus(hasPlan As Boolean, upcoming As Training)
        Dim today = Date.Today
        Dim days = TrainingService.GetTrainingDaysBetween(CurrentUser.Id, AppDates.GetMondayOfWeek(today), AppDates.GetNextWeekStart().AddDays(7)).
            Where(Function(d) Not d.IsRestDay AndAlso Not d.IsSuspended).ToList()
        Dim todayPending = days.FirstOrDefault(Function(d) d.TrainingDate.Date = today AndAlso Not d.IsCompleted)
        Dim todayDone = days.LastOrDefault(Function(d) d.TrainingDate.Date = today AndAlso d.IsCompleted)
        Dim nextDay = days.FirstOrDefault(Function(d) d.TrainingDate.Date > today AndAlso Not d.IsCompleted)
        Dim lateDay = days.LastOrDefault(Function(d) d.TrainingDate.Date < today AndAlso Not d.IsCompleted)

        pnlFocus.Visible = hasPlan OrElse days.Count > 0
        pnlIntro.Visible = Not pnlFocus.Visible
        If Not pnlFocus.Visible Then Return

        lnkNextPlan.Text = If(upcoming Is Nothing, "Crear la próxima semana", "Ver la próxima semana")
        lnkNextPlan.NavigateUrl = If(upcoming Is Nothing, "~/CreatePlan.aspx", "~/Week.aspx?week=" & AppDates.WeekStartParam(AppDates.GetNextWeekStart()))

        If todayPending IsNot Nothing Then
            ShowFocus(todayPending, "Hoy · " & AppDates.FormatLongDate(today), "Ir al entrenamiento")
            ShowOther("Te quedó pendiente", lateDay)
        ElseIf todayDone IsNot Nothing Then
            pnlFocus.CssClass &= " is-done"
            ShowFocus(todayDone, "Hecho hoy", "Ver el entrenamiento")
            litFocusText.Text = "¡Buen trabajo! Ya cuenta en tu historial."
            lnkFocus.CssClass = "btn btn-ghost btn-lg"
            ShowOther("Siguiente", nextDay)
        ElseIf nextDay IsNot Nothing Then
            ShowFocus(nextDay, "Hoy no toca · próximo: " & AppDates.FormatLongDate(nextDay.TrainingDate), "Ver el entrenamiento")
            ShowOther("Te quedó pendiente", lateDay)
        ElseIf lateDay IsNot Nothing Then
            ShowFocus(lateDay, "Te quedó pendiente · " & AppDates.FormatLongDate(lateDay.TrainingDate), "Ir al entrenamiento")
        Else
            pnlFocus.CssClass &= " is-done"
            litFocusKicker.Text = "Semana en curso"
            litFocusTitle.Text = "No te queda nada pendiente"
            litFocusText.Text = "Crea la próxima semana cuando quieras."
            pnlFocusMeta.Visible = False
            lnkFocus.Text = lnkNextPlan.Text
            lnkFocus.NavigateUrl = lnkNextPlan.NavigateUrl
            lnkNextPlan.Visible = False
        End If
    End Sub

    Private Sub ShowFocus(summary As TrainingDay, kicker As String, action As String)
        ' El listado no trae los bloques: se lee el día entero.
        Dim day = If(TrainingService.GetTrainingDay(CurrentUser.Id, summary.TrainingDayId), summary)
        litFocusKicker.Text = HttpUtility.HtmlEncode(kicker)
        litFocusTitle.Text = HttpUtility.HtmlEncode(day.Title)
        litFocusText.Text = HttpUtility.HtmlEncode(day.Focus)
        litFocusMinutes.Text = day.EstimatedMinutes.ToString()
        litFocusBlocks.Text = day.BlockCount.ToString()
        litFocusEquipment.Text = HttpUtility.HtmlEncode(day.EquipmentText)
        lnkFocus.Text = action
        lnkFocus.NavigateUrl = "~/" & day.DayUrl
    End Sub

    Private Sub ShowOther(label As String, day As TrainingDay)
        lnkFocusOther.Visible = day IsNot Nothing
        If day Is Nothing Then Return
        lnkFocusOther.Text = HttpUtility.HtmlEncode(label & ": " & day.DayName.ToLowerInvariant() & " · " & day.Title) & "&nbsp;→"
        lnkFocusOther.NavigateUrl = "~/" & day.DayUrl
    End Sub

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

Imports System.Web

Public Class Week
    Inherits Page

    Private _weekProgress As Integer = 0

    Public ReadOnly Property WeekProgress As Integer
        Get
            Return _weekProgress
        End Get
    End Property

    ''' <summary>Semanas a las que se puede copiar un plan (0.102): de 4 semanas antes de la actual a 8 después.</summary>
    Private Shared Function CopyTargets(source As Date) As List(Of Date)
        Dim first = AppDates.GetMondayOfWeek(Date.Today).AddDays(-28)
        Dim result As New List(Of Date)
        For i = 0 To 12
            Dim week = first.AddDays(7 * i)
            If week <> source Then result.Add(week)
        Next
        Return result
    End Function

    ''' <summary>«Copiar semana»: ventana para elegir a qué semana se copia este plan (por defecto, la siguiente).</summary>
    Private Sub ConfigureCopy(weekStart As Date)
        hfWeekStart.Value = AppDates.WeekStartParam(weekStart)
        Dim userId = CurrentUser.Id
        Dim thisWeek = AppDates.GetMondayOfWeek(Date.Today)
        ddlCopyWeek.Items.Clear()
        For Each week In CopyTargets(weekStart)
            ' Una semana con entrenamientos hechos no se sustituye (son historial).
            If TrainingService.WeekHasCompletedSessions(userId, week) Then Continue For
            Dim label = AppDates.FormatWeekRange(week)
            If week = thisWeek Then label &= " (esta semana)"
            If week = thisWeek.AddDays(7) Then label &= " (la próxima)"
            Dim hasPlan = TrainingService.GetTrainingByWeekStart(userId, week) IsNot Nothing
            If hasPlan Then label &= " · ya tiene plan"
            Dim item As New ListItem(label, AppDates.WeekStartParam(week))
            If hasPlan Then item.Attributes("data-has-plan") = "1"
            If week = weekStart.AddDays(7) Then item.Selected = True
            ddlCopyWeek.Items.Add(item)
        Next
        phCopyWeek.Visible = ddlCopyWeek.Items.Count > 0
    End Sub

    Protected Sub btnCopyWeek_Click(sender As Object, e As EventArgs)
        Dim source = AppDates.TryParseWeek(hfWeekStart.Value)
        Dim chosen = AppDates.TryParseWeek(ddlCopyWeek.SelectedValue)
        If Not source.HasValue OrElse Not chosen.HasValue OrElse Not CopyTargets(AppDates.GetMondayOfWeek(source.Value)).Contains(AppDates.GetMondayOfWeek(chosen.Value)) Then
            LoadWeek()
            Return
        End If
        Dim target = AppDates.GetMondayOfWeek(chosen.Value)
        Try
            TrainingService.CopyWeek(CurrentUser.Id, source.Value, target)
        Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidOperationException
            Response.Redirect("~/Week.aspx?week=" & AppDates.WeekStartParam(source.Value) & "&copied=0", False)
            Context.ApplicationInstance.CompleteRequest()
            Return
        End Try
        Response.Redirect("~/Week.aspx?week=" & AppDates.WeekStartParam(target) & "&copied=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            LoadWeek()
        End If
    End Sub

    ''' <summary>Semana que se ve: «Añadir entrenamiento» propone antes sus días libres (0.162).</summary>
    Protected Property AddWorkoutWeek As Date?

    Private Sub LoadWeek()
        Dim requested = Request.QueryString("week")
        Dim plan As Training = Nothing

        If Not String.IsNullOrWhiteSpace(requested) Then
            Dim parsed = AppDates.TryParseWeek(requested)
            If parsed.HasValue Then plan = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, parsed.Value)
        End If

        If plan Is Nothing AndAlso String.IsNullOrWhiteSpace(requested) Then
            plan = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, AppDates.GetNextWeekStart())
            If plan Is Nothing Then plan = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, AppDates.GetMondayOfWeek(Date.Today))
            If plan Is Nothing Then plan = TrainingService.GetLatestTraining(CurrentUser.Id)
        End If

        If plan Is Nothing Then
            pnlEmpty.Visible = True
            pnlWeek.Visible = False
            Return
        End If

        pnlEmpty.Visible = False
        pnlWeek.Visible = True
        Title = "Semana"

        ConfigureCopy(plan.WeekStart)
        AddWorkoutWeek = plan.WeekStart

        _weekProgress = plan.ProgressPercent
        Dim thisWeek = AppDates.GetMondayOfWeek(Date.Today)
        litWeekEyebrow.Text = If(plan.WeekStart = thisWeek, "Esta semana", If(plan.WeekStart = thisWeek.AddDays(7), "Próxima semana", If(plan.WeekStart = thisWeek.AddDays(-7), "Semana pasada", "Semana")))
        litWeekTitle.Text = HttpUtility.HtmlEncode(plan.WeekRangeText)
        Dim boxingDays = plan.BoxingDays
        If boxingDays <= 0 AndAlso plan.IncludeBoxing Then
            boxingDays = plan.Days.Where(Function(d) Not d.IsRestDay AndAlso d.Title IsNot Nothing AndAlso d.Title.StartsWith("Boxeo", StringComparison.OrdinalIgnoreCase)).Count()
        End If
        Dim totalMinutes = plan.Days.Where(Function(d) Not d.IsRestDay AndAlso Not d.IsSuspended).Sum(Function(d) d.EstimatedMinutes)
        litWeekSubtitle.Text = HttpUtility.HtmlEncode(totalMinutes.ToString() & " min · " & plan.EquipmentText &
            If(plan.IncludeBoxing, " · boxeo " & If(boxingDays = 1, "1 día", boxingDays.ToString() & " días"), ""))
        litWeekProgressText.Text = plan.CompletedDayCount.ToString() & " de " & plan.TrainingDayCount.ToString() & " entrenamientos completados"
        litWeekProgressPercent.Text = plan.ProgressPercent.ToString() & "%"

        ' Eventos del club de la semana (p. ej. local reservado) en cada día.
        Dim events = ClubEventService.GetBetween(plan.WeekStart, plan.WeekStart.AddDays(6))
        For Each day In plan.Days
            Dim dayEvents = events.Where(Function(ev) ev.Covers(day.TrainingDate)).ToList()
            If dayEvents.Count > 0 Then
                day.ClubEventText = String.Join(" · ", dayEvents.Select(Function(ev) ev.ShortText))
                day.ClubEventCss = If(dayEvents.Any(Function(ev) ev.VenueReserved), "is-reserved", "is-club")
            End If
        Next
        Dim clash = plan.Days.Where(Function(d) Not d.IsRestDay AndAlso events.Any(Function(ev) ev.VenueReserved AndAlso ev.Covers(d.TrainingDate))).ToList()
        pnlWeekEvents.Visible = clash.Count > 0
        If clash.Count > 0 Then
            litWeekEvents.Text = HttpUtility.HtmlEncode("El local está reservado " & If(clash.Count = 1, "un día", clash.Count.ToString() & " días") &
                " en los que tienes entrenamiento (" & String.Join(", ", clash.Select(Function(d) d.DayShort & " " & d.DateNumber.ToString())) &
                "). Puedes hacerlo en otro sitio o moverlo a otro día.")
        End If

        rptDays.DataSource = plan.Days
        rptDays.DataBind()

        Dim previous = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, plan.WeekStart.AddDays(-7))
        If previous IsNot Nothing Then
            lnkPrevWeek.Visible = True
            lnkPrevWeek.NavigateUrl = "~/Week.aspx?week=" & previous.WeekParam
        End If

        Dim [next] = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, plan.WeekStart.AddDays(7))
        If [next] IsNot Nothing Then
            lnkNextWeek.Visible = True
            lnkNextWeek.NavigateUrl = "~/Week.aspx?week=" & [next].WeekParam
        End If
    End Sub

End Class

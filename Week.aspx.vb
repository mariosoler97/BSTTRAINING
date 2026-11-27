Imports System.Web

Public Class Week
    Inherits Page

    Private _weekProgress As Integer = 0

    Public ReadOnly Property WeekProgress As Integer
        Get
            Return _weekProgress
        End Get
    End Property

    ''' <summary>Botón «Repetir la semana siguiente»: copia este plan en la semana de después.</summary>
    Private Sub ConfigureRepeat(weekStart As Date)
        hfWeekStart.Value = AppDates.WeekStartParam(weekStart)
        Dim target = weekStart.AddDays(7)
        If TrainingService.WeekHasCompletedSessions(CurrentUser.Id, target) Then
            btnRepeat.Visible = False
            Return
        End If
        btnRepeat.Visible = True
        btnRepeat.ToolTip = "Copia este plan en la semana del " & AppDates.FormatWeekRange(target)
        If TrainingService.GetTrainingByWeekStart(CurrentUser.Id, target) IsNot Nothing Then
            btnRepeat.Attributes("data-confirm") = "La semana del " & AppDates.FormatWeekRange(target) & " ya tiene un plan (sin sesiones). ¿Sustituirlo por una copia de esta semana?"
        Else
            btnRepeat.Attributes.Remove("data-confirm")
        End If
    End Sub

    Protected Sub btnRepeat_Click(sender As Object, e As EventArgs)
        Dim source = AppDates.TryParseWeek(hfWeekStart.Value)
        If Not source.HasValue Then
            LoadWeek()
            Return
        End If
        Dim target = AppDates.GetMondayOfWeek(source.Value).AddDays(7)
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

        ConfigureRepeat(plan.WeekStart)

        _weekProgress = plan.ProgressPercent
        litWeekEyebrow.Text = "Semana del " & HttpUtility.HtmlEncode(plan.WeekRangeText)
        litWeekTitle.Text = HttpUtility.HtmlEncode(plan.Title)
        litWeekSubtitle.Text = HttpUtility.HtmlEncode(plan.EquipmentText & " · Plan generado automáticamente")
        litTrainingDays.Text = plan.TrainingDayCount.ToString()
        litCompletedDays.Text = plan.CompletedDayCount.ToString()
        litTotalMinutes.Text = plan.Days.Where(Function(d) Not d.IsRestDay).Sum(Function(d) d.EstimatedMinutes).ToString()
        litWeekEquipment.Text = HttpUtility.HtmlEncode(plan.EquipmentText)
        pnlBoxingPill.Visible = plan.IncludeBoxing
        Dim boxingDays = plan.BoxingDays
        If boxingDays <= 0 AndAlso plan.IncludeBoxing Then
            boxingDays = plan.Days.Where(Function(d) Not d.IsRestDay AndAlso d.Title IsNot Nothing AndAlso d.Title.StartsWith("Boxeo", StringComparison.OrdinalIgnoreCase)).Count()
        End If
        litBoxingPillText.Text = If(boxingDays = 1, "· 1 día", "· " & boxingDays.ToString() & " días")
        litWeekProgressText.Text = plan.CompletedDayCount.ToString() & " de " & plan.TrainingDayCount.ToString() & " entrenamientos completados"
        litWeekProgressPercent.Text = plan.ProgressPercent.ToString() & "%"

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

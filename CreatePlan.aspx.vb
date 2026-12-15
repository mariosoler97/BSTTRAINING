Imports System.Globalization
Imports System.Web
Imports System.Web.Script.Services
Imports System.Web.Services
Imports System.Web.UI.WebControls

Public Class CreatePlan
    Inherits Page

    ' Datos del paso 1 que necesita el paso 2 para recalcular la duración máxima (data-* de #reviewDuration).
    Protected ReadOnly Property ReviewMask As String
        Get
            Return Convert.ToString(ViewState("ReviewMask"), CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected ReadOnly Property ReviewWeekdays As String
        Get
            Return Convert.ToString(ViewState("ReviewWeekdays"), CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected ReadOnly Property ReviewBoxing As String
        Get
            Return Convert.ToString(ViewState("ReviewBoxing"), CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected ReadOnly Property ReviewMax As String
        Get
            Return Convert.ToString(ViewState("ReviewMax"), CultureInfo.InvariantCulture)
        End Get
    End Property

    ''' <summary>Duración máxima posible con los ejercicios marcados (paso 2). Solo lee el catálogo.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function MaxMinutes(equipmentMask As Integer, weekdays As Integer(), boxingDays As Integer, exerciseIds As Integer()) As Object
        CurrentUser.RequireId()
        Dim days = If(weekdays, New Integer() {}).Where(Function(d) d >= 0 AndAlso d <= 6).Distinct().ToList()
        If days.Count = 0 Then Return New With {.ok = False, .max = WorkoutGenerator.MinSessionMinutes}
        Dim ids = New HashSet(Of Integer)(If(exerciseIds, New Integer() {}))
        Dim mask = equipmentMask And ActiveEquipmentMask()
        Dim selected = TrainingService.GetExercisesForEquipment(mask).Where(Function(x) ids.Contains(x.ExerciseId)).ToList()
        Return New With {.ok = True, .max = WorkoutGenerator.MaxMinutesFor(mask, days, Math.Max(0, Math.Min(3, boxingDays)), selected)}
    End Function

    Private Shared Function ActiveEquipmentMask() As Integer
        Dim activeMask = 0
        For Each equipment In EquipmentInfo.Active()
            activeMask = activeMask Or equipment.Mask
        Next
        Return activeMask
    End Function

    Private Shared Sub BindDurations(list As DropDownList, selected As Integer)
        list.Items.Clear()
        For Each minutes In WorkoutGenerator.DurationOptions
            list.Items.Add(New ListItem(WorkoutGenerator.DurationLabel(minutes), minutes.ToString(CultureInfo.InvariantCulture)) With {.Selected = minutes = selected})
        Next
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            ViewState("CreateStep") = 1
            BindDurations(ddlDuration, 45)
            BindDurations(ddlReviewDuration, 45)
            rptEquipment.DataSource = EquipmentInfo.Active()
            rptEquipment.DataBind()
            txtWeekStart.Text = AppDates.GetNextWeekStart().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            txtWeekStart.Attributes("min") = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            UpdateWeekRangeLabel()
            PreselectWeekdays()
        End If
        UpdateSummaryLabels()
        UpdateStep()
    End Sub

    Protected Sub btnPreview_Click(sender As Object, e As EventArgs)
        HideMessages()
        Dim weekStart = ReadWeekStart()
        If Not weekStart.HasValue Then Return

        If SelectedWeekdays().Count = 0 Then
            ShowMessage("Marca al menos un día para entrenar.", True)
            Return
        End If

        Dim mask = SelectedEquipmentMask()
        Dim trainingDays = SelectedTrainingDays()
        Dim boxingDays = SelectedBoxingDays()
        Dim includeBoxing = boxingDays > 0
        Dim duration = SelectedDuration()
        ddlBoxingDays.SelectedValue = boxingDays.ToString(CultureInfo.InvariantCulture)
        Dim available = TrainingService.GetExercisesForEquipment(mask)

        If available.Count = 0 Then
            ShowMessage("No hay ejercicios disponibles con ese material. Prueba a marcar alguna opción más.", False)
            Return
        End If

        BuildExerciseLists(available, includeBoxing)
        UpdateReviewSummary(weekStart.Value, mask, trainingDays, boxingDays, duration)

        ' Duración en el paso 2: se puede cambiar y su máximo baja si se desmarcan ejercicios.
        Dim weekdays = SelectedWeekdays()
        Dim maxMinutes = WorkoutGenerator.MaxMinutesFor(mask, weekdays, boxingDays, available)
        ViewState("ReviewMask") = mask.ToString(CultureInfo.InvariantCulture)
        ViewState("ReviewWeekdays") = String.Join(",", weekdays.Select(Function(d) d.ToString(CultureInfo.InvariantCulture)))
        ViewState("ReviewBoxing") = boxingDays.ToString(CultureInfo.InvariantCulture)
        ViewState("ReviewMax") = maxMinutes.ToString(CultureInfo.InvariantCulture)
        BindDurations(ddlReviewDuration, Math.Min(duration, maxMinutes))
        litReviewDurationHint.Text = HttpUtility.HtmlEncode("Con los ejercicios marcados, cada sesión puede durar hasta " & maxMinutes.ToString(CultureInfo.InvariantCulture) & " min." &
            If(duration > maxMinutes, " Hemos bajado la duración a " & maxMinutes.ToString(CultureInfo.InvariantCulture) & " min.", ""))

        Dim existing = TrainingService.GetTrainingByWeekStart(CurrentUser.Id, weekStart.Value)
        pnlExisting.Visible = existing IsNot Nothing
        If existing IsNot Nothing Then
            Dim hasHistory = TrainingService.WeekHasCompletedSessions(CurrentUser.Id, weekStart.Value)
            If hasHistory Then
                litExisting.Text = "Ya existe un plan para esta semana y tiene sesiones completadas. No se puede sustituir para no perder tu historial: elige otra semana."
                btnCreate.Enabled = False
                btnCreate.Text = "Semana con historial"
            Else
                litExisting.Text = "Ya existe un plan para esta semana. Si continúas, se sustituirá por el nuevo. Todavía no tiene sesiones completadas."
                btnCreate.Enabled = True
                btnCreate.Text = "Reemplazar plan semanal"
            End If
        Else
            btnCreate.Enabled = True
            btnCreate.Text = "Crear entrenamientos"
        End If

        SetStep(2)
        pnlStep2Message.Visible = False
    End Sub

    Protected Sub btnBack_Click(sender As Object, e As EventArgs)
        HideMessages()
        SetStep(1)
        UpdateWeekRangeLabel()
    End Sub

    Protected Sub btnCreate_Click(sender As Object, e As EventArgs)
        pnlStep2Message.Visible = False
        Dim weekStart = ReadWeekStart()
        If Not weekStart.HasValue Then
            SetStep(1)
            Return
        End If

        If TrainingService.WeekHasCompletedSessions(CurrentUser.Id, weekStart.Value) Then
            ShowStep2Message("Esta semana ya tiene sesiones completadas y no se puede sustituir para no perder tu historial. Elige otra semana.", True)
            Return
        End If

        Dim weekdays = SelectedWeekdays()
        If weekdays.Count = 0 Then
            SetStep(1)
            ShowMessage("Marca al menos un día para entrenar.", True)
            Return
        End If

        Dim mask = SelectedEquipmentMask()
        Dim trainingDays = SelectedTrainingDays()
        Dim boxingDays = SelectedBoxingDays()
        Dim includeBoxing = boxingDays > 0
        Dim duration = SelectedReviewDuration()
        Dim selectedIds = CollectSelectedIds()

        Dim allEligible = TrainingService.GetExercisesForEquipment(mask)
        Dim selected = allEligible.Where(Function(exercise) selectedIds.Contains(exercise.ExerciseId)).ToList()

        Dim warmupCount = selected.Where(Function(x) x.IsWarmup OrElse String.Equals(x.Category, "Calentamiento", StringComparison.OrdinalIgnoreCase)).Count()
        Dim strengthCount = selected.Where(Function(x) String.Equals(x.Category, "Fuerza", StringComparison.OrdinalIgnoreCase)).Count()
        Dim conditioningCount = selected.Where(Function(x) String.Equals(x.Category, "Metabolico", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(x.Category, "Cardio", StringComparison.OrdinalIgnoreCase)).Count()
        Dim coreCount = selected.Where(Function(x) String.Equals(x.Category, "Core", StringComparison.OrdinalIgnoreCase)).Count()
        Dim boxingCount = selected.Where(Function(x) String.Equals(x.Category, "Boxeo", StringComparison.OrdinalIgnoreCase)).Count()

        Dim problems As New List(Of String)
        If warmupCount < 3 Then problems.Add("al menos 3 ejercicios de calentamiento")
        If strengthCount < 4 Then problems.Add("al menos 4 ejercicios de fuerza")
        If conditioningCount < 2 Then problems.Add("al menos 2 ejercicios metabólicos")
        If coreCount < 2 Then problems.Add("al menos 2 ejercicios de core")
        If includeBoxing AndAlso boxingCount < 4 Then problems.Add("al menos 4 ejercicios de boxeo para sesiones completas")

        If problems.Count > 0 Then
            ShowStep2Message("Para crear un plan equilibrado necesitas " & String.Join(", ", problems) & ". Vuelve a marcar algún ejercicio.", True)
            Return
        End If

        ' Nunca más de lo que dan los ejercicios marcados (por si el navegador no lo actualizó).
        duration = Math.Min(duration, WorkoutGenerator.MaxMinutesFor(mask, weekdays, boxingDays, selected))

        Try
            Dim adaptation As WeekAdaptation = Nothing
            If chkAdapt.Checked Then adaptation = WeekAdaptation.ForWeek(CurrentUser.Id, weekStart.Value)
            Dim training = WorkoutGenerator.Generate(weekStart.Value, mask, trainingDays, boxingDays, duration, selected, adaptation, weekdays)
            TrainingService.SaveTraining(CurrentUser.Id, training)
            Dim adaptParam = If(adaptation IsNot Nothing AndAlso adaptation.Level <> 0, "&adapt=" & adaptation.Code, "")
            Response.Redirect("~/Week.aspx?week=" & AppDates.WeekStartParam(weekStart.Value) & "&created=1" & adaptParam, False)
            Context.ApplicationInstance.CompleteRequest()
        Catch ex As Exception
            ShowStep2Message("No se pudo crear el plan: " & HttpUtility.HtmlEncode(ex.Message), True)
        End Try
    End Sub

    Private Sub BuildExerciseLists(exercises As List(Of ExerciseCatalogItem), includeBoxing As Boolean)
        Dim warmup = exercises.Where(Function(x) x.IsWarmup OrElse String.Equals(x.Category, "Calentamiento", StringComparison.OrdinalIgnoreCase)).ToList()
        Dim strength = exercises.Where(Function(x) String.Equals(x.Category, "Fuerza", StringComparison.OrdinalIgnoreCase)).ToList()
        Dim conditioning = exercises.Where(Function(x) String.Equals(x.Category, "Metabolico", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(x.Category, "Cardio", StringComparison.OrdinalIgnoreCase)).ToList()
        Dim core = exercises.Where(Function(x) String.Equals(x.Category, "Core", StringComparison.OrdinalIgnoreCase)).ToList()
        Dim boxing = If(includeBoxing,
            exercises.Where(Function(x) String.Equals(x.Category, "Boxeo", StringComparison.OrdinalIgnoreCase)).ToList(),
            New List(Of ExerciseCatalogItem)())

        BindList(cblWarmup, warmup)
        BindList(cblStrength, strength)
        BindList(cblConditioning, conditioning)
        BindList(cblCore, core)
        BindList(cblBoxing, boxing)

        pnlWarmupGroup.Visible = warmup.Count > 0
        pnlStrengthGroup.Visible = strength.Count > 0
        pnlConditioningGroup.Visible = conditioning.Count > 0
        pnlCoreGroup.Visible = core.Count > 0
        pnlBoxingGroup.Visible = includeBoxing AndAlso boxing.Count > 0

        litWarmupCount.Text = warmup.Count.ToString()
        litStrengthCount.Text = strength.Count.ToString()
        litConditioningCount.Text = conditioning.Count.ToString()
        litCoreCount.Text = core.Count.ToString()
        litBoxingCount.Text = boxing.Count.ToString()
    End Sub

    Private Shared Sub BindList(list As CheckBoxList, exercises As List(Of ExerciseCatalogItem))
        list.Items.Clear()
        For Each exercise In exercises
            Dim item As New ListItem(exercise.DisplayText, exercise.ExerciseId.ToString(CultureInfo.InvariantCulture)) With {
                .Selected = True
            }
            list.Items.Add(item)
        Next
    End Sub

    Private Sub UpdateReviewSummary(weekStart As Date, mask As Integer, trainingDays As Integer, boxingDays As Integer, durationMinutes As Integer)
        litReviewWeek.Text = HttpUtility.HtmlEncode(AppDates.FormatWeekRange(weekStart))
        litReviewEquipment.Text = HttpUtility.HtmlEncode(EquipmentInfo.Text(mask))
        litReviewTrainingDays.Text = HttpUtility.HtmlEncode(WeekdaysLabel())
        litReviewBoxing.Text = HttpUtility.HtmlEncode(BoxingDaysLabel(boxingDays))

        ' Eventos del club esa semana (p. ej. local reservado): se avisa antes de crearla.
        Dim events = ClubEventService.GetBetween(weekStart, weekStart.AddDays(6))
        pnlEvents.Visible = events.Count > 0
        litEvents.Text = String.Concat(events.Select(Function(ev)
                                                         Return "<li><strong>" & HttpUtility.HtmlEncode(ev.ShortText) & "</strong> · " & HttpUtility.HtmlEncode(ev.DatesText) &
                                                             If(ev.VenueReserved, HttpUtility.HtmlEncode(". Esos días no se puede entrenar en el local."), "") & "</li>"
                                                     End Function))

        ' Ajuste automático según la semana anterior (días completados y esfuerzo percibido).
        Dim adaptation = WeekAdaptation.ForWeek(CurrentUser.Id, weekStart)
        pnlAdapt.Visible = adaptation.HasHistory
        If adaptation.HasHistory Then
            litAdaptHeadline.Text = HttpUtility.HtmlEncode(adaptation.Headline)
            litAdaptHistory.Text = HttpUtility.HtmlEncode(adaptation.HistoryText)
            litAdaptReason.Text = HttpUtility.HtmlEncode(adaptation.Reason)
            pnlAdapt.CssClass = "adapt-box is-" & adaptation.Code
        End If
    End Sub

    Private Sub UpdateSummaryLabels()
        litSummaryTrainingDays.Text = HttpUtility.HtmlEncode(WeekdaysLabel())
        litSummaryBoxing.Text = HttpUtility.HtmlEncode(BoxingDaysLabel(SelectedBoxingDays()))
        litSummaryDuration.Text = SelectedDuration().ToString(CultureInfo.InvariantCulture) & " min"
    End Sub

    Private Shared Function DaysLabel(days As Integer) As String
        Return days.ToString(CultureInfo.InvariantCulture) & If(days = 1, " día", " días")
    End Function

    Private Shared Function BoxingDaysLabel(days As Integer) As String
        If days <= 0 Then Return "Sin boxeo"
        Return DaysLabel(days)
    End Function

    ''' <summary>Días marcados (0 = lunes … 6 = domingo), ordenados.</summary>
    Private Function SelectedWeekdays() As List(Of Integer)
        Dim result As New List(Of Integer)
        For Each item As ListItem In cblWeekdays.Items
            Dim value As Integer
            If item.Selected AndAlso Integer.TryParse(item.Value, NumberStyles.None, CultureInfo.InvariantCulture, value) AndAlso
               value >= 0 AndAlso value <= 6 Then
                result.Add(value)
            End If
        Next
        Return result
    End Function

    Private Function SelectedTrainingDays() As Integer
        Return SelectedWeekdays().Count
    End Function

    ''' <summary>«3 días · Lun, Mié, Vie».</summary>
    Private Function WeekdaysLabel() As String
        Dim names = cblWeekdays.Items.Cast(Of ListItem)().Where(Function(i) i.Selected).Select(Function(i) i.Text.Substring(0, 3)).ToList()
        If names.Count = 0 Then Return "Ninguno"
        Return DaysLabel(names.Count) & " · " & String.Join(", ", names)
    End Function

    ''' <summary>
    ''' Marca los días de la última semana del usuario (los que no eran de descanso, sin contar entrenamientos
    ''' del club añadidos); si no tiene ninguna, lunes, martes, jueves, viernes y sábado.
    ''' </summary>
    Private Sub PreselectWeekdays()
        Dim days As New HashSet(Of Integer)(WorkoutGenerator.DefaultWeekdays(5))
        Dim latest = TrainingService.GetLatestTraining(CurrentUser.Id)
        If latest IsNot Nothing Then
            Dim used = latest.Days.Where(Function(d) Not d.IsRestDay AndAlso d.DayIndex >= 0 AndAlso d.DayIndex <= 6 AndAlso d.ClubWorkoutId Is Nothing) _
                                  .Select(Function(d) d.DayIndex).ToList()
            If used.Count > 0 Then days = New HashSet(Of Integer)(used)
        End If
        For Each item As ListItem In cblWeekdays.Items
            Dim value As Integer
            item.Selected = Integer.TryParse(item.Value, value) AndAlso days.Contains(value)
        Next
    End Sub

    Private Function SelectedBoxingDays() As Integer
        Dim maxBoxing = Math.Min(3, SelectedTrainingDays())
        Dim days As Integer
        If Integer.TryParse(ddlBoxingDays.SelectedValue, days) Then
            Return Math.Max(0, Math.Min(maxBoxing, days))
        End If
        Return 0
    End Function

    Private Function SelectedDuration() As Integer
        Dim minutes As Integer
        If Integer.TryParse(ddlDuration.SelectedValue, minutes) Then Return WorkoutGenerator.NormalizeMinutes(minutes)
        Return 45
    End Function

    Private Function SelectedReviewDuration() As Integer
        Dim minutes As Integer
        If Integer.TryParse(ddlReviewDuration.SelectedValue, minutes) Then Return WorkoutGenerator.NormalizeMinutes(minutes)
        Return SelectedDuration()
    End Function

    Private Function ReadWeekStart() As Date?
        Dim parsed As Date
        If Not Date.TryParseExact(txtWeekStart.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
            If Not Date.TryParse(txtWeekStart.Text, CultureInfo.GetCultureInfo("es-ES"), DateTimeStyles.None, parsed) Then
                ShowMessage("Elige una fecha válida para la semana.", False)
                Return Nothing
            End If
        End If

        Dim monday = AppDates.GetMondayOfWeek(parsed)
        txtWeekStart.Text = monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        UpdateWeekRangeLabel()
        Return monday
    End Function

    Private Sub UpdateWeekRangeLabel()
        Dim parsed As Date
        If Date.TryParseExact(txtWeekStart.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
            litWeekRange.Text = "Semana del " & HttpUtility.HtmlEncode(AppDates.FormatWeekRange(parsed)) & "."
        End If
    End Sub

    ''' <summary>Bits del material marcado. Solo cuenta material que sigue activo.</summary>
    Private Function SelectedEquipmentMask() As Integer
        Dim activeMask = 0
        For Each equipment In EquipmentInfo.Active()
            activeMask = activeMask Or equipment.Mask
        Next

        Dim mask = 0
        For Each item As RepeaterItem In rptEquipment.Items
            Dim check = TryCast(item.FindControl("chkEquipment"), CheckBox)
            Dim hidden = TryCast(item.FindControl("hfMask"), HiddenField)
            Dim value As Integer
            If check IsNot Nothing AndAlso check.Checked AndAlso hidden IsNot Nothing AndAlso
               Integer.TryParse(hidden.Value, NumberStyles.None, CultureInfo.InvariantCulture, value) Then
                mask = mask Or value
            End If
        Next
        Return mask And activeMask
    End Function

    Private Function CollectSelectedIds() As HashSet(Of Integer)
        Dim ids As New HashSet(Of Integer)
        Dim lists As CheckBoxList() = {cblWarmup, cblStrength, cblConditioning, cblCore, cblBoxing}
        For Each list In lists
            For Each item As ListItem In list.Items
                Dim id As Integer
                If item.Selected AndAlso Integer.TryParse(item.Value, id) Then ids.Add(id)
            Next
        Next
        Return ids
    End Function

    Private Sub SetStep(stepNumber As Integer)
        ViewState("CreateStep") = stepNumber
        UpdateStep()
    End Sub

    Private Sub UpdateStep()
        Dim stepNumber = 1
        If ViewState("CreateStep") IsNot Nothing Then stepNumber = Convert.ToInt32(ViewState("CreateStep"))
        pnlStep1.Visible = stepNumber = 1
        pnlStep2.Visible = stepNumber = 2
    End Sub

    Private Sub HideMessages()
        pnlMessage.Visible = False
        pnlStep2Message.Visible = False
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", "")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

    Private Sub ShowStep2Message(text As String, warning As Boolean)
        pnlStep2Message.Visible = True
        pnlStep2Message.CssClass = "form-message is-visible" & If(warning, " is-warning", "")
        litStep2Message.Text = HttpUtility.HtmlEncode(text)
        SetStep(2)
    End Sub

End Class

Imports System.Globalization
Imports System.Web

Public Class Calendar
    Inherits Page

    ''' <summary>Opciones de duración (20 a 75 min) del «Añadir entrenamiento».</summary>
    Protected ReadOnly Property DurationOptionsHtml As String
        Get
            Return String.Concat(WorkoutGenerator.DurationOptions.Select(Function(m)
                                     Return "<option value=""" & m.ToString(CultureInfo.InvariantCulture) & """" & If(m = 45, " selected", "") & ">" &
                                            HttpUtility.HtmlEncode(WorkoutGenerator.DurationLabel(m)) & "</option>"
                                 End Function))
        End Get
    End Property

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
        ' Puede haber dos días en la misma fecha (el del plan y un entrenamiento del club).
        Dim byDate As New Dictionary(Of Date, List(Of TrainingDay))
        For Each day In days
            If Not byDate.ContainsKey(day.TrainingDate.Date) Then byDate(day.TrainingDate.Date) = New List(Of TrainingDay)
            byDate(day.TrainingDate.Date).Add(day)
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

            Dim sameDay As List(Of TrainingDay) = Nothing
            If byDate.TryGetValue(dateValue.Date, sameDay) Then
                Dim workouts = sameDay.Where(Function(d) Not d.IsRestDay).ToList()
                ' Enlace al primero pendiente (o al primero si ya están todos hechos).
                Dim day = If(workouts.FirstOrDefault(Function(d) Not d.IsCompleted), If(workouts.FirstOrDefault(), sameDay(0)))
                cell.IsRestDay = workouts.Count = 0
                cell.HasTraining = workouts.Count > 0
                cell.IsCompleted = workouts.Count > 0 AndAlso workouts.Any(Function(d) d.IsCompleted)
                cell.Title = If(workouts.Count > 1, String.Join(" + ", workouts.Select(Function(d) d.Title)), day.Title)
                cell.Url = "Day.aspx?id=" & day.TrainingDayId.ToString(CultureInfo.InvariantCulture)
                cell.Workouts = workouts
                ' Suspendido solo si no queda ninguno activo ni hecho ese día.
                cell.IsSuspended = workouts.Count > 0 AndAlso workouts.All(Function(d) d.IsSuspended AndAlso Not d.IsCompleted)
                cell.StatusText = If(cell.IsRestDay, "Descanso",
                                  If(workouts.All(Function(d) d.IsCompleted), "Completado",
                                  If(cell.IsCompleted, "En parte",
                                  If(cell.IsSuspended, "Suspendido", "Planificado"))))
            End If

            cell.CanAdd = Not cell.HasTraining AndAlso Math.Abs((dateValue.Date - Date.Today).TotalDays) <= TrainingService.MoveRangeDays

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
        Dim monthDays = days.Where(Function(d) d.TrainingDate.Month = monthStart.Month AndAlso d.TrainingDate.Year = monthStart.Year AndAlso Not d.IsRestDay AndAlso (d.IsCompleted OrElse Not d.IsSuspended)).ToList()
        litMonthSummary.Text = monthDays.Count.ToString(CultureInfo.InvariantCulture) & " entrenamientos · " &
            monthDays.Where(Function(d) d.IsCompleted).Count().ToString(CultureInfo.InvariantCulture) & " completados"

        lnkPrevMonth.NavigateUrl = "~/Calendar.aspx?month=" & monthStart.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture)
        lnkNextMonth.NavigateUrl = "~/Calendar.aspx?month=" & monthStart.AddMonths(1).ToString("yyyy-MM", CultureInfo.InvariantCulture)

        LoadHistory()
        LoadAddOptions()
    End Sub

    ''' <summary>Opciones de la ventana «Añadir entrenamiento»: tipos de sesión y material (el del último plan, marcado).</summary>
    Private Sub LoadAddOptions()
        rptAddTypes.DataSource = WorkoutGenerator.SessionTypes()
        rptAddTypes.DataBind()
        Dim latest = TrainingService.GetLatestTraining(CurrentUser.Id)
        _defaultMask = If(latest IsNot Nothing, latest.EquipmentMask, 0)
        rptAddEquipment.DataSource = EquipmentInfo.Active()
        rptAddEquipment.DataBind()
    End Sub

    Private _defaultMask As Integer

    Protected Function IsDefaultEquipment(mask As Object) As Boolean
        Dim value = Convert.ToInt32(mask, CultureInfo.InvariantCulture)
        Return value <> 0 AndAlso (_defaultMask And value) = value
    End Function

    ''' <summary>Añade un entrenamiento generado en un día vacío. Devuelve { ok, message, url }.</summary>
    <System.Web.Services.WebMethod(EnableSession:=False)>
    <System.Web.Script.Services.ScriptMethod(ResponseFormat:=System.Web.Script.Services.ResponseFormat.Json)>
    Public Shared Function AddWorkout(newDate As String, sessionType As String, minutes As Integer, equipmentMask As Integer) As Object
        Dim parsed As Date
        If Not TryParseDay(newDate, parsed) Then Return AddResult("Fecha no válida.", 0)
        Dim dayId As Integer
        Dim problem = TrainingService.AddCustomDay(CurrentUser.RequireId(), parsed, sessionType, minutes, equipmentMask, dayId)
        Return AddResult(problem, dayId)
    End Function

    ''' <summary>Entrenamiento vacío con ese material (0.160). Devuelve { ok, message, url }.</summary>
    <System.Web.Services.WebMethod(EnableSession:=False)>
    <System.Web.Script.Services.ScriptMethod(ResponseFormat:=System.Web.Script.Services.ResponseFormat.Json)>
    Public Shared Function AddEmptyWorkout(newDate As String, equipmentMask As Integer) As Object
        Dim parsed As Date
        If Not TryParseDay(newDate, parsed) Then Return AddResult("Fecha no válida.", 0)
        Dim dayId As Integer
        Return AddResult(TrainingService.AddEmptyDay(CurrentUser.RequireId(), parsed, equipmentMask, dayId), dayId)
    End Function

    ''' <summary>Copia de un día favorito (0.161). Devuelve { ok, message, url }.</summary>
    <System.Web.Services.WebMethod(EnableSession:=False)>
    <System.Web.Script.Services.ScriptMethod(ResponseFormat:=System.Web.Script.Services.ResponseFormat.Json)>
    Public Shared Function AddFavoriteDay(newDate As String, favoriteDayId As Integer) As Object
        Dim parsed As Date
        If Not TryParseDay(newDate, parsed) Then Return AddResult("Fecha no válida.", 0)
        Dim dayId As Integer
        Return AddResult(FavoriteDayService.AddToDate(CurrentUser.RequireId(), favoriteDayId, parsed, dayId), dayId)
    End Function

    Private Shared Function TryParseDay(text As String, ByRef value As Date) As Boolean
        Return Date.TryParseExact(If(text, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, value)
    End Function

    Private Shared Function AddResult(problem As String, dayId As Integer) As Object
        Return New With {
            .ok = problem.Length = 0,
            .message = problem,
            .url = If(problem.Length = 0, VirtualPathUtility.ToAbsolute("~/Day.aspx") & "?id=" & dayId.ToString(CultureInfo.InvariantCulture), "")
        }
    End Function

    ''' <summary>
    ''' Resumen de un entrenamiento hecho para la ventana del calendario (0.99): datos de la última sesión y
    ''' los ejercicios de cada bloque. Solo días del usuario con alguna sesión completada.
    ''' </summary>
    <System.Web.Services.WebMethod(EnableSession:=False)>
    <System.Web.Script.Services.ScriptMethod(ResponseFormat:=System.Web.Script.Services.ResponseFormat.Json)>
    Public Shared Function GetDaySummary(dayId As Integer) As Object
        Dim userId = CurrentUser.RequireId()
        Dim day = TrainingService.GetTrainingDay(userId, dayId)
        Dim sessions = If(day Is Nothing, New List(Of SessionSummary), TrainingService.GetDaySessions(userId, dayId))
        If day Is Nothing OrElse sessions.Count = 0 Then
            Return New With {.ok = False, .message = "No se ha encontrado ese entrenamiento hecho."}
        End If
        Dim last = sessions(0)
        Dim dateText = AppDates.DayName(day.TrainingDate) & " " & AppDates.FormatShortDate(day.TrainingDate)
        If dateText.Length > 0 Then dateText = Char.ToUpper(dateText(0), CultureInfo.GetCultureInfo("es-ES")) & dateText.Substring(1)
        Return New With {
            .ok = True,
            .title = day.Title,
            .focus = If(day.Focus, ""),
            .dateText = dateText,
            .time = last.CompletedAt.ToString("HH:mm", CultureInfo.InvariantCulture),
            .duration = last.DurationText,
            .sets = last.TotalSets,
            .calories = If(last.HasCalories, last.CaloriesText, ""),
            .effort = If(last.HasEffort, last.Effort.Value, 0),
            .effortText = last.EffortText,
            .effortCss = last.EffortCss,
            .notes = If(last.HasNotes, last.Notes.Trim(), ""),
            .times = sessions.Count,
            .url = VirtualPathUtility.ToAbsolute("~/Day.aspx") & "?id=" & dayId.ToString(CultureInfo.InvariantCulture),
            .dayId = dayId,
            .sessionId = last.SessionId,
            .dateParam = day.TrainingDateParam,
            .icons = day.Blocks.SelectMany(Function(b) b.ShownEquipment.Concat(b.ShownExerciseEquipment)).Distinct().
                Select(Function(name) New With {.name = name, .svg = EquipmentInfo.IconSvg(name)}).ToList(),
            .blocks = day.Blocks.Where(Function(b) b.Exercises.Count > 0).Select(Function(b) New With {
                .title = b.ShownTitle,
                .gear = If(b.EquipmentMask.HasValue, b.ShownEquipment, New List(Of String)),
                .warmup = String.Equals(b.BlockType, "Calentamiento", StringComparison.OrdinalIgnoreCase),
                .exercises = b.Exercises.Select(Function(x) New With {.name = x.ShownName, .amount = x.SummaryAmount, .gear = x.ShownEquipment}).ToList()
            }).ToList()
        }
    End Function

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
        Dim user = UserService.GetById(CurrentUser.Id)
        phWeightHint.Visible = sessions.Count > 0 AndAlso (user Is Nothing OrElse Not user.WeightKg.HasValue)
        pnlNoHistory.Visible = sessions.Count = 0
        If sessions.Count > 0 Then
            rptHistory.DataSource = sessions
            rptHistory.DataBind()
        End If
    End Sub

End Class

Imports System.Web
Imports System.Web.Services
Imports System.Web.Script.Services
Imports Newtonsoft.Json

Public Class Day
    Inherits Page

    Private _dayId As Integer = 0

    Public ReadOnly Property DayId As Integer
        Get
            Return _dayId
        End Get
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        Dim rawId = Request.QueryString("id")
        Dim id As Integer
        If Not Integer.TryParse(rawId, id) Then
            ShowNotFound()
            Return
        End If

        _dayId = id
        Dim day = TrainingService.GetTrainingDay(CurrentUser.Id, id)
        If day Is Nothing Then
            ShowNotFound()
            Return
        End If

        RenderDay(day)
    End Sub

    Private Sub ShowNotFound()
        pnlNotFound.Visible = True
        pnlDay.Visible = False
        litWorkoutJson.Text = "window.WORKOUT_DATA = null; window.WORKOUT_META = null;"
    End Sub

    Private Sub RenderDay(day As TrainingDay)
        pnlNotFound.Visible = False
        pnlDay.Visible = True
        Title = day.Title

        lnkBack.HRef = "Week.aspx?week=" & AppDates.WeekStartParam(day.WeekStart)
        litDayEyebrow.Text = HttpUtility.HtmlEncode(AppDates.FormatLongDate(day.TrainingDate) & " · Semana del " & AppDates.FormatWeekRange(day.WeekStart))
        litDayTitle.Text = HttpUtility.HtmlEncode(day.Title)
        litDayFocus.Text = HttpUtility.HtmlEncode(day.Focus)
        litDayDuration.Text = day.EstimatedMinutes.ToString()
        litDayBlocks.Text = day.BlockCount.ToString()
        litDayEquipment.Text = HttpUtility.HtmlEncode(day.EquipmentText)
        pnlBoxingPill.Visible = day.IncludeBoxing
        litParticipantOptions.Text = BuildParticipantOptions(day.Participants)

        pnlStart.Visible = Not day.IsRestDay AndAlso day.Blocks.Count > 0
        pnlRest.Visible = day.IsRestDay
        pnlBlocks.Visible = day.Blocks.Count > 0
        litRestText.Text = HttpUtility.HtmlEncode(day.Focus)

        If day.IsCompleted Then
            pnlCompleted.Visible = True
            Dim times = If(day.CompletedSessionCount = 1, "1 vez", day.CompletedSessionCount.ToString() & " veces")
            Dim last = If(day.LastCompletedAt.HasValue, day.LastCompletedAt.Value.ToString("d MMM · HH:mm", System.Globalization.CultureInfo.GetCultureInfo("es-ES")), "")
            litCompletedText.Text = HttpUtility.HtmlEncode("Completado " & times & " · última sesión " & last & " (" & day.DurationText & ")")
        Else
            pnlCompleted.Visible = False
        End If

        rptBlocks.DataSource = day.Blocks
        rptBlocks.DataBind()

        litWorkoutJson.Text = BuildWorkoutScript(day)
    End Sub

    Private Shared Function BuildParticipantOptions(current As Integer) As String
        Dim safe = Math.Min(9, Math.Max(1, current))
        Dim builder As New Text.StringBuilder()
        For count = 1 To 9
            Dim label = If(count = 1, "Individual", If(count = 9, "9+ personas", count.ToString() & " personas"))
            builder.Append("<option value=""").Append(count.ToString()).Append("""")
            If count = safe Then builder.Append(" selected=""selected""")
            builder.Append(">").Append(label).Append("</option>")
        Next
        Return builder.ToString()
    End Function

    Private Shared Function BuildWorkoutScript(day As TrainingDay) As String
        Dim blocksData As New List(Of Object)
        For Each block In day.Blocks
            Dim exercisesData As New List(Of Object)
            For Each exercise In block.Exercises
                exercisesData.Add(New With {
                    .id = exercise.TrainingExerciseId,
                    .name = exercise.Name,
                    .metric = If(exercise.IsTimed, "time", "reps"),
                    .sets = Math.Max(1, exercise.Sets),
                    .reps = exercise.Reps.GetValueOrDefault(),
                    .seconds = exercise.Seconds.GetValueOrDefault(),
                    .restSeconds = exercise.RestSeconds,
                    .instructions = exercise.Instructions,
                    .equipment = exercise.EquipmentLabel
                })
            Next
            blocksData.Add(New With {
                .title = block.Title,
                .type = block.BlockType,
                .rounds = block.Rounds,
                .restSeconds = block.RestSeconds,
                .exercises = exercisesData
            })
        Next

        Dim data = New With {
            .dayId = day.TrainingDayId,
            .dayTitle = day.Title,
            .focus = day.Focus,
            .restDay = day.IsRestDay,
            .blocks = blocksData
        }
        Dim meta = New With {
            .dayId = day.TrainingDayId,
            .title = day.Title,
            .focus = day.Focus
        }

        Dim dataJson = JsonConvert.SerializeObject(data, Formatting.None).Replace("</", "<\/")
        Dim metaJson = JsonConvert.SerializeObject(meta, Formatting.None).Replace("</", "<\/")
        Return "window.WORKOUT_DATA = " & dataJson & ";" & vbCrLf &
               "window.WORKOUT_META = " & metaJson & ";"
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetParticipants(dayId As Integer, participants As Integer) As String
        TrainingService.SetDayParticipants(CurrentUser.RequireId(), dayId, participants)
        Return "ok"
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CompleteWorkout(dayId As Integer,
                                           startedAt As String,
                                           durationSeconds As Integer,
                                           totalSets As Integer,
                                           exercisesCompleted As Integer) As String
        Try
            Dim sessionId = TrainingService.SaveWorkoutSession(CurrentUser.RequireId(), dayId, startedAt, durationSeconds, totalSets, exercisesCompleted)
            Return "ok:" & sessionId.ToString()
        Catch ex As Exception
            Throw New Exception("No se pudo guardar la sesión: " & ex.Message)
        End Try
    End Function

End Class

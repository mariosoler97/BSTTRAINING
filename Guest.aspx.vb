Imports System.Web
Imports Newtonsoft.Json

''' <summary>
''' Modo invitado: entrenamientos predefinidos (GuestWorkouts) que se pueden hacer sin cuenta.
''' Página pública; no lee ni escribe nada en la base de datos.
''' </summary>
Public Class GuestPage
    Inherits Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        Dim key = Request.QueryString("w")
        Dim workout = GuestWorkouts.GetByKey(key)
        If workout Is Nothing Then
            ' Sin elección (o una que no existe): lista de entrenamientos.
            pnlList.Visible = True
            pnlWorkout.Visible = False
            rptWorkouts.DataSource = GuestWorkouts.All()
            rptWorkouts.DataBind()
            litWorkoutJson.Text = "window.WORKOUT_DATA = null;"
            Return
        End If

        pnlList.Visible = False
        pnlWorkout.Visible = True
        Title = workout.Title & " · Modo invitado"
        litLevel.Text = HttpUtility.HtmlEncode("Entrenamiento de prueba · " & workout.Level)
        litTitle.Text = HttpUtility.HtmlEncode(workout.Title)
        litFocus.Text = HttpUtility.HtmlEncode(workout.Focus)
        litDuration.Text = workout.EstimatedMinutes.ToString()
        litBlocks.Text = workout.BlockCount.ToString()
        litEquipment.Text = HttpUtility.HtmlEncode(workout.EquipmentText)
        rptBlocks.DataSource = workout.Blocks
        rptBlocks.DataBind()
        litWorkoutJson.Text = BuildWorkoutScript(workout)
    End Sub

    Private Shared Function BuildWorkoutScript(workout As GuestWorkout) As String
        Dim blocksData As New List(Of Object)
        For Each block In workout.Blocks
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
            .guest = True,
            .dayId = 0,
            .dayTitle = workout.Title,
            .focus = workout.Focus,
            .restDay = False,
            .blocks = blocksData
        }
        Return "window.WORKOUT_DATA = " & JsonConvert.SerializeObject(data, Formatting.None).Replace("</", "<\/") & ";"
    End Function

End Class

Imports System.Globalization
Imports System.Text
Imports System.Web
Imports Newtonsoft.Json

''' <summary>
''' Modo invitado: 1) duración, personas y grupo; 2) entrenamientos del grupo; 3) el entrenamiento,
''' adaptado a esas opciones (GuestWorkouts). Página pública; no lee ni escribe nada en la base de datos.
''' URL: Guest.aspx[?g=grupo | ?w=entrenamiento]&amp;min=30&amp;p=1.
''' </summary>
Public Class GuestPage
    Inherits Page

    Protected Property Options As New GuestOptions()
    Protected Property BackUrl As String = ""

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        Options = GuestOptions.FromQuery(Request.QueryString)
        litWorkoutJson.Text = "window.WORKOUT_DATA = null;"

        Dim workout = GuestWorkouts.GetByKey(Request.QueryString("w"), Options)
        If workout IsNot Nothing Then
            ShowWorkout(workout)
            Return
        End If

        Dim group = GuestWorkouts.GetGroup(Request.QueryString("g"))
        If group IsNot Nothing Then
            ShowGroup(group)
            Return
        End If

        pnlGroups.Visible = True
        rptGroups.DataSource = GuestWorkouts.Groups()
        rptGroups.DataBind()
    End Sub

    Private Sub ShowGroup(group As GuestGroup)
        pnlGroups.Visible = False
        pnlList.Visible = True
        Title = group.Title & " · Modo invitado"
        litGroupTitle.Text = HttpUtility.HtmlEncode(group.Title)
        litGroupDescription.Text = HttpUtility.HtmlEncode(group.Description)
        rptWorkouts.DataSource = GuestWorkouts.ForGroup(group.Key, Options)
        rptWorkouts.DataBind()
    End Sub

    Private Sub ShowWorkout(workout As GuestWorkout)
        pnlGroups.Visible = False
        pnlWorkout.Visible = True
        Title = workout.Title & " · Modo invitado"
        Dim group = GuestWorkouts.GetGroup(workout.GroupKey)
        BackUrl = OptionUrl("~/Guest.aspx?g=" & workout.GroupKey)
        litBack.Text = HttpUtility.HtmlEncode(If(group IsNot Nothing, group.Title, "Otros entrenamientos"))
        litLevel.Text = HttpUtility.HtmlEncode("Entrenamiento de prueba · " & workout.Level)
        litTitle.Text = HttpUtility.HtmlEncode(workout.Title)
        litFocus.Text = HttpUtility.HtmlEncode(workout.Focus)
        litDuration.Text = workout.EstimatedMinutes.ToString(CultureInfo.InvariantCulture)
        litBlocks.Text = workout.BlockCount.ToString(CultureInfo.InvariantCulture)
        litEquipment.Text = HttpUtility.HtmlEncode(workout.EquipmentText)
        litPeople.Text = HttpUtility.HtmlEncode(workout.PeopleLabel)
        If Options.People >= 2 Then
            phTeamTip.Visible = True
            litTeamTipTitle.Text = HttpUtility.HtmlEncode(If(Options.People = 2, "Entrenáis en pareja.", "Entrenáis en grupo."))
            litTeamTipLabel.Text = HttpUtility.HtmlEncode(workout.PeopleLabel)
        End If
        rptBlocks.DataSource = workout.Blocks
        rptBlocks.DataBind()
        litWorkoutJson.Text = BuildWorkoutScript(workout)
    End Sub

    ''' <summary>URL con la duración y las personas elegidas.</summary>
    Protected Function OptionUrl(path As String) As String
        Return ResolveUrl(path & If(path.Contains("?"), "&", "?") & Options.QueryString)
    End Function

    ''' <summary>
    ''' Selector de duración y personas. Sin recarga (paso 1) solo actualiza los enlaces a los grupos;
    ''' con recarga (pasos 2 y 3) vuelve a cargar la página con las nuevas opciones.
    ''' </summary>
    Protected Function RenderConfig(reload As Boolean) As String
        Dim html As New StringBuilder()
        Dim explicitOptions = Not String.IsNullOrEmpty(Request.QueryString("min")) OrElse Not String.IsNullOrEmpty(Request.QueryString("p"))
        html.Append("<div class=""guest-config").Append(If(reload, " is-compact", "")).Append(""" data-guest-config data-reload=""").
             Append(If(reload, "1", "0")).Append(""" data-explicit=""").Append(If(explicitOptions, "1", "0")).Append(""">")

        html.Append("<div class=""guest-config-row"">")
        If Not reload Then html.Append("<span class=""guest-step-num"">1</span>")
        html.Append("<span class=""guest-config-label"" id=""cfgMinLabel"">Duración</span>")
        html.Append("<div class=""guest-chips"" role=""radiogroup"" aria-labelledby=""cfgMinLabel"">")
        For Each minutes In GuestOptions.DurationChoices
            AppendChip(html, "guestMin", minutes.ToString(CultureInfo.InvariantCulture), minutes.ToString(CultureInfo.InvariantCulture) & " min", minutes = Options.Minutes)
        Next
        html.Append("</div></div>")

        html.Append("<div class=""guest-config-row"">")
        If Not reload Then html.Append("<span class=""guest-step-num"">2</span>")
        html.Append("<span class=""guest-config-label"" id=""cfgPeopleLabel"">Personas</span>")
        html.Append("<div class=""guest-chips"" role=""radiogroup"" aria-labelledby=""cfgPeopleLabel"">")
        AppendChip(html, "guestPeople", "1", "Solo", Options.People = 1)
        AppendChip(html, "guestPeople", "2", "En pareja", Options.People = 2)
        AppendChip(html, "guestPeople", "3", "En grupo (3+)", Options.People = 3)
        html.Append("</div></div>")

        html.Append("</div>")
        Return html.ToString()
    End Function

    Private Shared Sub AppendChip(html As StringBuilder, name As String, value As String, label As String, selected As Boolean)
        html.Append("<label class=""guest-chip""><input type=""radio"" name=""").Append(name).Append(""" value=""").Append(value).Append("""")
        If selected Then html.Append(" checked")
        html.Append("><span>").Append(HttpUtility.HtmlEncode(label)).Append("</span></label>")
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
                .restAfterSeconds = WorkoutGenerator.ClampBlockRest(block.RestAfterSeconds),
                .exercises = exercisesData
            })
        Next

        Dim data = New With {
            .guest = True,
            .dayId = 0,
            .dayTitle = workout.Title,
            .focus = workout.Focus,
            .restDay = False,
            .gearIcons = EquipmentInfo.IconsByName(workout.Blocks.SelectMany(Function(b) b.Exercises).SelectMany(Function(x) EquipmentInfo.SplitNames(x.EquipmentLabel)), False),
            .blocks = blocksData
        }
        Return "window.WORKOUT_DATA = " & JsonConvert.SerializeObject(data, Formatting.None).Replace("</", "<\/") & ";"
    End Function

End Class

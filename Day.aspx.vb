Imports System.Web
Imports System.Web.Services
Imports System.Web.Script.Services
Imports Newtonsoft.Json

Public Class Day
    Inherits Page

    Private _dayId As Integer = 0
    Private _startText As String = "Comenzar entrenamiento"

    ''' <summary>Texto del botón de inicio («Repetir entrenamiento» si el día ya está completado).</summary>
    Public ReadOnly Property StartText As String
        Get
            Return _startText
        End Get
    End Property

    Public ReadOnly Property DayId As Integer
        Get
            Return _dayId
        End Get
    End Property

    Private _dayTitle As String = ""
    Private _canEdit As Boolean

    ''' <summary>Se pueden editar los ejercicios: día de entrenamiento todavía sin hacer.</summary>
    Private _weekEquipmentMask As Integer

    ''' <summary>Cuerpo de las animaciones 3D («male» / «female»), según el perfil (0.174).</summary>
    Protected ReadOnly Property Body3D As String
        Get
            Return Exercise3D.BodyFor(UserService.GetById(CurrentUser.Id)?.Sex)
        End Get
    End Property

    ''' <summary>Material de la semana del día: el que sale marcado al añadir un bloque (0.119).</summary>
    Protected ReadOnly Property WeekEquipmentMask As Integer
        Get
            Return _weekEquipmentMask
        End Get
    End Property

    Public ReadOnly Property CanEditExercises As Boolean
        Get
            Return _canEdit
        End Get
    End Property
    Private _favoriteKeys As New HashSet(Of String)

    ''' <summary>Huella del contenido del bloque (FavoriteBlockService.KeyOf) para la estrella.</summary>
    Protected Shared Function FavoriteKey(item As Object) As String
        Return FavoriteBlockService.KeyOf(DirectCast(item, TrainingBlock))
    End Function

    ''' <summary>Con favoritos, «Añadir bloque» se abre por ellos.</summary>
    Protected ReadOnly Property HasFavorites As Boolean
        Get
            Return _favoriteKeys.Count > 0
        End Get
    End Property

    ''' <summary>El usuario tiene guardado un bloque con ese contenido.</summary>
    Protected Function IsFavorite(item As Object) As Boolean
        Return _favoriteKeys.Contains(FavoriteKey(item))
    End Function

    Private _hasBlocks As Boolean
    Private _isFavoriteDay As Boolean

    ''' <summary>El entrenamiento tiene algún bloque (uno creado desde cero empieza sin ninguno, 0.160).</summary>
    Protected ReadOnly Property HasBlocks As Boolean
        Get
            Return _hasBlocks
        End Get
    End Property

    ''' <summary>El usuario tiene guardado un día con estos mismos bloques (0.161).</summary>
    Protected ReadOnly Property IsFavoriteDay As Boolean
        Get
            Return _isFavoriteDay
        End Get
    End Property

    Private _rateText As String = "Valorar"

    ''' <summary>Botón de valorar un entrenamiento hecho (0.149).</summary>
    Protected ReadOnly Property RateText As String
        Get
            Return _rateText
        End Get
    End Property

    Private _isPair As Boolean

    ''' <summary>El día se hace en pareja (0.151).</summary>
    Protected ReadOnly Property IsPair As Boolean
        Get
            Return _isPair
        End Get
    End Property

    ''' <summary>Etiqueta «Synchro» / «I go, you go» de un ejercicio; es un botón si se puede cambiar.</summary>
    Protected Function PairTag(item As Object) As String
        Dim exercise = DirectCast(item, TrainingExercise)
        If Not exercise.IsPairExercise Then Return ""
        Dim css = "tag tag-pair " & If(exercise.IsTurns, "is-turns", "is-sync")
        ' En el móvil, «S» o «1-1» para que quepa todo en una línea (0.151.1); en escritorio, el nombre entero.
        Dim text = "<span class=""pair-long"">" & HttpUtility.HtmlEncode(exercise.PairText) & "</span><span class=""pair-short"" aria-hidden=""true"">" & If(exercise.IsMitts, "M", If(exercise.IsTurns, "1-1", "S")) & "</span>"
        If Not (_canEdit AndAlso exercise.CanChoosePairMode) Then Return "<span class=""" & css & """ title=""" & HttpUtility.HtmlAttributeEncode(exercise.PairText) & """>" & text & "</span>"
        Return "<button type=""button"" class=""" & css & """ data-pair-ex=""" & exercise.TrainingExerciseId & """ data-pair-mode=""" & exercise.PairMode &
            """ title=""Cambiar entre Synchro y I go, you go"" aria-label=""" & HttpUtility.HtmlAttributeEncode(exercise.Name & ": " & exercise.PairText & ". Cambiar de modo") & """>" & text &
            "<svg viewBox=""0 0 24 24"" width=""12"" height=""12"" fill=""none"" stroke=""currentColor"" stroke-width=""2.4"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true""><path d=""M7 7h11l-3-3M17 17H6l3 3""></path></svg></button>"
    End Function

    ''' <summary>Material del día para marcar de qué hay para los dos (la primera vez, lo de la última pareja).</summary>
    Private Shared Function BuildPairGear(day As TrainingDay) As String
        Dim names = day.Blocks.SelectMany(Function(b) b.ExerciseEquipment).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        ' El saco no se pregunta (0.157): en pareja se hace con manoplas.
        Dim hasBag = EquipmentInfo.Names(EquipmentInfo.Saco).Any(Function(name) names.Contains(name, StringComparer.OrdinalIgnoreCase))
        Dim bagHint = If(hasBag, "<p class=""new-block-hint"">El saco se cambia por manoplas: uno las lleva y el otro pega; en la ronda siguiente, cambiáis.</p>", "")
        Dim items = EquipmentInfo.All().Where(Function(e) e.Mask <> EquipmentInfo.Saco AndAlso names.Contains(e.Name, StringComparer.OrdinalIgnoreCase)).ToList()
        If items.Count = 0 AndAlso hasBag Then Return bagHint
        If items.Count = 0 Then Return "<p class=""new-block-hint"">Este entrenamiento no lleva material.</p>"
        Dim mask = If(day.PairEquipmentMask, TrainingService.GetLastPairMask(CurrentUser.Id))
        Dim html As New Text.StringBuilder("<span class=""day-move-label"" id=""pairGearLabel"">¿De qué hay para los dos?</span><div class=""new-block-chips"" role=""group"" aria-labelledby=""pairGearLabel"">")
        For Each item In items
            html.Append("<label class=""new-block-chip""><input type=""checkbox"" data-pair-mask value=""").Append(item.Mask).Append("""").
                Append(If((mask And item.Mask) <> 0, " checked", "")).Append(" /> <span>").Append(HttpUtility.HtmlEncode(item.Name)).Append("</span></label>")
        Next
        Return html.Append("</div><p class=""new-block-hint"">Lo que no marques lo usáis por turnos.</p>").Append(bagHint).ToString()
    End Function

    Private _dayDateParam As String = ""
    Private _blockCount As Integer
    Private _startRestSeconds As Integer

    Protected ReadOnly Property StartRestText As String
        Get
            Return If(_startRestSeconds <= 0, "Sin espera", AppDates.FormatSeconds(_startRestSeconds))
        End Get
    End Property

    ''' <summary>Tiempo antes del primer bloque (0.154): desplegable en días sin hacer, texto en los demás.</summary>
    Protected ReadOnly Property StartRestSeconds As Integer
        Get
            Return _startRestSeconds
        End Get
    End Property

    Private _blocks As New List(Of TrainingBlock)

    ''' <summary>
    ''' Mensaje de la pausa de antes del bloque de esa posición (0.179): botón que abre la ventana (day-edit.js) en días
    ''' sin hacer; en los demás, el texto si lo hay.
    ''' </summary>
    Protected Function PrepMessageHtml(index As Integer) As String
        If index < 0 OrElse index >= _blocks.Count Then Return ""
        Dim block = _blocks(index)
        Dim text = HttpUtility.HtmlEncode(If(block.PrepMessage, ""))
        Const Icon As String = "<svg viewBox=""0 0 24 24"" width=""15"" height=""15"" fill=""none"" stroke=""currentColor"" stroke-width=""2"" stroke-linecap=""round"" stroke-linejoin=""round"" aria-hidden=""true""><path d=""M4 5.5h16v11H11l-4.5 4v-4H4z""></path></svg>"
        If Not CanEditExercises Then Return If(text.Length = 0, "", "<span class=""block-msg is-set"">" & Icon & "<span>" & text & "</span></span>")
        Return "<button type=""button"" class=""block-msg" & If(text.Length = 0, "", " is-set") & """ data-prep-message=""" & block.BlockId & """ data-message=""" & text &
            """ title=""Mensaje durante esta pausa"">" & Icon & "<span>" & If(text.Length = 0, "Mensaje", "<span class=""visually-hidden"">Mensaje: </span>" & text) & "</span></button>"
    End Function

    ''' <summary>Hay otro bloque detrás (para pintar el descanso entre bloques).</summary>
    Protected Function HasNextBlock(index As Integer) As Boolean
        Return index < _blockCount - 1
    End Function

    ''' <summary>Opciones del desplegable de descanso entre bloques (o antes de empezar), con la actual marcada.</summary>
    Protected Shared Function BlockRestOptionsHtml(current As Integer, Optional zeroText As String = "Sin descanso") As String
        Dim values = WorkoutGenerator.BlockRestOptions.ToList()
        If Not values.Contains(current) Then
            values.Add(current)
            values.Sort()
        End If
        Return String.Join("", values.Select(Function(v) "<option value=""" & v.ToString(System.Globalization.CultureInfo.InvariantCulture) & """" &
            If(v = current, " selected", "") & ">" & HttpUtility.HtmlEncode(If(v <= 0, zeroText, AppDates.FormatSeconds(v))) & "</option>"))
    End Function

    ''' <summary>Título y fecha del día para los botones de mover y suspender (day-actions.js).</summary>
    Public ReadOnly Property DayTitle As String
        Get
            Return _dayTitle
        End Get
    End Property

    Public ReadOnly Property DayDateParam As String
        Get
            Return _dayDateParam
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
        litDayEyebrow.Text = HttpUtility.HtmlEncode(If(day.IsClubWorkout, "Entrenamiento del club · ", "") & AppDates.FormatLongDate(day.TrainingDate) & " · Semana del " & AppDates.FormatWeekRange(day.WeekStart))
        litDayTitle.Text = HttpUtility.HtmlEncode(day.Title)
        litDayFocus.Text = HttpUtility.HtmlEncode(day.Focus)
        litDayDuration.Text = day.EstimatedMinutes.ToString()
        litDayBlocks.Text = day.BlockCount.ToString()
        litDayEquipment.Text = EquipmentInfo.IconsHtml(DayEquipment(day))
        pnlBoxingPill.Visible = day.IncludeBoxing
        _isPair = day.IsPair
        phPair.Visible = Not day.IsRestDay AndAlso day.Blocks.Count > 0
        phPairDialog.Visible = phPair.Visible
        If phPair.Visible Then litPairGear.Text = BuildPairGear(day)

        _dayTitle = day.Title
        _canEdit = Not day.IsRestDay AndAlso Not day.IsCompleted
        phAddNewBlock.Visible = _canEdit
        _hasBlocks = day.Blocks.Count > 0
        _isFavoriteDay = FavoriteDayService.IsFavorite(CurrentUser.Id, day)
        If _canEdit Then _weekEquipmentMask = TrainingService.GetDayEquipmentMask(CurrentUser.Id, day.TrainingDayId)
        _dayDateParam = day.TrainingDateParam
        _startRestSeconds = day.StartRestSeconds
        ' Suspendido: no se puede empezar hasta reactivarlo.
        pnlStart.Visible = Not day.IsRestDay AndAlso day.Blocks.Count > 0 AndAlso Not (day.IsSuspended AndAlso Not day.IsCompleted)
        phReschedule.Visible = day.CanReschedule
        phCopy.Visible = day.CanCopy AndAlso day.Blocks.Count > 0
        phSuspend.Visible = Not day.IsSuspended
        pnlSuspended.Visible = day.IsSuspended AndAlso Not day.IsCompleted
        pnlRest.Visible = day.IsRestDay
        pnlBlocks.Visible = day.Blocks.Count > 0 OrElse _canEdit ' Vacío (0.160): solo «Añadir bloque».
        litRestText.Text = HttpUtility.HtmlEncode(day.Focus)

        If day.IsCompleted Then
            _startText = "Repetir entrenamiento"
            pnlCompleted.Visible = True
            Dim times = If(day.CompletedSessionCount = 1, "1 vez", day.CompletedSessionCount.ToString() & " veces")
            Dim last = If(day.LastCompletedAt.HasValue, day.LastCompletedAt.Value.ToString("d MMM · HH:mm", System.Globalization.CultureInfo.GetCultureInfo("es-ES")), "")
            Dim weight = UserService.GetById(CurrentUser.Id)?.WeightKg
            Dim kcal = CalorieEstimator.Estimate(CalorieEstimator.DayMet(day.Blocks), weight, day.LastDurationSeconds)
            Dim lastSession = TrainingService.GetDaySessions(CurrentUser.Id, day.TrainingDayId).FirstOrDefault()
            Dim effort = If(lastSession IsNot Nothing AndAlso lastSession.HasEffort, " · " & lastSession.EffortText, "")
            _rateText = If(effort.Length > 0, "Cambiar valoración", "Valorar")
            litCompletedText.Text = HttpUtility.HtmlEncode("Completado " & times & " · última sesión " & last & " (" & day.DurationText &
                                                           If(kcal > 0, " · " & CalorieEstimator.Text(kcal), "") & ")" & effort)
        Else
            pnlCompleted.Visible = False
        End If

        Dim events = ClubEventService.GetForDay(day.TrainingDate)
        pnlClubEvent.Visible = events.Count > 0
        If events.Count > 0 Then
            litClubEvent.Text = String.Join("<br />", events.Select(Function(ev)
                                                                     Return "<strong>" & HttpUtility.HtmlEncode(ev.ShortText) & "</strong>" &
                                                                         If(ev.VenueReserved, HttpUtility.HtmlEncode(" — este día no se puede entrenar en el local."), "") &
                                                                         If(String.IsNullOrWhiteSpace(ev.Description), "", " " & HttpUtility.HtmlEncode(ev.Description))
                                                                 End Function))
        End If

        _blockCount = day.Blocks.Count
        _blocks = day.Blocks
        _favoriteKeys = FavoriteBlockService.GetKeys(CurrentUser.Id)
        rptBlocks.DataSource = day.Blocks
        rptBlocks.DataBind()

        Dim resumable = TrainingService.GetResumableSession(CurrentUser.Id, day)
        phResume.Visible = resumable IsNot Nothing AndAlso pnlStart.Visible
        litWorkoutJson.Text = BuildWorkoutScript(day, resumable)
    End Sub

    Private Shared Function BuildWorkoutScript(day As TrainingDay, resumable As SessionSummary) As String
        Dim blocksData As New List(Of Object)
        For Each block In day.Blocks
            Dim exercisesData As New List(Of Object)
            For Each exercise In block.Exercises
                exercisesData.Add(New With {
                    .id = exercise.TrainingExerciseId,
                    .name = exercise.ShownName,
                    .metric = If(exercise.RunsByTime, "time", "reps"),
                    .sets = exercise.EffectiveSets,
                    .reps = If(exercise.RunsByTime, 0, exercise.EffectiveReps),
                    .seconds = exercise.Seconds.GetValueOrDefault(),
                    .restSeconds = exercise.EffectiveRestSeconds,
                    .capSeconds = If(exercise.HasTimeCap, exercise.TimeCapSeconds.Value, 0),
                    .pair = If(Not exercise.IsPairExercise, "", If(exercise.IsMitts, "mitts", If(exercise.IsTurns, "turns", "sync"))),
                    .pairText = exercise.PairText,
                    .instructions = exercise.ShownInstructions,
                    .equipment = If(exercise.IsMitts, String.Join(" · ", exercise.ShownEquipment), exercise.EquipmentLabel),
                    .media = If(exercise.HasMedia, exercise.MediaUrl.Trim(), ""),
                    .mediaIsImage = exercise.HasImage,
                    .model = exercise.Model3D
                })
            Next
            blocksData.Add(New With {
                .title = block.ShownTitle,
                .type = block.BlockType,
                .rounds = block.Rounds,
                .restSeconds = block.RestSeconds,
                .restAfterSeconds = WorkoutGenerator.ClampBlockRest(block.RestAfterSeconds),
                .prepMessage = If(block.PrepMessage, ""),
                .gear = block.ShownEquipment,
                .exercises = exercisesData
            })
        Next

        Dim data = New With {
            .dayId = day.TrainingDayId,
            .dayTitle = day.Title,
            .focus = day.Focus,
            .restDay = day.IsRestDay,
            .startRestSeconds = WorkoutGenerator.ClampBlockRest(day.StartRestSeconds),
            .gearIcons = EquipmentInfo.IconsByName(day.Blocks.SelectMany(Function(b) b.ShownEquipment.Concat(b.ShownExerciseEquipment)), True),
            .resume = If(resumable Is Nothing, Nothing, New With {
                .sessionId = resumable.SessionId,
                .totalSets = resumable.TotalSets,
                .exercisesCompleted = resumable.ExercisesCompleted,
                .durationSeconds = resumable.DurationSeconds
            }),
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

    ' ---- Editar ejercicios (Scripts/day-edit.js). Todos devuelven { ok, message }.

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function UpdateExercise(trainingExerciseId As Integer, sets As Integer, amount As Integer, restSeconds As Integer, timeCapSeconds As Integer, wholeBlock As Boolean) As Object
        Return Result(TrainingService.UpdateExercise(CurrentUser.RequireId(), trainingExerciseId, sets, amount, restSeconds, timeCapSeconds, wholeBlock))
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function RemoveExercise(trainingExerciseId As Integer) As Object
        Dim undoToken As String = ""
        Dim problem = TrainingService.RemoveExercise(CurrentUser.RequireId(), trainingExerciseId, undoToken)
        Return New With {.ok = problem.Length = 0, .message = problem, .undo = undoToken}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function MoveExercise(trainingExerciseId As Integer, direction As Integer) As Object
        Return Result(TrainingService.MoveExercise(CurrentUser.RequireId(), trainingExerciseId, direction))
    End Function

    ''' <summary>Tiempo antes del primer bloque (0.154; 0-600 s).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetStartRest(dayId As Integer, seconds As Integer) As Object
        Return Result(TrainingService.SetStartRest(CurrentUser.RequireId(), dayId, seconds))
    End Function

    ''' <summary>Descanso después del bloque, antes del siguiente (0-600 s).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetBlockRest(blockId As Integer, seconds As Integer) As Object
        Return Result(TrainingService.SetBlockRestAfter(CurrentUser.RequireId(), blockId, seconds))
    End Function

    ''' <summary>Mensaje de la pausa de antes del bloque (0.179; vacío = sin mensaje).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetPrepMessage(blockId As Integer, message As String) As Object
        Return Result(TrainingService.SetPrepMessage(CurrentUser.RequireId(), blockId, message))
    End Function

    ''' <summary>Cambia el nombre (0.135) y el material (0.139; -1 = sin cambios) de un bloque.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function UpdateBlock(blockId As Integer, title As String, equipmentMask As Integer) As Object
        Return Result(TrainingService.UpdateBlock(CurrentUser.RequireId(), blockId, title, equipmentMask))
    End Function

    ''' <summary>Elimina un bloque entero del entrenamiento (0.140).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DeleteBlock(blockId As Integer) As Object
        Dim undoToken As String = ""
        Dim problem = TrainingService.DeleteBlock(CurrentUser.RequireId(), blockId, undoToken)
        Return New With {.ok = problem.Length = 0, .message = problem, .undo = undoToken}
    End Function

    ''' <summary>Recupera el ejercicio o el bloque recién quitado (0.163, UndoStore).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Undo(token As String) As Object
        Return Result(UndoStore.Run(CurrentUser.RequireId(), token))
    End Function

    ''' <summary>Guarda un bloque en favoritos o lo quita (0.136).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetFavoriteBlock(blockId As Integer, favorite As Boolean) As Object
        Return Result(FavoriteBlockService.SetFavorite(CurrentUser.RequireId(), blockId, favorite))
    End Function

    ''' <summary>Bloques favoritos del usuario y de los administradores (0.178: own / admin) para «Añadir bloque» (0.136). Devuelve { ok, message, items }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetFavoriteBlocks() As Object
        Dim items = FavoriteBlockService.GetVisible(CurrentUser.RequireId())
        Return New With {
            .ok = True,
            .message = "",
            .items = items.Select(Function(f) New With {
                .id = f.FavoriteBlockId,
                .key = f.ContentKey,
                .own = f.IsOwn,
                .admin = f.IsAdmin,
                .title = f.Block.Title,
                .type = f.Block.BlockType,
                .minutes = WorkoutGenerator.EstimateMinutes(New List(Of TrainingBlock) From {f.Block}),
                .equipment = f.Block.EquipmentNeededText,
                .manualMask = If(f.Block.EquipmentMask, -1),
                .exercises = f.Block.Exercises.Select(Function(e, i) New With {
                    .name = e.Name,
                    .dose = e.DoseText,
                    .source = i + 1,
                    .exerciseId = e.ExerciseId.GetValueOrDefault(),
                    .timed = e.IsTimed,
                    .sets = Math.Max(1, e.Sets),
                    .amount = If(e.IsTimed, e.Seconds, e.Reps).GetValueOrDefault(),
                    .rest = e.RestSeconds,
                    .cap = If(e.HasTimeCap, e.TimeCapSeconds.Value, 0),
                    .mask = FavoriteBlockService.MaskOf(e.EquipmentNames)
                }).ToList()
            }).ToList()
        }
    End Function

    ''' <summary>Añade un bloque favorito al final del día (0.136).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function AddFavoriteBlock(dayId As Integer, favoriteBlockId As Integer) As Object
        Return Result(FavoriteBlockService.AddToDay(CurrentUser.RequireId(), dayId, favoriteBlockId))
    End Function

    ''' <summary>Catálogo para añadir ejercicios a un favorito (0.150). Devuelve { ok, items }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetFavoriteCatalog() As Object
        CurrentUser.RequireId()
        Return New With {
            .ok = True,
            .items = FavoriteBlockService.GetCatalog().Select(Function(e) New With {
                .id = e.ExerciseId,
                .name = e.Name,
                .type = If(e.Category, ""),
                .focus = If(e.FocusArea, ""),
                .equipment = If(String.IsNullOrWhiteSpace(e.EquipmentText), "Peso corporal", e.EquipmentText),
                .mask = e.EquipmentMask,
                .timed = String.Equals(e.MetricType, "time", StringComparison.OrdinalIgnoreCase),
                .sets = Math.Max(1, Math.Min(TrainingService.MaxEditSets, If(e.DefaultSets > 0, e.DefaultSets, 3))),
                .amount = If(String.Equals(e.MetricType, "time", StringComparison.OrdinalIgnoreCase), If(e.DefaultSeconds, 30), If(e.DefaultReps, 10)),
                .rest = WorkoutGenerator.ClampRest(If(e.DefaultRestSeconds > 0, e.DefaultRestSeconds, 30))
            }).ToList()
        }
    End Function

    ''' <summary>Guarda los cambios de un favorito (0.150). Devuelve { ok, message, key } (key: contenido nuevo, para las estrellas).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function UpdateFavoriteBlock(favoriteBlockId As Integer, key As String, title As String, equipmentMask As Integer, exercises As List(Of FavoriteExerciseEdit)) As Object
        Dim newKey As String = ""
        Dim problem = FavoriteBlockService.Update(CurrentUser.RequireId(), favoriteBlockId, key, title, equipmentMask, exercises, newKey)
        Return New With {.ok = problem.Length = 0, .message = problem, .key = newKey}
    End Function

    ''' <summary>Crea un favorito desde cero para el usuario de la sesión (0.153, AdminFavorites.aspx). Devuelve { ok, message }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CreateFavoriteBlock(title As String, equipmentMask As Integer, exercises As List(Of FavoriteExerciseEdit)) As Object
        Return Result(FavoriteBlockService.Create(CurrentUser.RequireId(), title, equipmentMask, exercises))
    End Function

    ''' <summary>Quita un bloque de los favoritos desde la lista (0.136).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DeleteFavoriteBlock(favoriteBlockId As Integer) As Object
        Return Result(FavoriteBlockService.Delete(CurrentUser.RequireId(), favoriteBlockId))
    End Function

    ''' <summary>Cambia el nombre del entrenamiento (0.160).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function RenameDay(dayId As Integer, title As String) As Object
        Return Result(TrainingService.RenameDay(CurrentUser.RequireId(), dayId, title))
    End Function

    ' ---- Días favoritos (0.161, Scripts/favorite-days.js).

    ''' <summary>Guarda el entrenamiento entero en favoritos o lo quita.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetFavoriteDay(dayId As Integer, favorite As Boolean) As Object
        Return Result(FavoriteDayService.SetFavorite(CurrentUser.RequireId(), dayId, favorite))
    End Function

    ''' <summary>Días favoritos del usuario y de los administradores (0.178: own / admin). Devuelve { ok, message, items }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetFavoriteDays() As Object
        Return New With {
            .ok = True,
            .message = "",
            .items = FavoriteDayService.GetVisible(CurrentUser.RequireId()).Select(Function(f) New With {
                .id = f.FavoriteDayId,
                .own = f.IsOwn,
                .admin = f.IsAdmin,
                .title = f.Title,
                .minutes = WorkoutGenerator.EstimateMinutes(f.Blocks, f.StartRestSeconds),
                .equipment = EquipmentInfo.Text(FavoriteBlockService.MaskOf(f.Blocks.SelectMany(Function(b) b.EquipmentNeeded))),
                .blocks = f.Blocks.Select(Function(b) New With {
                    .title = b.Title,
                    .exercises = b.Exercises.Select(Function(e) e.Name & " (" & e.DoseText & ")").ToList()
                }).ToList()
            }).ToList()
        }
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function RenameFavoriteDay(favoriteDayId As Integer, title As String) As Object
        Return Result(FavoriteDayService.Rename(CurrentUser.RequireId(), favoriteDayId, title))
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DeleteFavoriteDay(favoriteDayId As Integer) As Object
        Return Result(FavoriteDayService.Delete(CurrentUser.RequireId(), favoriteDayId))
    End Function

    ''' <summary>Pone el ejercicio en esa posición de su bloque (1 = primero); al arrastrarlo en el listado.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function PlaceExercise(trainingExerciseId As Integer, position As Integer) As Object
        Return Result(TrainingService.PlaceExercise(CurrentUser.RequireId(), trainingExerciseId, position))
    End Function

    ''' <summary>Ejercicios para añadir a un bloque: todos los activos (0.171); recommended = mismo tipo y material del día, primero.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetAdditions(blockId As Integer) As Object
        Dim recommended As HashSet(Of Integer) = Nothing
        Dim items = TrainingService.GetBlockAdditions(CurrentUser.RequireId(), blockId, recommended)
        If items Is Nothing Then Return New With {.ok = False, .message = "No se puede editar este entrenamiento.", .items = New List(Of Object)()}
        Return New With {
            .ok = True,
            .message = "",
            .items = items.Select(Function(e) New With {
                .id = e.ExerciseId,
                .name = e.Name,
                .type = If(e.Category, ""),
                .recommended = recommended.Contains(e.ExerciseId),
                .focus = e.FocusArea,
                .equipment = If(String.IsNullOrWhiteSpace(e.EquipmentText), "Peso corporal", e.EquipmentText),
                .metric = If(String.Equals(e.MetricType, "time", StringComparison.OrdinalIgnoreCase), "Por tiempo", "Por repeticiones")
            }).ToList()
        }
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function AddExercise(blockId As Integer, exerciseId As Integer) As Object
        Return Result(TrainingService.AddExercise(CurrentUser.RequireId(), blockId, exerciseId))
    End Function

    ''' <summary>Ejercicios para un bloque nuevo con ese material (0.119). Devuelve { ok, message, items }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetNewBlockCatalog(dayId As Integer, equipmentMask As Integer) As Object
        Dim items = TrainingService.GetNewBlockCatalog(CurrentUser.RequireId(), dayId, equipmentMask)
        If items Is Nothing Then Return New With {.ok = False, .message = "No se puede editar este entrenamiento.", .items = New List(Of Object)()}
        Return New With {
            .ok = True,
            .message = "",
            .items = items.Select(Function(e) New With {
                .id = e.ExerciseId,
                .name = e.Name,
                .type = If(e.Category, ""),
                .focus = If(e.FocusArea, ""),
                .equipment = If(String.IsNullOrWhiteSpace(e.EquipmentText), "Peso corporal", e.EquipmentText),
                .metric = If(String.Equals(e.MetricType, "time", StringComparison.OrdinalIgnoreCase), "Por tiempo", "Por repeticiones")
            }).ToList()
        }
    End Function

    ''' <summary>Crea un bloque nuevo al final del día con los ejercicios elegidos (0.119). Devuelve { ok, message }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function AddBlock(dayId As Integer, title As String, equipmentMask As Integer, exerciseIds As List(Of Integer)) As Object
        Dim blockId As Integer
        Return Result(TrainingService.AddBlock(CurrentUser.RequireId(), dayId, title, equipmentMask, exerciseIds, blockId))
    End Function

    ''' <summary>Material activo para la ventana «Añadir bloque» (JSON en data-equipment): [{ mask, name }].</summary>
    Protected ReadOnly Property NewBlockEquipmentJson As String
        Get
            Return EquipmentInfo.ActiveJson()
        End Get
    End Property

    ''' <summary>Papelera de cada bloque (0.140): días sin hacer y con más de un bloque.</summary>
    Protected ReadOnly Property CanDeleteBlocks As Boolean
        Get
            Return CanEditExercises AndAlso _blockCount > 1
        End Get
    End Property

    ''' <summary>Material del día; en pareja, manoplas en vez del saco si hoy se usan.</summary>
    Private Shared Function DayEquipment(day As TrainingDay) As List(Of String)
        Dim names = EquipmentInfo.SplitNames(day.EquipmentText)
        Return If(day.Blocks.Any(Function(b) b.HasMitts), PairWorkout.MittsEquipment(names), names)
    End Function

    ''' <summary>Material de un bloque o de un ejercicio con iconos (0.142).</summary>
    Protected Function GearIcons(names As Object) As String
        Return EquipmentInfo.IconsHtml(TryCast(names, List(Of String)))
    End Function

    ''' <summary>Bits del material que se muestra en un bloque, para marcarlo en la ventana de editar (0.139).</summary>
    Protected Function BlockEquipmentMask(item As Object) As Integer
        Return FavoriteBlockService.MaskOf(DirectCast(item, TrainingBlock).EquipmentNeeded)
    End Function

    Private Shared Function Result(problem As String) As Object
        Return New With {.ok = String.IsNullOrEmpty(problem), .message = If(problem, "")}
    End Function

    ''' <summary>Mueve el entrenamiento a otra fecha (yyyy-MM-dd). Devuelve { ok, message }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function MoveDay(dayId As Integer, newDate As String) As Object
        Dim parsed As Date
        If Not Date.TryParseExact(newDate, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, parsed) Then
            Return New With {.ok = False, .message = "Elige una fecha válida."}
        End If
        Dim problem = TrainingService.MoveDay(CurrentUser.RequireId(), dayId, parsed)
        Return New With {.ok = problem.Length = 0, .message = problem}
    End Function

    ''' <summary>Copia el entrenamiento (hecho o no) a otra fecha (0.102). Devuelve { ok, message, url } (url: el día nuevo).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CopyDay(dayId As Integer, newDate As String) As Object
        Dim parsed As Date
        If Not Date.TryParseExact(If(newDate, ""), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, parsed) Then
            Return New With {.ok = False, .message = "Elige una fecha válida.", .url = ""}
        End If
        Dim newDayId As Integer
        Dim problem = TrainingService.CopyDay(CurrentUser.RequireId(), dayId, parsed, newDayId)
        Dim url = If(problem.Length = 0, VirtualPathUtility.ToAbsolute("~/Day.aspx") & "?id=" & newDayId.ToString(System.Globalization.CultureInfo.InvariantCulture), "")
        Return New With {.ok = problem.Length = 0, .message = problem, .url = url}
    End Function

    ''' <summary>Elimina el entrenamiento (sin hacer). Devuelve { ok, message, url } (url: la semana del plan).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DeleteDay(dayId As Integer) As Object
        Dim weekStart As Date
        Dim userId = CurrentUser.RequireId()
        Dim problem = TrainingService.DeleteDay(userId, dayId, weekStart)
        Dim url = ""
        If problem.Length = 0 Then
            ' A su semana; si el plan se ha quedado sin días (y se ha borrado), al calendario de ese mes.
            url = If(TrainingService.GetTrainingByWeekStart(userId, weekStart) IsNot Nothing,
                     VirtualPathUtility.ToAbsolute("~/Week.aspx") & "?week=" & AppDates.WeekStartParam(weekStart),
                     VirtualPathUtility.ToAbsolute("~/Calendar.aspx") & "?month=" & weekStart.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture))
        End If
        Return New With {.ok = problem.Length = 0, .message = problem, .url = url}
    End Function

    ''' <summary>Suspende (true) o reactiva (false) el entrenamiento. Devuelve { ok, message }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetSuspended(dayId As Integer, suspended As Boolean) As Object
        Dim problem = TrainingService.SetDaySuspended(CurrentUser.RequireId(), dayId, suspended)
        Return New With {.ok = problem.Length = 0, .message = problem}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetPair(dayId As Integer, pair As Boolean, forBothMask As Integer) As Object
        Return Result(TrainingService.SetPair(CurrentUser.RequireId(), dayId, pair, forBothMask))
    End Function

    ''' <summary>Modo de un ejercicio en pareja: 1 = Synchro, 2 = I go, you go (0.151).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetPairMode(trainingExerciseId As Integer, mode As Integer) As Object
        Return Result(TrainingService.SetPairMode(CurrentUser.RequireId(), trainingExerciseId, mode))
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetAlternatives(trainingExerciseId As Integer) As Object
        Return TrainingService.GetSwapAlternatives(CurrentUser.RequireId(), trainingExerciseId) _
            .Select(Function(e) New With {
                .id = e.ExerciseId,
                .name = e.Name,
                .focus = e.FocusArea,
                .equipment = If(String.IsNullOrWhiteSpace(e.EquipmentText), "Peso corporal", e.EquipmentText),
                .metric = If(String.Equals(e.MetricType, "time", StringComparison.OrdinalIgnoreCase), "Por tiempo", "Por repeticiones")
            }).ToList()
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SwapExercise(trainingExerciseId As Integer, exerciseId As Integer) As String
        TrainingService.SwapExercise(CurrentUser.RequireId(), trainingExerciseId, exerciseId)
        Return "ok"
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SaveFeedback(sessionId As Integer, effort As Integer, notes As String) As String
        TrainingService.SetSessionFeedback(CurrentUser.RequireId(), sessionId, effort, notes)
        Return "ok"
    End Function

    ''' <summary>Guarda un entrenamiento reanudado en su misma sesión (0.137). Misma respuesta que CompleteWorkout.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function ResumeWorkout(dayId As Integer,
                                         sessionId As Integer,
                                         durationSeconds As Integer,
                                         totalSets As Integer,
                                         exercisesCompleted As Integer) As String
        Return SaveAndDescribe(dayId, durationSeconds,
            Function(userId)
                TrainingService.UpdateResumedSession(userId, dayId, sessionId, durationSeconds, totalSets, exercisesCompleted)
                Return sessionId
            End Function, "Day.aspx/ResumeWorkout")
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CompleteWorkout(dayId As Integer,
                                           startedAt As String,
                                           durationSeconds As Integer,
                                           totalSets As Integer,
                                           exercisesCompleted As Integer) As String
        Return SaveAndDescribe(dayId, durationSeconds,
            Function(userId) TrainingService.SaveWorkoutSession(userId, dayId, startedAt, durationSeconds, totalSets, exercisesCompleted),
            "Day.aspx/CompleteWorkout")
    End Function

    ''' <summary>Guarda la sesión con save y devuelve "ok:id:kcal|insignia|…".</summary>
    Private Shared Function SaveAndDescribe(dayId As Integer, durationSeconds As Integer, save As Func(Of Integer, Integer), source As String) As String
        Try
            Dim userId = CurrentUser.RequireId()
            Dim before = BadgeService.EarnedKeys(userId)
            Dim sessionId = save(userId)
            ' Insignias nuevas con esta sesión: "ok:<id>|Título|Título".
            Dim newBadges = BadgeService.GetBadges(userId).Where(Function(b) b.Earned AndAlso Not before.Contains(b.Key)).Select(Function(b) b.Title.Replace("|", " "))
            Dim kcal = TrainingService.EstimateSessionCalories(userId, dayId, durationSeconds)
            Return "ok:" & sessionId.ToString() & ":" & kcal.ToString(System.Globalization.CultureInfo.InvariantCulture) & String.Concat(newBadges.Select(Function(t) "|" & t))
        Catch ex As Exception
            If Not TypeOf ex Is ArgumentException AndAlso Not TypeOf ex Is UnauthorizedAccessException Then
                ErrorLogService.Log(ex, source:=source)
            End If
            Throw New Exception("No se pudo guardar la sesión: " & ex.Message)
        End Try
    End Function

End Class

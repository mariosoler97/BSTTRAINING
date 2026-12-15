Imports System.Globalization
Imports System.Linq

''' <summary>Construye un plan semanal coherente a partir del equipamiento y del catálogo seleccionado.</summary>
Public NotInheritable Class WorkoutGenerator

    ''' <summary>Descanso máximo entre series o ejercicios (decisión del club: nunca más de 1 minuto).</summary>
    Public Const MaxRestSeconds As Integer = 60

    ''' <summary>Descanso dentro del máximo permitido.</summary>
    Public Shared Function ClampRest(seconds As Integer) As Integer
        Return Math.Max(0, Math.Min(MaxRestSeconds, seconds))
    End Function

    Private Const MinTrainingDays As Integer = 1
    Private Const MaxTrainingDays As Integer = 7
    Private Const MaxBoxingDays As Integer = 3
    Private Const DurationToleranceMinutes As Integer = 3

    Private Class DayDefinition
        Public Property DayIndex As Integer
        Public Property Title As String
        Public Property Focus As String
        Public Property IsRest As Boolean
        Public Property StrengthFocus As String
        Public Property IncludeConditioning As Boolean
        Public Property IsBoxingDay As Boolean
        Public Property BoxingSlot As Integer = -1
        Public Property IncludeCore As Boolean
    End Class

    Private Class SessionProfile
        Public Property TargetMinutes As Integer
        Public Property WarmupCount As Integer
        Public Property StrengthCount As Integer
        Public Property StrengthSets As Integer
        Public Property ConditioningCount As Integer
        Public Property ConditioningSets As Integer
        Public Property CoreCount As Integer
        Public Property CoreSets As Integer
        Public Property RestScale As Double
        ''' <summary>Ajuste por la semana anterior (WeekAdaptation); 1.0 = sin cambios.</summary>
        Public Property RepsFactor As Double = 1.0
        Public Property SecondsFactor As Double = 1.0
    End Class

    Public Shared Function Generate(weekStart As Date,
                                    equipmentMask As Integer,
                                    trainingDays As Integer,
                                    boxingDays As Integer,
                                    targetMinutes As Integer,
                                    exercises As List(Of ExerciseCatalogItem),
                                    Optional adaptation As WeekAdaptation = Nothing,
                                    Optional weekdays As IEnumerable(Of Integer) = Nothing) As Training
        If exercises Is Nothing OrElse exercises.Count = 0 Then
            Throw New InvalidOperationException("No hay ejercicios seleccionados para generar el plan.")
        End If

        ' Días elegidos (0 = lunes … 6 = domingo). Sin elección se usa el reparto por número de días.
        Dim chosen = If(weekdays, Enumerable.Empty(Of Integer)()).Where(Function(d) d >= 0 AndAlso d <= 6).Distinct().OrderBy(Function(d) d).ToList()
        If chosen.Count > 0 Then trainingDays = chosen.Count
        Dim safeTrainingDays = Math.Max(MinTrainingDays, Math.Min(MaxTrainingDays, trainingDays))
        If chosen.Count = 0 Then chosen = DefaultWeekdays(safeTrainingDays)
        Dim safeBoxingDays = Math.Max(0, Math.Min(Math.Min(MaxBoxingDays, safeTrainingDays), boxingDays))
        Dim profile = GetProfile(targetMinutes)
        If adaptation IsNot Nothing AndAlso adaptation.Level <> 0 Then
            profile.RepsFactor = adaptation.RepsFactor
            profile.SecondsFactor = adaptation.SecondsFactor
            profile.RestScale *= adaptation.RestFactor
        End If
        Dim monday = AppDates.GetMondayOfWeek(weekStart)
        Dim seed = monday.Year * 10000 + monday.Month * 100 + monday.Day
        Dim random As New Random(seed Xor equipmentMask Xor (safeBoxingDays * 31) Xor (safeTrainingDays * 101) Xor profile.TargetMinutes)

        Dim training As New Training With {
            .WeekStart = monday,
            .WeekEnd = monday.AddDays(6),
            .Title = "Plan funcional · " & AppDates.FormatWeekRange(monday),
            .IncludeBoxing = safeBoxingDays > 0,
            .TrainingDays = safeTrainingDays,
            .BoxingDays = safeBoxingDays,
            .TargetMinutes = profile.TargetMinutes,
            .EquipmentMask = equipmentMask,
            .EquipmentText = EquipmentInfo.Text(equipmentMask),
            .CreatedAt = Date.Now
        }

        Dim definitions = BuildDefinitions(chosen, safeBoxingDays)
        For Each definition In definitions
            training.Days.Add(BuildDay(training, definition, exercises, random, profile))
        Next

        Return training
    End Function

    ''' <summary>Tipos de sesión que se pueden añadir sueltos desde el calendario (clave → título).</summary>
    Public Shared Function SessionTypes() As List(Of KeyValuePair(Of String, String))
        Return New List(Of KeyValuePair(Of String, String)) From {
            New KeyValuePair(Of String, String)("legs", TrainingDayDefinition(0).Title),
            New KeyValuePair(Of String, String)("upper", TrainingDayDefinition(1).Title),
            New KeyValuePair(Of String, String)("upper-core", TrainingDayDefinition(4).Title),
            New KeyValuePair(Of String, String)("fullbody", TrainingDayDefinition(2).Title),
            New KeyValuePair(Of String, String)("fullbody-metabolic", TrainingDayDefinition(3).Title),
            New KeyValuePair(Of String, String)("conditioning", TrainingDayDefinition(5).Title),
            New KeyValuePair(Of String, String)("boxing", BoxingTitle(0))
        }
    End Function

    ''' <summary>
    ''' Genera un solo día de entrenamiento (para añadirlo al calendario) del tipo indicado.
    ''' Nothing si el tipo no existe.
    ''' </summary>
    Public Shared Function GenerateSingleDay(dateValue As Date,
                                             sessionType As String,
                                             equipmentMask As Integer,
                                             targetMinutes As Integer,
                                             exercises As List(Of ExerciseCatalogItem)) As TrainingDay
        If exercises Is Nothing OrElse exercises.Count = 0 Then
            Throw New InvalidOperationException("No hay ejercicios para ese material.")
        End If
        Dim definition As DayDefinition
        Select Case If(sessionType, "")
            Case "legs" : definition = TrainingDayDefinition(0)
            Case "upper" : definition = TrainingDayDefinition(1)
            Case "fullbody" : definition = TrainingDayDefinition(2)
            Case "fullbody-metabolic" : definition = TrainingDayDefinition(3)
            Case "upper-core" : definition = TrainingDayDefinition(4)
            Case "conditioning" : definition = TrainingDayDefinition(5)
            Case "boxing"
                definition = New DayDefinition With {
                    .Title = BoxingTitle(0),
                    .Focus = BoxingFocus(0),
                    .IsBoxingDay = True,
                    .BoxingSlot = 0,
                    .IncludeCore = True
                }
            Case Else
                Return Nothing
        End Select

        Dim monday = AppDates.GetMondayOfWeek(dateValue)
        definition.DayIndex = (dateValue.Date - monday).Days
        Dim training As New Training With {
            .WeekStart = monday,
            .WeekEnd = monday.AddDays(6),
            .IncludeBoxing = definition.IsBoxingDay,
            .EquipmentMask = equipmentMask,
            .EquipmentText = EquipmentInfo.Text(equipmentMask)
        }
        ' Semilla variable: añadir dos veces el mismo tipo no da siempre los mismos ejercicios.
        Dim random As New Random(Environment.TickCount Xor (dateValue.DayOfYear * 7919) Xor equipmentMask)
        Return BuildDay(training, definition, exercises, random, GetProfile(targetMinutes))
    End Function

    Private Shared Function GetProfile(targetMinutes As Integer) As SessionProfile
        If targetMinutes <= 20 Then
            Return New SessionProfile With {
                .TargetMinutes = 20,
                .WarmupCount = 3,
                .StrengthCount = 3,
                .StrengthSets = 2,
                .ConditioningCount = 2,
                .ConditioningSets = 2,
                .CoreCount = 2,
                .CoreSets = 1,
                .RestScale = 0.55
            }
        End If

        If targetMinutes <= 30 Then
            Return New SessionProfile With {
                .TargetMinutes = 30,
                .WarmupCount = 3,
                .StrengthCount = 4,
                .StrengthSets = 2,
                .ConditioningCount = 3,
                .ConditioningSets = 2,
                .CoreCount = 2,
                .CoreSets = 2,
                .RestScale = 0.75
            }
        End If

        If targetMinutes <= 45 Then
            Return New SessionProfile With {
                .TargetMinutes = 45,
                .WarmupCount = 4,
                .StrengthCount = 4,
                .StrengthSets = 3,
                .ConditioningCount = 4,
                .ConditioningSets = 3,
                .CoreCount = 3,
                .CoreSets = 3,
                .RestScale = 1.0
            }
        End If

        Return New SessionProfile With {
            .TargetMinutes = 60,
            .WarmupCount = 4,
            .StrengthCount = 5,
            .StrengthSets = 3,
            .ConditioningCount = 6,
            .ConditioningSets = 3,
            .CoreCount = 4,
            .CoreSets = 3,
            .RestScale = 1.1
        }
    End Function

    ''' <summary>Días de entrenamiento por defecto según cuántos se quieren (0 = lunes).</summary>
    Public Shared Function DefaultWeekdays(trainingDays As Integer) As List(Of Integer)
        If trainingDays >= 7 Then Return Enumerable.Range(0, 7).ToList()
        Return TrainingTemplates(trainingDays).ToList()
    End Function

    Private Shared Function BuildDefinitions(chosen As List(Of Integer), boxingDays As Integer) As List(Of DayDefinition)
        Dim weekdays As New HashSet(Of Integer)(chosen)
        Dim boxingSlotByDay = ChooseBoxingDays(weekdays, boxingDays)
        ' Cada día elegido recibe, en orden, el tipo de sesión del reparto estándar para ese número de días
        ' (así se mantiene la variedad: piernas, tren superior, full body…), sea cual sea el día de la semana.
        Dim templates = TrainingTemplates(chosen.Count)
        Dim templateByDay As New Dictionary(Of Integer, Integer)
        For i = 0 To chosen.Count - 1
            templateByDay(chosen(i)) = templates(i)
        Next

        Dim definitions As New List(Of DayDefinition)
        For dayIndex = 0 To 6
            Dim boxingSlot As Integer
            If boxingSlotByDay.TryGetValue(dayIndex, boxingSlot) Then
                definitions.Add(New DayDefinition With {
                    .DayIndex = dayIndex,
                    .Title = BoxingTitle(boxingSlot),
                    .Focus = BoxingFocus(boxingSlot),
                    .IsBoxingDay = True,
                    .BoxingSlot = boxingSlot,
                    .IncludeCore = True
                })
                Continue For
            End If

            If weekdays.Contains(dayIndex) Then
                Dim definition = TrainingDayDefinition(templateByDay(dayIndex))
                definition.DayIndex = dayIndex
                definitions.Add(definition)
                Continue For
            End If

            If dayIndex = 6 Then
                definitions.Add(New DayDefinition With {
                    .DayIndex = dayIndex,
                    .Title = "Descanso total",
                    .Focus = "Recuperación y sueño de calidad",
                    .IsRest = True
                })
            Else
                definitions.Add(New DayDefinition With {
                    .DayIndex = dayIndex,
                    .Title = "Descanso activo",
                    .Focus = "Movilidad, paseo suave y estiramientos",
                    .IsRest = True
                })
            End If
        Next

        Return definitions
    End Function

    ''' <summary>
    ''' Tipos de sesión (plantillas de TrainingDayDefinition, 0-5) en orden para un número de días; también son
    ''' los días de la semana por defecto. Con 7 días se repite el full body el domingo.
    ''' </summary>
    Private Shared Function TrainingTemplates(trainingDays As Integer) As Integer()
        Select Case trainingDays
            Case Is <= 1
                Return {2}
            Case 2
                Return {0, 3}
            Case 3
                Return {0, 2, 4}
            Case 4
                Return {0, 1, 3, 5}
            Case 5
                Return {0, 1, 3, 4, 5}
            Case 6
                Return {0, 1, 2, 3, 4, 5}
            Case Else
                Return {0, 1, 2, 3, 4, 5, 2}
        End Select
    End Function

    ''' <summary>Reparte los días de boxeo entre los días de entrenamiento disponibles.</summary>
    Private Shared Function ChooseBoxingDays(weekdays As HashSet(Of Integer), boxingDays As Integer) As Dictionary(Of Integer, Integer)
        Dim preference = New Integer() {1, 4, 5, 3, 0, 2, 6}
        Dim result As New Dictionary(Of Integer, Integer)
        For Each dayIndex In preference
            If result.Count >= boxingDays Then Exit For
            If weekdays.Contains(dayIndex) Then result(dayIndex) = result.Count
        Next
        Return result
    End Function

    Private Shared Function TrainingDayDefinition(dayIndex As Integer) As DayDefinition
        Select Case dayIndex
            Case 0
                Return New DayDefinition With {
                    .DayIndex = 0,
                    .Title = "Fuerza de piernas",
                    .Focus = "Tren inferior + core",
                    .StrengthFocus = "Tren inferior",
                    .IncludeCore = True
                }
            Case 1
                Return New DayDefinition With {
                    .DayIndex = 1,
                    .Title = "Tren superior + metabólico",
                    .Focus = "Tren superior",
                    .StrengthFocus = "Tren superior",
                    .IncludeConditioning = True,
                    .IncludeCore = True
                }
            Case 2
                Return New DayDefinition With {
                    .DayIndex = 2,
                    .Title = "Circuito full body",
                    .Focus = "Full body",
                    .StrengthFocus = "Full body",
                    .IncludeConditioning = True,
                    .IncludeCore = True
                }
            Case 3
                Return New DayDefinition With {
                    .DayIndex = 3,
                    .Title = "Full body metabólico",
                    .Focus = "Full body",
                    .StrengthFocus = "Full body",
                    .IncludeConditioning = True,
                    .IncludeCore = True
                }
            Case 4
                Return New DayDefinition With {
                    .DayIndex = 4,
                    .Title = "Tren superior + core",
                    .Focus = "Tren superior",
                    .StrengthFocus = "Tren superior",
                    .IncludeConditioning = True,
                    .IncludeCore = True
                }
            Case Else
                Return New DayDefinition With {
                    .DayIndex = 5,
                    .Title = "Acondicionamiento + core",
                    .Focus = "Acondicionamiento",
                    .IncludeConditioning = True,
                    .IncludeCore = True
                }
        End Select
    End Function

    Private Shared Function BoxingTitle(slot As Integer) As String
        Select Case slot
            Case 0
                Return "Boxeo · técnica y guardia"
            Case 1
                Return "Boxeo · ritmo y potencia"
            Case Else
                Return "Boxeo · combinaciones y acondicionamiento"
        End Select
    End Function

    Private Shared Function BoxingFocus(slot As Integer) As String
        Select Case slot
            Case 0
                Return "Sesión completa de boxeo"
            Case 1
                Return "Boxeo de potencia"
            Case Else
                Return "Boxeo y acondicionamiento"
        End Select
    End Function

    Private Shared Function BuildDay(training As Training,
                                     definition As DayDefinition,
                                     exercises As List(Of ExerciseCatalogItem),
                                     random As Random,
                                     profile As SessionProfile) As TrainingDay
        Dim day As New TrainingDay With {
            .TrainingId = training.TrainingId,
            .DayIndex = definition.DayIndex,
            .TrainingDate = training.WeekStart.AddDays(definition.DayIndex),
            .Title = definition.Title,
            .Focus = definition.Focus,
            .IsRestDay = definition.IsRest,
            .WeekStart = training.WeekStart,
            .EquipmentText = training.EquipmentText,
            .IncludeBoxing = training.IncludeBoxing
        }

        If definition.IsRest Then
            day.EstimatedMinutes = 0
            Return day
        End If

        Dim used As New HashSet(Of Integer)
        Dim order = 1

        ' Calentamiento
        Dim warmupPool = BuildPool(exercises, "Calentamiento", "Calentamiento")
        Dim warmup = Pick(warmupPool, profile.WarmupCount, used, random)
        If warmup.Count > 0 Then
            Dim block = NewBlock(order, "Calentamiento", "Calentamiento", 1, 5)
            AddExercises(block, warmup, 1, Nothing, Nothing, Nothing)
            day.Blocks.Add(block)
            order += 1
        End If

        ' Día completo de boxeo: técnica, combinaciones, comba y core.
        If definition.IsBoxingDay Then
            BuildBoxingDayBlocks(day, definition, exercises, random, used, order, profile)
            ApplyIntensity(day, profile)
            FitToDuration(day, profile.TargetMinutes)
            day.EstimatedMinutes = EstimateMinutes(day.Blocks)
            Return day
        End If

        ' Bloque principal de fuerza
        If Not String.IsNullOrEmpty(definition.StrengthFocus) Then
            Dim strengthPool = BuildPool(exercises, "Fuerza", definition.StrengthFocus)
            Dim strength = Pick(strengthPool, profile.StrengthCount, used, random)
            If strength.Count > 0 Then
                Dim rest = ScaledRest(75, profile.RestScale)
                Dim block = NewBlock(order, "Fuerza · " & definition.StrengthFocus, "Fuerza", 1, rest)
                AddExercises(block, strength, profile.StrengthSets, rest, Nothing, Nothing)
                day.Blocks.Add(block)
                order += 1
            End If
        End If

        ' Acondicionamiento metabólico
        If definition.IncludeConditioning Then
            Dim conditioningPool = BuildPool(exercises, "Metabolico", "Acondicionamiento")
            Dim conditioning = Pick(conditioningPool, profile.ConditioningCount, used, random)
            If conditioning.Count > 0 Then
                Dim rest = ScaledRest(20, profile.RestScale)
                Dim block = NewBlock(order, "Circuito metabólico", "Metabolico", profile.ConditioningSets, rest)
                AddExercises(block, conditioning, profile.ConditioningSets, rest, Nothing, Nothing)
                day.Blocks.Add(block)
                order += 1
            End If
        End If

        ' Core
        If definition.IncludeCore Then
            Dim corePool = BuildPool(exercises, "Core", "Core")
            Dim core = Pick(corePool, profile.CoreCount, used, random)
            If core.Count > 0 Then
                Dim rest = ScaledRest(30, profile.RestScale)
                Dim block = NewBlock(order, "Core y estabilidad", "Core", profile.CoreSets, rest)
                AddExercises(block, core, profile.CoreSets, rest, Nothing, Nothing)
                day.Blocks.Add(block)
            End If
        End If

        ApplyIntensity(day, profile)
        FitToDuration(day, profile.TargetMinutes)
        day.EstimatedMinutes = EstimateMinutes(day.Blocks)
        Return day
    End Function

    ''' <summary>Aplica el ajuste de la semana anterior a repeticiones y tiempos (no al calentamiento).</summary>
    Private Shared Sub ApplyIntensity(day As TrainingDay, profile As SessionProfile)
        If profile.RepsFactor = 1.0 AndAlso profile.SecondsFactor = 1.0 Then Return
        For Each block In day.Blocks
            If String.Equals(block.BlockType, "Calentamiento", StringComparison.OrdinalIgnoreCase) Then Continue For
            For Each exercise In block.Exercises
                If exercise.IsTimed Then
                    Dim seconds = exercise.Seconds.GetValueOrDefault(30) * profile.SecondsFactor
                    exercise.Seconds = Math.Max(10, Math.Min(300, CInt(Math.Round(seconds / 5.0)) * 5))
                Else
                    Dim reps = exercise.Reps.GetValueOrDefault(10) * profile.RepsFactor
                    exercise.Reps = Math.Max(3, Math.Min(50, CInt(Math.Round(reps))))
                End If
            Next
        Next
    End Sub

    Private Shared Sub BuildBoxingDayBlocks(day As TrainingDay,
                                            definition As DayDefinition,
                                            exercises As List(Of ExerciseCatalogItem),
                                            random As Random,
                                            used As HashSet(Of Integer),
                                            ByRef order As Integer,
                                            profile As SessionProfile)
        Dim isPowerDay = definition.BoxingSlot >= 1
        Dim boxingPool = BuildPool(exercises, "Boxeo", "Boxeo")
        Dim boxingSets = If(profile.TargetMinutes <= 30, 1, 2)

        ' Técnica: guardia, desplazamientos y golpes base.
        Dim technique = Pick(boxingPool, 2, used, random)
        If technique.Count > 0 Then
            Dim rest = ScaledRest(120, profile.RestScale)
            Dim block = NewBlock(order, If(isPowerDay, "Boxeo · técnica de golpeo", "Boxeo · guardia y técnica"), "Boxeo", boxingSets, rest)
            AddExercises(block, technique, boxingSets, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            order += 1
        End If

        ' Combinaciones encadenadas.
        Dim combinations = Pick(boxingPool, 2, used, random)
        If combinations.Count > 0 Then
            Dim rest = ScaledRest(120, profile.RestScale)
            Dim block = NewBlock(order, If(isPowerDay, "Boxeo · combinaciones y ángulos", "Boxeo · combinaciones básicas"), "Boxeo", boxingSets, rest)
            AddExercises(block, combinations, boxingSets, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            order += 1
        End If

        ' Comba y ritmo: usa la comba si está disponible y si no, más sombra.
        Dim rhythmPool = boxingPool.Where(Function(e) e.Name.IndexOf("Comba", StringComparison.OrdinalIgnoreCase) >= 0).ToList()
        If rhythmPool.Count = 0 Then rhythmPool = boxingPool
        Dim rhythm = Pick(rhythmPool, 1, used, random)
        If rhythm.Count > 0 Then
            Dim rest = ScaledRest(90, profile.RestScale)
            Dim block = NewBlock(order, If(isPowerDay, "Boxeo · ritmo y potencia", "Boxeo · comba y ritmo"), "Boxeo", boxingSets, rest)
            AddExercises(block, rhythm, boxingSets, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            order += 1
        End If

        ' Core específico para sostener la guardia y rotar el tronco.
        Dim corePool = BuildPool(exercises, "Core", "Core")
        Dim core = Pick(corePool, profile.CoreCount, used, random)
        If core.Count > 0 Then
            Dim rest = ScaledRest(30, profile.RestScale)
            Dim block = NewBlock(order, If(isPowerDay, "Core y estabilidad", "Core de boxeo"), "Core", profile.CoreSets, rest)
            AddExercises(block, core, profile.CoreSets, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            order += 1
        End If
    End Sub

    ''' <summary>Ajusta las series de los bloques para acercar la sesión a la duración elegida.</summary>
    Private Shared Sub FitToDuration(day As TrainingDay, targetMinutes As Integer)
        If targetMinutes <= 0 Then Return

        Dim adjustable = day.Blocks _
            .Where(Function(b) Not String.Equals(b.BlockType, "Calentamiento", StringComparison.OrdinalIgnoreCase)) _
            .SelectMany(Function(b) b.Exercises) _
            .ToList()

        If adjustable.Count = 0 Then Return

        For attempt = 1 To 120
            Dim estimate = EstimateMinutes(day.Blocks)
            Dim difference = estimate - targetMinutes
            If Math.Abs(difference) <= DurationToleranceMinutes Then Exit For

            Dim changed = False
            If difference < 0 Then
                Dim candidate = adjustable.OrderBy(Function(e) e.Sets).ThenBy(Function(e) e.ExerciseOrder).FirstOrDefault()
                If candidate IsNot Nothing AndAlso candidate.Sets < 6 Then
                    candidate.Sets += 1
                    changed = True
                Else
                    ' Si ya no caben más series, alargamos ligeramente los descansos (sin pasar del máximo).
                    Dim restCandidate = adjustable.OrderBy(Function(e) e.RestSeconds).ThenBy(Function(e) e.ExerciseOrder).FirstOrDefault()
                    If restCandidate IsNot Nothing AndAlso restCandidate.RestSeconds < MaxRestSeconds Then
                        restCandidate.RestSeconds = ClampRest(restCandidate.RestSeconds + 10)
                        changed = True
                    End If
                End If
            Else
                Dim candidate = adjustable.OrderByDescending(Function(e) e.Sets).ThenBy(Function(e) e.ExerciseOrder).FirstOrDefault()
                If candidate IsNot Nothing AndAlso candidate.Sets > 1 Then
                    candidate.Sets -= 1
                    changed = True
                Else
                    Dim restCandidate = adjustable.OrderByDescending(Function(e) e.RestSeconds).ThenBy(Function(e) e.ExerciseOrder).FirstOrDefault()
                    If restCandidate IsNot Nothing AndAlso restCandidate.RestSeconds > 0 Then
                        restCandidate.RestSeconds = Math.Max(0, restCandidate.RestSeconds - 10)
                        changed = True
                    End If
                End If
            End If

            If Not changed Then Exit For
        Next
    End Sub

    Private Shared Function ScaledRest(seconds As Integer, factor As Double) As Integer
        Return ClampRest(CInt(Math.Round(seconds * factor)))
    End Function

    Private Shared Function NewBlock(order As Integer, title As String, blockType As String, rounds As Integer, restSeconds As Integer) As TrainingBlock
        Return New TrainingBlock With {
            .BlockOrder = order,
            .Title = title,
            .BlockType = blockType,
            .Rounds = Math.Max(1, rounds),
            .RestSeconds = ClampRest(restSeconds)
        }
    End Function

    Private Shared Sub AddExercises(block As TrainingBlock,
                                    source As List(Of ExerciseCatalogItem),
                                    setsOverride As Integer?,
                                    restOverride As Integer?,
                                    repsOverride As Integer?,
                                    secondsOverride As Integer?)
        Dim order = 1
        For Each exercise In source
            Dim sets = If(setsOverride.HasValue AndAlso setsOverride.Value > 0, setsOverride.Value, Math.Max(1, exercise.DefaultSets))
            Dim rest = If(restOverride.HasValue, restOverride.Value, exercise.DefaultRestSeconds)
            block.Exercises.Add(MakeExercise(exercise, order, sets, rest, repsOverride, secondsOverride))
            order += 1
        Next
        If block.Exercises.Count > 0 Then
            block.RestSeconds = block.Exercises.Select(Function(e) e.RestSeconds).DefaultIfEmpty(0).Max()
        End If
    End Sub

    Private Shared Function MakeExercise(exercise As ExerciseCatalogItem,
                                         order As Integer,
                                         sets As Integer,
                                         restSeconds As Integer,
                                         repsOverride As Integer?,
                                         secondsOverride As Integer?) As TrainingExercise
        Dim isTime = String.Equals(exercise.MetricType, "time", StringComparison.OrdinalIgnoreCase)
        Dim reps As Integer? = Nothing
        Dim seconds As Integer? = Nothing

        If isTime Then
            seconds = If(secondsOverride.HasValue AndAlso secondsOverride.Value > 0,
                         secondsOverride.Value,
                         If(exercise.DefaultSeconds.GetValueOrDefault() > 0, exercise.DefaultSeconds.GetValueOrDefault(), 30))
        Else
            reps = If(repsOverride.HasValue AndAlso repsOverride.Value > 0,
                      repsOverride.Value,
                      If(exercise.DefaultReps.GetValueOrDefault() > 0, exercise.DefaultReps.GetValueOrDefault(), 10))
        End If

        Return New TrainingExercise With {
            .ExerciseOrder = order,
            .ExerciseId = exercise.ExerciseId,
            .Name = exercise.Name,
            .MetricType = If(isTime, "time", "reps"),
            .Sets = Math.Max(1, sets),
            .Reps = reps,
            .Seconds = seconds,
            .RestSeconds = ClampRest(restSeconds),
            .Instructions = exercise.Instructions,
            .EquipmentText = exercise.EquipmentText
        }
    End Function

    Private Shared Function BuildPool(exercises As List(Of ExerciseCatalogItem), category As String, focus As String) As List(Of ExerciseCatalogItem)
        Dim categoryPool = exercises.Where(Function(e) String.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase)).ToList()
        If String.Equals(focus, "Full body", StringComparison.OrdinalIgnoreCase) Then Return categoryPool

        Dim focused = categoryPool.Where(Function(e) String.Equals(e.FocusArea, focus, StringComparison.OrdinalIgnoreCase)).ToList()
        If focused.Count >= 3 Then Return focused

        Dim combined = New List(Of ExerciseCatalogItem)(focused)
        combined.AddRange(categoryPool.Where(Function(e) Not combined.Any(Function(x) x.ExerciseId = e.ExerciseId)))
        Return combined
    End Function

    Private Shared Function Pick(pool As List(Of ExerciseCatalogItem),
                                 count As Integer,
                                 used As HashSet(Of Integer),
                                 random As Random) As List(Of ExerciseCatalogItem)
        Dim result As New List(Of ExerciseCatalogItem)
        If pool Is Nothing OrElse pool.Count = 0 Then Return result

        Dim candidates = pool.Where(Function(e) Not used.Contains(e.ExerciseId)).ToList()
        If candidates.Count = 0 Then candidates = New List(Of ExerciseCatalogItem)(pool)

        While result.Count < count AndAlso candidates.Count > 0
            Dim index = random.Next(candidates.Count)
            Dim item = candidates(index)
            result.Add(item)
            candidates.RemoveAt(index)
            used.Add(item.ExerciseId)
        End While

        Return result
    End Function

    ''' <summary>Minutos estimados de un día (también al editar sus ejercicios).</summary>
    Public Shared Function EstimateMinutes(blocks As List(Of TrainingBlock)) As Integer
        Dim totalSeconds As Double = 0
        For Each block In blocks
            For Each exercise In block.Exercises
                Dim workSeconds = If(exercise.IsTimed, exercise.Seconds.GetValueOrDefault(30), 28)
                Dim sets = Math.Max(1, exercise.Sets)
                totalSeconds += sets * (workSeconds + exercise.RestSeconds)
            Next
        Next
        If totalSeconds <= 0 Then Return 0
        Return Math.Max(1, CInt(Math.Ceiling(totalSeconds / 60.0)))
    End Function

End Class

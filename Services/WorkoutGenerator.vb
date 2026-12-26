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

    ' Tiempo límite por serie en vez de descanso (0.173): solo ejercicios por repeticiones.
    Public Const MinTimeCapSeconds As Integer = 15
    Public Const MaxTimeCapSeconds As Integer = 300

    ''' <summary>Tiempo límite válido, o Nothing (sin límite).</summary>
    Public Shared Function ClampTimeCap(seconds As Integer?) As Integer?
        If seconds.GetValueOrDefault() <= 0 Then Return Nothing
        Return Math.Max(MinTimeCapSeconds, Math.Min(MaxTimeCapSeconds, seconds.Value))
    End Function

    ' Descanso entre bloques (0.97): aparte del de las series (MaxRestSeconds no se aplica aquí).
    Public Const DefaultBlockRestSeconds As Integer = 120
    Public Const MaxBlockRestSeconds As Integer = 600

    ' Tiempo antes del primer bloque (0.154, TrainingDays.StartRestSeconds): mismos límites (ClampBlockRest).
    Public Const DefaultStartRestSeconds As Integer = 60

    ''' <summary>Opciones de los desplegables «Antes de empezar» y «Descanso entre bloques» de Day.aspx.</summary>
    Public Shared ReadOnly BlockRestOptions As Integer() = {0, 30, 60, 90, 120, 150, 180, 240, 300, 420, 600}

    Public Shared Function ClampBlockRest(seconds As Integer) As Integer
        Return Math.Max(0, Math.Min(MaxBlockRestSeconds, seconds))
    End Function

    ''' <summary>Duraciones que se pueden elegir al planificar (de 5 en 5, hasta 75 min).</summary>
    Public Const MinSessionMinutes As Integer = 20
    Public Const MaxSessionMinutes As Integer = 75
    Public Const SessionMinutesStep As Integer = 5

    Public Shared ReadOnly Property DurationOptions As Integer()
        Get
            Return Enumerable.Range(0, (MaxSessionMinutes - MinSessionMinutes) \ SessionMinutesStep + 1) _
                .Select(Function(i) MinSessionMinutes + i * SessionMinutesStep).ToArray()
        End Get
    End Property

    Public Shared Function DurationLabel(minutes As Integer) As String
        Return minutes.ToString(CultureInfo.InvariantCulture) & " min" & If(minutes = MinSessionMinutes, " · exprés", "")
    End Function

    ''' <summary>Duración válida más cercana por debajo (múltiplo de 5 entre 20 y 75).</summary>
    Public Shared Function NormalizeMinutes(minutes As Integer) As Integer
        Dim clamped = Math.Max(MinSessionMinutes, Math.Min(MaxSessionMinutes, minutes))
        Return MinSessionMinutes + ((clamped - MinSessionMinutes) \ SessionMinutesStep) * SessionMinutesStep
    End Function

    ''' <summary>
    ''' Cuánto pueden durar como mucho las sesiones con esos ejercicios: se genera la semana a 75 min y se toma
    ''' la sesión más corta (sin contar el boxeo, que tiene sus rondas). Con menos ejercicios marcados, menos minutos.
    ''' </summary>
    Public Shared Function MaxMinutesFor(equipmentMask As Integer, weekdays As IEnumerable(Of Integer), boxingDays As Integer,
                                         exercises As List(Of ExerciseCatalogItem)) As Integer
        If exercises Is Nothing OrElse exercises.Count = 0 Then Return MinSessionMinutes
        Dim days = If(weekdays, Enumerable.Empty(Of Integer)()).ToList()
        Dim training = Generate(AppDates.GetNextWeekStart(), equipmentMask, Math.Max(1, days.Count), boxingDays, MaxSessionMinutes, exercises, Nothing, days)
        Dim sessions = training.Days.Where(Function(d) Not d.IsRestDay AndAlso d.EstimatedMinutes > 0).ToList()
        Dim regular = sessions.Where(Function(d) Not d.Blocks.Any(Function(b) String.Equals(b.BlockType, "Boxeo", StringComparison.OrdinalIgnoreCase))).ToList()
        If regular.Count = 0 Then regular = sessions
        If regular.Count = 0 Then Return MinSessionMinutes
        ' Se admite el margen de tolerancia: una sesión de 72 min «llega» a 75.
        Return NormalizeMinutes(regular.Min(Function(d) d.EstimatedMinutes) + DurationToleranceMinutes)
    End Function

    ''' <summary>Bloque al que se pueden añadir (o quitar) ejercicios para ajustar la duración.</summary>
    Private Class BlockFiller
        Public Property Block As TrainingBlock
        Public Property Pool As List(Of ExerciseCatalogItem)
        Public Property Sets As Integer
        Public Property Rest As Integer
        Public Property MinCount As Integer = 1
        Public Property MaxCount As Integer = 8
        Public Property Closed As Boolean
        ''' <summary>Sus tiempos no cambian con el ajuste de la semana anterior (saco: siempre 3 min).</summary>
        Public Property KeepSeconds As Boolean
    End Class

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

    ''' <summary>
    ''' Punto de partida de una sesión. Las series y los descansos solo dependen de si es corta (20-30 min) o
    ''' normal; los minutos de más se llenan con más ejercicios (FitToDuration), no alargando los que hay.
    ''' </summary>
    Private Shared Function GetProfile(targetMinutes As Integer) As SessionProfile
        Dim minutes = NormalizeMinutes(targetMinutes)
        If minutes <= 25 Then
            Return New SessionProfile With {
                .TargetMinutes = minutes,
                .WarmupCount = 3,
                .StrengthCount = 2,
                .StrengthSets = 2,
                .ConditioningCount = 2,
                .ConditioningSets = 2,
                .CoreCount = 1,
                .CoreSets = 1,
                .RestScale = 0.55
            }
        End If

        If minutes <= 35 Then
            Return New SessionProfile With {
                .TargetMinutes = minutes,
                .WarmupCount = 3,
                .StrengthCount = 3,
                .StrengthSets = 2,
                .ConditioningCount = 2,
                .ConditioningSets = 2,
                .CoreCount = 2,
                .CoreSets = 2,
                .RestScale = 0.75
            }
        End If

        Return New SessionProfile With {
            .TargetMinutes = minutes,
            .WarmupCount = 4,
            .StrengthCount = 3,
            .StrengthSets = 3,
            .ConditioningCount = 3,
            .ConditioningSets = 3,
            .CoreCount = 2,
            .CoreSets = 3,
            .RestScale = 1.0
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
        Dim fillers As New List(Of BlockFiller)

        ' Calentamiento
        Dim warmupPool = BuildPool(exercises, "Calentamiento", "Calentamiento")
        Dim warmup = Pick(warmupPool, profile.WarmupCount, used, random)
        If warmup.Count > 0 Then
            Dim block = NewBlock(order, "Calentamiento", "Calentamiento", 1, 5)
            AddExercises(block, warmup, 1, Nothing, Nothing, Nothing)
            day.Blocks.Add(block)
            order += 1
        End If

        ' Día completo de boxeo: técnica, combinaciones, saco (si lo hay), comba y core.
        If definition.IsBoxingDay Then
            BuildBoxingDayBlocks(day, definition, exercises, random, used, order, profile, fillers)
            ApplyIntensity(day, profile, fillers.Where(Function(f) f.KeepSeconds).Select(Function(f) f.Block).ToList())
            FitToDuration(day, profile, fillers, used, random)
            day.EstimatedMinutes = EstimateMinutes(day)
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
                fillers.Add(New BlockFiller With {.Block = block, .Pool = strengthPool, .Sets = profile.StrengthSets, .Rest = rest, .MinCount = 2, .MaxCount = 12})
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
                ' Para alargar el circuito sirve cualquier ejercicio metabólico (no solo los del foco del día).
                fillers.Add(New BlockFiller With {.Block = block, .Pool = BuildPool(exercises, "Metabolico", "Full body"), .Sets = profile.ConditioningSets, .Rest = rest, .MinCount = 2, .MaxCount = 16})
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
                fillers.Add(New BlockFiller With {.Block = block, .Pool = corePool, .Sets = profile.CoreSets, .Rest = rest, .MinCount = 1, .MaxCount = 12})
            End If
        End If

        ApplyIntensity(day, profile)
        FitToDuration(day, profile, fillers, used, random)
        day.EstimatedMinutes = EstimateMinutes(day)
        Return day
    End Function

    ''' <summary>Aplica el ajuste de la semana anterior a repeticiones y tiempos (no al calentamiento).</summary>
    Private Shared Sub ApplyIntensity(day As TrainingDay, profile As SessionProfile, Optional except As List(Of TrainingBlock) = Nothing)
        If profile.RepsFactor = 1.0 AndAlso profile.SecondsFactor = 1.0 Then Return
        For Each block In day.Blocks
            If String.Equals(block.BlockType, "Calentamiento", StringComparison.OrdinalIgnoreCase) Then Continue For
            If except IsNot Nothing AndAlso except.Contains(block) Then Continue For
            For Each exercise In block.Exercises
                ApplyIntensityTo(exercise, profile)
            Next
        Next
    End Sub

    Private Shared Sub ApplyIntensityTo(exercise As TrainingExercise, profile As SessionProfile)
        If profile.RepsFactor = 1.0 AndAlso profile.SecondsFactor = 1.0 Then Return
        If exercise.IsTimed Then
            Dim seconds = exercise.Seconds.GetValueOrDefault(30) * profile.SecondsFactor
            exercise.Seconds = Math.Max(10, Math.Min(300, CInt(Math.Round(seconds / 5.0)) * 5))
        Else
            Dim reps = exercise.Reps.GetValueOrDefault(10) * profile.RepsFactor
            exercise.Reps = Math.Max(3, Math.Min(50, CInt(Math.Round(reps))))
        End If
    End Sub

    Private Shared Sub BuildBoxingDayBlocks(day As TrainingDay,
                                            definition As DayDefinition,
                                            exercises As List(Of ExerciseCatalogItem),
                                            random As Random,
                                            used As HashSet(Of Integer),
                                            ByRef order As Integer,
                                            profile As SessionProfile,
                                            fillers As List(Of BlockFiller))
        Dim isPowerDay = definition.BoxingSlot >= 1
        ' Los ejercicios de saco van juntos en su bloque; el resto de bloques usa los demás.
        Dim allBoxing = BuildPool(exercises, "Boxeo", "Boxeo")
        Dim bagPool = allBoxing.Where(Function(e) (e.EquipmentMask And EquipmentInfo.Saco) <> 0 AndAlso String.Equals(e.MetricType, "time", StringComparison.OrdinalIgnoreCase)).ToList()
        Dim boxingPool = allBoxing.Where(Function(e) (e.EquipmentMask And EquipmentInfo.Saco) = 0).ToList()
        Dim hasBag = bagPool.Count > 0
        ' Con saco, la comba se reserva para su bloque: así no sale dos veces.
        Dim ropePool = boxingPool.Where(Function(e) e.Name.IndexOf("Comba", StringComparison.OrdinalIgnoreCase) >= 0).ToList()
        Dim mainPool = boxingPool
        If hasBag AndAlso boxingPool.Count - ropePool.Count >= 2 Then mainPool = boxingPool.Except(ropePool).ToList()
        Dim boxingSets = If(profile.TargetMinutes <= 30, 1, 2)

        ' Técnica: guardia, desplazamientos y golpes base.
        Dim technique = Pick(mainPool, If(hasBag, 1, 2), used, random)
        If technique.Count > 0 Then
            Dim rest = ScaledRest(120, profile.RestScale)
            Dim block = NewBlock(order, If(isPowerDay, "Boxeo · técnica de golpeo", "Boxeo · guardia y técnica"), "Boxeo", boxingSets, rest)
            AddExercises(block, technique, boxingSets, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            If hasBag Then fillers.Add(New BlockFiller With {.Block = block, .Pool = mainPool, .Sets = boxingSets, .Rest = rest, .MinCount = 1, .MaxCount = 3})
            order += 1
        End If

        ' Combinaciones encadenadas.
        ' Con saco, en las sesiones más cortas se quitan las combinaciones (y la comba) para que quepa.
        Dim combinations = Pick(mainPool, If(hasBag, If(profile.TargetMinutes <= 25, 0, 1), 2), used, random)
        If combinations.Count > 0 Then
            Dim rest = ScaledRest(120, profile.RestScale)
            Dim block = NewBlock(order, If(isPowerDay, "Boxeo · combinaciones y ángulos", "Boxeo · combinaciones básicas"), "Boxeo", boxingSets, rest)
            AddExercises(block, combinations, boxingSets, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            fillers.Add(New BlockFiller With {.Block = block, .Pool = mainPool, .Sets = boxingSets, .Rest = rest, .MinCount = 1, .MaxCount = 4})
            order += 1
        End If

        ' Saco (0.156): un asalto de 3 minutos de cada ejercicio, empezando por los primeros del catálogo (técnica suave).
        If hasBag Then
            Dim minRounds = If(profile.TargetMinutes >= 40, 3, 2)
            Dim bag = Pick(bagPool, If(profile.TargetMinutes >= 60, 5, minRounds), used, random).OrderBy(Function(e) e.ExerciseId).ToList()
            Dim rest = ScaledRest(120, profile.RestScale)
            Dim block = NewBlock(order, "Boxeo · saco", "Boxeo", 1, rest)
            AddExercises(block, bag, 1, rest, Nothing, Nothing)
            day.Blocks.Add(block)
            fillers.Add(New BlockFiller With {.Block = block, .Pool = bagPool, .Sets = 1, .Rest = rest, .MinCount = minRounds, .MaxCount = 5, .KeepSeconds = True})
            order += 1
        End If

        ' Comba y ritmo: usa la comba si está disponible y si no, más sombra.
        Dim rhythmPool = If(ropePool.Count > 0, ropePool, boxingPool)
        Dim rhythm = Pick(rhythmPool, If(hasBag AndAlso profile.TargetMinutes <= 30, 0, 1), used, random)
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
            fillers.Add(New BlockFiller With {.Block = block, .Pool = corePool, .Sets = profile.CoreSets, .Rest = rest, .MinCount = 1, .MaxCount = 12})
            order += 1
        End If
    End Sub

    ''' <summary>
    ''' Acerca la sesión a la duración elegida cambiando el NÚMERO de ejercicios, no su duración: si falta
    ''' tiempo se añaden ejercicios del material elegido (sin repetir) a los bloques que tienen menos; si sobra,
    ''' se quitan los últimos. Solo si ya no se puede quitar ninguno se baja alguna serie. Si no quedan más
    ''' ejercicios, la sesión se queda más corta (CreatePlan avisa de cuánto puede durar como mucho).
    ''' </summary>
    Private Shared Sub FitToDuration(day As TrainingDay, profile As SessionProfile, fillers As List(Of BlockFiller),
                                     used As HashSet(Of Integer), random As Random)
        Dim target = profile.TargetMinutes
        If target <= 0 OrElse fillers.Count = 0 Then Return

        For attempt = 1 To 200
            Dim estimate = EstimateMinutes(day)
            Dim difference = estimate - target
            If Math.Abs(difference) <= DurationToleranceMinutes Then Exit For

            If difference < 0 Then
                Dim options = fillers.Where(Function(f) Not f.Closed AndAlso f.Block.Exercises.Count < f.MaxCount AndAlso
                                                       f.Pool.Any(Function(e) Not used.Contains(e.ExerciseId))).ToList()
                If options.Count = 0 Then Exit For
                Dim filler = options.OrderBy(Function(f) f.Block.Exercises.Count).ThenBy(Function(f) f.Block.BlockOrder).First()
                Dim candidates = filler.Pool.Where(Function(e) Not used.Contains(e.ExerciseId)).ToList()
                Dim item = candidates(random.Next(candidates.Count))
                used.Add(item.ExerciseId)
                Dim exercise = MakeExercise(item, filler.Block.Exercises.Count + 1, filler.Sets, filler.Rest, Nothing, Nothing)
                If Not filler.KeepSeconds Then ApplyIntensityTo(exercise, profile)
                filler.Block.Exercises.Add(exercise)
                Dim after = EstimateMinutes(day) - target
                ' Si con él nos pasamos más de lo que faltaba, no se añade y ese bloque ya no crece.
                If after > DurationToleranceMinutes AndAlso Math.Abs(after) > Math.Abs(difference) Then
                    filler.Block.Exercises.Remove(exercise)
                    filler.Closed = True
                End If
            Else
                Dim removable = fillers.Where(Function(f) f.Block.Exercises.Count > f.MinCount) _
                                       .OrderByDescending(Function(f) f.Block.Exercises.Count).ThenByDescending(Function(f) f.Block.BlockOrder).FirstOrDefault()
                If removable IsNot Nothing Then
                    Dim last = removable.Block.Exercises(removable.Block.Exercises.Count - 1)
                    removable.Block.Exercises.Remove(last)
                    Dim after = EstimateMinutes(day) - target
                    If after < -DurationToleranceMinutes AndAlso Math.Abs(after) > Math.Abs(difference) Then
                        removable.Block.Exercises.Add(last)
                        Exit For
                    End If
                Else
                    ' Sesión corta con lo mínimo: entonces sí se baja una serie.
                    Dim candidate = day.Blocks.Where(Function(b) Not String.Equals(b.BlockType, "Calentamiento", StringComparison.OrdinalIgnoreCase)) _
                                              .SelectMany(Function(b) b.Exercises).Where(Function(e) e.Sets > 1) _
                                              .OrderByDescending(Function(e) e.Sets).ThenBy(Function(e) e.ExerciseOrder).FirstOrDefault()
                    If candidate Is Nothing Then Exit For
                    candidate.Sets -= 1
                End If
            End If
        Next

        For Each block In day.Blocks
            If block.Exercises.Count > 0 Then block.RestSeconds = block.Exercises.Max(Function(e) e.RestSeconds)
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

    ''' <summary>Minutos estimados de un día (también al editar sus ejercicios), con el tiempo antes del primer bloque.</summary>
    Public Shared Function EstimateMinutes(day As TrainingDay) As Integer
        Return EstimateMinutes(day.Blocks, If(day.Blocks.Count = 0, 0, ClampBlockRest(day.StartRestSeconds)))
    End Function

    Public Shared Function EstimateMinutes(blocks As List(Of TrainingBlock), Optional startSeconds As Integer = 0) As Integer
        Dim totalSeconds As Double = startSeconds
        For Each block In blocks
            For Each exercise In block.Exercises
                ' Por turnos (0.151) la serie dura el doble: la hace uno y luego el otro.
                Dim workSeconds = exercise.WorkSeconds * If(exercise.IsTurns, 2, 1)
                Dim sets = exercise.EffectiveSets
                totalSeconds += sets * (workSeconds + exercise.EffectiveRestSeconds)
            Next
        Next
        ' Descansos entre bloques (0.97): cuentan dentro de la duración elegida al planificar.
        For i = 0 To blocks.Count - 2
            totalSeconds += ClampBlockRest(blocks(i).RestAfterSeconds)
        Next
        If totalSeconds <= 0 Then Return 0
        Return Math.Max(1, CInt(Math.Ceiling(totalSeconds / 60.0)))
    End Function

End Class

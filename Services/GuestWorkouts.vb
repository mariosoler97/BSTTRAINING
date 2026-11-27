Imports System.Globalization

''' <summary>Entrenamiento predefinido del modo invitado (no se guarda en la base de datos).</summary>
Public Class GuestWorkout
    Public Property Key As String
    Public Property Title As String
    Public Property Focus As String
    Public Property Level As String
    Public Property EquipmentText As String
    Public Property IncludesBoxing As Boolean
    Public Property Blocks As New List(Of TrainingBlock)

    Public ReadOnly Property BlockCount As Integer
        Get
            Return Blocks.Count
        End Get
    End Property

    Public ReadOnly Property ExerciseCount As Integer
        Get
            Return Blocks.Sum(Function(b) b.Exercises.Count)
        End Get
    End Property

    ''' <summary>Duración estimada en minutos (trabajo + descansos; ~3 s por repetición).</summary>
    Public ReadOnly Property EstimatedMinutes As Integer
        Get
            Dim seconds = 0
            For Each block In Blocks
                For Each exercise In block.Exercises
                    Dim sets = Math.Max(1, exercise.Sets)
                    Dim work = If(exercise.IsTimed, exercise.Seconds.GetValueOrDefault(30), exercise.Reps.GetValueOrDefault(10) * 3)
                    seconds += sets * (work + exercise.RestSeconds)
                Next
            Next
            Return Math.Max(5, CInt(Math.Round(seconds / 60.0)))
        End Get
    End Property

    Public ReadOnly Property Url As String
        Get
            Return "~/Guest.aspx?w=" & Key
        End Get
    End Property

    Public ReadOnly Property BlockSummary As String
        Get
            Return String.Join(", ", Blocks.Select(Function(b) b.Title))
        End Get
    End Property
End Class

''' <summary>
''' Entrenamientos predefinidos para el modo invitado. Se construyen en memoria a partir del
''' catálogo inicial (SeedExercises) para no depender de la base de datos ni de una cuenta.
''' </summary>
Public NotInheritable Class GuestWorkouts

    Private Shared ReadOnly _all As New Lazy(Of List(Of GuestWorkout))(AddressOf Build)

    Public Shared Function All() As List(Of GuestWorkout)
        Return _all.Value
    End Function

    Public Shared Function GetByKey(key As String) As GuestWorkout
        If String.IsNullOrWhiteSpace(key) Then Return Nothing
        Return All().FirstOrDefault(Function(w) String.Equals(w.Key, key.Trim(), StringComparison.OrdinalIgnoreCase))
    End Function

    Private Shared Function Build() As List(Of GuestWorkout)
        Dim catalog = SeedExercises.All()
        Dim list As New List(Of GuestWorkout)

        list.Add(Workout(catalog, "express", "Express sin material", "Cuerpo completo en 20 minutos, en cualquier sitio.", "Iniciación", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad articular general", "Calentamiento", 1, Nothing, 45, 5),
                  E("Salto de tijera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Sentadilla al aire", "Calentamiento", 1, 10, Nothing, 5)),
            Block("Fuerza · cuerpo completo", "Fuerza",
                  E("Sentadilla al aire", "Fuerza", 3, 15, Nothing, 45),
                  E("Flexiones", "Fuerza", 3, 10, Nothing, 45),
                  E("Zancada alterna", "Fuerza", 3, 10, Nothing, 45)),
            Block("Circuito metabólico", "Metabolico",
                  E("Burpee", "Metabolico", 2, 8, Nothing, 30),
                  E("Mountain climbers", "Metabolico", 2, Nothing, 30, 30)),
            Block("Core", "Core",
                  E("Plancha frontal", "Core", 2, Nothing, 30, 20))))

        list.Add(Workout(catalog, "core", "Core y estabilidad", "Tronco fuerte y equilibrio para aguantar mejor sobre la tabla.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Gato-camello", "Calentamiento", 1, 8, Nothing, 5),
                  E("Rotaciones de cadera", "Calentamiento", 1, Nothing, 40, 5),
                  E("Puente de glúteo", "Calentamiento", 1, 12, Nothing, 5)),
            Block("Core y estabilidad", "Core",
                  E("Plancha frontal", "Core", 3, Nothing, 40, 25),
                  E("Dead bug", "Core", 3, 10, Nothing, 25),
                  E("Plancha lateral", "Core", 2, Nothing, 30, 20),
                  E("Bird dog", "Core", 2, 10, Nothing, 20),
                  E("Hollow hold", "Core", 2, Nothing, 25, 25)),
            Block("Fuerza · cadena posterior", "Fuerza",
                  E("Peso muerto a una pierna", "Fuerza", 3, 8, Nothing, 40),
                  E("Superman", "Fuerza", 3, 12, Nothing, 40))))

        list.Add(Workout(catalog, "piernas", "Piernas y potencia", "Fuerza y explosividad de tren inferior para el take-off.", "Intermedio", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Skipping suave", "Calentamiento", 1, Nothing, 40, 5),
                  E("Balanceo de pierna", "Calentamiento", 1, Nothing, 40, 5),
                  E("Movilidad de tobillo", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Fuerza · tren inferior", "Fuerza",
                  E("Sentadilla con salto", "Fuerza", 3, 10, Nothing, 60),
                  E("Zancada alterna", "Fuerza", 3, 12, Nothing, 50),
                  E("Peso muerto a una pierna", "Fuerza", 3, 8, Nothing, 45),
                  E("Elevación de talones", "Fuerza", 2, 20, Nothing, 40)),
            Block("Circuito metabólico", "Metabolico",
                  E("Jumping lunges", "Metabolico", 2, 12, Nothing, 30),
                  E("High knees", "Metabolico", 2, Nothing, 30, 30))))

        list.Add(Workout(catalog, "mancuernas", "Full body con mancuernas", "Fuerza general con un par de mancuernas.", "Intermedio", "Mancuernas",
            Block("Calentamiento", "Calentamiento",
                  E("Movilidad articular general", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Sentadilla al aire", "Calentamiento", 1, 10, Nothing, 5)),
            Block("Fuerza · cuerpo completo", "Fuerza",
                  E("Sentadilla goblet", "Fuerza", 3, 12, Nothing, 60),
                  E("Remo con mancuerna", "Fuerza", 3, 10, Nothing, 60),
                  E("Press militar con mancuernas", "Fuerza", 3, 10, Nothing, 60),
                  E("Peso muerto rumano con mancuernas", "Fuerza", 3, 10, Nothing, 60)),
            Block("Circuito metabólico", "Metabolico",
                  E("Thruster con mancuernas", "Metabolico", 2, 10, Nothing, 30),
                  E("Swing con mancuerna", "Metabolico", 2, 15, Nothing, 30)),
            Block("Core", "Core",
                  E("Russian twist con mancuerna", "Core", 2, 20, Nothing, 25))))

        list.Add(Workout(catalog, "boxeo", "Boxeo y cardio", "Sombra, ritmo y acondicionamiento sin material.", "Todos los niveles", "Peso corporal",
            Block("Calentamiento", "Calentamiento",
                  E("Marcha en el sitio", "Calentamiento", 1, Nothing, 45, 5),
                  E("Círculos de brazos", "Calentamiento", 1, Nothing, 40, 5),
                  E("Skipping suave", "Calentamiento", 1, Nothing, 40, 5)),
            Block("Boxeo · técnica y guardia", "Boxeo",
                  E("Sombra jab-cross", "Boxeo", 2, Nothing, 120, 45),
                  E("Combinaciones 1-2-3-2", "Boxeo", 2, Nothing, 120, 45),
                  E("Trabajo de pies", "Boxeo", 2, Nothing, 90, 45)),
            Block("Circuito metabólico", "Metabolico",
                  E("Burpee", "Metabolico", 2, 8, Nothing, 30),
                  E("High knees", "Metabolico", 2, Nothing, 30, 30)),
            Block("Core", "Core",
                  E("Plancha con toque de hombro", "Core", 2, 20, Nothing, 25))))

        Return list
    End Function

    ' ---- Ayudantes de construcción ----

    Private NotInheritable Class ExerciseRef
        Public Name As String
        Public Category As String
        Public Sets As Integer
        Public Reps As Integer?
        Public Seconds As Integer?
        Public Rest As Integer
    End Class

    Private NotInheritable Class BlockRef
        Public Title As String
        Public BlockType As String
        Public Exercises As ExerciseRef()
    End Class

    Private Shared Function E(name As String, category As String, sets As Integer, reps As Integer?, seconds As Integer?, rest As Integer) As ExerciseRef
        Return New ExerciseRef With {.Name = name, .Category = category, .Sets = sets, .Reps = reps, .Seconds = seconds, .Rest = rest}
    End Function

    Private Shared Function Block(title As String, blockType As String, ParamArray exercises As ExerciseRef()) As BlockRef
        Return New BlockRef With {.Title = title, .BlockType = blockType, .Exercises = exercises}
    End Function

    Private Shared Function Workout(catalog As List(Of ExerciseCatalogItem), key As String, title As String, focus As String,
                                    level As String, equipment As String, ParamArray blocks As BlockRef()) As GuestWorkout
        Dim result As New GuestWorkout With {
            .Key = key, .Title = title, .Focus = focus, .Level = level, .EquipmentText = equipment,
            .IncludesBoxing = blocks.Any(Function(b) b.BlockType = "Boxeo")
        }
        Dim blockOrder = 0
        Dim exerciseId = 0
        For Each ref In blocks
            blockOrder += 1
            Dim trainingBlock As New TrainingBlock With {
                .BlockOrder = blockOrder,
                .Title = ref.Title,
                .BlockType = ref.BlockType,
                .Rounds = ref.Exercises.Select(Function(x) x.Sets).DefaultIfEmpty(1).Max(),
                .RestSeconds = ref.Exercises.Select(Function(x) x.Rest).DefaultIfEmpty(0).Max()
            }
            Dim exerciseOrder = 0
            For Each item In ref.Exercises
                Dim source = catalog.FirstOrDefault(Function(c) String.Equals(c.Name, item.Name, StringComparison.Ordinal) AndAlso
                                                                 String.Equals(c.Category, item.Category, StringComparison.Ordinal))
                If source Is Nothing Then
                    Throw New InvalidOperationException("Entrenamiento de invitado '" & key & "': no existe el ejercicio '" & item.Name & "' (" & item.Category & ") en el catálogo inicial.")
                End If
                Dim timed = source.MetricType = "time"
                If (timed AndAlso item.Seconds.GetValueOrDefault() <= 0) OrElse (Not timed AndAlso item.Reps.GetValueOrDefault() <= 0) Then
                    Throw New InvalidOperationException("Entrenamiento de invitado '" & key & "': '" & item.Name & "' se mide en " & If(timed, "segundos", "repeticiones") & ".")
                End If
                exerciseOrder += 1
                exerciseId += 1
                trainingBlock.Exercises.Add(New TrainingExercise With {
                    .TrainingExerciseId = exerciseId,
                    .ExerciseOrder = exerciseOrder,
                    .Name = source.Name,
                    .MetricType = source.MetricType,
                    .Sets = Math.Max(1, item.Sets),
                    .Reps = If(source.MetricType = "time", Nothing, item.Reps),
                    .Seconds = If(source.MetricType = "time", item.Seconds, Nothing),
                    .RestSeconds = Math.Max(0, item.Rest),
                    .Instructions = source.Instructions,
                    .EquipmentText = If(source.EquipmentMask = 0, "", equipment)
                })
            Next
            result.Blocks.Add(trainingBlock)
        Next
        Return result
    End Function

End Class

Imports System.Data.SqlClient
Imports System.Globalization

''' <summary>Entrenamiento del club propuesto por el entrenador para un día (dbo.ClubWorkouts).</summary>
Public Class ClubWorkout
    Public Property ClubWorkoutId As Integer
    Public Property WorkoutDate As Date
    Public Property Title As String
    Public Property Description As String
    ''' <summary>Series de cada ejercicio (el calentamiento siempre 1).</summary>
    Public Property Sets As Integer = 3
    ''' <summary>Descanso entre series de todos sus ejercicios (0-60 s); Nothing = el de cada ejercicio en el catálogo.</summary>
    Public Property RestSeconds As Integer?
    Public Property IsActive As Boolean = True
    Public Property ExerciseIds As New List(Of Integer)
    Public Property DoneCount As Integer

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public ReadOnly Property DateText As String
        Get
            Return WorkoutDate.ToString("dddd d 'de' MMMM", Es)
        End Get
    End Property

    Public ReadOnly Property ExerciseCount As Integer
        Get
            Return ExerciseIds.Count
        End Get
    End Property

    Public ReadOnly Property SummaryText As String
        Get
            Return ExerciseCount.ToString(CultureInfo.InvariantCulture) & If(ExerciseCount = 1, " ejercicio", " ejercicios") &
                   " · " & Sets.ToString(CultureInfo.InvariantCulture) & If(Sets = 1, " serie", " series") &
                   If(RestSeconds.HasValue, " · descanso " & AppDates.FormatSeconds(RestSeconds.Value), " · descanso del catálogo")
        End Get
    End Property

    Public ReadOnly Property DoneText As String
        Get
            Return If(DoneCount = 1, "Hecho por 1 persona", "Hecho por " & DoneCount.ToString(CultureInfo.InvariantCulture) & " personas")
        End Get
    End Property
End Class

''' <summary>
''' Entrenamientos del club: el admin elige ejercicios del catálogo para un día y la app se lo
''' propone a todos en el inicio ese día. Al aceptarlo se copia como un día más del plan del
''' usuario (TrainingDays.ClubWorkoutId), así que usa el mismo reproductor, historial, insignias…
''' </summary>
Public NotInheritable Class ClubWorkoutService

    Private Shared ReadOnly CategoryOrder As String() = {"Calentamiento", "Fuerza", "Metabolico", "Core", "Boxeo"}

    Public Shared Function GetForDate(day As Date) As List(Of ClubWorkout)
        Return Load("WHERE w.IsActive = 1 AND w.WorkoutDate = @Date ORDER BY w.ClubWorkoutId", Db.Param("@Date", day.Date))
    End Function

    Public Shared Function GetAll() As List(Of ClubWorkout)
        Return Load("ORDER BY w.WorkoutDate DESC, w.ClubWorkoutId DESC")
    End Function

    Public Shared Function GetById(id As Integer) As ClubWorkout
        Return Load("WHERE w.ClubWorkoutId = @Id", Db.Param("@Id", id)).FirstOrDefault()
    End Function

    Private Shared Function Load(whereAndOrder As String, ParamArray parameters As SqlParameter()) As List(Of ClubWorkout)
        Dim table = Db.Query(
            "SELECT w.ClubWorkoutId, w.WorkoutDate, w.Title, w.Description, w.Sets, w.RestSeconds, w.IsActive, " &
            "(SELECT COUNT(DISTINCT t.UserId) FROM dbo.TrainingDays d JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE d.ClubWorkoutId = w.ClubWorkoutId AND EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed')) AS DoneCount " &
            "FROM dbo.ClubWorkouts w " & whereAndOrder, parameters)
        Dim result As New List(Of ClubWorkout)
        For Each row As DataRow In table.Rows
            result.Add(New ClubWorkout With {
                .ClubWorkoutId = Db.IntValue(row, "ClubWorkoutId"),
                .WorkoutDate = Db.DateValue(row, "WorkoutDate"),
                .Title = Db.StringValue(row, "Title"),
                .Description = Db.StringValue(row, "Description"),
                .Sets = Db.IntValue(row, "Sets", 3),
                .RestSeconds = Db.NullableInt(row, "RestSeconds"),
                .IsActive = Db.BoolValue(row, "IsActive", True),
                .DoneCount = Db.IntValue(row, "DoneCount")
            })
        Next
        If result.Count > 0 Then
            Dim ids = String.Join(",", result.Select(Function(w) w.ClubWorkoutId.ToString(CultureInfo.InvariantCulture)))
            ' ids son enteros generados aquí (no vienen del usuario).
            Dim exercises = Db.Query("SELECT ClubWorkoutId, ExerciseId FROM dbo.ClubWorkoutExercises WHERE ClubWorkoutId IN (" & ids & ") ORDER BY SortOrder")
            For Each row As DataRow In exercises.Rows
                Dim wid = Db.IntValue(row, "ClubWorkoutId")
                result.First(Function(w) w.ClubWorkoutId = wid).ExerciseIds.Add(Db.IntValue(row, "ExerciseId"))
            Next
        End If
        Return result
    End Function

    Public Shared Function Save(item As ClubWorkout, adminUserId As Integer) As Integer
        item.Title = If(item.Title, "").Trim()
        item.Description = If(item.Description, "").Trim()
        If item.Title.Length = 0 Then Throw New ArgumentException("Ponle un nombre al entrenamiento.")
        If item.Title.Length > 120 Then Throw New ArgumentException("El nombre es demasiado largo (máximo 120 caracteres).")
        If item.Description.Length > 500 Then Throw New ArgumentException("La descripción es demasiado larga (máximo 500 caracteres).")
        If item.Sets < 1 OrElse item.Sets > 6 Then Throw New ArgumentException("Las series deben estar entre 1 y 6.")
        If item.RestSeconds.HasValue AndAlso (item.RestSeconds.Value < 0 OrElse item.RestSeconds.Value > WorkoutGenerator.MaxRestSeconds) Then
            Throw New ArgumentException("El descanso debe estar entre 0 y " & WorkoutGenerator.MaxRestSeconds.ToString(CultureInfo.InvariantCulture) & " segundos.")
        End If
        item.ExerciseIds = item.ExerciseIds.Distinct().ToList()
        If item.ExerciseIds.Count = 0 Then Throw New ArgumentException("Elige al menos un ejercicio.")
        If item.ExerciseIds.Count > 30 Then Throw New ArgumentException("Como mucho 30 ejercicios.")

        Using connection = Db.OpenConnection()
            Using tx = connection.BeginTransaction()
                Try
                    Dim id = item.ClubWorkoutId
                    If id <= 0 Then
                        Using cmd As New SqlCommand(
                            "INSERT INTO dbo.ClubWorkouts (WorkoutDate, Title, Description, Sets, RestSeconds, IsActive, CreatedBy, CreatedAt) " &
                            "VALUES (@Date, @Title, @Description, @Sets, @Rest, 1, @CreatedBy, SYSDATETIME()); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, tx)
                            AddCommon(cmd, item)
                            cmd.Parameters.AddWithValue("@CreatedBy", adminUserId)
                            id = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture)
                        End Using
                    Else
                        Using cmd As New SqlCommand(
                            "UPDATE dbo.ClubWorkouts SET WorkoutDate = @Date, Title = @Title, Description = @Description, Sets = @Sets, RestSeconds = @Rest WHERE ClubWorkoutId = @Id; " &
                            "DELETE FROM dbo.ClubWorkoutExercises WHERE ClubWorkoutId = @Id;", connection, tx)
                            AddCommon(cmd, item)
                            cmd.Parameters.AddWithValue("@Id", id)
                            cmd.ExecuteNonQuery()
                        End Using
                    End If
                    Dim order = 0
                    For Each exerciseId In item.ExerciseIds
                        order += 1
                        Using cmd As New SqlCommand(
                            "INSERT INTO dbo.ClubWorkoutExercises (ClubWorkoutId, ExerciseId, SortOrder) " &
                            "SELECT @Id, ExerciseId, @Order FROM dbo.Exercises WHERE ExerciseId = @ExerciseId", connection, tx)
                            cmd.Parameters.AddWithValue("@Id", id)
                            cmd.Parameters.AddWithValue("@Order", order)
                            cmd.Parameters.AddWithValue("@ExerciseId", exerciseId)
                            cmd.ExecuteNonQuery()
                        End Using
                    Next
                    tx.Commit()
                    item.ClubWorkoutId = id
                    Return id
                Catch
                    tx.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    Private Shared Sub AddCommon(cmd As SqlCommand, item As ClubWorkout)
        cmd.Parameters.AddWithValue("@Date", item.WorkoutDate.Date)
        cmd.Parameters.AddWithValue("@Title", item.Title)
        cmd.Parameters.AddWithValue("@Description", If(item.Description.Length = 0, CObj(DBNull.Value), item.Description))
        cmd.Parameters.AddWithValue("@Sets", item.Sets)
        cmd.Parameters.Add("@Rest", SqlDbType.Int).Value = If(item.RestSeconds.HasValue, CObj(item.RestSeconds.Value), DBNull.Value)
    End Sub

    Public Shared Sub SetActive(id As Integer, active As Boolean)
        Db.Execute("UPDATE dbo.ClubWorkouts SET IsActive = @Active WHERE ClubWorkoutId = @Id", Db.Param("@Active", active), Db.Param("@Id", id))
    End Sub

    ''' <summary>Bloques del entrenamiento (por tipo de ejercicio, con los valores del catálogo y su descanso si lo tiene).</summary>
    Public Shared Function BuildBlocks(workout As ClubWorkout) As List(Of TrainingBlock)
        Dim blocks As New List(Of TrainingBlock)
        If workout.ExerciseIds.Count = 0 Then Return blocks
        Dim ids = String.Join(",", workout.ExerciseIds.Select(Function(i) i.ToString(CultureInfo.InvariantCulture)))
        Dim table = Db.Query(
            "SELECT ExerciseId, Name, Category, EquipmentMask, MetricType, DefaultReps, DefaultSeconds, DefaultRestSeconds, Instructions " &
            "FROM dbo.Exercises WHERE ExerciseId IN (" & ids & ")")
        Dim rows = table.Rows.Cast(Of DataRow)().ToDictionary(Function(r) Db.IntValue(r, "ExerciseId"))
        Dim order = 0
        For Each category In CategoryOrder
            Dim inBlock = workout.ExerciseIds.Where(Function(i) rows.ContainsKey(i) AndAlso
                                                        String.Equals(Db.StringValue(rows(i), "Category"), category, StringComparison.OrdinalIgnoreCase)).ToList()
            If inBlock.Count = 0 Then Continue For
            order += 1
            Dim isWarmup = category = "Calentamiento"
            Dim sets = If(isWarmup, 1, workout.Sets)
            Dim block As New TrainingBlock With {
                .BlockOrder = order,
                .Title = If(category = "Metabolico", "Circuito metabólico", If(category = "Boxeo", "Boxeo", category)),
                .BlockType = category,
                .Rounds = sets
            }
            Dim exerciseOrder = 0
            For Each id In inBlock
                Dim r = rows(id)
                exerciseOrder += 1
                Dim timed = String.Equals(Db.StringValue(r, "MetricType"), "time", StringComparison.OrdinalIgnoreCase)
                block.Exercises.Add(New TrainingExercise With {
                    .ExerciseOrder = exerciseOrder,
                    .ExerciseId = id,
                    .Name = Db.StringValue(r, "Name"),
                    .MetricType = If(timed, "time", "reps"),
                    .Sets = sets,
                    .Reps = If(timed, Nothing, CType(Math.Max(1, Db.IntValue(r, "DefaultReps", 10)), Integer?)),
                    .Seconds = If(timed, CType(Math.Max(5, Db.IntValue(r, "DefaultSeconds", 30)), Integer?), Nothing),
                    .RestSeconds = WorkoutGenerator.ClampRest(If(workout.RestSeconds.HasValue, workout.RestSeconds.Value, Db.IntValue(r, "DefaultRestSeconds", 30))),
                    .Instructions = Db.StringValue(r, "Instructions"),
                    .EquipmentText = EquipmentInfo.Text(Db.IntValue(r, "EquipmentMask"))
                })
            Next
            block.RestSeconds = block.Exercises.Select(Function(e) e.RestSeconds).DefaultIfEmpty(0).Max()
            blocks.Add(block)
        Next
        Return blocks
    End Function

    Public Shared Function EstimateMinutes(blocks As List(Of TrainingBlock)) As Integer
        Dim seconds = blocks.SelectMany(Function(b) b.Exercises).Sum(Function(e) Math.Max(1, e.Sets) * (If(e.IsTimed, e.Seconds.GetValueOrDefault(30), 28) + e.RestSeconds))
        Return Math.Max(1, CInt(Math.Ceiling(seconds / 60.0)))
    End Function

End Class

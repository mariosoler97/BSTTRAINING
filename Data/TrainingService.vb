Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Linq

''' <summary>Consultas y escrituras relacionadas con planes, días, bloques y sesiones.</summary>
Public NotInheritable Class TrainingService

    Private Const DaySelectSql As String =
        "SELECT d.TrainingDayId, d.TrainingId, d.DayIndex, d.TrainingDate, d.Title, d.Focus, d.IsRestDay, d.IsSuspended, d.EstimatedMinutes, d.Participants, d.PairEquipmentMask, d.StartRestSeconds, d.EquipmentMask AS DayEquipmentMask, d.ClubWorkoutId, " &
        "t.WeekStart, t.EquipmentText, t.IncludeBoxing, " &
        "(SELECT COUNT(*) FROM dbo.TrainingBlocks b WHERE b.TrainingDayId = d.TrainingDayId) AS BlockCount, " &
        "(SELECT COUNT(*) FROM dbo.TrainingBlocks b INNER JOIN dbo.TrainingExercises e ON e.BlockId = b.BlockId WHERE b.TrainingDayId = d.TrainingDayId) AS ExerciseCount, " &
        "(SELECT COUNT(*) FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed') AS CompletedSessionCount, " &
        "(SELECT MAX(s.CompletedAt) FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed') AS LastCompletedAt, " &
        "(SELECT TOP 1 s.DurationSeconds FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed' ORDER BY s.CompletedAt DESC) AS LastDurationSeconds " &
        "FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId "

    Public Shared Function GetExercisesForEquipment(equipmentMask As Integer) As List(Of ExerciseCatalogItem)
        Dim table = Db.Query(
            "SELECT ExerciseId, Name, Description, Category, FocusArea, EquipmentMask, MetricType, DefaultSets, DefaultReps, DefaultSeconds, " &
            "DefaultRestSeconds, IsWarmup, IsBoxing, Difficulty, Instructions, IsActive, SeedKey " &
            "FROM dbo.Exercises WHERE IsActive = 1 AND (EquipmentMask & @Mask) = EquipmentMask " &
            "ORDER BY Category, FocusArea, Name",
            Db.Param("@Mask", equipmentMask))

        Dim result As New List(Of ExerciseCatalogItem)
        For Each row As DataRow In table.Rows
            result.Add(MapCatalog(row))
        Next
        Return result
    End Function

    Private Const TrainingSelectSql As String =
        "SELECT t.TrainingId, t.UserId, t.WeekStart, t.WeekEnd, t.Title, t.IncludeBoxing, t.TrainingDays, t.BoxingDays, t.TargetMinutes, t.EquipmentMask, t.EquipmentText, t.CreatedAt, " &
        "(SELECT COUNT(*) FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
        " WHERE d.TrainingId = t.TrainingId AND s.Status = N'Completed') AS TotalCompletedSessions " &
        "FROM dbo.Trainings t "

    Public Shared Function GetTrainingByWeekStart(userId As Integer, weekStart As Date) As Training
        Dim table = Db.Query(
            TrainingSelectSql & "WHERE t.UserId = @UserId AND t.WeekStart = @WeekStart",
            Db.Param("@UserId", userId),
            Db.Param("@WeekStart", AppDates.GetMondayOfWeek(weekStart).Date))
        Return LoadTraining(table)
    End Function

    Public Shared Function GetLatestTraining(userId As Integer) As Training
        Dim table = Db.Query(
            TrainingSelectSql.Replace("SELECT t.TrainingId", "SELECT TOP 1 t.TrainingId") &
            "WHERE t.UserId = @UserId ORDER BY t.WeekStart DESC",
            Db.Param("@UserId", userId))
        Return LoadTraining(table)
    End Function

    Public Shared Function GetTrainingById(userId As Integer, trainingId As Integer) As Training
        Dim table = Db.Query(
            TrainingSelectSql & "WHERE t.UserId = @UserId AND t.TrainingId = @TrainingId",
            Db.Param("@UserId", userId),
            Db.Param("@TrainingId", trainingId))
        Return LoadTraining(table)
    End Function

    Private Shared Function LoadTraining(table As DataTable) As Training
        If table.Rows.Count = 0 Then Return Nothing
        Dim training = MapTraining(table.Rows(0))
        LoadDays(training)
        Return training
    End Function

    ''' <summary>Devuelve el día solo si pertenece al usuario indicado.</summary>
    Public Shared Function GetTrainingDay(userId As Integer, dayId As Integer) As TrainingDay
        Dim table = Db.Query(DaySelectSql & "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId",
                             Db.Param("@DayId", dayId),
                             Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then Return Nothing

        Dim day = MapDay(table.Rows(0))
        Dim blocksTable = Db.Query(
            "SELECT BlockId, TrainingDayId, BlockOrder, Title, BlockType, Rounds, RestSeconds, RestAfterSeconds, EquipmentMask, PrepMessage, Notes " &
            "FROM dbo.TrainingBlocks WHERE TrainingDayId = @DayId ORDER BY BlockOrder",
            Db.Param("@DayId", dayId))

        For Each blockRow As DataRow In blocksTable.Rows
            Dim block = MapBlock(blockRow)
            block.Exercises = LoadExercises(block.BlockId)
            day.Blocks.Add(block)
        Next

        PairWorkout.Apply(day)
        Return day
    End Function

    Public Shared Function GetRecentSessions(userId As Integer, limit As Integer) As List(Of SessionSummary)
        Dim safeLimit = Math.Max(1, Math.Min(limit, 100))
        Dim table = Db.Query(
            "SELECT TOP (@Limit) s.SessionId, s.TrainingDayId, s.CompletedAt, s.DurationSeconds, s.TotalSets, s.ExercisesCompleted, s.Participants, s.Effort, s.Notes, " &
            "d.Title, d.Focus, d.TrainingDate, t.WeekStart " &
            "FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.Status = N'Completed' ORDER BY s.CompletedAt DESC",
            Db.Param("@Limit", safeLimit),
            Db.Param("@UserId", userId))

        Dim result As New List(Of SessionSummary)
        For Each row As DataRow In table.Rows
            result.Add(MapSession(row))
        Next
        ApplyCalories(userId, result)
        Return result
    End Function

    ''' <summary>Sesiones completadas de un día del usuario (la última primero), con calorías. Vacía si no es suyo.</summary>
    Public Shared Function GetDaySessions(userId As Integer, dayId As Integer) As List(Of SessionSummary)
        Dim table = Db.Query(
            "SELECT TOP (20) s.SessionId, s.TrainingDayId, s.CompletedAt, s.DurationSeconds, s.TotalSets, s.ExercisesCompleted, s.Participants, s.Effort, s.Notes, " &
            "d.Title, d.Focus, d.TrainingDate, t.WeekStart " &
            "FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.TrainingDayId = @DayId AND s.Status = N'Completed' ORDER BY s.CompletedAt DESC",
            Db.Param("@UserId", userId),
            Db.Param("@DayId", dayId))
        Dim result As New List(Of SessionSummary)
        For Each row As DataRow In table.Rows
            result.Add(MapSession(row))
        Next
        ApplyCalories(userId, result)
        Return result
    End Function

    ''' <summary>Sesiones completadas del usuario entre dos fechas (fin exclusivo), con calorías. Máximo 2000.</summary>
    Public Shared Function GetSessionsBetween(userId As Integer, fromDate As Date, toDateExclusive As Date) As List(Of SessionSummary)
        Dim table = Db.Query(
            "SELECT TOP (2000) s.SessionId, s.TrainingDayId, s.CompletedAt, s.DurationSeconds, s.TotalSets, s.ExercisesCompleted, s.Participants, s.Effort, s.Notes, " &
            "d.Title, d.Focus, d.TrainingDate, t.WeekStart " &
            "FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.Status = N'Completed' AND s.CompletedAt >= @From AND s.CompletedAt < @To " &
            "ORDER BY s.CompletedAt DESC",
            Db.Param("@UserId", userId),
            New SqlParameter("@From", SqlDbType.DateTime2) With {.Value = fromDate.Date},
            New SqlParameter("@To", SqlDbType.DateTime2) With {.Value = toDateExclusive.Date})
        Dim result As New List(Of SessionSummary)
        For Each row As DataRow In table.Rows
            result.Add(MapSession(row))
        Next
        ApplyCalories(userId, result)
        Return result
    End Function

    ' ---------------------------------------------------------------- Calorías (CalorieEstimator)

    ''' <summary>MET medio de cada día (por la mezcla de sus bloques). Solo días del usuario.</summary>
    Public Shared Function GetDayMets(userId As Integer, dayIds As IEnumerable(Of Integer)) As Dictionary(Of Integer, Double)
        Dim ids = If(dayIds, Enumerable.Empty(Of Integer)()).Distinct().ToList()
        Dim result As New Dictionary(Of Integer, Double)
        If ids.Count = 0 Then Return result
        Dim seconds As New Dictionary(Of Integer, Dictionary(Of String, Double))
        ' Por tandas para no pasar del límite de parámetros de SQL Server.
        For start = 0 To ids.Count - 1 Step 500
            Dim chunk = ids.Skip(start).Take(500).ToList()
            Dim parameters As New List(Of SqlParameter) From {Db.Param("@UserId", userId)}
            Dim names As New List(Of String)
            For i = 0 To chunk.Count - 1
                names.Add("@D" & i.ToString(CultureInfo.InvariantCulture))
                parameters.Add(Db.Param(names(i), chunk(i)))
            Next
            Dim table = Db.Query(
                "SELECT b.TrainingDayId, b.BlockType, " &
                "SUM(CAST(CASE WHEN te.Sets < 1 THEN 1 ELSE te.Sets END AS FLOAT) * (CASE WHEN te.MetricType = N'time' THEN ISNULL(te.Seconds, 30) ELSE ISNULL(te.TimeCapSeconds, 28) END + CASE WHEN te.TimeCapSeconds IS NOT NULL THEN 0 WHEN te.RestSeconds > 60 THEN 60 ELSE te.RestSeconds END)) AS Secs " &
                "FROM dbo.TrainingBlocks b " &
                "INNER JOIN dbo.TrainingExercises te ON te.BlockId = b.BlockId " &
                "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
                "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
                "WHERE t.UserId = @UserId AND b.TrainingDayId IN (" & String.Join(", ", names) & ") " &
                "GROUP BY b.TrainingDayId, b.BlockType",
                parameters.ToArray())
            For Each row As DataRow In table.Rows
                Dim dayId = Db.IntValue(row, "TrainingDayId")
                If Not seconds.ContainsKey(dayId) Then seconds(dayId) = New Dictionary(Of String, Double)(StringComparer.OrdinalIgnoreCase)
                seconds(dayId)(Db.StringValue(row, "BlockType")) = Convert.ToDouble(row("Secs"), CultureInfo.InvariantCulture)
            Next
        Next
        For Each id In ids
            result(id) = If(seconds.ContainsKey(id), CalorieEstimator.WeightedMet(seconds(id)), CalorieEstimator.DefaultWorkoutMet)
        Next
        Return result
    End Function

    ''' <summary>Rellena SessionSummary.Calories con el peso actual del usuario.</summary>
    Public Shared Sub ApplyCalories(userId As Integer, sessions As List(Of SessionSummary))
        If sessions Is Nothing OrElse sessions.Count = 0 Then Return
        Dim user = UserService.GetById(userId)
        Dim weight = If(user IsNot Nothing, user.WeightKg, Nothing)
        Dim mets = GetDayMets(userId, sessions.Select(Function(s) s.TrainingDayId))
        For Each session In sessions
            Dim met = If(mets.ContainsKey(session.TrainingDayId), mets(session.TrainingDayId), CalorieEstimator.DefaultWorkoutMet)
            session.Calories = CalorieEstimator.Estimate(met, weight, session.DurationSeconds, session.Effort)
        Next
    End Sub

    ''' <summary>Calorías de una sesión recién guardada (sin esfuerzo todavía).</summary>
    Public Shared Function EstimateSessionCalories(userId As Integer, dayId As Integer, durationSeconds As Integer) As Integer
        Dim user = UserService.GetById(userId)
        Dim mets = GetDayMets(userId, {dayId})
        Return CalorieEstimator.Estimate(mets(dayId), If(user IsNot Nothing, user.WeightKg, Nothing), durationSeconds)
    End Function

    Public Shared Function GetTrainingDaysBetween(userId As Integer, fromDate As Date, toDate As Date) As List(Of TrainingDay)
        Dim table = Db.Query(
            "SELECT d.TrainingDayId, d.TrainingId, d.DayIndex, d.TrainingDate, d.Title, d.Focus, d.IsRestDay, d.IsSuspended, d.EstimatedMinutes, d.Participants, d.PairEquipmentMask, d.StartRestSeconds, d.EquipmentMask AS DayEquipmentMask, d.ClubWorkoutId, " &
            "t.WeekStart, t.EquipmentText, t.IncludeBoxing, " &
            "(SELECT COUNT(*) FROM dbo.TrainingBlocks b WHERE b.TrainingDayId = d.TrainingDayId) AS BlockCount, " &
            "(SELECT COUNT(*) FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed') AS CompletedSessionCount " &
            "FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND d.TrainingDate >= @FromDate AND d.TrainingDate < @ToDate " &
            "ORDER BY d.TrainingDate",
            Db.Param("@UserId", userId),
            Db.Param("@FromDate", fromDate.Date),
            Db.Param("@ToDate", toDate.Date))

        Dim result As New List(Of TrainingDay)
        For Each row As DataRow In table.Rows
            result.Add(MapDay(row))
        Next
        Return result
    End Function

    Public Shared Function GetDashboardStats(userId As Integer) As DashboardStats
        Dim monthStart = AppDates.StartOfMonth(Date.Today)
        Dim monthEnd = monthStart.AddMonths(1)

        Dim table = Db.Query(
            "SELECT COUNT(*) AS TotalSessions, ISNULL(SUM(CAST(s.DurationSeconds AS BIGINT)), 0) AS TotalSeconds, " &
            "ISNULL(SUM(CASE WHEN s.CompletedAt >= @MonthStart AND s.CompletedAt < @MonthEnd THEN 1 ELSE 0 END), 0) AS MonthSessions " &
            "FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.Status = N'Completed'",
            Db.Param("@UserId", userId),
            Db.Param("@MonthStart", monthStart),
            Db.Param("@MonthEnd", monthEnd))

        Dim stats As New DashboardStats()
        If table.Rows.Count > 0 Then
            Dim row = table.Rows(0)
            stats.TotalSessions = Db.IntValue(row, "TotalSessions")
            stats.TotalMinutes = CInt(Math.Round(Db.IntValue(row, "TotalSeconds") / 60.0, MidpointRounding.AwayFromZero))
            stats.MonthSessions = Db.IntValue(row, "MonthSessions")
        End If

        stats.StreakDays = CalculateStreak(userId)
        Return stats
    End Function

    ''' <summary>
    ''' Primeros pasos del inicio (0.165), calculados al vuelo: se ven hasta tener un entrenamiento, haberlo hecho y haberlo
    ''' valorado, y como mucho hasta la quinta sesión (quien ya usa la app sin valorar no los necesita).
    ''' </summary>
    Public Shared Function GetFirstSteps(userId As Integer) As FirstSteps
        Dim row = Db.Query(
            "SELECT (SELECT COUNT(*) FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId WHERE t.UserId = @UserId AND d.IsRestDay = 0) AS Workouts, " &
            "ISNULL((SELECT TOP (1) d.TrainingDayId FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE t.UserId = @UserId AND d.IsRestDay = 0 AND d.IsSuspended = 0 AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed') " &
            "  ORDER BY CASE WHEN d.TrainingDate >= @Today THEN 0 ELSE 1 END, ABS(DATEDIFF(DAY, @Today, d.TrainingDate))), 0) AS NextDayId, " &
            "COUNT(s.SessionId) AS Sessions, COUNT(s.Effort) AS Ratings, ISNULL(MAX(CASE WHEN s.LastFirst = 1 THEN s.TrainingDayId END), 0) AS LastDoneDayId " &
            "FROM (SELECT x.SessionId, x.Effort, x.TrainingDayId, ROW_NUMBER() OVER (ORDER BY x.CompletedAt DESC) AS LastFirst " &
            "  FROM dbo.WorkoutSessions x INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = x.TrainingDayId INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE t.UserId = @UserId AND x.Status = N'Completed') s",
            Db.Param("@UserId", userId), Db.Param("@Today", Date.Today)).Rows(0)
        Dim sessions = Db.IntValue(row, "Sessions")
        Dim steps As New FirstSteps With {
            .HasWorkout = Db.IntValue(row, "Workouts") > 0,
            .HasSession = sessions > 0,
            .HasRating = Db.IntValue(row, "Ratings") > 0,
            .NextDayId = Db.IntValue(row, "NextDayId"),
            .LastDoneDayId = Db.IntValue(row, "LastDoneDayId")
        }
        steps.IsVisible = sessions < 5 AndAlso Not (steps.HasWorkout AndAlso steps.HasSession AndAlso steps.HasRating)
        Return steps
    End Function

    Public Shared Function WeekHasCompletedSessions(userId As Integer, weekStart As Date) As Boolean
        Dim count = Db.Scalar(Of Integer)(
            "SELECT COUNT(*) FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND t.WeekStart = @WeekStart AND s.Status = N'Completed'",
            Db.Param("@UserId", userId),
            Db.Param("@WeekStart", AppDates.GetMondayOfWeek(weekStart).Date))
        Return count > 0
    End Function

    Public Shared Function SaveTraining(userId As Integer, training As Training) As Integer
        If training Is Nothing Then Throw New ArgumentNullException(NameOf(training))
        If userId <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(userId))
        Dim weekStart = AppDates.GetMondayOfWeek(training.WeekStart)

        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Try
                    Using deleteCommand As New SqlCommand("DELETE FROM dbo.Trainings WHERE UserId = @UserId AND WeekStart = @WeekStart", connection, transaction)
                        deleteCommand.Parameters.AddWithValue("@UserId", userId)
                        deleteCommand.Parameters.AddWithValue("@WeekStart", weekStart)
                        deleteCommand.ExecuteNonQuery()
                    End Using

                    Dim trainingId As Integer
                    Using insertCommand As New SqlCommand(
                        "INSERT INTO dbo.Trainings (UserId, WeekStart, WeekEnd, Title, IncludeBoxing, TrainingDays, BoxingDays, TargetMinutes, EquipmentMask, EquipmentText, CreatedAt) " &
                        "VALUES (@UserId, @WeekStart, @WeekEnd, @Title, @IncludeBoxing, @TrainingDays, @BoxingDays, @TargetMinutes, @EquipmentMask, @EquipmentText, @CreatedAt); " &
                        "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                        insertCommand.Parameters.AddWithValue("@UserId", userId)
                        insertCommand.Parameters.AddWithValue("@WeekStart", weekStart)
                        insertCommand.Parameters.AddWithValue("@WeekEnd", weekStart.AddDays(6))
                        insertCommand.Parameters.AddWithValue("@Title", If(String.IsNullOrWhiteSpace(training.Title), "Plan funcional", training.Title))
                        insertCommand.Parameters.AddWithValue("@IncludeBoxing", training.IncludeBoxing)
                        insertCommand.Parameters.AddWithValue("@TrainingDays", Math.Max(0, Math.Min(7, training.TrainingDays)))
                        insertCommand.Parameters.AddWithValue("@BoxingDays", Math.Max(0, Math.Min(3, training.BoxingDays)))
                        insertCommand.Parameters.AddWithValue("@TargetMinutes", Math.Max(0, training.TargetMinutes))
                        insertCommand.Parameters.AddWithValue("@EquipmentMask", training.EquipmentMask)
                        insertCommand.Parameters.AddWithValue("@EquipmentText", If(training.EquipmentText, ""))
                        insertCommand.Parameters.AddWithValue("@CreatedAt", Date.Now)
                        trainingId = Convert.ToInt32(insertCommand.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using

                    For Each day In training.Days
                        Dim dayId = InsertDay(connection, transaction, trainingId, day)
                        day.TrainingId = trainingId
                        day.TrainingDayId = dayId
                        For Each block In day.Blocks
                            Dim blockId = InsertBlock(connection, transaction, dayId, block)
                            block.BlockId = blockId
                            block.TrainingDayId = dayId
                            For Each exercise In block.Exercises
                                exercise.BlockId = blockId
                                exercise.TrainingExerciseId = InsertExercise(connection, transaction, blockId, exercise)
                            Next
                        Next
                    Next

                    transaction.Commit()
                    training.TrainingId = trainingId
                    Return trainingId
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Copia el plan de una semana del usuario (días, bloques y ejercicios) en otra semana. Si la
    ''' semana destino tiene un plan sin sesiones, se sustituye; si tiene sesiones, no se toca.
    ''' </summary>
    Public Shared Function CopyWeek(userId As Integer, sourceWeekStart As Date, targetWeekStart As Date) As Integer
        Dim source = GetTrainingByWeekStart(userId, sourceWeekStart)
        If source Is Nothing Then Throw New ArgumentException("No existe esa semana.")
        Dim target = AppDates.GetMondayOfWeek(targetWeekStart)
        If target = source.WeekStart Then Throw New ArgumentException("La semana destino es la misma.")
        If WeekHasCompletedSessions(userId, target) Then
            Throw New InvalidOperationException("La semana destino ya tiene sesiones completadas y no se puede sustituir.")
        End If

        Dim copy As New Training With {
            .WeekStart = target,
            .WeekEnd = target.AddDays(6),
            .Title = "Plan funcional · " & AppDates.FormatWeekRange(target),
            .IncludeBoxing = source.IncludeBoxing,
            .TrainingDays = source.TrainingDays,
            .BoxingDays = source.BoxingDays,
            .TargetMinutes = source.TargetMinutes,
            .EquipmentMask = source.EquipmentMask,
            .EquipmentText = source.EquipmentText,
            .CreatedAt = Date.Now
        }
        For Each sourceDay In source.Days
            ' Los entrenamientos del club son de un día concreto: no se copian a otra semana.
            If sourceDay.IsClubWorkout Then Continue For
            ' El día completo (con bloques y ejercicios); SaveTraining inserta copias nuevas.
            Dim day = GetTrainingDay(userId, sourceDay.TrainingDayId)
            If day Is Nothing Then Continue For
            day.TrainingDate = target.AddDays((sourceDay.TrainingDate.Date - source.WeekStart.Date).Days)
            day.WeekStart = target
            copy.Days.Add(day)
        Next
        Return SaveTraining(userId, copy)
    End Function

    ''' <summary>
    ''' Ejercicios por los que se puede cambiar uno del plan: misma categoría que el bloque, material
    ''' disponible en esa semana, activos y que no estén ya en el día. Primero los de la misma zona.
    ''' </summary>
    Public Shared Function GetSwapAlternatives(userId As Integer, trainingExerciseId As Integer) As List(Of ExerciseCatalogItem)
        Dim problem As String = ""
        If GetEditableExercise(userId, trainingExerciseId, problem) Is Nothing Then Throw New ArgumentException(problem) ' tampoco en días hechos (0.140.1)
        Dim info = Db.Query(
            "SELECT b.BlockType, b.TrainingDayId, ISNULL(d.EquipmentMask, t.EquipmentMask) | ISNULL(b.EquipmentMask, 0) AS EquipmentMask, te.ExerciseId, ISNULL(e.FocusArea, N'') AS FocusArea " &
            "FROM dbo.TrainingExercises te " &
            "INNER JOIN dbo.TrainingBlocks b ON b.BlockId = te.BlockId " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "LEFT JOIN dbo.Exercises e ON e.ExerciseId = te.ExerciseId " &
            "WHERE te.TrainingExerciseId = @Id AND t.UserId = @UserId",
            Db.Param("@Id", trainingExerciseId), Db.Param("@UserId", userId))
        If info.Rows.Count = 0 Then Throw New ArgumentException("El ejercicio no existe.")
        Dim row = info.Rows(0)
        Dim category = Db.StringValue(row, "BlockType")
        Dim focus = Db.StringValue(row, "FocusArea")
        Dim dayId = Db.IntValue(row, "TrainingDayId")

        Dim inDay = Db.Query(
            "SELECT DISTINCT te.ExerciseId FROM dbo.TrainingExercises te INNER JOIN dbo.TrainingBlocks b ON b.BlockId = te.BlockId " &
            "WHERE b.TrainingDayId = @DayId AND te.ExerciseId IS NOT NULL",
            Db.Param("@DayId", dayId))
        Dim used As New HashSet(Of Integer)
        For Each r As DataRow In inDay.Rows
            used.Add(Db.IntValue(r, "ExerciseId"))
        Next

        Return GetExercisesForEquipment(Db.IntValue(row, "EquipmentMask")) _
            .Where(Function(e) String.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase) AndAlso Not used.Contains(e.ExerciseId)) _
            .OrderBy(Function(e) If(String.Equals(e.FocusArea, focus, StringComparison.OrdinalIgnoreCase), 0, 1)) _
            .ThenBy(Function(e) e.Name) _
            .ToList()
    End Function

    ''' <summary>Cambia un ejercicio del plan por otro del catálogo (de las alternativas permitidas).</summary>
    Public Shared Sub SwapExercise(userId As Integer, trainingExerciseId As Integer, exerciseId As Integer)
        Dim replacement = GetSwapAlternatives(userId, trainingExerciseId).FirstOrDefault(Function(e) e.ExerciseId = exerciseId)
        If replacement Is Nothing Then Throw New ArgumentException("Ese ejercicio no es una alternativa válida.")

        Dim current = Db.Query("SELECT MetricType, Reps, Seconds FROM dbo.TrainingExercises WHERE TrainingExerciseId = @Id", Db.Param("@Id", trainingExerciseId))
        Dim currentRow = current.Rows(0)
        Dim isTime = String.Equals(replacement.MetricType, "time", StringComparison.OrdinalIgnoreCase)
        Dim sameMetric = String.Equals(Db.StringValue(currentRow, "MetricType"), replacement.MetricType, StringComparison.OrdinalIgnoreCase)
        ' Misma métrica: se conserva la prescripción del plan (incluido el ajuste semanal). Si cambia, la del catálogo.
        Dim reps As Integer? = Nothing
        Dim seconds As Integer? = Nothing
        If isTime Then
            seconds = If(sameMetric AndAlso Db.NullableInt(currentRow, "Seconds").HasValue, Db.NullableInt(currentRow, "Seconds"), If(replacement.DefaultSeconds, 30))
        Else
            reps = If(sameMetric AndAlso Db.NullableInt(currentRow, "Reps").HasValue, Db.NullableInt(currentRow, "Reps"), If(replacement.DefaultReps, 10))
        End If

        Db.Execute(
            "UPDATE dbo.TrainingExercises SET ExerciseId = @ExerciseId, Name = @Name, MetricType = @MetricType, Reps = @Reps, Seconds = @Seconds, " &
            "Instructions = @Instructions, EquipmentText = @EquipmentText, PairMode = NULL, " &
            "TimeCapSeconds = CASE WHEN @MetricType = N'time' THEN NULL ELSE TimeCapSeconds END WHERE TrainingExerciseId = @Id",
            Db.Param("@ExerciseId", replacement.ExerciseId),
            Db.Param("@Name", replacement.Name),
            Db.Param("@MetricType", If(isTime, "time", "reps")),
            Db.Param("@Reps", reps),
            Db.Param("@Seconds", seconds),
            Db.Param("@Instructions", If(replacement.Instructions, "")),
            Db.Param("@EquipmentText", If(replacement.EquipmentText, "")),
            Db.Param("@Id", trainingExerciseId))
        IncludeBlockEquipment(Db.Scalar(Of Integer)("SELECT BlockId FROM dbo.TrainingExercises WHERE TrainingExerciseId = @Id", Db.Param("@Id", trainingExerciseId)), replacement.EquipmentMask)
    End Sub

    ''' <summary>Margen para mover un entrenamiento: hasta 60 días antes o después de hoy.</summary>
    Public Const MoveRangeDays As Integer = 60

    ''' <summary>
    ''' Mueve un entrenamiento del usuario (sin hacer) a otra fecha. Si esa fecha es un día de descanso de la
    ''' misma semana, se intercambian (el descanso pasa a la fecha antigua). Devuelve el mensaje de error o "".
    ''' </summary>
    Public Shared Function MoveDay(userId As Integer, dayId As Integer, newDate As Date) As String
        Dim day = GetDayHeader(userId, dayId)
        If day Is Nothing Then Return "No se ha encontrado ese entrenamiento."
        If day.IsRestDay Then Return "Los días de descanso no se mueven: mueve a ese día el entrenamiento que quieras."
        If day.IsCompleted Then Return "Este entrenamiento ya está hecho y forma parte de tu historial: no se puede mover."
        Dim target = newDate.Date
        If Math.Abs((target - Date.Today).TotalDays) > MoveRangeDays Then
            Return "Elige una fecha de los próximos dos meses (o de los dos últimos)."
        End If
        If target = day.TrainingDate.Date Then Return ""

        Db.Execute(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "UPDATE r SET TrainingDate = @OldDate FROM dbo.TrainingDays r " &
            "  INNER JOIN dbo.Trainings t ON t.TrainingId = r.TrainingId " &
            "  WHERE t.UserId = @UserId AND r.TrainingId = @TrainingId AND r.TrainingDate = @NewDate AND r.IsRestDay = 1 AND r.TrainingDayId <> @DayId; " &
            "UPDATE d SET TrainingDate = @NewDate FROM dbo.TrainingDays d " &
            "  INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE t.UserId = @UserId AND d.TrainingDayId = @DayId; " &
            "COMMIT;",
            Db.Param("@UserId", userId),
            Db.Param("@TrainingId", day.TrainingId),
            Db.Param("@DayId", dayId),
            Db.Param("@OldDate", day.TrainingDate.Date),
            Db.Param("@NewDate", target))
        Return ""
    End Function

    ''' <summary>
    ''' Elimina un entrenamiento del usuario que todavía no está hecho (por si se creó por error), con sus bloques y
    ''' ejercicios (0.100). Si es uno de los 7 días del plan semanal (DayIndex 0-6) se queda como día de descanso,
    ''' para que la semana siga completa; si es un día añadido aparte (DayIndex ≥ 7: del calendario o del club) se
    ''' borra, y también el plan si se queda sin días. Devuelve el error o "" y en weekStart la semana del plan.
    ''' </summary>
    Public Shared Function DeleteDay(userId As Integer, dayId As Integer, ByRef weekStart As Date) As String
        Dim day = GetDayHeader(userId, dayId)
        If day Is Nothing Then Return "No se ha encontrado ese entrenamiento."
        If day.IsRestDay Then Return "Los días de descanso no se eliminan."
        If day.IsCompleted Then Return "Este entrenamiento ya está hecho y forma parte de tu historial: no se puede eliminar."
        weekStart = Db.Scalar(Of Date)("SELECT WeekStart FROM dbo.Trainings WHERE TrainingId = @TrainingId AND UserId = @UserId",
                                       Db.Param("@TrainingId", day.TrainingId), Db.Param("@UserId", userId))
        Dim restTitle = If(day.TrainingDate.DayOfWeek = DayOfWeek.Sunday, "Descanso total", "Descanso activo")
        Dim restFocus = If(day.TrainingDate.DayOfWeek = DayOfWeek.Sunday, "Recuperación y sueño de calidad", "Movilidad, paseo suave y estiramientos")
        ' Todo en una transacción y comprobando otra vez (dentro) que es del usuario y no tiene sesiones completadas.
        Dim affected = Db.Scalar(Of Integer)(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "DECLARE @Ok INT = (SELECT COUNT(*) FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId AND d.IsRestDay = 0 " &
            "  AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed')); " &
            "IF @Ok = 1 BEGIN " &
            "  IF (SELECT DayIndex FROM dbo.TrainingDays WHERE TrainingDayId = @DayId) <= 6 BEGIN " &
            "    DELETE FROM dbo.TrainingBlocks WHERE TrainingDayId = @DayId; " &
            "    DELETE FROM dbo.WorkoutSessions WHERE TrainingDayId = @DayId; " &
            "    UPDATE dbo.TrainingDays SET IsRestDay = 1, IsSuspended = 0, Title = @RestTitle, Focus = @RestFocus, EstimatedMinutes = 0, Participants = 1, PairEquipmentMask = NULL, StartRestSeconds = DEFAULT, EquipmentMask = NULL, ClubWorkoutId = NULL WHERE TrainingDayId = @DayId; " &
            "  END ELSE BEGIN " &
            "    DELETE FROM dbo.TrainingDays WHERE TrainingDayId = @DayId; " &
            "    DELETE FROM dbo.Trainings WHERE TrainingId = @TrainingId AND UserId = @UserId AND NOT EXISTS (SELECT 1 FROM dbo.TrainingDays WHERE TrainingId = @TrainingId); " &
            "  END " &
            "END; " &
            "COMMIT; SELECT @Ok;",
            Db.Param("@DayId", dayId),
            Db.Param("@UserId", userId),
            Db.Param("@TrainingId", day.TrainingId),
            Db.Param("@RestTitle", restTitle),
            Db.Param("@RestFocus", restFocus))
        If affected <> 1 Then Return "No se ha podido eliminar este entrenamiento."
        Return ""
    End Function

    ''' <summary>Suspende o reactiva un entrenamiento del usuario (sin hacer). Devuelve el mensaje de error o "".</summary>
    Public Shared Function SetDaySuspended(userId As Integer, dayId As Integer, suspended As Boolean) As String
        Dim day = GetDayHeader(userId, dayId)
        If day Is Nothing Then Return "No se ha encontrado ese entrenamiento."
        If day.IsRestDay Then Return "Los días de descanso no se suspenden."
        If suspended AndAlso day.IsCompleted Then Return "Este entrenamiento ya está hecho: no se puede suspender."
        Db.Execute(
            "UPDATE d SET IsSuspended = @Suspended FROM dbo.TrainingDays d " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND d.TrainingDayId = @DayId",
            Db.Param("@Suspended", suspended),
            Db.Param("@UserId", userId),
            Db.Param("@DayId", dayId))
        Return ""
    End Function

    ' ---------------------------------------------------------------- Editar los ejercicios de un día

    Public Const MaxEditSets As Integer = 10
    Public Const MaxEditReps As Integer = 200
    Public Const MinEditSeconds As Integer = 5
    Public Const MaxEditSeconds As Integer = 900
    Public Const MaxEditRest As Integer = WorkoutGenerator.MaxRestSeconds

    Private Class ExerciseContext
        Public BlockId As Integer
        Public DayId As Integer
        Public IsTimed As Boolean
    End Class

    ''' <summary>Bloque y día del ejercicio si es del usuario y el día se puede editar; si no, el mensaje de error.</summary>
    Private Shared Function GetEditableExercise(userId As Integer, trainingExerciseId As Integer, ByRef problem As String) As ExerciseContext
        Dim table = Db.Query(
            "SELECT te.BlockId, b.TrainingDayId, te.MetricType, " &
            "(SELECT COUNT(*) FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = b.TrainingDayId AND s.Status = N'Completed') AS Completed " &
            "FROM dbo.TrainingExercises te " &
            "INNER JOIN dbo.TrainingBlocks b ON b.BlockId = te.BlockId " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE te.TrainingExerciseId = @Id AND t.UserId = @UserId",
            Db.Param("@Id", trainingExerciseId), Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then
            problem = "No se ha encontrado ese ejercicio."
            Return Nothing
        End If
        Dim row = table.Rows(0)
        If Db.IntValue(row, "Completed") > 0 Then
            problem = "Este entrenamiento ya está hecho y forma parte de tu historial: no se puede editar."
            Return Nothing
        End If
        problem = ""
        Return New ExerciseContext With {
            .BlockId = Db.IntValue(row, "BlockId"),
            .DayId = Db.IntValue(row, "TrainingDayId"),
            .IsTimed = String.Equals(Db.StringValue(row, "MetricType"), "time", StringComparison.OrdinalIgnoreCase)
        }
    End Function

    ''' <summary>Límites de series, repeticiones o segundos, descanso y tiempo límite (0 = sin él) al editar un día o un favorito. Devuelve el error o "".</summary>
    Friend Shared Function ValidateAmounts(isTimed As Boolean, sets As Integer, amount As Integer, restSeconds As Integer, timeCapSeconds As Integer) As String
        If sets < 1 OrElse sets > MaxEditSets Then Return "Las series van de 1 a " & MaxEditSets.ToString(CultureInfo.InvariantCulture) & "."
        If isTimed Then
            If amount < MinEditSeconds OrElse amount > MaxEditSeconds Then Return "El tiempo va de " & MinEditSeconds.ToString(CultureInfo.InvariantCulture) & " a " & MaxEditSeconds.ToString(CultureInfo.InvariantCulture) & " segundos."
        ElseIf amount < 1 OrElse amount > MaxEditReps Then
            Return "Las repeticiones van de 1 a " & MaxEditReps.ToString(CultureInfo.InvariantCulture) & "."
        End If
        If restSeconds < 0 OrElse restSeconds > MaxEditRest Then Return "El descanso va de 0 a " & MaxEditRest.ToString(CultureInfo.InvariantCulture) & " segundos."
        If timeCapSeconds <> 0 Then
            If isTimed Then Return "El tiempo límite es solo para ejercicios por repeticiones."
            If timeCapSeconds < WorkoutGenerator.MinTimeCapSeconds OrElse timeCapSeconds > WorkoutGenerator.MaxTimeCapSeconds Then
                Return "El tiempo límite va de " & WorkoutGenerator.MinTimeCapSeconds.ToString(CultureInfo.InvariantCulture) & " a " & WorkoutGenerator.MaxTimeCapSeconds.ToString(CultureInfo.InvariantCulture) & " segundos."
            End If
        End If
        Return ""
    End Function

    ''' <summary>
    ''' Cambia series, repeticiones o segundos, descanso y tiempo límite (0.173; 0 = con descanso) de un ejercicio. Con
    ''' wholeBlock, el límite (ponerlo o quitarlo) vale para todos los de repeticiones de su bloque. Devuelve el error o "".
    ''' </summary>
    Public Shared Function UpdateExercise(userId As Integer, trainingExerciseId As Integer, sets As Integer, amount As Integer, restSeconds As Integer,
                                          timeCapSeconds As Integer, wholeBlock As Boolean) As String
        Dim problem As String = ""
        Dim context = GetEditableExercise(userId, trainingExerciseId, problem)
        If context Is Nothing Then Return problem
        problem = ValidateAmounts(context.IsTimed, sets, amount, restSeconds, timeCapSeconds)
        If problem.Length > 0 Then Return problem

        Db.Execute(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "UPDATE dbo.TrainingExercises SET Sets = @Sets, Reps = @Reps, Seconds = @Seconds, RestSeconds = @Rest, TimeCapSeconds = @TimeCap WHERE TrainingExerciseId = @Id; " &
            "IF @WholeBlock = 1 UPDATE dbo.TrainingExercises SET TimeCapSeconds = @TimeCap WHERE BlockId = @BlockId AND MetricType <> N'time'; " &
            "COMMIT;",
            Db.Param("@TimeCap", If(timeCapSeconds > 0, timeCapSeconds, CType(Nothing, Integer?))),
            Db.Param("@WholeBlock", wholeBlock AndAlso Not context.IsTimed),
            Db.Param("@BlockId", context.BlockId),
            Db.Param("@Sets", sets),
            Db.Param("@Reps", If(context.IsTimed, CType(Nothing, Integer?), amount)),
            Db.Param("@Seconds", If(context.IsTimed, amount, CType(Nothing, Integer?))),
            Db.Param("@Rest", restSeconds),
            Db.Param("@Id", trainingExerciseId))
        RefreshDayTotals(userId, context.DayId)
        Return ""
    End Function

    ''' <summary>Quita un ejercicio del día (no el último de su bloque). Devuelve el error o "".</summary>
    Public Shared Function RemoveExercise(userId As Integer, trainingExerciseId As Integer, ByRef undoToken As String) As String
        undoToken = ""
        Dim problem As String = ""
        Dim context = GetEditableExercise(userId, trainingExerciseId, problem)
        If context Is Nothing Then Return problem
        Dim count = Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.TrainingExercises WHERE BlockId = @BlockId", Db.Param("@BlockId", context.BlockId))
        If count <= 1 Then Return "Es el único ejercicio del bloque: cámbialo por otro en lugar de quitarlo."
        Dim removed = LoadExercises(context.BlockId).FirstOrDefault(Function(x) x.TrainingExerciseId = trainingExerciseId)
        Db.Execute(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "DELETE FROM dbo.TrainingExercises WHERE TrainingExerciseId = @Id; " &
            "WITH o AS (SELECT ExerciseOrder, ROW_NUMBER() OVER (ORDER BY ExerciseOrder, TrainingExerciseId) AS n FROM dbo.TrainingExercises WHERE BlockId = @BlockId) " &
            "UPDATE o SET ExerciseOrder = n; " &
            "COMMIT;",
            Db.Param("@Id", trainingExerciseId),
            Db.Param("@BlockId", context.BlockId))
        RefreshDayTotals(userId, context.DayId)
        If removed IsNot Nothing Then undoToken = UndoStore.Save(userId, Function() RestoreExercise(userId, context.DayId, context.BlockId, removed))
        Return ""
    End Function

    ''' <summary>Vuelve a poner en su sitio un ejercicio recién quitado (UndoStore, 0.163). Devuelve el error o "".</summary>
    Private Shared Function RestoreExercise(userId As Integer, dayId As Integer, blockId As Integer, exercise As TrainingExercise) As String
        ForgetDeletedExercises({exercise})
        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Try
                    Using check As New SqlCommand(
                        "SELECT COUNT(*) FROM dbo.TrainingBlocks b INNER JOIN dbo.TrainingDays d WITH (UPDLOCK) ON d.TrainingDayId = b.TrainingDayId " &
                        "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId WHERE b.BlockId = @BlockId AND t.UserId = @UserId " &
                        "AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed')", connection, transaction)
                        check.Parameters.AddWithValue("@BlockId", blockId)
                        check.Parameters.AddWithValue("@UserId", userId)
                        If Convert.ToInt32(check.ExecuteScalar(), CultureInfo.InvariantCulture) <> 1 Then
                            transaction.Rollback()
                            Return "Ya no se puede deshacer."
                        End If
                    End Using
                    Using shift As New SqlCommand("UPDATE dbo.TrainingExercises SET ExerciseOrder = ExerciseOrder + 1 WHERE BlockId = @BlockId AND ExerciseOrder >= @Order", connection, transaction)
                        shift.Parameters.AddWithValue("@BlockId", blockId)
                        shift.Parameters.AddWithValue("@Order", exercise.ExerciseOrder)
                        shift.ExecuteNonQuery()
                    End Using
                    InsertExercise(connection, transaction, blockId, exercise)
                    transaction.Commit()
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
        RefreshDayTotals(userId, dayId)
        Return ""
    End Function

    ''' <summary>Si un admin ha eliminado del catálogo alguno de estos ejercicios, se queda como copia sin enlace (como hace CatalogService.Delete).</summary>
    Private Shared Sub ForgetDeletedExercises(exercises As IEnumerable(Of TrainingExercise))
        For Each item In exercises.Where(Function(x) x.ExerciseId.HasValue)
            If Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.Exercises WHERE ExerciseId = @Id", Db.Param("@Id", item.ExerciseId.Value)) = 0 Then item.ExerciseId = Nothing
        Next
    End Sub

    ''' <summary>Sube (-1) o baja (+1) un ejercicio dentro de su bloque. Devuelve el error o "".</summary>
    Public Shared Function MoveExercise(userId As Integer, trainingExerciseId As Integer, direction As Integer) As String
        Dim problem As String = ""
        Dim context = GetEditableExercise(userId, trainingExerciseId, problem)
        If context Is Nothing Then Return problem
        If direction <> -1 AndAlso direction <> 1 Then Return "Dirección no válida."
        ' Se renumera primero (1..n) y se intercambia con el vecino; si ya está en el extremo, no cambia nada.
        Db.Execute(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "WITH o AS (SELECT ExerciseOrder, ROW_NUMBER() OVER (ORDER BY ExerciseOrder, TrainingExerciseId) AS n FROM dbo.TrainingExercises WHERE BlockId = @BlockId) " &
            "UPDATE o SET ExerciseOrder = n; " &
            "DECLARE @Current INT = (SELECT ExerciseOrder FROM dbo.TrainingExercises WHERE TrainingExerciseId = @Id); " &
            "DECLARE @Target INT = @Current + @Direction; " &
            "IF EXISTS (SELECT 1 FROM dbo.TrainingExercises WHERE BlockId = @BlockId AND ExerciseOrder = @Target) " &
            "BEGIN " &
            "  UPDATE dbo.TrainingExercises SET ExerciseOrder = @Current WHERE BlockId = @BlockId AND ExerciseOrder = @Target; " &
            "  UPDATE dbo.TrainingExercises SET ExerciseOrder = @Target WHERE TrainingExerciseId = @Id; " &
            "END; " &
            "COMMIT;",
            Db.Param("@Id", trainingExerciseId),
            Db.Param("@BlockId", context.BlockId),
            Db.Param("@Direction", direction))
        Return ""
    End Function

    ''' <summary>
    ''' Coloca un ejercicio en la posición indicada (1 = primero) de su bloque, corriendo los demás; es lo
    ''' que hace arrastrarlo en el listado del día (0.96). Una posición fuera de rango va al extremo.
    ''' Devuelve el error o "".
    ''' </summary>
    Public Shared Function PlaceExercise(userId As Integer, trainingExerciseId As Integer, position As Integer) As String
        Dim problem As String = ""
        Dim context = GetEditableExercise(userId, trainingExerciseId, problem)
        If context Is Nothing Then Return problem
        Db.Execute(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "WITH o AS (SELECT ExerciseOrder, ROW_NUMBER() OVER (ORDER BY ExerciseOrder, TrainingExerciseId) AS n FROM dbo.TrainingExercises WHERE BlockId = @BlockId) " &
            "UPDATE o SET ExerciseOrder = n; " &
            "DECLARE @Current INT = (SELECT ExerciseOrder FROM dbo.TrainingExercises WHERE TrainingExerciseId = @Id); " &
            "DECLARE @Count INT = (SELECT COUNT(*) FROM dbo.TrainingExercises WHERE BlockId = @BlockId); " &
            "DECLARE @Target INT = CASE WHEN @Position < 1 THEN 1 WHEN @Position > @Count THEN @Count ELSE @Position END; " &
            "IF @Target < @Current " &
            "  UPDATE dbo.TrainingExercises SET ExerciseOrder = ExerciseOrder + 1 WHERE BlockId = @BlockId AND ExerciseOrder >= @Target AND ExerciseOrder < @Current; " &
            "IF @Target > @Current " &
            "  UPDATE dbo.TrainingExercises SET ExerciseOrder = ExerciseOrder - 1 WHERE BlockId = @BlockId AND ExerciseOrder > @Current AND ExerciseOrder <= @Target; " &
            "UPDATE dbo.TrainingExercises SET ExerciseOrder = @Target WHERE TrainingExerciseId = @Id; " &
            "COMMIT;",
            Db.Param("@Id", trainingExerciseId),
            Db.Param("@BlockId", context.BlockId),
            Db.Param("@Position", position))
        Return ""
    End Function

    ''' <summary>Bloque (con sus ejercicios) de un entrenamiento del usuario, hecho o no; Nothing si no es suyo.</summary>
    Public Shared Function GetUserBlock(userId As Integer, blockId As Integer) As TrainingBlock
        Dim dayId = Db.Scalar(Of Integer)(
            "SELECT ISNULL(MAX(b.TrainingDayId), 0) FROM dbo.TrainingBlocks b INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId WHERE b.BlockId = @BlockId AND t.UserId = @UserId",
            Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        If dayId = 0 Then Return Nothing
        Return GetTrainingDay(userId, dayId)?.Blocks.FirstOrDefault(Function(b) b.BlockId = blockId)
    End Function

    ''' <summary>Si el material del bloque se eligió a mano (0.139), le suma el que necesita un ejercicio que entra nuevo.</summary>
    Private Shared Sub IncludeBlockEquipment(blockId As Integer, exerciseMask As Integer)
        Db.Execute("UPDATE dbo.TrainingBlocks SET EquipmentMask = EquipmentMask | @Mask WHERE BlockId = @BlockId AND EquipmentMask IS NOT NULL",
                   Db.Param("@Mask", exerciseMask), Db.Param("@BlockId", blockId))
    End Sub

    ''' <summary>
    ''' Cambia el nombre (0.135) y el material (0.139) de un bloque en un día del usuario sin hacer. equipmentMask:
    ''' bits del material elegido (0 = sin material) o negativo para no tocarlo; si coincide con el de sus ejercicios
    ''' vuelve a ser automático (NULL). Devuelve el error o "".
    ''' </summary>
    Public Shared Function UpdateBlock(userId As Integer, blockId As Integer, title As String, equipmentMask As Integer) As String
        Dim clean = If(title, "").Trim()
        If clean.Length = 0 Then Return "Escribe un nombre para el bloque."
        If clean.Length > 120 Then Return "El nombre puede tener como mucho 120 caracteres."
        Dim block = GetUserBlock(userId, blockId)
        If block Is Nothing Then Return "No se ha encontrado ese bloque."
        Dim newMask = block.EquipmentMask
        If equipmentMask >= 0 Then
            Dim known = EquipmentInfo.All().Aggregate(0, Function(acc, e) acc Or e.Mask)
            If (equipmentMask And Not known) <> 0 Then Return "Ese material ya no existe. Vuelve a cargar la página."
            newMask = equipmentMask
            If New HashSet(Of String)(EquipmentInfo.Names(equipmentMask), StringComparer.OrdinalIgnoreCase).SetEquals(block.ExerciseEquipment) Then newMask = Nothing
        End If
        Dim changed = Db.Execute(
            "UPDATE b SET Title = @Title, EquipmentMask = @EquipmentMask FROM dbo.TrainingBlocks b INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId WHERE b.BlockId = @BlockId AND t.UserId = @UserId " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = b.TrainingDayId AND s.Status = N'Completed')",
            Db.Param("@Title", clean), Db.Param("@EquipmentMask", newMask), Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        If changed = 0 Then Return "Este entrenamiento ya está hecho y forma parte de tu historial: no se puede editar."
        FavoriteBlockService.UpdateMatching(userId, block, clean, newMask)
        Return ""
    End Function

    ''' <summary>
    ''' Elimina un bloque entero con sus ejercicios (0.140) de un día del usuario sin hacer. Nunca el último: para eso
    ''' está eliminar el entrenamiento (DeleteDay). Los favoritos son copias y no cambian. Devuelve el error o "".
    ''' </summary>
    Public Shared Function DeleteBlock(userId As Integer, blockId As Integer, ByRef undoToken As String) As String
        undoToken = ""
        ' Copia para «Deshacer» (0.163), antes de borrarlo.
        Dim copy = Db.Query("SELECT b.* FROM dbo.TrainingBlocks b INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
                            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId WHERE b.BlockId = @BlockId AND t.UserId = @UserId",
                            Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        Dim removed As TrainingBlock = Nothing
        If copy.Rows.Count > 0 Then
            removed = MapBlock(copy.Rows(0))
            removed.Exercises.AddRange(LoadExercises(blockId))
        End If
        Dim table = Db.Query(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "DECLARE @DayId INT, @Done INT, @Blocks INT, @Result INT = 0; " &
            "SELECT @DayId = d.TrainingDayId FROM dbo.TrainingDays d WITH (UPDLOCK) " &
            "  INNER JOIN dbo.TrainingBlocks b ON b.TrainingDayId = d.TrainingDayId INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE b.BlockId = @BlockId AND t.UserId = @UserId; " &
            "SELECT @Done = COUNT(*) FROM dbo.WorkoutSessions WHERE TrainingDayId = @DayId AND Status = N'Completed'; " &
            "SELECT @Blocks = COUNT(*) FROM dbo.TrainingBlocks WHERE TrainingDayId = @DayId; " &
            "IF @DayId IS NULL SET @Result = 1; ELSE IF @Done > 0 SET @Result = 2; ELSE IF @Blocks <= 1 SET @Result = 3; " &
            "ELSE BEGIN " &
            "  DELETE FROM dbo.TrainingBlocks WHERE BlockId = @BlockId; " &
            "  WITH o AS (SELECT BlockOrder, ROW_NUMBER() OVER (ORDER BY BlockOrder, BlockId) AS n FROM dbo.TrainingBlocks WHERE TrainingDayId = @DayId) " &
            "  UPDATE o SET BlockOrder = n; " &
            "END " &
            "COMMIT; SELECT @Result AS Result, ISNULL(@DayId, 0) AS DayId;",
            Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        Select Case Db.IntValue(table.Rows(0), "Result")
            Case 1 : Return "No se ha encontrado ese bloque."
            Case 2 : Return "Este entrenamiento ya está hecho y forma parte de tu historial: no se puede editar."
            Case 3 : Return "Es el único bloque: si no lo quieres, elimina el entrenamiento entero."
        End Select
        RefreshDayTotals(userId, Db.IntValue(table.Rows(0), "DayId"))
        If removed IsNot Nothing Then
            undoToken = UndoStore.Save(userId, Function()
                                                   Dim newId As Integer
                                                   ForgetDeletedExercises(removed.Exercises)
                                                   Return AppendBlock(userId, removed.TrainingDayId, removed, newId, removed.BlockOrder)
                                               End Function)
        End If
        Return ""
    End Function

    ''' <summary>
    ''' Tiempo antes del primer bloque (0.154; 0 a 10 min). Solo en días del usuario todavía sin hacer. Devuelve el error o "".
    ''' </summary>
    Public Shared Function SetStartRest(userId As Integer, dayId As Integer, seconds As Integer) As String
        Dim updated = Db.Execute(
            "UPDATE d SET d.StartRestSeconds = @Seconds " &
            "FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId AND d.IsRestDay = 0 " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed')",
            Db.Param("@Seconds", WorkoutGenerator.ClampBlockRest(seconds)), Db.Param("@DayId", dayId), Db.Param("@UserId", userId))
        If updated = 0 Then Return "No se puede editar este entrenamiento."
        RefreshDayTotals(userId, dayId)
        Return ""
    End Function

    ''' <summary>
    ''' Descanso después de un bloque, antes del siguiente (0.97; 0 a 10 min, WorkoutGenerator.ClampBlockRest).
    ''' Solo en días del usuario todavía sin hacer. Devuelve el error o "".
    ''' </summary>
    Public Shared Function SetBlockRestAfter(userId As Integer, blockId As Integer, seconds As Integer) As String
        Dim info = Db.Query(
            "SELECT b.TrainingDayId, " &
            "(SELECT COUNT(*) FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = b.TrainingDayId AND s.Status = N'Completed') AS Completed " &
            "FROM dbo.TrainingBlocks b " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE b.BlockId = @BlockId AND t.UserId = @UserId",
            Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        If info.Rows.Count = 0 OrElse Db.IntValue(info.Rows(0), "Completed") > 0 Then Return "No se puede editar este entrenamiento."
        Db.Execute("UPDATE dbo.TrainingBlocks SET RestAfterSeconds = @Seconds WHERE BlockId = @BlockId",
                   Db.Param("@Seconds", WorkoutGenerator.ClampBlockRest(seconds)), Db.Param("@BlockId", blockId))
        RefreshDayTotals(userId, Db.IntValue(info.Rows(0), "TrainingDayId"))
        Return ""
    End Function

    ''' <summary>Máximo de caracteres del mensaje de una pausa (columna PrepMessage).</summary>
    Public Const MaxPrepMessage As Integer = 60

    ''' <summary>Mensaje de la pausa de antes de un bloque, para guardarlo (NULL si no hay).</summary>
    Friend Shared Function PrepMessageParam(block As TrainingBlock) As SqlParameter
        Return New SqlParameter("@PrepMessage", SqlDbType.NVarChar, MaxPrepMessage) With {
            .Value = If(String.IsNullOrWhiteSpace(block.PrepMessage), CObj(DBNull.Value), block.PrepMessage)}
    End Function

    ''' <summary>
    ''' Mensaje de la pausa de antes de un bloque (0.179): el descanso entre bloques o, en el primero, «Antes de empezar».
    ''' Vacío = sin mensaje. Solo en días del usuario todavía sin hacer. Devuelve el error o "".
    ''' </summary>
    Public Shared Function SetPrepMessage(userId As Integer, blockId As Integer, message As String) As String
        Dim clean = System.Text.RegularExpressions.Regex.Replace(If(message, ""), "[\s\p{C}]+", " ").Trim()
        If clean.Length > MaxPrepMessage Then Return "El mensaje puede tener como mucho " & MaxPrepMessage & " caracteres."
        Dim updated = Db.Execute(
            "UPDATE b SET PrepMessage = NULLIF(@Message, N'') " &
            "FROM dbo.TrainingBlocks b INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId WHERE b.BlockId = @BlockId AND t.UserId = @UserId " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = b.TrainingDayId AND s.Status = N'Completed')",
            Db.Param("@Message", clean), Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        Return If(updated = 0, "No se puede editar este entrenamiento.", "")
    End Function

    ''' <summary>
    ''' Ejercicios que se pueden añadir a un bloque: cualquiera activo que no esté ya en ese bloque (0.171). Primero
    ''' los recomendados (recommended: mismo tipo que el bloque, material del día y que no están ya en él).
    ''' Nothing si el bloque no es del usuario o el día no se puede editar.
    ''' </summary>
    Public Shared Function GetBlockAdditions(userId As Integer, blockId As Integer, ByRef recommended As HashSet(Of Integer)) As List(Of ExerciseCatalogItem)
        recommended = New HashSet(Of Integer)()
        Dim info = Db.Query(
            "SELECT b.BlockType, b.TrainingDayId, ISNULL(d.EquipmentMask, t.EquipmentMask) | ISNULL(b.EquipmentMask, 0) AS EquipmentMask, " &
            "(SELECT COUNT(*) FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = b.TrainingDayId AND s.Status = N'Completed') AS Completed " &
            "FROM dbo.TrainingBlocks b " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = b.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE b.BlockId = @BlockId AND t.UserId = @UserId",
            Db.Param("@BlockId", blockId), Db.Param("@UserId", userId))
        If info.Rows.Count = 0 OrElse Db.IntValue(info.Rows(0), "Completed") > 0 Then Return Nothing
        Dim row = info.Rows(0)
        Dim category = Db.StringValue(row, "BlockType")
        Dim dayMask = Db.IntValue(row, "EquipmentMask")
        Dim inDay = Db.Query(
            "SELECT DISTINCT te.ExerciseId, te.BlockId FROM dbo.TrainingExercises te INNER JOIN dbo.TrainingBlocks b ON b.BlockId = te.BlockId " &
            "WHERE b.TrainingDayId = @DayId AND te.ExerciseId IS NOT NULL",
            Db.Param("@DayId", Db.IntValue(row, "TrainingDayId")))
        Dim usedInDay As New HashSet(Of Integer)
        Dim usedInBlock As New HashSet(Of Integer)
        For Each r As DataRow In inDay.Rows
            usedInDay.Add(Db.IntValue(r, "ExerciseId"))
            If Db.IntValue(r, "BlockId") = blockId Then usedInBlock.Add(Db.IntValue(r, "ExerciseId"))
        Next
        Dim items = FavoriteBlockService.GetCatalog().Where(Function(e) Not usedInBlock.Contains(e.ExerciseId)).ToList()
        Dim first As New HashSet(Of Integer)(items _
            .Where(Function(e) String.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase) AndAlso
                               (e.EquipmentMask And Not dayMask) = 0 AndAlso Not usedInDay.Contains(e.ExerciseId)) _
            .Select(Function(e) e.ExerciseId))
        recommended = first
        Return items.OrderBy(Function(e) If(first.Contains(e.ExerciseId), 0, 1)).ThenBy(Function(e) e.Name).ToList()
    End Function

    ''' <summary>Añade al final del bloque cualquier ejercicio activo del catálogo que no esté ya en él. Devuelve el error o "".</summary>
    Public Shared Function AddExercise(userId As Integer, blockId As Integer, exerciseId As Integer) As String
        Dim recommended As HashSet(Of Integer) = Nothing
        Dim additions = GetBlockAdditions(userId, blockId, recommended)
        If additions Is Nothing Then Return "No se puede editar este entrenamiento."
        Dim exercise = additions.FirstOrDefault(Function(e) e.ExerciseId = exerciseId)
        If exercise Is Nothing Then Return "Ese ejercicio no se puede añadir a este bloque."
        Dim isTime = String.Equals(exercise.MetricType, "time", StringComparison.OrdinalIgnoreCase)

        ' Series y descanso (o tiempo límite, si lo llevan todos los de repeticiones) como los del resto del bloque;
        ' repeticiones o segundos, los del catálogo.
        Db.Execute(
            "INSERT INTO dbo.TrainingExercises (BlockId, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, TimeCapSeconds, Instructions, EquipmentText) " &
            "SELECT @BlockId, ISNULL(MAX(ExerciseOrder), 0) + 1, @ExerciseId, @Name, @MetricType, ISNULL(MAX(Sets), 3), @Reps, @Seconds, ISNULL(MAX(RestSeconds), 30), " &
            "CASE WHEN @MetricType <> N'time' AND COUNT(TimeCapSeconds) = SUM(CASE WHEN MetricType <> N'time' THEN 1 ELSE 0 END) THEN MAX(TimeCapSeconds) END, @Instructions, @EquipmentText " &
            "FROM dbo.TrainingExercises WHERE BlockId = @BlockId",
            Db.Param("@BlockId", blockId),
            Db.Param("@ExerciseId", exercise.ExerciseId),
            Db.Param("@Name", exercise.Name),
            Db.Param("@MetricType", If(isTime, "time", "reps")),
            Db.Param("@Reps", If(isTime, CType(Nothing, Integer?), If(exercise.DefaultReps, 10))),
            Db.Param("@Seconds", If(isTime, If(exercise.DefaultSeconds, 30), CType(Nothing, Integer?))),
            Db.Param("@Instructions", If(exercise.Instructions, "")),
            Db.Param("@EquipmentText", If(exercise.EquipmentText, "")))
        IncludeBlockEquipment(blockId, exercise.EquipmentMask)
        Dim dayId = Db.Scalar(Of Integer)("SELECT TrainingDayId FROM dbo.TrainingBlocks WHERE BlockId = @BlockId", Db.Param("@BlockId", blockId))
        ' Un día con su propio material (0.160) suma el del ejercicio, como al añadir un bloque.
        Db.Execute("UPDATE dbo.TrainingDays SET EquipmentMask = EquipmentMask | @Mask WHERE TrainingDayId = @DayId AND EquipmentMask IS NOT NULL",
                   Db.Param("@Mask", exercise.EquipmentMask), Db.Param("@DayId", dayId))
        RefreshDayTotals(userId, dayId)
        Return ""
    End Function

    ''' <summary>Material del plan (semana) al que pertenece el día del usuario, o 0.</summary>
    Public Shared Function GetDayEquipmentMask(userId As Integer, dayId As Integer) As Integer
        Return Db.Scalar(Of Integer)(
            "SELECT ISNULL(MAX(ISNULL(d.EquipmentMask, t.EquipmentMask)), 0) FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId",
            Db.Param("@DayId", dayId), Db.Param("@UserId", userId))
    End Function

    ''' <summary>Máximo de ejercicios al crear un bloque nuevo (0.119).</summary>
    Public Const MaxNewBlockExercises As Integer = 12

    ''' <summary>
    ''' Ejercicios del catálogo para un bloque nuevo (0.119): activos y que solo necesitan material de equipmentMask
    ''' (sin material siempre vale). Nothing si el día no es del usuario o no se puede editar (descanso o ya hecho).
    ''' </summary>
    Public Shared Function GetNewBlockCatalog(userId As Integer, dayId As Integer, equipmentMask As Integer) As List(Of ExerciseCatalogItem)
        Dim day = GetDayHeader(userId, dayId)
        If day Is Nothing OrElse day.IsRestDay OrElse day.IsCompleted Then Return Nothing
        Dim activeMask = EquipmentInfo.Active().Aggregate(0, Function(acc, e) acc Or e.Mask)
        Return GetExercisesForEquipment(equipmentMask And activeMask).OrderBy(Function(e) e.Name).ToList()
    End Function

    ''' <summary>
    ''' Añade al final del día un bloque nuevo con los ejercicios elegidos (0.119), que tienen que ser del catálogo
    ''' para ese material. El tipo del bloque es el más repetido entre sus ejercicios; series, repeticiones o
    ''' segundos y descanso, los del catálogo. Devuelve el error o "" (y el id del bloque en blockId).
    ''' </summary>
    Public Shared Function AddBlock(userId As Integer, dayId As Integer, title As String, equipmentMask As Integer, exerciseIds As IEnumerable(Of Integer), ByRef blockId As Integer) As String
        blockId = 0
        Dim catalog = GetNewBlockCatalog(userId, dayId, equipmentMask)
        If catalog Is Nothing Then Return "No se puede editar este entrenamiento."
        Dim ids = If(exerciseIds, Enumerable.Empty(Of Integer)()).Distinct().ToList()
        If ids.Count = 0 Then Return "Elige al menos un ejercicio para el bloque."
        If ids.Count > MaxNewBlockExercises Then Return "Un bloque puede tener como mucho " & MaxNewBlockExercises.ToString(CultureInfo.InvariantCulture) & " ejercicios."
        Dim byId = catalog.ToDictionary(Function(e) e.ExerciseId)
        If ids.Any(Function(id) Not byId.ContainsKey(id)) Then Return "Alguno de esos ejercicios no se puede usar con el material elegido."
        Dim chosen = ids.Select(Function(id) byId(id)).ToList()

        Dim cleanTitle = If(title, "").Trim()
        If cleanTitle.Length = 0 Then cleanTitle = "Bloque extra"
        If cleanTitle.Length > 120 Then cleanTitle = cleanTitle.Substring(0, 120)
        Dim blockType = chosen.GroupBy(Function(e) If(e.Category, "")).OrderByDescending(Function(g) g.Count()).First().Key
        If String.IsNullOrWhiteSpace(blockType) Then blockType = "Fuerza"
        If blockType.Length > 30 Then blockType = blockType.Substring(0, 30)

        Dim block As New TrainingBlock With {.Title = cleanTitle, .BlockType = blockType, .Notes = Nothing,
                                             .RestAfterSeconds = WorkoutGenerator.DefaultBlockRestSeconds}
        Dim order = 0
        For Each item In chosen
            order += 1
            Dim isTime = String.Equals(item.MetricType, "time", StringComparison.OrdinalIgnoreCase)
            block.Exercises.Add(New TrainingExercise With {
                .ExerciseOrder = order,
                .ExerciseId = item.ExerciseId,
                .Name = item.Name,
                .MetricType = If(isTime, "time", "reps"),
                .Sets = Math.Max(1, Math.Min(10, If(item.DefaultSets > 0, item.DefaultSets, 3))),
                .Reps = If(isTime, CType(Nothing, Integer?), If(item.DefaultReps, 10)),
                .Seconds = If(isTime, If(item.DefaultSeconds, 30), CType(Nothing, Integer?)),
                .RestSeconds = WorkoutGenerator.ClampRest(If(item.DefaultRestSeconds > 0, item.DefaultRestSeconds, 30)),
                .Instructions = If(item.Instructions, ""),
                .EquipmentText = If(item.EquipmentText, "")
            })
        Next
        block.Rounds = block.Exercises.Max(Function(x) x.Sets)
        block.RestSeconds = block.Exercises.Max(Function(x) x.RestSeconds)
        Return AppendBlock(userId, dayId, block, blockId)
    End Function

    ''' <summary>
    ''' Guarda un bloque ya montado al final de un día del usuario sin hacer (bloque nuevo, 0.119, o favorito, 0.136).
    ''' Con position (1 = el primero) entra en ese puesto y baja los siguientes («Deshacer», 0.163).
    ''' Devuelve el error o "" (y el id del bloque en blockId).
    ''' </summary>
    Friend Shared Function AppendBlock(userId As Integer, dayId As Integer, block As TrainingBlock, ByRef blockId As Integer, Optional position As Integer = 0) As String
        blockId = 0
        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Try
                    ' Otra vez dentro: el día es del usuario y sigue sin sesiones completadas.
                    Using check As New SqlCommand(
                        "SELECT COUNT(*) FROM dbo.TrainingDays d WITH (UPDLOCK) INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
                        "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId AND d.IsRestDay = 0 " &
                        "AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed')", connection, transaction)
                        check.Parameters.AddWithValue("@DayId", dayId)
                        check.Parameters.AddWithValue("@UserId", userId)
                        If Convert.ToInt32(check.ExecuteScalar(), CultureInfo.InvariantCulture) <> 1 Then
                            transaction.Rollback()
                            Return "No se puede editar este entrenamiento."
                        End If
                    End Using
                    Using maxOrder As New SqlCommand("SELECT ISNULL(MAX(BlockOrder), 0) FROM dbo.TrainingBlocks WHERE TrainingDayId = @DayId", connection, transaction)
                        maxOrder.Parameters.AddWithValue("@DayId", dayId)
                        block.BlockOrder = Convert.ToInt32(maxOrder.ExecuteScalar(), CultureInfo.InvariantCulture) + 1
                    End Using
                    If position > 0 AndAlso position < block.BlockOrder Then
                        block.BlockOrder = position
                        Using shift As New SqlCommand("UPDATE dbo.TrainingBlocks SET BlockOrder = BlockOrder + 1 WHERE TrainingDayId = @DayId AND BlockOrder >= @Order", connection, transaction)
                            shift.Parameters.AddWithValue("@DayId", dayId)
                            shift.Parameters.AddWithValue("@Order", position)
                            shift.ExecuteNonQuery()
                        End Using
                    End If
                    blockId = InsertBlock(connection, transaction, dayId, block)
                    For Each exercise In block.Exercises
                        InsertExercise(connection, transaction, blockId, exercise)
                    Next
                    ' Un día con su propio material (0.160) suma el del bloque que entra.
                    Using gear As New SqlCommand("UPDATE dbo.TrainingDays SET EquipmentMask = EquipmentMask | @Mask WHERE TrainingDayId = @DayId AND EquipmentMask IS NOT NULL", connection, transaction)
                        gear.Parameters.AddWithValue("@Mask", FavoriteBlockService.MaskOf(block.EquipmentNeeded))
                        gear.Parameters.AddWithValue("@DayId", dayId)
                        gear.ExecuteNonQuery()
                    End Using
                    transaction.Commit()
                Catch
                    transaction.Rollback()
                    blockId = 0
                    Throw
                End Try
            End Using
        End Using
        RefreshDayTotals(userId, dayId)
        Return ""
    End Function

    ''' <summary>Tras editar: rondas (solo bloques por rondas) y descanso de cada bloque (los mayores de sus ejercicios) y minutos estimados del día.</summary>
    Private Shared Sub RefreshDayTotals(userId As Integer, dayId As Integer)
        Db.Execute(
            "UPDATE b SET Rounds = CASE WHEN b.BlockType IN (N'Fuerza', N'Calentamiento') THEN b.Rounds ELSE x.MaxSets END, RestSeconds = x.MaxRest FROM dbo.TrainingBlocks b " &
            "INNER JOIN (SELECT BlockId, MAX(Sets) AS MaxSets, MAX(RestSeconds) AS MaxRest FROM dbo.TrainingExercises GROUP BY BlockId) x ON x.BlockId = b.BlockId " &
            "WHERE b.TrainingDayId = @DayId",
            Db.Param("@DayId", dayId))
        Dim day = GetTrainingDay(userId, dayId)
        If day Is Nothing Then Return
        Db.Execute("UPDATE dbo.TrainingDays SET EstimatedMinutes = @Minutes WHERE TrainingDayId = @DayId",
                   Db.Param("@Minutes", WorkoutGenerator.EstimateMinutes(day)),
                   Db.Param("@DayId", dayId))
    End Sub

    ''' <summary>Datos del día (sin bloques) solo si pertenece al usuario.</summary>
    Private Shared Function GetDayHeader(userId As Integer, dayId As Integer) As TrainingDay
        Dim table = Db.Query(DaySelectSql & "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId",
                             Db.Param("@DayId", dayId),
                             Db.Param("@UserId", userId))
        Return If(table.Rows.Count = 0, Nothing, MapDay(table.Rows(0)))
    End Function

    ''' <summary>Día del plan del usuario en el que ya copió este entrenamiento del club, o 0.</summary>
    Public Shared Function GetClubWorkoutDayId(userId As Integer, clubWorkoutId As Integer) As Integer
        Return Db.Scalar(Of Integer)(
            "SELECT ISNULL(MIN(d.TrainingDayId), 0) FROM dbo.TrainingDays d JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND d.ClubWorkoutId = @ClubWorkoutId",
            Db.Param("@UserId", userId), Db.Param("@ClubWorkoutId", clubWorkoutId))
    End Function

    ''' <summary>
    ''' Copia un entrenamiento del club como un día más del plan del usuario en esa semana (si no tiene
    ''' plan, se crea uno solo con este día) y devuelve el TrainingDayId. Si ya lo había copiado, devuelve ese.
    ''' </summary>
    Public Shared Function AddClubWorkoutToPlan(userId As Integer, workout As ClubWorkout) As Integer
        If workout Is Nothing OrElse Not workout.IsActive Then Throw New ArgumentException("Ese entrenamiento del club no está disponible.")
        Dim existing = GetClubWorkoutDayId(userId, workout.ClubWorkoutId)
        If existing > 0 Then Return existing

        Dim blocks = ClubWorkoutService.BuildBlocks(workout)
        If blocks.Count = 0 Then Throw New InvalidOperationException("El entrenamiento del club no tiene ejercicios.")
        Dim weekStart = AppDates.GetMondayOfWeek(workout.WorkoutDate)

        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction(IsolationLevel.Serializable)
                Try
                    ' Otra petición simultánea del mismo usuario pudo copiarlo ya.
                    Using check As New SqlCommand(
                        "SELECT ISNULL(MIN(d.TrainingDayId), 0) FROM dbo.TrainingDays d WITH (UPDLOCK, HOLDLOCK) JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
                        "WHERE t.UserId = @UserId AND d.ClubWorkoutId = @ClubWorkoutId", connection, transaction)
                        check.Parameters.AddWithValue("@UserId", userId)
                        check.Parameters.AddWithValue("@ClubWorkoutId", workout.ClubWorkoutId)
                        Dim found = Convert.ToInt32(check.ExecuteScalar(), CultureInfo.InvariantCulture)
                        If found > 0 Then
                            transaction.Commit()
                            Return found
                        End If
                    End Using

                    Dim trainingId As Integer
                    Using find As New SqlCommand("SELECT ISNULL(MAX(TrainingId), 0) FROM dbo.Trainings WITH (UPDLOCK, HOLDLOCK) WHERE UserId = @UserId AND WeekStart = @WeekStart", connection, transaction)
                        find.Parameters.AddWithValue("@UserId", userId)
                        find.Parameters.AddWithValue("@WeekStart", weekStart)
                        trainingId = Convert.ToInt32(find.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using
                    If trainingId = 0 Then
                        Using insert As New SqlCommand(
                            "INSERT INTO dbo.Trainings (UserId, WeekStart, WeekEnd, Title, IncludeBoxing, TrainingDays, BoxingDays, TargetMinutes, EquipmentMask, EquipmentText, CreatedAt) " &
                            "VALUES (@UserId, @WeekStart, @WeekEnd, @Title, 0, 0, 0, 0, 0, N'', SYSDATETIME()); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                            insert.Parameters.AddWithValue("@UserId", userId)
                            insert.Parameters.AddWithValue("@WeekStart", weekStart)
                            insert.Parameters.AddWithValue("@WeekEnd", weekStart.AddDays(6))
                            insert.Parameters.AddWithValue("@Title", "Entrenamientos del club · " & AppDates.FormatWeekRange(weekStart))
                            trainingId = Convert.ToInt32(insert.ExecuteScalar(), CultureInfo.InvariantCulture)
                        End Using
                    End If

                    Dim dayIndex As Integer
                    Using maxIndex As New SqlCommand("SELECT ISNULL(MAX(DayIndex), 6) FROM dbo.TrainingDays WHERE TrainingId = @TrainingId", connection, transaction)
                        maxIndex.Parameters.AddWithValue("@TrainingId", trainingId)
                        ' Los días del plan usan 0-6; los del club van a continuación (la fecha real está en TrainingDate).
                        dayIndex = Math.Max(7, Convert.ToInt32(maxIndex.ExecuteScalar(), CultureInfo.InvariantCulture) + 1)
                    End Using

                    Dim day As New TrainingDay With {
                        .DayIndex = dayIndex,
                        .TrainingDate = workout.WorkoutDate.Date,
                        .Title = "Del club: " & workout.Title,
                        .Focus = If(String.IsNullOrWhiteSpace(workout.Description), "Entrenamiento propuesto por el club", workout.Description),
                        .IsRestDay = False,
                        .EstimatedMinutes = ClubWorkoutService.EstimateMinutes(blocks),
                        .Participants = 1,
                        .ClubWorkoutId = workout.ClubWorkoutId
                    }
                    If day.Title.Length > 120 Then day.Title = day.Title.Substring(0, 120)
                    If day.Focus.Length > 120 Then day.Focus = day.Focus.Substring(0, 120)
                    Dim dayId = InsertDay(connection, transaction, trainingId, day)
                    For Each block In blocks
                        Dim blockId = InsertBlock(connection, transaction, dayId, block)
                        For Each exercise In block.Exercises
                            InsertExercise(connection, transaction, blockId, exercise)
                        Next
                    Next
                    transaction.Commit()
                    Return dayId
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    ' ---------------------------------------------------------------- Añadir un entrenamiento suelto (calendario)

    Public Shared ReadOnly AllowedAddMinutes As Integer() = WorkoutGenerator.DurationOptions

    ''' <summary>
    ''' Genera un entrenamiento del tipo elegido y lo añade al plan de esa semana (lo crea si no hay plan).
    ''' Si ese día era de descanso del plan, el descanso pasa a ser el entrenamiento. Solo en días sin
    ''' entrenamiento y a ±MoveRangeDays de hoy. Devuelve el error o "" (y el id del día en dayId).
    ''' </summary>
    Public Shared Function AddCustomDay(userId As Integer, dateValue As Date, sessionType As String, minutes As Integer, equipmentMask As Integer, ByRef dayId As Integer) As String
        dayId = 0
        Dim target = dateValue.Date
        If Math.Abs((target - Date.Today).TotalDays) > MoveRangeDays Then Return "Elige una fecha de los próximos dos meses (o de los dos últimos)."
        If Not AllowedAddMinutes.Contains(minutes) Then Return "Elige una duración de la lista."
        ' Solo material activo.
        Dim activeMask = EquipmentInfo.Active().Aggregate(0, Function(acc, e) acc Or e.Mask)
        Dim mask = equipmentMask And activeMask

        If CountWorkoutsOn(userId, target) > 0 Then Return "Ese día ya tiene un entrenamiento."
        Dim day = WorkoutGenerator.GenerateSingleDay(target, sessionType, mask, minutes, GetExercisesForEquipment(mask))
        If day Is Nothing Then Return "Elige un tipo de entrenamiento de la lista."
        If day.Blocks.Where(Function(b) Not String.Equals(b.BlockType, "Calentamiento", StringComparison.OrdinalIgnoreCase)).Sum(Function(b) b.Exercises.Count) = 0 Then
            Return "No hay ejercicios de ese tipo con el material elegido. Prueba con otro tipo o añade material."
        End If
        day.TrainingDate = target
        day.Participants = 1
        day.ClubWorkoutId = Nothing
        Return AddDayToWeek(userId, target, day, minutes, mask, dayId)
    End Function

    ''' <summary>Nombre de un entrenamiento creado desde cero mientras no se cambia.</summary>
    Public Const EmptyDayTitle As String = "Mi entrenamiento"

    ''' <summary>
    ''' Entrenamiento vacío en un día libre (0.160): solo se elige el material; los bloques se añaden en Day.aspx.
    ''' Mismas reglas de fecha que AddCustomDay. Devuelve el error o "" (y el id del día en dayId).
    ''' </summary>
    Public Shared Function AddEmptyDay(userId As Integer, dateValue As Date, equipmentMask As Integer, ByRef dayId As Integer) As String
        Dim activeMask = EquipmentInfo.Active().Aggregate(0, Function(acc, e) acc Or e.Mask)
        Return AddPreparedDay(userId, dateValue, New TrainingDay With {.Title = EmptyDayTitle, .Focus = "Creado por ti", .Participants = 1}, equipmentMask And activeMask, dayId)
    End Function

    ''' <summary>Pone un día ya montado (vacío o de favoritos, 0.161) en una fecha libre, a ±MoveRangeDays de hoy. Devuelve el error o "".</summary>
    Friend Shared Function AddPreparedDay(userId As Integer, dateValue As Date, day As TrainingDay, mask As Integer, ByRef dayId As Integer) As String
        dayId = 0
        Dim target = dateValue.Date
        If Math.Abs((target - Date.Today).TotalDays) > MoveRangeDays Then Return "Elige una fecha de los próximos dos meses (o de los dos últimos)."
        If CountWorkoutsOn(userId, target) > 0 Then Return "Ese día ya tiene un entrenamiento."
        day.TrainingDate = target
        day.EstimatedMinutes = WorkoutGenerator.EstimateMinutes(day)
        Return AddDayToWeek(userId, target, day, Math.Max(1, day.EstimatedMinutes), mask, dayId)
    End Function

    ''' <summary>Cambia el nombre de un entrenamiento del usuario sin hacer (0.160). Devuelve el error o "".</summary>
    Public Shared Function RenameDay(userId As Integer, dayId As Integer, title As String) As String
        Dim clean = If(title, "").Trim()
        If clean.Length = 0 Then Return "Escribe un nombre para el entrenamiento."
        If clean.Length > 120 Then Return "El nombre puede tener como mucho 120 caracteres."
        Dim day = GetTrainingDay(userId, dayId)
        If day Is Nothing Then Return "No se ha encontrado ese entrenamiento."
        Dim changed = Db.Execute(
            "UPDATE d SET Title = @Title FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId AND d.IsRestDay = 0 " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed')",
            Db.Param("@Title", clean), Db.Param("@DayId", dayId), Db.Param("@UserId", userId))
        If changed = 0 Then Return "No se puede editar este entrenamiento."
        FavoriteDayService.UpdateMatching(userId, day, clean)
        Return ""
    End Function

    ''' <summary>
    ''' Copia un entrenamiento del usuario (hecho o no; con sus bloques, ejercicios, series y descansos) a otra
    ''' fecha (0.102). Igual que AddCustomDay: va al plan de esa semana (lo crea si no hay), convierte el descanso
    ''' de ese día si lo había y no se puede si ese día ya tiene un entrenamiento. La copia queda sin hacer y no
    ''' es del club. Devuelve el error o "" (y el id del día nuevo en newDayId).
    ''' </summary>
    Public Shared Function CopyDay(userId As Integer, dayId As Integer, dateValue As Date, ByRef newDayId As Integer) As String
        newDayId = 0
        Dim day = GetTrainingDay(userId, dayId)
        If day Is Nothing Then Return "No se ha encontrado ese entrenamiento."
        If day.IsRestDay OrElse day.Blocks.Count = 0 Then Return "Los días de descanso no se copian."
        Dim target = dateValue.Date
        If Math.Abs((target - Date.Today).TotalDays) > MoveRangeDays Then Return "Elige una fecha de los próximos dos meses (o de los dos últimos)."
        If target = day.TrainingDate.Date Then Return "Elige otro día: este ya tiene este entrenamiento."
        If CountWorkoutsOn(userId, target) > 0 Then Return "Ese día ya tiene un entrenamiento. Elige otro o mueve antes el que hay."
        Dim mask = GetDayEquipmentMask(userId, dayId)
        day.TrainingDate = target
        day.IsSuspended = False
        day.ClubWorkoutId = Nothing
        Return AddDayToWeek(userId, target, day, Math.Max(1, day.EstimatedMinutes), mask, newDayId)
    End Function

    ''' <summary>
    ''' Guarda un día completo (con bloques y ejercicios) en el plan del usuario de esa semana (lo crea si no hay):
    ''' en su descanso de esa fecha si lo hay (mismo DayIndex) o como día añadido (DayIndex ≥ 7). Comprueba dentro
    ''' de la transacción que esa fecha sigue sin entrenamiento.
    ''' </summary>
    Private Shared Function AddDayToWeek(userId As Integer, target As Date, day As TrainingDay, minutes As Integer, mask As Integer, ByRef dayId As Integer) As String
        dayId = 0
        Dim weekStart = AppDates.GetMondayOfWeek(target)
        day.DayEquipmentMask = mask ' El plan de esa semana puede tener otro material (0.160).

        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction(IsolationLevel.Serializable)
                Try
                    ' Otra petición simultánea pudo llenar ese día.
                    Using check As New SqlCommand(
                        "SELECT COUNT(*) FROM dbo.TrainingDays d WITH (UPDLOCK, HOLDLOCK) JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
                        "WHERE t.UserId = @UserId AND d.TrainingDate = @Date AND d.IsRestDay = 0", connection, transaction)
                        check.Parameters.AddWithValue("@UserId", userId)
                        check.Parameters.Add("@Date", SqlDbType.Date).Value = target
                        If Convert.ToInt32(check.ExecuteScalar(), CultureInfo.InvariantCulture) > 0 Then
                            transaction.Rollback()
                            Return "Ese día ya tiene un entrenamiento."
                        End If
                    End Using

                    Dim trainingId As Integer
                    Using find As New SqlCommand("SELECT ISNULL(MAX(TrainingId), 0) FROM dbo.Trainings WITH (UPDLOCK, HOLDLOCK) WHERE UserId = @UserId AND WeekStart = @WeekStart", connection, transaction)
                        find.Parameters.AddWithValue("@UserId", userId)
                        find.Parameters.AddWithValue("@WeekStart", weekStart)
                        trainingId = Convert.ToInt32(find.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using
                    If trainingId = 0 Then
                        Using insert As New SqlCommand(
                            "INSERT INTO dbo.Trainings (UserId, WeekStart, WeekEnd, Title, IncludeBoxing, TrainingDays, BoxingDays, TargetMinutes, EquipmentMask, EquipmentText, CreatedAt) " &
                            "VALUES (@UserId, @WeekStart, @WeekEnd, @Title, @IncludeBoxing, 1, @BoxingDays, @Minutes, @Mask, @MaskText, SYSDATETIME()); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                            insert.Parameters.AddWithValue("@UserId", userId)
                            insert.Parameters.AddWithValue("@WeekStart", weekStart)
                            insert.Parameters.AddWithValue("@WeekEnd", weekStart.AddDays(6))
                            insert.Parameters.AddWithValue("@Title", "Entrenamientos añadidos · " & AppDates.FormatWeekRange(weekStart))
                            insert.Parameters.AddWithValue("@IncludeBoxing", day.IncludeBoxing)
                            insert.Parameters.AddWithValue("@BoxingDays", If(day.IncludeBoxing, 1, 0))
                            insert.Parameters.AddWithValue("@Minutes", minutes)
                            insert.Parameters.AddWithValue("@Mask", mask)
                            insert.Parameters.AddWithValue("@MaskText", EquipmentInfo.Text(mask))
                            trainingId = Convert.ToInt32(insert.ExecuteScalar(), CultureInfo.InvariantCulture)
                        End Using
                    End If

                    ' ¿Era un día de descanso de ese plan? Entonces se convierte (mismo DayIndex).
                    Dim restDayId As Integer
                    Using rest As New SqlCommand(
                        "SELECT ISNULL(MIN(d.TrainingDayId), 0) FROM dbo.TrainingDays d WHERE d.TrainingId = @TrainingId AND d.TrainingDate = @Date AND d.IsRestDay = 1 " &
                        "AND NOT EXISTS (SELECT 1 FROM dbo.TrainingBlocks b WHERE b.TrainingDayId = d.TrainingDayId)", connection, transaction)
                        rest.Parameters.AddWithValue("@TrainingId", trainingId)
                        rest.Parameters.Add("@Date", SqlDbType.Date).Value = target
                        restDayId = Convert.ToInt32(rest.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using

                    day.Title = If(day.Title, "")
                    day.Focus = If(day.Focus, "")
                    If day.Title.Length > 120 Then day.Title = day.Title.Substring(0, 120)
                    If day.Focus.Length > 120 Then day.Focus = day.Focus.Substring(0, 120)
                    If restDayId > 0 Then
                        Using update As New SqlCommand(
                            "UPDATE dbo.TrainingDays SET Title = @Title, Focus = @Focus, IsRestDay = 0, IsSuspended = 0, EstimatedMinutes = @Minutes, Participants = @Participants, PairEquipmentMask = @PairMask, StartRestSeconds = @StartRest, EquipmentMask = @DayMask, ClubWorkoutId = NULL WHERE TrainingDayId = @Id", connection, transaction)
                            update.Parameters.AddWithValue("@Title", day.Title)
                            update.Parameters.AddWithValue("@Focus", day.Focus)
                            update.Parameters.AddWithValue("@Minutes", Math.Max(0, day.EstimatedMinutes))
                            update.Parameters.AddWithValue("@Participants", Math.Max(1, Math.Min(99, day.Participants)))
                            update.Parameters.AddWithValue("@PairMask", If(day.PairEquipmentMask.HasValue, CObj(day.PairEquipmentMask.Value), DBNull.Value))
                            update.Parameters.AddWithValue("@StartRest", WorkoutGenerator.ClampBlockRest(day.StartRestSeconds))
                            update.Parameters.AddWithValue("@DayMask", mask)
                            update.Parameters.AddWithValue("@Id", restDayId)
                            update.ExecuteNonQuery()
                        End Using
                        dayId = restDayId
                    Else
                        Using maxIndex As New SqlCommand("SELECT ISNULL(MAX(DayIndex), 6) FROM dbo.TrainingDays WHERE TrainingId = @TrainingId", connection, transaction)
                            maxIndex.Parameters.AddWithValue("@TrainingId", trainingId)
                            ' Los días del plan usan 0-6; los añadidos van a continuación (la fecha real está en TrainingDate).
                            day.DayIndex = Math.Max(7, Convert.ToInt32(maxIndex.ExecuteScalar(), CultureInfo.InvariantCulture) + 1)
                        End Using
                        dayId = InsertDay(connection, transaction, trainingId, day)
                    End If

                    For Each block In day.Blocks
                        Dim blockId = InsertBlock(connection, transaction, dayId, block)
                        For Each exercise In block.Exercises
                            InsertExercise(connection, transaction, blockId, exercise)
                        Next
                    Next
                    transaction.Commit()
                    Return ""
                Catch
                    transaction.Rollback()
                    dayId = 0
                    Throw
                End Try
            End Using
        End Using
    End Function

    Private Shared Function CountWorkoutsOn(userId As Integer, dateValue As Date) As Integer
        Return Db.Scalar(Of Integer)(
            "SELECT COUNT(*) FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND d.TrainingDate = @Date AND d.IsRestDay = 0",
            Db.Param("@UserId", userId), New SqlParameter("@Date", SqlDbType.Date) With {.Value = dateValue.Date})
    End Function

    Private Shared Function UserOwnsDay(userId As Integer, dayId As Integer) As Boolean
        Return Db.Scalar(Of Integer)(
            "SELECT COUNT(*) FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId",
            Db.Param("@DayId", dayId),
            Db.Param("@UserId", userId)) > 0
    End Function

    Public Shared Function SaveWorkoutSession(userId As Integer,
                                              dayId As Integer,
                                              startedAtIso As String,
                                              durationSeconds As Integer,
                                              totalSets As Integer,
                                              exercisesCompleted As Integer) As Integer
        If Not UserOwnsDay(userId, dayId) Then Throw New ArgumentException("El día de entrenamiento no existe.")

        Dim startedAt = ParseClientDate(startedAtIso)
        Dim now = Date.Now
        If startedAt > now OrElse startedAt < now.AddDays(-2) Then startedAt = now
        Dim safeDuration = Math.Max(0, Math.Min(86400, durationSeconds))
        Dim safeSets = Math.Max(0, Math.Min(2000, totalSets))
        Dim safeExercises = Math.Max(0, Math.Min(200, exercisesCompleted))
        Dim participants = Math.Max(1, Db.Scalar(Of Integer)(
            "SELECT ISNULL(Participants, 1) FROM dbo.TrainingDays WHERE TrainingDayId = @DayId",
            Db.Param("@DayId", dayId)))

        ' Evita duplicados si la misma sesión llega dos veces (reintento, envío pendiente sin conexión).
        ' Se compara con margen de unos milisegundos: datetime y datetime2 no guardan la misma precisión.
        Dim existing = Db.Scalar(Of Integer)(
            "SELECT ISNULL(MAX(SessionId), 0) FROM dbo.WorkoutSessions " &
            "WHERE TrainingDayId = @DayId AND Status = N'Completed' " &
            "AND StartedAt BETWEEN DATEADD(MILLISECOND, -5, @StartedAt) AND DATEADD(MILLISECOND, 5, @StartedAt)",
            Db.Param("@DayId", dayId),
            New SqlParameter("@StartedAt", SqlDbType.DateTime2) With {.Value = startedAt})
        If existing > 0 Then Return existing

        Return Db.Scalar(Of Integer)(
            "INSERT INTO dbo.WorkoutSessions (TrainingDayId, StartedAt, CompletedAt, DurationSeconds, TotalSets, ExercisesCompleted, Participants, Status) " &
            "VALUES (@DayId, @StartedAt, @CompletedAt, @DurationSeconds, @TotalSets, @ExercisesCompleted, @Participants, N'Completed'); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);",
            Db.Param("@DayId", dayId),
            New SqlParameter("@StartedAt", SqlDbType.DateTime2) With {.Value = startedAt},
            Db.Param("@CompletedAt", now),
            Db.Param("@DurationSeconds", safeDuration),
            Db.Param("@TotalSets", safeSets),
            Db.Param("@ExercisesCompleted", safeExercises),
            Db.Param("@Participants", participants))
    End Function

    ''' <summary>Días que se puede reanudar un entrenamiento desde que se cerró (0.137).</summary>
    Public Const ResumeDays As Integer = 7

    ''' <summary>
    ''' Última sesión de un día del usuario si se puede reanudar (0.137): cerrada hace como mucho ResumeDays días y
    ''' con menos series de las que tiene el entrenamiento. Nothing si no la hay.
    ''' </summary>
    Public Shared Function GetResumableSession(userId As Integer, day As TrainingDay) As SessionSummary
        If day Is Nothing OrElse day.IsRestDay OrElse Not day.IsCompleted Then Return Nothing
        Dim table = Db.Query(
            "SELECT TOP (1) s.SessionId, s.TotalSets, s.ExercisesCompleted, s.DurationSeconds, s.CompletedAt FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE s.TrainingDayId = @DayId AND t.UserId = @UserId AND s.Status = N'Completed' ORDER BY s.CompletedAt DESC, s.SessionId DESC",
            Db.Param("@DayId", day.TrainingDayId), Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then Return Nothing
        Dim row = table.Rows(0)
        Dim planned = day.Blocks.Sum(Function(b) b.TotalSets)
        If Db.IntValue(row, "TotalSets") >= planned OrElse Db.DateValue(row, "CompletedAt") < Date.Now.AddDays(-ResumeDays) Then Return Nothing
        Return New SessionSummary With {
            .SessionId = Db.IntValue(row, "SessionId"),
            .TotalSets = Db.IntValue(row, "TotalSets"),
            .ExercisesCompleted = Db.IntValue(row, "ExercisesCompleted"),
            .DurationSeconds = Db.IntValue(row, "DurationSeconds"),
            .CompletedAt = Db.DateValue(row, "CompletedAt")
        }
    End Function

    ''' <summary>
    ''' Guarda lo hecho al reanudar en la misma sesión (0.137). Los valores son los totales (lo de antes más lo
    ''' nuevo) y nunca bajan, así que un reintento no suma dos veces. La hora de fin solo cambia si se reanuda el
    ''' mismo día, para que la sesión no salte de fecha en el historial.
    ''' </summary>
    Public Shared Sub UpdateResumedSession(userId As Integer, dayId As Integer, sessionId As Integer, durationSeconds As Integer, totalSets As Integer, exercisesCompleted As Integer)
        ' Dos días de margen sobre ResumeDays: puede llegar tarde si se hizo sin conexión.
        Dim updated = Db.Execute(
            "UPDATE s SET DurationSeconds = CASE WHEN @Duration > s.DurationSeconds THEN @Duration ELSE s.DurationSeconds END, " &
            "TotalSets = CASE WHEN @Sets > s.TotalSets THEN @Sets ELSE s.TotalSets END, " &
            "ExercisesCompleted = CASE WHEN @Exercises > s.ExercisesCompleted THEN @Exercises ELSE s.ExercisesCompleted END, " &
            "CompletedAt = CASE WHEN CAST(s.CompletedAt AS DATE) = CAST(@Now AS DATE) THEN @Now ELSE s.CompletedAt END " &
            "FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE s.SessionId = @SessionId AND s.TrainingDayId = @DayId AND t.UserId = @UserId AND s.Status = N'Completed' AND s.CompletedAt >= @Oldest",
            Db.Param("@Duration", Math.Max(0, Math.Min(86400, durationSeconds))),
            Db.Param("@Sets", Math.Max(0, Math.Min(2000, totalSets))),
            Db.Param("@Exercises", Math.Max(0, Math.Min(200, exercisesCompleted))),
            Db.Param("@Now", Date.Now),
            Db.Param("@Oldest", Date.Now.AddDays(-ResumeDays - 2)),
            Db.Param("@SessionId", sessionId), Db.Param("@DayId", dayId), Db.Param("@UserId", userId))
        If updated = 0 Then Throw New ArgumentException("Ese entrenamiento ya no se puede reanudar.")
    End Sub

    ''' <summary>
    ''' Individual o en pareja (0.151), con el material del que hay para los dos (bits de dbo.Equipment). Al volver a
    ''' individual se conserva esa elección. Recalcula los minutos del día (por turnos se tarda más).
    ''' </summary>
    Public Shared Function SetPair(userId As Integer, dayId As Integer, pair As Boolean, forBothMask As Integer) As String
        Dim known = EquipmentInfo.All().Aggregate(0, Function(total, item) total Or item.Mask)
        Dim updated = Db.Execute(
            "UPDATE d SET d.Participants = @Participants, d.PairEquipmentMask = CASE WHEN @Participants = 2 THEN @Mask ELSE d.PairEquipmentMask END " &
            "FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId AND d.IsRestDay = 0",
            Db.Param("@Participants", If(pair, 2, 1)),
            Db.Param("@Mask", forBothMask And known),
            Db.Param("@DayId", dayId),
            Db.Param("@UserId", userId))
        If updated = 0 Then Return "No se ha encontrado ese entrenamiento."
        RefreshDayTotals(userId, dayId)
        Return ""
    End Function

    ''' <summary>Material para los dos que el usuario eligió en su último entrenamiento en pareja (0 = ninguno).</summary>
    Public Shared Function GetLastPairMask(userId As Integer) As Integer
        Return Db.Scalar(Of Integer)(
            "SELECT ISNULL((SELECT TOP (1) d.PairEquipmentMask FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND d.PairEquipmentMask IS NOT NULL ORDER BY d.TrainingDate DESC, d.TrainingDayId DESC), 0)",
            Db.Param("@UserId", userId))
    End Function

    ''' <summary>Cambia un ejercicio de un día en pareja, sin hacer, entre Synchro e I go, you go (0.151).</summary>
    Public Shared Function SetPairMode(userId As Integer, trainingExerciseId As Integer, mode As Integer) As String
        If mode <> PairWorkout.Synchro AndAlso mode <> PairWorkout.IGoYouGo Then Return "Ese modo no existe."
        Dim problem As String = ""
        Dim context = GetEditableExercise(userId, trainingExerciseId, problem)
        If context Is Nothing Then Return problem
        Dim day = GetTrainingDay(userId, context.DayId)
        Dim exercise = day.Blocks.SelectMany(Function(b) b.Exercises).First(Function(e) e.TrainingExerciseId = trainingExerciseId)
        If Not exercise.IsPairExercise Then Return "Este entrenamiento es individual."
        If exercise.PairSharesGear Then Return "No hay material para los dos: este ejercicio va por turnos."
        If exercise.IsTimed Then Return "Los ejercicios por tiempo van siempre a la vez (Synchro)."
        Db.Execute("UPDATE dbo.TrainingExercises SET PairMode = @Mode WHERE TrainingExerciseId = @Id",
                   Db.Param("@Mode", mode), Db.Param("@Id", trainingExerciseId))
        RefreshDayTotals(userId, context.DayId)
        Return ""
    End Function

    Private Shared Function InsertDay(connection As SqlConnection, transaction As SqlTransaction, trainingId As Integer, day As TrainingDay) As Integer
        Using command As New SqlCommand(
            "INSERT INTO dbo.TrainingDays (TrainingId, DayIndex, TrainingDate, Title, Focus, IsRestDay, EstimatedMinutes, Participants, PairEquipmentMask, StartRestSeconds, EquipmentMask, ClubWorkoutId) " &
            "VALUES (@TrainingId, @DayIndex, @TrainingDate, @Title, @Focus, @IsRestDay, @EstimatedMinutes, @Participants, @PairMask, @StartRest, @DayMask, @ClubWorkoutId); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
            command.Parameters.AddWithValue("@TrainingId", trainingId)
            command.Parameters.AddWithValue("@DayIndex", day.DayIndex)
            command.Parameters.AddWithValue("@TrainingDate", day.TrainingDate.Date)
            command.Parameters.AddWithValue("@Title", If(day.Title, ""))
            command.Parameters.AddWithValue("@Focus", If(day.Focus, ""))
            command.Parameters.AddWithValue("@IsRestDay", day.IsRestDay)
            command.Parameters.AddWithValue("@EstimatedMinutes", Math.Max(0, day.EstimatedMinutes))
            command.Parameters.AddWithValue("@Participants", Math.Max(1, Math.Min(99, day.Participants)))
            command.Parameters.AddWithValue("@PairMask", If(day.PairEquipmentMask.HasValue, CObj(day.PairEquipmentMask.Value), DBNull.Value))
            command.Parameters.AddWithValue("@StartRest", WorkoutGenerator.ClampBlockRest(day.StartRestSeconds))
            command.Parameters.AddWithValue("@DayMask", If(day.DayEquipmentMask.HasValue, CObj(day.DayEquipmentMask.Value), DBNull.Value))
            command.Parameters.AddWithValue("@ClubWorkoutId", If(day.ClubWorkoutId.HasValue, CObj(day.ClubWorkoutId.Value), DBNull.Value))
            Return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
        End Using
    End Function

    Private Shared Function InsertBlock(connection As SqlConnection, transaction As SqlTransaction, dayId As Integer, block As TrainingBlock) As Integer
        Using command As New SqlCommand(
            "INSERT INTO dbo.TrainingBlocks (TrainingDayId, BlockOrder, Title, BlockType, Rounds, RestSeconds, RestAfterSeconds, EquipmentMask, PrepMessage, Notes) " &
            "VALUES (@TrainingDayId, @BlockOrder, @Title, @BlockType, @Rounds, @RestSeconds, @RestAfterSeconds, @EquipmentMask, @PrepMessage, @Notes); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
            command.Parameters.AddWithValue("@TrainingDayId", dayId)
            command.Parameters.AddWithValue("@BlockOrder", block.BlockOrder)
            command.Parameters.AddWithValue("@Title", If(block.Title, ""))
            command.Parameters.AddWithValue("@BlockType", If(block.BlockType, ""))
            command.Parameters.AddWithValue("@Rounds", Math.Max(1, block.Rounds))
            command.Parameters.AddWithValue("@RestSeconds", WorkoutGenerator.ClampRest(block.RestSeconds))
            command.Parameters.AddWithValue("@RestAfterSeconds", WorkoutGenerator.ClampBlockRest(block.RestAfterSeconds))
            command.Parameters.AddWithValue("@EquipmentMask", If(block.EquipmentMask.HasValue, CObj(block.EquipmentMask.Value), DBNull.Value))
            command.Parameters.Add(PrepMessageParam(block))
            command.Parameters.AddWithValue("@Notes", If(block.Notes, CObj(DBNull.Value)))
            Return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
        End Using
    End Function

    Private Shared Function InsertExercise(connection As SqlConnection, transaction As SqlTransaction, blockId As Integer, exercise As TrainingExercise) As Integer
        Using command As New SqlCommand(
            "INSERT INTO dbo.TrainingExercises (BlockId, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, TimeCapSeconds, Instructions, EquipmentText, PairMode) " &
            "VALUES (@BlockId, @ExerciseOrder, @ExerciseId, @Name, @MetricType, @Sets, @Reps, @Seconds, @RestSeconds, @TimeCap, @Instructions, @EquipmentText, @PairMode); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
            command.Parameters.AddWithValue("@BlockId", blockId)
            command.Parameters.AddWithValue("@ExerciseOrder", exercise.ExerciseOrder)
            command.Parameters.AddWithValue("@ExerciseId", If(exercise.ExerciseId.HasValue, CObj(exercise.ExerciseId.Value), CObj(DBNull.Value)))
            command.Parameters.AddWithValue("@Name", If(exercise.Name, ""))
            command.Parameters.AddWithValue("@MetricType", If(exercise.MetricType, "reps"))
            command.Parameters.AddWithValue("@Sets", Math.Max(1, exercise.Sets))
            command.Parameters.AddWithValue("@Reps", If(exercise.Reps.HasValue, CObj(exercise.Reps.Value), CObj(DBNull.Value)))
            command.Parameters.AddWithValue("@Seconds", If(exercise.Seconds.HasValue, CObj(exercise.Seconds.Value), CObj(DBNull.Value)))
            command.Parameters.AddWithValue("@RestSeconds", WorkoutGenerator.ClampRest(exercise.RestSeconds))
            command.Parameters.Add(Db.Param("@TimeCap", If(exercise.HasTimeCap, WorkoutGenerator.ClampTimeCap(exercise.TimeCapSeconds), CType(Nothing, Integer?))))
            command.Parameters.AddWithValue("@Instructions", If(exercise.Instructions, ""))
            command.Parameters.AddWithValue("@EquipmentText", If(exercise.EquipmentText, ""))
            command.Parameters.AddWithValue("@PairMode", If(exercise.PairChoice.HasValue, CObj(exercise.PairChoice.Value), DBNull.Value))
            Return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
        End Using
    End Function

    Private Shared Sub LoadDays(training As Training)
        training.Days.Clear()
        Dim table = Db.Query(DaySelectSql & "WHERE d.TrainingId = @TrainingId ORDER BY d.TrainingDate, d.DayIndex", Db.Param("@TrainingId", training.TrainingId))
        For Each row As DataRow In table.Rows
            training.Days.Add(MapDay(row))
        Next
    End Sub

    Private Shared Function LoadExercises(blockId As Integer) As List(Of TrainingExercise)
        Dim table = Db.Query(
            "SELECT te.TrainingExerciseId, te.BlockId, te.ExerciseOrder, te.ExerciseId, te.Name, te.MetricType, te.Sets, te.Reps, te.Seconds, te.RestSeconds, te.TimeCapSeconds, " &
            "te.Instructions, te.EquipmentText, te.PairMode, e.MediaUrl, e.SeedKey " &
            "FROM dbo.TrainingExercises te LEFT JOIN dbo.Exercises e ON e.ExerciseId = te.ExerciseId " &
            "WHERE te.BlockId = @BlockId ORDER BY te.ExerciseOrder",
            Db.Param("@BlockId", blockId))

        Dim result As New List(Of TrainingExercise)
        For Each row As DataRow In table.Rows
            result.Add(MapExercise(row))
        Next
        Return result
    End Function

    Public Shared Function CalculateStreak(userId As Integer) As Integer
        Dim table = Db.Query(
            "SELECT DISTINCT CAST(s.CompletedAt AS DATE) AS SessionDay FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.Status = N'Completed' ORDER BY SessionDay DESC",
            Db.Param("@UserId", userId))
        Dim days As New HashSet(Of Date)
        For Each row As DataRow In table.Rows
            days.Add(DateValue(row))
        Next

        Dim cursor = Date.Today
        If Not days.Contains(cursor) Then cursor = cursor.AddDays(-1)
        Dim streak = 0
        While days.Contains(cursor)
            streak += 1
            cursor = cursor.AddDays(-1)
        End While
        Return streak
    End Function

    Private Shared Function DateValue(row As DataRow) As Date
        Return Convert.ToDateTime(row("SessionDay"), CultureInfo.InvariantCulture).Date
    End Function

    Private Shared Function ParseClientDate(value As String) As DateTime
        If String.IsNullOrWhiteSpace(value) Then Return Date.Now
        Dim parsed As DateTime
        If DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, parsed) Then
            If parsed.Kind = DateTimeKind.Utc Then Return parsed.ToLocalTime()
            Return parsed
        End If
        Return Date.Now
    End Function

    Private Shared Function MapCatalog(row As DataRow) As ExerciseCatalogItem
        Return New ExerciseCatalogItem With {
            .ExerciseId = Db.IntValue(row, "ExerciseId"),
            .Name = Db.StringValue(row, "Name"),
            .Description = Db.StringValue(row, "Description"),
            .Category = Db.StringValue(row, "Category"),
            .FocusArea = Db.StringValue(row, "FocusArea"),
            .EquipmentMask = Db.IntValue(row, "EquipmentMask"),
            .MetricType = Db.StringValue(row, "MetricType", "reps"),
            .DefaultSets = Db.IntValue(row, "DefaultSets", 3),
            .DefaultReps = Db.NullableInt(row, "DefaultReps"),
            .DefaultSeconds = Db.NullableInt(row, "DefaultSeconds"),
            .DefaultRestSeconds = Db.IntValue(row, "DefaultRestSeconds", 60),
            .IsWarmup = Db.BoolValue(row, "IsWarmup"),
            .IsBoxing = Db.BoolValue(row, "IsBoxing"),
            .Difficulty = Db.IntValue(row, "Difficulty", 2),
            .Instructions = Db.StringValue(row, "Instructions"),
            .IsActive = Db.BoolValue(row, "IsActive", True),
            .SeedKey = If(row.Table.Columns.Contains("SeedKey"), Db.StringValue(row, "SeedKey"), Nothing)
        }
    End Function

    Private Shared Function MapTraining(row As DataRow) As Training
        Return New Training With {
            .TrainingId = Db.IntValue(row, "TrainingId"),
            .WeekStart = Db.DateValue(row, "WeekStart"),
            .WeekEnd = Db.DateValue(row, "WeekEnd", Db.DateValue(row, "WeekStart").AddDays(6)),
            .Title = Db.StringValue(row, "Title"),
            .IncludeBoxing = Db.BoolValue(row, "IncludeBoxing"),
            .TrainingDays = Db.IntValue(row, "TrainingDays"),
            .BoxingDays = Db.IntValue(row, "BoxingDays"),
            .TargetMinutes = Db.IntValue(row, "TargetMinutes"),
            .EquipmentMask = Db.IntValue(row, "EquipmentMask"),
            .EquipmentText = Db.StringValue(row, "EquipmentText"),
            .CreatedAt = Db.DateValue(row, "CreatedAt"),
            .TotalCompletedSessions = Db.IntValue(row, "TotalCompletedSessions")
        }
    End Function

    Private Shared Function MapDay(row As DataRow) As TrainingDay
        Return New TrainingDay With {
            .TrainingDayId = Db.IntValue(row, "TrainingDayId"),
            .TrainingId = Db.IntValue(row, "TrainingId"),
            .DayIndex = Db.IntValue(row, "DayIndex"),
            .TrainingDate = Db.DateValue(row, "TrainingDate"),
            .Title = Db.StringValue(row, "Title"),
            .Focus = Db.StringValue(row, "Focus"),
            .IsRestDay = Db.BoolValue(row, "IsRestDay"),
            .IsSuspended = Db.BoolValue(row, "IsSuspended"),
            .EstimatedMinutes = Db.IntValue(row, "EstimatedMinutes"),
            .Participants = Db.IntValue(row, "Participants", 1),
            .PairEquipmentMask = Db.NullableInt(row, "PairEquipmentMask"),
            .StartRestSeconds = WorkoutGenerator.ClampBlockRest(Db.IntValue(row, "StartRestSeconds", WorkoutGenerator.DefaultStartRestSeconds)),
            .WeekStart = Db.DateValue(row, "WeekStart"),
            .DayEquipmentMask = Db.NullableInt(row, "DayEquipmentMask"),
            .EquipmentText = If(Db.NullableInt(row, "DayEquipmentMask").HasValue, EquipmentInfo.Text(Db.IntValue(row, "DayEquipmentMask")), Db.StringValue(row, "EquipmentText")),
            .IncludeBoxing = Db.BoolValue(row, "IncludeBoxing"),
            .BlockCount = Db.IntValue(row, "BlockCount"),
            .ExerciseCount = Db.IntValue(row, "ExerciseCount"),
            .CompletedSessionCount = Db.IntValue(row, "CompletedSessionCount"),
            .LastCompletedAt = Db.NullableDate(row, "LastCompletedAt"),
            .LastDurationSeconds = Db.IntValue(row, "LastDurationSeconds"),
            .ClubWorkoutId = Db.NullableInt(row, "ClubWorkoutId")
        }
    End Function

    Private Shared Function MapBlock(row As DataRow) As TrainingBlock
        Return New TrainingBlock With {
            .BlockId = Db.IntValue(row, "BlockId"),
            .TrainingDayId = Db.IntValue(row, "TrainingDayId"),
            .BlockOrder = Db.IntValue(row, "BlockOrder"),
            .Title = Db.StringValue(row, "Title"),
            .BlockType = Db.StringValue(row, "BlockType"),
            .Rounds = Db.IntValue(row, "Rounds", 1),
            .RestSeconds = WorkoutGenerator.ClampRest(Db.IntValue(row, "RestSeconds")),
            .RestAfterSeconds = WorkoutGenerator.ClampBlockRest(Db.IntValue(row, "RestAfterSeconds", WorkoutGenerator.DefaultBlockRestSeconds)),
            .EquipmentMask = Db.NullableInt(row, "EquipmentMask"),
            .PrepMessage = Db.StringValue(row, "PrepMessage"),
            .Notes = Db.StringValue(row, "Notes")
        }
    End Function

    Private Shared Function MapExercise(row As DataRow) As TrainingExercise
        Return New TrainingExercise With {
            .TrainingExerciseId = Db.IntValue(row, "TrainingExerciseId"),
            .BlockId = Db.IntValue(row, "BlockId"),
            .ExerciseOrder = Db.IntValue(row, "ExerciseOrder"),
            .ExerciseId = Db.NullableInt(row, "ExerciseId"),
            .Name = Db.StringValue(row, "Name"),
            .MetricType = Db.StringValue(row, "MetricType", "reps"),
            .Sets = Db.IntValue(row, "Sets", 1),
            .Reps = Db.NullableInt(row, "Reps"),
            .Seconds = Db.NullableInt(row, "Seconds"),
            .RestSeconds = WorkoutGenerator.ClampRest(Db.IntValue(row, "RestSeconds")),
            .TimeCapSeconds = WorkoutGenerator.ClampTimeCap(Db.NullableInt(row, "TimeCapSeconds")),
            .Instructions = Db.StringValue(row, "Instructions"),
            .EquipmentText = Db.StringValue(row, "EquipmentText"),
            .PairChoice = Db.NullableInt(row, "PairMode"),
            .MediaUrl = Db.StringValue(row, "MediaUrl"),
            .SeedKey = Db.StringValue(row, "SeedKey")
        }
    End Function

    Private Shared Function MapSession(row As DataRow) As SessionSummary
        Return New SessionSummary With {
            .SessionId = Db.IntValue(row, "SessionId"),
            .TrainingDayId = Db.IntValue(row, "TrainingDayId"),
            .CompletedAt = Db.DateValue(row, "CompletedAt"),
            .DurationSeconds = Db.IntValue(row, "DurationSeconds"),
            .TotalSets = Db.IntValue(row, "TotalSets"),
            .ExercisesCompleted = Db.IntValue(row, "ExercisesCompleted"),
            .Participants = Db.IntValue(row, "Participants", 1),
            .Title = Db.StringValue(row, "Title"),
            .Focus = Db.StringValue(row, "Focus"),
            .TrainingDate = Db.DateValue(row, "TrainingDate"),
            .WeekStart = Db.DateValue(row, "WeekStart"),
            .Effort = If(row.Table.Columns.Contains("Effort") AndAlso Not Convert.IsDBNull(row("Effort")), CType(Convert.ToInt32(row("Effort"), CultureInfo.InvariantCulture), Integer?), Nothing),
            .Notes = Db.StringValue(row, "Notes")
        }
    End Function

    ''' <summary>Guarda el esfuerzo percibido (1-10) y la nota de una sesión del propio usuario.</summary>
    Public Shared Sub SetSessionFeedback(userId As Integer, sessionId As Integer, effort As Integer, notes As String)
        If effort < 1 OrElse effort > 10 Then Throw New ArgumentException("El esfuerzo va del 1 al 10.")
        Dim cleanNotes = If(notes, "").Trim()
        If cleanNotes.Length > 300 Then cleanNotes = cleanNotes.Substring(0, 300)
        Dim updated = Db.Execute(
            "UPDATE s SET s.Effort = @Effort, s.Notes = @Notes " &
            "FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE s.SessionId = @SessionId AND t.UserId = @UserId",
            Db.Param("@Effort", effort),
            Db.Param("@Notes", If(cleanNotes.Length = 0, Nothing, cleanNotes)),
            Db.Param("@SessionId", sessionId),
            Db.Param("@UserId", userId))
        If updated = 0 Then Throw New ArgumentException("La sesión no existe.")
    End Sub

End Class

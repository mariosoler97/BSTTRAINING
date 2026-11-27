Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Linq

''' <summary>Consultas y escrituras relacionadas con planes, días, bloques y sesiones.</summary>
Public NotInheritable Class TrainingService

    Private Const DaySelectSql As String =
        "SELECT d.TrainingDayId, d.TrainingId, d.DayIndex, d.TrainingDate, d.Title, d.Focus, d.IsRestDay, d.EstimatedMinutes, d.Participants, " &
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
            "DefaultRestSeconds, IsWarmup, IsBoxing, Difficulty, Instructions, IsActive " &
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
            "SELECT BlockId, TrainingDayId, BlockOrder, Title, BlockType, Rounds, RestSeconds, Notes " &
            "FROM dbo.TrainingBlocks WHERE TrainingDayId = @DayId ORDER BY BlockOrder",
            Db.Param("@DayId", dayId))

        For Each blockRow As DataRow In blocksTable.Rows
            Dim block = MapBlock(blockRow)
            block.Exercises = LoadExercises(block.BlockId)
            day.Blocks.Add(block)
        Next

        Return day
    End Function

    Public Shared Function GetRecentSessions(userId As Integer, limit As Integer) As List(Of SessionSummary)
        Dim safeLimit = Math.Max(1, Math.Min(limit, 100))
        Dim table = Db.Query(
            "SELECT TOP (@Limit) s.SessionId, s.TrainingDayId, s.CompletedAt, s.DurationSeconds, s.TotalSets, s.ExercisesCompleted, s.Participants, " &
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
        Return result
    End Function

    Public Shared Function GetTrainingDaysBetween(userId As Integer, fromDate As Date, toDate As Date) As List(Of TrainingDay)
        Dim table = Db.Query(
            "SELECT d.TrainingDayId, d.TrainingId, d.DayIndex, d.TrainingDate, d.Title, d.Focus, d.IsRestDay, d.EstimatedMinutes, d.Participants, " &
            "t.WeekStart, t.EquipmentText, t.IncludeBoxing, " &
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

        Dim existing = Db.Scalar(Of Integer)(
            "SELECT ISNULL(MAX(SessionId), 0) FROM dbo.WorkoutSessions " &
            "WHERE TrainingDayId = @DayId AND Status = N'Completed' AND StartedAt = @StartedAt",
            Db.Param("@DayId", dayId),
            Db.Param("@StartedAt", startedAt))
        If existing > 0 Then Return existing

        Return Db.Scalar(Of Integer)(
            "INSERT INTO dbo.WorkoutSessions (TrainingDayId, StartedAt, CompletedAt, DurationSeconds, TotalSets, ExercisesCompleted, Participants, Status) " &
            "VALUES (@DayId, @StartedAt, @CompletedAt, @DurationSeconds, @TotalSets, @ExercisesCompleted, @Participants, N'Completed'); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);",
            Db.Param("@DayId", dayId),
            Db.Param("@StartedAt", startedAt),
            Db.Param("@CompletedAt", now),
            Db.Param("@DurationSeconds", safeDuration),
            Db.Param("@TotalSets", safeSets),
            Db.Param("@ExercisesCompleted", safeExercises),
            Db.Param("@Participants", participants))
    End Function

    Public Shared Sub SetDayParticipants(userId As Integer, dayId As Integer, participants As Integer)
        Dim safe = Math.Max(1, Math.Min(99, participants))
        Dim updated = Db.Execute(
            "UPDATE d SET d.Participants = @Participants " &
            "FROM dbo.TrainingDays d INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE d.TrainingDayId = @DayId AND t.UserId = @UserId",
            Db.Param("@Participants", safe),
            Db.Param("@DayId", dayId),
            Db.Param("@UserId", userId))
        If updated = 0 Then Throw New ArgumentException("El día de entrenamiento no existe.")
    End Sub

    Private Shared Function InsertDay(connection As SqlConnection, transaction As SqlTransaction, trainingId As Integer, day As TrainingDay) As Integer
        Using command As New SqlCommand(
            "INSERT INTO dbo.TrainingDays (TrainingId, DayIndex, TrainingDate, Title, Focus, IsRestDay, EstimatedMinutes, Participants) " &
            "VALUES (@TrainingId, @DayIndex, @TrainingDate, @Title, @Focus, @IsRestDay, @EstimatedMinutes, @Participants); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
            command.Parameters.AddWithValue("@TrainingId", trainingId)
            command.Parameters.AddWithValue("@DayIndex", day.DayIndex)
            command.Parameters.AddWithValue("@TrainingDate", day.TrainingDate.Date)
            command.Parameters.AddWithValue("@Title", If(day.Title, ""))
            command.Parameters.AddWithValue("@Focus", If(day.Focus, ""))
            command.Parameters.AddWithValue("@IsRestDay", day.IsRestDay)
            command.Parameters.AddWithValue("@EstimatedMinutes", Math.Max(0, day.EstimatedMinutes))
            command.Parameters.AddWithValue("@Participants", Math.Max(1, Math.Min(99, day.Participants)))
            Return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
        End Using
    End Function

    Private Shared Function InsertBlock(connection As SqlConnection, transaction As SqlTransaction, dayId As Integer, block As TrainingBlock) As Integer
        Using command As New SqlCommand(
            "INSERT INTO dbo.TrainingBlocks (TrainingDayId, BlockOrder, Title, BlockType, Rounds, RestSeconds, Notes) " &
            "VALUES (@TrainingDayId, @BlockOrder, @Title, @BlockType, @Rounds, @RestSeconds, @Notes); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
            command.Parameters.AddWithValue("@TrainingDayId", dayId)
            command.Parameters.AddWithValue("@BlockOrder", block.BlockOrder)
            command.Parameters.AddWithValue("@Title", If(block.Title, ""))
            command.Parameters.AddWithValue("@BlockType", If(block.BlockType, ""))
            command.Parameters.AddWithValue("@Rounds", Math.Max(1, block.Rounds))
            command.Parameters.AddWithValue("@RestSeconds", Math.Max(0, block.RestSeconds))
            command.Parameters.AddWithValue("@Notes", If(block.Notes, CObj(DBNull.Value)))
            Return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
        End Using
    End Function

    Private Shared Function InsertExercise(connection As SqlConnection, transaction As SqlTransaction, blockId As Integer, exercise As TrainingExercise) As Integer
        Using command As New SqlCommand(
            "INSERT INTO dbo.TrainingExercises (BlockId, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, Instructions, EquipmentText) " &
            "VALUES (@BlockId, @ExerciseOrder, @ExerciseId, @Name, @MetricType, @Sets, @Reps, @Seconds, @RestSeconds, @Instructions, @EquipmentText); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
            command.Parameters.AddWithValue("@BlockId", blockId)
            command.Parameters.AddWithValue("@ExerciseOrder", exercise.ExerciseOrder)
            command.Parameters.AddWithValue("@ExerciseId", If(exercise.ExerciseId.HasValue, CObj(exercise.ExerciseId.Value), CObj(DBNull.Value)))
            command.Parameters.AddWithValue("@Name", If(exercise.Name, ""))
            command.Parameters.AddWithValue("@MetricType", If(exercise.MetricType, "reps"))
            command.Parameters.AddWithValue("@Sets", Math.Max(1, exercise.Sets))
            command.Parameters.AddWithValue("@Reps", If(exercise.Reps.HasValue, CObj(exercise.Reps.Value), CObj(DBNull.Value)))
            command.Parameters.AddWithValue("@Seconds", If(exercise.Seconds.HasValue, CObj(exercise.Seconds.Value), CObj(DBNull.Value)))
            command.Parameters.AddWithValue("@RestSeconds", Math.Max(0, exercise.RestSeconds))
            command.Parameters.AddWithValue("@Instructions", If(exercise.Instructions, ""))
            command.Parameters.AddWithValue("@EquipmentText", If(exercise.EquipmentText, ""))
            Return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
        End Using
    End Function

    Private Shared Sub LoadDays(training As Training)
        training.Days.Clear()
        Dim table = Db.Query(DaySelectSql & "WHERE d.TrainingId = @TrainingId ORDER BY d.DayIndex", Db.Param("@TrainingId", training.TrainingId))
        For Each row As DataRow In table.Rows
            training.Days.Add(MapDay(row))
        Next
    End Sub

    Private Shared Function LoadExercises(blockId As Integer) As List(Of TrainingExercise)
        Dim table = Db.Query(
            "SELECT TrainingExerciseId, BlockId, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, Instructions, EquipmentText " &
            "FROM dbo.TrainingExercises WHERE BlockId = @BlockId ORDER BY ExerciseOrder",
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
            .IsActive = Db.BoolValue(row, "IsActive", True)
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
            .EstimatedMinutes = Db.IntValue(row, "EstimatedMinutes"),
            .Participants = Db.IntValue(row, "Participants", 1),
            .WeekStart = Db.DateValue(row, "WeekStart"),
            .EquipmentText = Db.StringValue(row, "EquipmentText"),
            .IncludeBoxing = Db.BoolValue(row, "IncludeBoxing"),
            .BlockCount = Db.IntValue(row, "BlockCount"),
            .ExerciseCount = Db.IntValue(row, "ExerciseCount"),
            .CompletedSessionCount = Db.IntValue(row, "CompletedSessionCount"),
            .LastCompletedAt = Db.NullableDate(row, "LastCompletedAt"),
            .LastDurationSeconds = Db.IntValue(row, "LastDurationSeconds")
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
            .RestSeconds = Db.IntValue(row, "RestSeconds"),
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
            .RestSeconds = Db.IntValue(row, "RestSeconds"),
            .Instructions = Db.StringValue(row, "Instructions"),
            .EquipmentText = Db.StringValue(row, "EquipmentText")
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
            .WeekStart = Db.DateValue(row, "WeekStart")
        }
    End Function

End Class

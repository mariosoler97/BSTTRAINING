Imports System.Data
Imports System.Globalization
Imports System.Linq

''' <summary>
''' Progreso compartido entre usuarios. Solo se muestran usuarios con el perfil completado
''' y ShareProgress = 1 (además del propio usuario). Nunca se exponen email, peso, altura ni fecha de nacimiento.
''' </summary>
Public NotInheritable Class CommunityService

    Private Const MemberSelectSql As String =
        "SELECT u.UserId, u.DisplayName, u.FitnessLevel, u.Goal, u.CreatedAt, " &
        "ISNULL(a.TotalSessions, 0) AS TotalSessions, ISNULL(a.TotalSeconds, 0) AS TotalSeconds, " &
        "ISNULL(a.Last30Sessions, 0) AS Last30Sessions, ISNULL(a.MonthSeconds, 0) AS MonthSeconds, a.LastSessionAt " &
        "FROM dbo.Users u " &
        "LEFT JOIN ( " &
        "  SELECT t.UserId, COUNT(*) AS TotalSessions, SUM(CAST(s.DurationSeconds AS BIGINT)) AS TotalSeconds, " &
        "    SUM(CASE WHEN s.CompletedAt >= @Since30 THEN 1 ELSE 0 END) AS Last30Sessions, " &
        "    SUM(CASE WHEN s.CompletedAt >= @MonthStart THEN CAST(s.DurationSeconds AS BIGINT) ELSE 0 END) AS MonthSeconds, " &
        "    MAX(s.CompletedAt) AS LastSessionAt " &
        "  FROM dbo.WorkoutSessions s " &
        "  INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
        "  INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
        "  WHERE s.Status = N'Completed' AND t.UserId IS NOT NULL " &
        "  GROUP BY t.UserId " &
        ") a ON a.UserId = u.UserId " &
        "WHERE ((u.ShareProgress = 1 AND u.ProfileCompletedAt IS NOT NULL) OR u.UserId = @CurrentUserId) "

    Public Shared Function GetMembers(currentUserId As Integer) As List(Of CommunityMember)
        Dim table = Db.Query(
            MemberSelectSql & "ORDER BY Last30Sessions DESC, TotalSessions DESC, u.DisplayName",
            BuildParameters(currentUserId))

        Dim result As New List(Of CommunityMember)
        For Each row As DataRow In table.Rows
            result.Add(MapMember(row, currentUserId))
        Next
        Return result
    End Function

    ''' <summary>Devuelve el miembro solo si su progreso es visible para el usuario actual.</summary>
    Public Shared Function GetMember(currentUserId As Integer, userId As Integer) As CommunityMember
        Dim parameters = New List(Of SqlClient.SqlParameter)(BuildParameters(currentUserId))
        parameters.Add(Db.Param("@UserId", userId))
        Dim table = Db.Query(MemberSelectSql & "AND u.UserId = @UserId", parameters.ToArray())
        If table.Rows.Count = 0 Then Return Nothing
        Return MapMember(table.Rows(0), currentUserId)
    End Function

    ''' <summary>Sesiones y minutos por semana de las últimas <paramref name="weeks"/> semanas.</summary>
    Public Shared Function GetWeeklyActivity(userId As Integer, weeks As Integer) As List(Of WeeklyActivity)
        Dim safeWeeks = Math.Max(1, Math.Min(26, weeks))
        Dim firstWeek = AppDates.GetMondayOfWeek(Date.Today).AddDays(-7 * (safeWeeks - 1))

        Dim table = Db.Query(
            "SELECT s.CompletedAt, s.DurationSeconds FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.Status = N'Completed' AND s.CompletedAt >= @FromDate",
            Db.Param("@UserId", userId),
            Db.Param("@FromDate", firstWeek))

        Dim result As New List(Of WeeklyActivity)
        For index = 0 To safeWeeks - 1
            result.Add(New WeeklyActivity With {.WeekStart = firstWeek.AddDays(7 * index)})
        Next

        For Each row As DataRow In table.Rows
            Dim completed = Db.DateValue(row, "CompletedAt")
            Dim offset = CInt((AppDates.GetMondayOfWeek(completed).Date - firstWeek).TotalDays) \ 7
            If offset < 0 OrElse offset >= result.Count Then Continue For
            result(offset).Sessions += 1
            result(offset).Minutes += CInt(Math.Round(Db.IntValue(row, "DurationSeconds") / 60.0, MidpointRounding.AwayFromZero))
        Next

        Dim maxSessions = Math.Max(1, result.Max(Function(w) w.Sessions))
        For Each week In result
            week.HeightPercent = CInt(Math.Round(week.Sessions * 100.0 / maxSessions))
        Next
        Return result
    End Function

    Private Shared Function BuildParameters(currentUserId As Integer) As SqlClient.SqlParameter()
        Return {
            Db.Param("@CurrentUserId", currentUserId),
            Db.Param("@Since30", Date.Today.AddDays(-29)),
            Db.Param("@MonthStart", AppDates.StartOfMonth(Date.Today))
        }
    End Function

    Private Shared Function MapMember(row As DataRow, currentUserId As Integer) As CommunityMember
        Dim userId = Db.IntValue(row, "UserId")
        Return New CommunityMember With {
            .UserId = userId,
            .DisplayName = Db.StringValue(row, "DisplayName", "Usuario"),
            .FitnessLevel = Db.StringValue(row, "FitnessLevel"),
            .Goal = Db.StringValue(row, "Goal"),
            .MemberSince = Db.DateValue(row, "CreatedAt"),
            .TotalSessions = Db.IntValue(row, "TotalSessions"),
            .TotalMinutes = ToMinutes(row("TotalSeconds")),
            .Last30Sessions = Db.IntValue(row, "Last30Sessions"),
            .MonthMinutes = ToMinutes(row("MonthSeconds")),
            .LastSessionAt = Db.NullableDate(row, "LastSessionAt"),
            .StreakDays = TrainingService.CalculateStreak(userId),
            .IsCurrentUser = userId = currentUserId
        }
    End Function

    Private Shared Function ToMinutes(raw As Object) As Integer
        If raw Is Nothing OrElse Convert.IsDBNull(raw) Then Return 0
        Dim seconds = Convert.ToInt64(raw, CultureInfo.InvariantCulture)
        Return CInt(Math.Round(seconds / 60.0, MidpointRounding.AwayFromZero))
    End Function

End Class

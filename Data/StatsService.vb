Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Linq

''' <summary>Filtro de las estadísticas: desde qué fecha y, opcionalmente, solo un usuario.</summary>
Public Class StatsFilter
    Public Property FromDate As DateTime
    Public Property OnlyUserId As Integer?
End Class

''' <summary>
''' Estadísticas de uso. Solo cuentan sesiones completadas.
''' Privacidad: en el ranking de usuarios solo aparecen quienes comparten su progreso (y el propio
''' usuario), salvo para un administrador, que ve a todos. Nunca se muestra el email a quien no es admin.
''' Los ejercicios y tipos de trabajo se agregan sin identificar a nadie.
''' </summary>
Public NotInheritable Class StatsService

    Private Shared ReadOnly Spanish As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Private Const SessionJoins As String =
        "FROM dbo.WorkoutSessions s " &
        "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
        "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId "

    Private Const ExerciseJoins As String =
        "INNER JOIN dbo.TrainingBlocks b ON b.TrainingDayId = d.TrainingDayId " &
        "INNER JOIN dbo.TrainingExercises te ON te.BlockId = b.BlockId " &
        "LEFT JOIN dbo.Exercises e ON e.ExerciseId = te.ExerciseId "

    Public Shared Function GetSummary(filter As StatsFilter) As StatsSummary
        Dim table = Db.Query(
            "SELECT COUNT(*) AS Sessions, ISNULL(SUM(CAST(s.DurationSeconds AS BIGINT)), 0) AS Seconds, COUNT(DISTINCT t.UserId) AS Users " &
            SessionJoins & BaseWhere(filter),
            Params(filter))
        Dim row = table.Rows(0)
        Dim sessions = Db.IntValue(row, "Sessions")
        Dim minutes = CInt(Convert.ToInt64(row("Seconds"), CultureInfo.InvariantCulture) \ 60)
        Return New StatsSummary With {
            .Sessions = sessions,
            .Minutes = minutes,
            .ActiveUsers = Db.IntValue(row, "Users"),
            .AverageMinutes = If(sessions = 0, 0, CInt(Math.Round(minutes / CDbl(sessions))))
        }
    End Function

    ''' <summary>Usuarios con más sesiones completadas en el periodo.</summary>
    Public Shared Function GetTopUsers(filter As StatsFilter, viewerUserId As Integer, viewerIsAdmin As Boolean, top As Integer) As List(Of ChartBar)
        Dim parameters = New List(Of SqlParameter)(Params(filter))
        parameters.Add(Db.Param("@Viewer", viewerUserId))
        parameters.Add(Db.Param("@Top", Math.Max(1, Math.Min(50, top))))
        Dim visibility = If(viewerIsAdmin, "", "AND ((u.ShareProgress = 1 AND u.ProfileCompletedAt IS NOT NULL) OR u.UserId = @Viewer) ")

        Dim table = Db.Query(
            "SELECT TOP (@Top) u.UserId, u.DisplayName, u.Email, COUNT(*) AS Sessions, SUM(CAST(s.DurationSeconds AS BIGINT)) AS Seconds " &
            SessionJoins &
            "INNER JOIN dbo.Users u ON u.UserId = t.UserId " &
            BaseWhere(filter) & visibility &
            "GROUP BY u.UserId, u.DisplayName, u.Email " &
            "ORDER BY Sessions DESC, Seconds DESC, u.DisplayName",
            parameters.ToArray())

        Dim result As New List(Of ChartBar)
        For Each row As DataRow In table.Rows
            Dim sessions = Db.IntValue(row, "Sessions")
            Dim minutes = CInt(Convert.ToInt64(row("Seconds"), CultureInfo.InvariantCulture) \ 60)
            Dim name = Db.StringValue(row, "DisplayName")
            If String.IsNullOrWhiteSpace(name) Then name = If(viewerIsAdmin, Db.StringValue(row, "Email"), "Usuario")
            result.Add(New ChartBar With {
                .Label = name,
                .Value = sessions,
                .ValueText = Plural(sessions, "sesión", "sesiones"),
                .Detail = minutes.ToString("N0", Spanish) & " min",
                .IsHighlighted = Db.IntValue(row, "UserId") = viewerUserId
            })
        Next
        ChartBar.Scale(result)
        Return result
    End Function

    ''' <summary>
    ''' Ejercicios presentes en más sesiones completadas (sin contar el calentamiento).
    ''' Una sesión cuenta una vez por ejercicio; el detalle suma las series programadas.
    ''' </summary>
    Public Shared Function GetTopExercises(filter As StatsFilter, top As Integer) As List(Of ChartBar)
        Dim parameters = New List(Of SqlParameter)(Params(filter))
        parameters.Add(Db.Param("@Top", Math.Max(1, Math.Min(50, top))))

        Dim table = Db.Query(
            "SELECT TOP (@Top) COALESCE(e.Name, te.Name) AS Name, MAX(e.Category) AS Category, " &
            "  COUNT(DISTINCT s.SessionId) AS Sessions, SUM(te.Sets) AS Sets " &
            SessionJoins & ExerciseJoins &
            BaseWhere(filter) &
            "AND ISNULL(e.Category, N'') <> N'Calentamiento' AND ISNULL(e.IsWarmup, 0) = 0 " &
            "GROUP BY COALESCE(e.Name, te.Name) " &
            "ORDER BY Sessions DESC, Sets DESC, Name",
            parameters.ToArray())

        Dim result As New List(Of ChartBar)
        For Each row As DataRow In table.Rows
            Dim sessions = Db.IntValue(row, "Sessions")
            Dim sets = Db.IntValue(row, "Sets")
            result.Add(New ChartBar With {
                .Label = Db.StringValue(row, "Name"),
                .SubLabel = ExerciseTypes.CategoryText(Db.StringValue(row, "Category")),
                .Value = sessions,
                .ValueText = Plural(sessions, "sesión", "sesiones"),
                .Detail = Plural(sets, "serie", "series")
            })
        Next
        ChartBar.Scale(result)
        Return result
    End Function

    ''' <summary>Series realizadas por tipo de trabajo (calentamiento, fuerza, metabólico, core, boxeo).</summary>
    Public Shared Function GetWorkByCategory(filter As StatsFilter) As List(Of ChartBar)
        Dim table = Db.Query(
            "SELECT ISNULL(e.Category, b.BlockType) AS Category, SUM(te.Sets) AS Sets, COUNT(DISTINCT s.SessionId) AS Sessions " &
            SessionJoins & ExerciseJoins &
            BaseWhere(filter) &
            "GROUP BY ISNULL(e.Category, b.BlockType) " &
            "ORDER BY Sets DESC",
            Params(filter))

        Dim result As New List(Of ChartBar)
        For Each row As DataRow In table.Rows
            Dim sets = Db.IntValue(row, "Sets")
            result.Add(New ChartBar With {
                .Label = ExerciseTypes.CategoryText(Db.StringValue(row, "Category")),
                .Value = sets,
                .ValueText = Plural(sets, "serie", "series"),
                .Detail = "en " & Plural(Db.IntValue(row, "Sessions"), "sesión", "sesiones")
            })
        Next
        ChartBar.Scale(result)
        Return result
    End Function

    ''' <summary>Sesiones por semana (lunes a domingo) de las últimas <paramref name="weeks"/> semanas, la última es la actual.</summary>
    Public Shared Function GetWeeklySessions(onlyUserId As Integer?, weeks As Integer) As List(Of ChartBar)
        Dim safeWeeks = Math.Max(1, Math.Min(52, weeks))
        Dim firstWeek = AppDates.GetMondayOfWeek(Date.Today).AddDays(-7 * (safeWeeks - 1))
        Dim filter As New StatsFilter With {.FromDate = firstWeek, .OnlyUserId = onlyUserId}

        Dim counts(safeWeeks - 1) As Integer
        For Each completed In LoadCompletedDates(filter)
            Dim offset = CInt((AppDates.GetMondayOfWeek(completed).Date - firstWeek).TotalDays) \ 7
            If offset >= 0 AndAlso offset < safeWeeks Then counts(offset) += 1
        Next

        Dim result As New List(Of ChartBar)
        For index = 0 To safeWeeks - 1
            Dim weekStart = firstWeek.AddDays(7 * index)
            result.Add(New ChartBar With {
                .Label = weekStart.Day.ToString(CultureInfo.InvariantCulture) & " " & AppDates.ShortMonth(weekStart.Month),
                .Value = counts(index),
                .ValueText = Plural(counts(index), "sesión", "sesiones"),
                .Detail = "semana del " & AppDates.FormatWeekRange(weekStart),
                .IsHighlighted = index = safeWeeks - 1
            })
        Next
        ChartBar.Scale(result)
        Return result
    End Function

    ''' <summary>Sesiones por día de la semana (lunes primero) en el periodo.</summary>
    Public Shared Function GetSessionsByWeekday(filter As StatsFilter) As List(Of ChartBar)
        Dim counts(6) As Integer
        For Each completed In LoadCompletedDates(filter)
            Dim index = (CInt(completed.DayOfWeek) + 6) Mod 7
            counts(index) += 1
        Next

        Dim names = {"Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom"}
        Dim longNames = {"Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"}
        Dim result As New List(Of ChartBar)
        For index = 0 To 6
            result.Add(New ChartBar With {
                .Label = names(index),
                .Value = counts(index),
                .ValueText = Plural(counts(index), "sesión", "sesiones"),
                .Detail = longNames(index)
            })
        Next
        ChartBar.Scale(result)
        Return result
    End Function

    Private Shared Function LoadCompletedDates(filter As StatsFilter) As List(Of DateTime)
        Dim table = Db.Query("SELECT s.CompletedAt " & SessionJoins & BaseWhere(filter), Params(filter))
        Return table.Rows.Cast(Of DataRow)().Select(Function(r) Db.DateValue(r, "CompletedAt")).ToList()
    End Function

    Private Shared Function BaseWhere(filter As StatsFilter) As String
        Dim sql = "WHERE s.Status = N'Completed' AND t.UserId IS NOT NULL AND s.CompletedAt >= @From "
        If filter.OnlyUserId.HasValue Then sql &= "AND t.UserId = @OnlyUser "
        Return sql
    End Function

    Private Shared Function Params(filter As StatsFilter) As SqlParameter()
        Dim list As New List(Of SqlParameter) From {Db.Param("@From", filter.FromDate)}
        If filter.OnlyUserId.HasValue Then list.Add(Db.Param("@OnlyUser", filter.OnlyUserId.Value))
        Return list.ToArray()
    End Function

    Public Shared Function Plural(value As Integer, singular As String, pluralText As String) As String
        Return value.ToString("N0", Spanish) & " " & If(value = 1, singular, pluralText)
    End Function

End Class

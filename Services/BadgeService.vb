Imports System.Globalization

''' <summary>Insignia (logro) de un usuario. Se calculan al vuelo a partir de sus sesiones; no se guardan.</summary>
Public Class Badge
    Public Property Key As String
    Public Property Title As String
    Public Property Description As String
    ''' <summary>Grupo visual: sessions, streak, variety, effort.</summary>
    Public Property Kind As String
    Public Property Earned As Boolean
    Public Property Current As Integer
    Public Property Target As Integer = 1

    Public ReadOnly Property CssClass As String
        Get
            Return "badge-card badge-" & Kind & If(Earned, " is-earned", "")
        End Get
    End Property

    Public ReadOnly Property ProgressText As String
        Get
            If Earned Then Return "Conseguida"
            If Target <= 1 Then Return "Pendiente"
            Return Math.Min(Current, Target).ToString(CultureInfo.InvariantCulture) & " / " & Target.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property ProgressPercent As Integer
        Get
            If Earned Then Return 100
            If Target <= 0 Then Return 0
            Return Math.Max(0, Math.Min(100, CInt(Math.Floor(Current * 100.0 / Target))))
        End Get
    End Property

    ''' <summary>Número corto que se pinta dentro de la medalla.</summary>
    Public Property Mark As String
End Class

''' <summary>Insignias de los usuarios (perfil, progreso de la comunidad y aviso al terminar una sesión).</summary>
Public NotInheritable Class BadgeService

    Private Class SessionRow
        Public StartedAt As DateTime
        Public CompletedAt As DateTime
        Public DurationSeconds As Integer
        Public Effort As Integer?
        Public HasBoxing As Boolean
    End Class

    ''' <summary>Todas las insignias del usuario, conseguidas o no.</summary>
    Public Shared Function GetBadges(userId As Integer) As List(Of Badge)
        Dim sessions As New List(Of SessionRow)
        Dim table = Db.Query(
            "SELECT s.StartedAt, s.CompletedAt, s.DurationSeconds, s.Effort, " &
            "  CASE WHEN EXISTS (SELECT 1 FROM dbo.TrainingBlocks b WHERE b.TrainingDayId = s.TrainingDayId AND b.BlockType = N'Boxeo') THEN 1 ELSE 0 END AS HasBoxing " &
            "FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "WHERE t.UserId = @UserId AND s.Status = N'Completed'",
            Db.Param("@UserId", userId))
        For Each row As DataRow In table.Rows
            sessions.Add(New SessionRow With {
                .StartedAt = Db.DateValue(row, "StartedAt"),
                .CompletedAt = Db.DateValue(row, "CompletedAt"),
                .DurationSeconds = Db.IntValue(row, "DurationSeconds"),
                .Effort = If(Convert.IsDBNull(row("Effort")), CType(Nothing, Integer?), Convert.ToInt32(row("Effort"), CultureInfo.InvariantCulture)),
                .HasBoxing = Db.IntValue(row, "HasBoxing") = 1
            })
        Next

        Dim fullWeeks = Db.Scalar(Of Integer)(
            "SELECT COUNT(*) FROM dbo.Trainings t WHERE t.UserId = @UserId " &
            "AND EXISTS (SELECT 1 FROM dbo.TrainingDays d WHERE d.TrainingId = t.TrainingId AND d.IsRestDay = 0) " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.TrainingDays d WHERE d.TrainingId = t.TrainingId AND d.IsRestDay = 0 " &
            "  AND NOT EXISTS (SELECT 1 FROM dbo.WorkoutSessions s WHERE s.TrainingDayId = d.TrainingDayId AND s.Status = N'Completed'))",
            Db.Param("@UserId", userId))

        Dim count = sessions.Count
        Dim bestStreak = LongestStreak(sessions.Select(Function(s) s.CompletedAt.Date))
        Dim totalHours = sessions.Sum(Function(s) CLng(Math.Max(0, s.DurationSeconds))) / 3600.0
        Dim boxing = sessions.Where(Function(s) s.HasBoxing).Count()
        Dim early = sessions.Any(Function(s) s.StartedAt.Hour < 8)
        Dim late = sessions.Any(Function(s) s.StartedAt.Hour >= 21)
        Dim maxEffort = sessions.Any(Function(s) s.Effort.HasValue AndAlso s.Effort.Value >= 10)
        Dim consistentWeeks = LongestWeeklyRun(sessions.Select(Function(s) s.CompletedAt.Date), 2)

        Dim list As New List(Of Badge)
        list.Add(Make("first", "Primera sesión", "Completa tu primer entrenamiento.", "sessions", count, 1, "1"))
        list.Add(Make("sessions10", "10 sesiones", "Completa 10 entrenamientos.", "sessions", count, 10, "10"))
        list.Add(Make("sessions25", "25 sesiones", "Completa 25 entrenamientos.", "sessions", count, 25, "25"))
        list.Add(Make("sessions50", "50 sesiones", "Completa 50 entrenamientos.", "sessions", count, 50, "50"))
        list.Add(Make("sessions100", "100 sesiones", "Completa 100 entrenamientos.", "sessions", count, 100, "100"))
        list.Add(Make("streak3", "Racha de 3 días", "Entrena 3 días seguidos.", "streak", bestStreak, 3, "3d"))
        list.Add(Make("streak7", "Racha de 7 días", "Entrena 7 días seguidos.", "streak", bestStreak, 7, "7d"))
        list.Add(Make("fullweek", "Semana completa", "Completa todos los días de entrenamiento de una semana.", "streak", fullWeeks, 1, "7/7"))
        list.Add(Make("consistent4", "Constancia", "Entrena al menos 2 días por semana durante 4 semanas seguidas.", "streak", consistentWeeks, 4, "4s"))
        list.Add(Make("hours10", "10 horas", "Suma 10 horas de entrenamiento.", "sessions", CInt(Math.Floor(totalHours)), 10, "10h"))
        list.Add(Make("boxer", "Boxeador", "Completa 5 sesiones con boxeo.", "variety", boxing, 5, "B"))
        list.Add(Make("early", "Madrugador", "Empieza un entrenamiento antes de las 8:00.", "variety", If(early, 1, 0), 1, "AM"))
        list.Add(Make("night", "Nocturno", "Empieza un entrenamiento a partir de las 21:00.", "variety", If(late, 1, 0), 1, "PM"))
        list.Add(Make("max", "Al máximo", "Valora una sesión con esfuerzo 10.", "effort", If(maxEffort, 1, 0), 1, "10"))
        Return list
    End Function

    Public Shared Function EarnedKeys(userId As Integer) As HashSet(Of String)
        Return New HashSet(Of String)(GetBadges(userId).Where(Function(b) b.Earned).Select(Function(b) b.Key))
    End Function

    Private Shared Function Make(key As String, title As String, description As String, kind As String, current As Integer, target As Integer, mark As String) As Badge
        Return New Badge With {.Key = key, .Title = title, .Description = description, .Kind = kind,
                               .Current = current, .Target = target, .Earned = current >= target, .Mark = mark}
    End Function

    Private Shared Function LongestStreak(dates As IEnumerable(Of Date)) As Integer
        Dim ordered = dates.Distinct().OrderBy(Function(d) d).ToList()
        Dim best = 0, run = 0
        Dim previous As Date? = Nothing
        For Each day In ordered
            run = If(previous.HasValue AndAlso previous.Value.AddDays(1) = day, run + 1, 1)
            best = Math.Max(best, run)
            previous = day
        Next
        Return best
    End Function

    ''' <summary>Mayor número de semanas seguidas con al menos <paramref name="minDays"/> días entrenados.</summary>
    Private Shared Function LongestWeeklyRun(dates As IEnumerable(Of Date), minDays As Integer) As Integer
        Dim weeks = dates.Distinct() _
            .GroupBy(Function(d) AppDates.GetMondayOfWeek(d)) _
            .Where(Function(g) g.Count() >= minDays) _
            .Select(Function(g) g.Key).OrderBy(Function(d) d).ToList()
        Dim best = 0, run = 0
        Dim previous As Date? = Nothing
        For Each monday In weeks
            run = If(previous.HasValue AndAlso previous.Value.AddDays(7) = monday, run + 1, 1)
            best = Math.Max(best, run)
            previous = monday
        Next
        Return best
    End Function

End Class

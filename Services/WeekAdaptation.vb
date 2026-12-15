Imports System.Globalization

''' <summary>
''' Ajuste de intensidad de una semana nueva según cómo fue la anterior: días completados del plan
''' y esfuerzo percibido medio (WorkoutSessions.Effort).
''' </summary>
Public Class WeekAdaptation
    ''' <summary>+1 sube la intensidad, 0 la mantiene, -1 la baja.</summary>
    Public Property Level As Integer
    Public Property HasHistory As Boolean
    Public Property PlannedDays As Integer
    Public Property CompletedDays As Integer
    Public Property AverageEffort As Double?
    Public Property Reason As String = ""

    ''' <summary>Multiplicador de repeticiones de los ejercicios (no calentamiento).</summary>
    Public ReadOnly Property RepsFactor As Double
        Get
            Return If(Level > 0, 1.15, If(Level < 0, 0.85, 1.0))
        End Get
    End Property

    ''' <summary>Multiplicador del tiempo de trabajo de los ejercicios por tiempo.</summary>
    Public ReadOnly Property SecondsFactor As Double
        Get
            Return If(Level > 0, 1.1, If(Level < 0, 0.9, 1.0))
        End Get
    End Property

    ''' <summary>Multiplicador de los descansos.</summary>
    Public ReadOnly Property RestFactor As Double
        Get
            Return If(Level > 0, 0.9, If(Level < 0, 1.15, 1.0))
        End Get
    End Property

    ''' <summary>"up", "down" o "same" (para el aviso al crear la semana).</summary>
    Public ReadOnly Property Code As String
        Get
            Return If(Level > 0, "up", If(Level < 0, "down", "same"))
        End Get
    End Property

    Public ReadOnly Property Headline As String
        Get
            If Not HasHistory Then Return "Sin semana anterior"
            If Level > 0 Then Return "Subimos un poco la intensidad"
            If Level < 0 Then Return "Bajamos un poco la intensidad"
            Return "Mantenemos la intensidad"
        End Get
    End Property

    Public ReadOnly Property HistoryText As String
        Get
            If Not HasHistory Then Return "No hay un plan la semana anterior: se crea con la intensidad normal."
            Dim text = CompletedDays.ToString(CultureInfo.InvariantCulture) & " de " & PlannedDays.ToString(CultureInfo.InvariantCulture) &
                       If(PlannedDays = 1, " día completado", " días completados")
            If AverageEffort.HasValue Then
                text &= " · esfuerzo medio " & AverageEffort.Value.ToString("0.#", CultureInfo.GetCultureInfo("es-ES")) & "/10"
            End If
            Return text
        End Get
    End Property

    ''' <summary>Analiza la semana anterior a <paramref name="weekStart"/> del usuario.</summary>
    Public Shared Function ForWeek(userId As Integer, weekStart As Date) As WeekAdaptation
        Dim previous = AppDates.GetMondayOfWeek(weekStart).AddDays(-7)
        Dim table = Db.Query(
            "SELECT " &
            "  (SELECT COUNT(*) FROM dbo.TrainingDays d WHERE d.TrainingId = t.TrainingId AND d.IsRestDay = 0 AND d.IsSuspended = 0) AS PlannedDays, " &
            "  (SELECT COUNT(DISTINCT s.TrainingDayId) FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "     WHERE d.TrainingId = t.TrainingId AND s.Status = N'Completed') AS CompletedDays, " &
            "  (SELECT AVG(CAST(s.Effort AS FLOAT)) FROM dbo.WorkoutSessions s INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "     WHERE d.TrainingId = t.TrainingId AND s.Status = N'Completed' AND s.Effort IS NOT NULL) AS AverageEffort " &
            "FROM dbo.Trainings t WHERE t.UserId = @UserId AND t.WeekStart = @WeekStart",
            Db.Param("@UserId", userId),
            Db.Param("@WeekStart", previous.Date))

        Dim result As New WeekAdaptation()
        If table.Rows.Count = 0 Then Return result
        Dim row = table.Rows(0)
        result.PlannedDays = Db.IntValue(row, "PlannedDays")
        result.CompletedDays = Db.IntValue(row, "CompletedDays")
        If Not Convert.IsDBNull(row("AverageEffort")) Then result.AverageEffort = Convert.ToDouble(row("AverageEffort"), CultureInfo.InvariantCulture)
        result.HasHistory = result.PlannedDays > 0
        If Not result.HasHistory Then Return result

        Dim adherence = result.CompletedDays / CDbl(result.PlannedDays)
        Dim effort = result.AverageEffort
        If adherence < 0.5 Then
            result.Level = -1
            result.Reason = "Completaste menos de la mitad de los días: la semana será algo más llevadera."
        ElseIf effort.HasValue AndAlso effort.Value >= 9 Then
            result.Level = If(adherence >= 0.8, 0, -1)
            result.Reason = If(adherence >= 0.8,
                               "Lo completaste todo, pero con un esfuerzo muy alto: mantenemos la intensidad.",
                               "El esfuerzo fue muy alto: bajamos un poco la carga.")
        ElseIf adherence >= 0.8 Then
            result.Level = 1
            result.Reason = "Completaste casi todo" & If(effort.HasValue, " con un esfuerzo asumible", "") & ": más repeticiones y algo menos de descanso."
        Else
            result.Level = 0
            result.Reason = "Semana a medias: mantenemos la intensidad."
        End If
        Return result
    End Function
End Class

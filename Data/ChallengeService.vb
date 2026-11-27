Imports System.Globalization

Public Class ChallengeContributor
    Public Property DisplayName As String
    Public Property Value As Integer
    Public Property IsCurrentUser As Boolean
End Class

''' <summary>Reto del club (dbo.Challenges): un objetivo común que suma la actividad de todos.</summary>
Public Class Challenge
    Public Property ChallengeId As Integer
    Public Property Title As String
    Public Property Description As String
    ''' <summary>sessions, minutes o activedays (ver ChallengeService.Metrics).</summary>
    Public Property Metric As String
    Public Property Target As Integer
    Public Property StartDate As Date
    Public Property EndDate As Date
    Public Property IsActive As Boolean = True
    Public Property Progress As Integer
    Public Property MyContribution As Integer
    Public Property Participants As Integer
    Public Property TopContributors As New List(Of ChallengeContributor)

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public ReadOnly Property MetricLabel As String
        Get
            Return ChallengeService.MetricLabel(Metric)
        End Get
    End Property

    Public ReadOnly Property Percent As Integer
        Get
            If Target <= 0 Then Return 0
            Return Math.Max(0, Math.Min(100, CInt(Math.Floor(Progress * 100.0 / Target))))
        End Get
    End Property

    Public ReadOnly Property IsCompleted As Boolean
        Get
            Return Progress >= Target
        End Get
    End Property

    Public ReadOnly Property DatesText As String
        Get
            Return StartDate.ToString("d MMM", Es) & " – " & EndDate.ToString("d MMM yyyy", Es)
        End Get
    End Property

    Public ReadOnly Property ProgressText As String
        Get
            Return Progress.ToString("N0", Es) & " de " & Target.ToString("N0", Es) & " " & MetricLabel
        End Get
    End Property

    Public ReadOnly Property StatusText As String
        Get
            Dim today = Date.Today
            If Not IsActive Then Return "Desactivado"
            If today < StartDate Then Return "Empieza el " & StartDate.ToString("d 'de' MMMM", Es)
            If today > EndDate Then Return If(IsCompleted, "Terminado · ¡conseguido!", "Terminado")
            If IsCompleted Then Return "¡Conseguido!"
            Dim left = (EndDate - today).Days
            Return If(left = 0, "Último día", "Quedan " & (left + 1).ToString(CultureInfo.InvariantCulture) & " días")
        End Get
    End Property

    Public ReadOnly Property MyContributionText As String
        Get
            If MyContribution <= 0 Then Return "Todavía no has sumado: ¡tu próxima sesión cuenta!"
            Return "Tú llevas " & MyContribution.ToString("N0", Es) & " " & MetricLabel
        End Get
    End Property

    Public ReadOnly Property CssClass As String
        Get
            Return "challenge-card" & If(IsCompleted, " is-completed", "")
        End Get
    End Property
End Class

''' <summary>
''' Retos del club. El progreso suma las sesiones completadas de todos los usuarios entre las fechas
''' del reto; en el ranking de quién aporta más solo aparecen quienes comparten su progreso (y uno mismo).
''' </summary>
Public NotInheritable Class ChallengeService

    Public Shared ReadOnly Metrics As String() = {"sessions", "minutes", "activedays"}

    Public Shared Function MetricLabel(metric As String) As String
        Select Case metric
            Case "minutes" : Return "minutos"
            Case "activedays" : Return "días activos"
            Case Else : Return "sesiones"
        End Select
    End Function

    Private Const SelectSql As String =
        "SELECT ChallengeId, Title, Description, Metric, Target, StartDate, EndDate, IsActive FROM dbo.Challenges "

    ''' <summary>Retos activos que están en curso o acaban de terminar (últimos 7 días), con su progreso.</summary>
    Public Shared Function GetCurrent(currentUserId As Integer) As List(Of Challenge)
        Dim table = Db.Query(
            SelectSql & "WHERE IsActive = 1 AND StartDate <= @Today AND EndDate >= DATEADD(DAY, -7, @Today) ORDER BY EndDate, ChallengeId",
            Db.Param("@Today", Date.Today))
        Dim result = Map(table)
        For Each challenge In result
            LoadProgress(challenge, currentUserId)
        Next
        Return result
    End Function

    ''' <summary>Todos los retos (administración), con su progreso.</summary>
    Public Shared Function GetAll(currentUserId As Integer) As List(Of Challenge)
        Dim result = Map(Db.Query(SelectSql & "ORDER BY StartDate DESC, ChallengeId DESC"))
        For Each challenge In result
            LoadProgress(challenge, currentUserId)
        Next
        Return result
    End Function

    Public Shared Function GetById(challengeId As Integer) As Challenge
        Return Map(Db.Query(SelectSql & "WHERE ChallengeId = @Id", Db.Param("@Id", challengeId))).FirstOrDefault()
    End Function

    Public Shared Function Save(item As Challenge, adminUserId As Integer) As Integer
        Validate(item)
        Dim parameters = {
            Db.Param("@Title", item.Title),
            Db.Param("@Description", If(String.IsNullOrWhiteSpace(item.Description), Nothing, item.Description)),
            Db.Param("@Metric", item.Metric),
            Db.Param("@Target", item.Target),
            Db.Param("@StartDate", item.StartDate.Date),
            Db.Param("@EndDate", item.EndDate.Date),
            Db.Param("@CreatedBy", adminUserId),
            Db.Param("@Id", item.ChallengeId)
        }
        If item.ChallengeId <= 0 Then
            Return Db.Scalar(Of Integer)(
                "INSERT INTO dbo.Challenges (Title, Description, Metric, Target, StartDate, EndDate, IsActive, CreatedBy, CreatedAt) " &
                "VALUES (@Title, @Description, @Metric, @Target, @StartDate, @EndDate, 1, @CreatedBy, SYSDATETIME()); " &
                "SELECT CAST(SCOPE_IDENTITY() AS INT);", parameters)
        End If
        If Db.Execute("UPDATE dbo.Challenges SET Title = @Title, Description = @Description, Metric = @Metric, Target = @Target, " &
                      "StartDate = @StartDate, EndDate = @EndDate WHERE ChallengeId = @Id", parameters) = 0 Then
            Throw New InvalidOperationException("El reto ya no existe.")
        End If
        Return item.ChallengeId
    End Function

    Public Shared Sub SetActive(challengeId As Integer, active As Boolean)
        Db.Execute("UPDATE dbo.Challenges SET IsActive = @Active WHERE ChallengeId = @Id", Db.Param("@Active", active), Db.Param("@Id", challengeId))
    End Sub

    Private Shared Sub Validate(item As Challenge)
        item.Title = If(item.Title, "").Trim()
        item.Description = If(item.Description, "").Trim()
        If item.Title.Length = 0 Then Throw New ArgumentException("Ponle un nombre al reto.")
        If item.Title.Length > 100 Then Throw New ArgumentException("El nombre del reto es demasiado largo (máximo 100 caracteres).")
        If item.Description.Length > 300 Then item.Description = item.Description.Substring(0, 300)
        If Not Metrics.Contains(item.Metric) Then Throw New ArgumentException("Elige qué se cuenta en el reto.")
        If item.Target < 1 OrElse item.Target > 1000000 Then Throw New ArgumentException("El objetivo debe ser un número mayor que 0.")
        If item.EndDate < item.StartDate Then Throw New ArgumentException("La fecha de fin no puede ser anterior a la de inicio.")
        If (item.EndDate - item.StartDate).TotalDays > 366 Then Throw New ArgumentException("Un reto puede durar como mucho un año.")
    End Sub

    ''' <summary>Valor de la métrica por usuario dentro de las fechas del reto (solo cuentas activas).</summary>
    Private Shared Function ValueSql(metric As String) As String
        Select Case metric
            Case "minutes" : Return "SUM(s.DurationSeconds) / 60"
            Case "activedays" : Return "COUNT(DISTINCT CAST(s.CompletedAt AS DATE))"
            Case Else : Return "COUNT(*)"
        End Select
    End Function

    Private Shared Sub LoadProgress(challenge As Challenge, currentUserId As Integer)
        Dim valueExpr = ValueSql(challenge.Metric)
        Dim table = Db.Query(
            "SELECT u.UserId, u.DisplayName, u.Email, u.ShareProgress, u.ProfileCompletedAt, " & valueExpr & " AS Value " &
            "FROM dbo.WorkoutSessions s " &
            "INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "INNER JOIN dbo.Users u ON u.UserId = t.UserId " &
            "WHERE s.Status = N'Completed' AND u.IsDisabled = 0 AND s.CompletedAt >= @From AND s.CompletedAt < @To " &
            "GROUP BY u.UserId, u.DisplayName, u.Email, u.ShareProgress, u.ProfileCompletedAt",
            Db.Param("@From", challenge.StartDate.Date),
            Db.Param("@To", challenge.EndDate.Date.AddDays(1)))

        Dim total = 0
        Dim contributors As New List(Of ChallengeContributor)
        For Each row As DataRow In table.Rows
            Dim value = Db.IntValue(row, "Value")
            total += value
            Dim userId = Db.IntValue(row, "UserId")
            Dim isMe = userId = currentUserId
            If isMe Then challenge.MyContribution = value
            Dim visible = isMe OrElse (Db.BoolValue(row, "ShareProgress") AndAlso Db.NullableDate(row, "ProfileCompletedAt").HasValue)
            If visible AndAlso value > 0 Then
                Dim name = Db.StringValue(row, "DisplayName")
                ' Nunca se muestra el email: si no hay nombre, «Usuario».
                contributors.Add(New ChallengeContributor With {.DisplayName = If(String.IsNullOrWhiteSpace(name), "Usuario", name), .Value = value, .IsCurrentUser = isMe})
            End If
        Next
        challenge.Progress = total
        challenge.Participants = table.Rows.Count
        challenge.TopContributors = contributors.OrderByDescending(Function(c) c.Value).ThenBy(Function(c) c.DisplayName).Take(3).ToList()
    End Sub

    Private Shared Function Map(table As DataTable) As List(Of Challenge)
        Dim result As New List(Of Challenge)
        For Each row As DataRow In table.Rows
            result.Add(New Challenge With {
                .ChallengeId = Db.IntValue(row, "ChallengeId"),
                .Title = Db.StringValue(row, "Title"),
                .Description = Db.StringValue(row, "Description"),
                .Metric = Db.StringValue(row, "Metric", "sessions"),
                .Target = Db.IntValue(row, "Target"),
                .StartDate = Db.DateValue(row, "StartDate"),
                .EndDate = Db.DateValue(row, "EndDate"),
                .IsActive = Db.BoolValue(row, "IsActive", True)
            })
        Next
        Return result
    End Function

End Class

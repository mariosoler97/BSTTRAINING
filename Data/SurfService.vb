Imports System.Data
Imports System.Globalization

''' <summary>
''' Sesiones de surf que apunta cada usuario (Surf.aspx). Todas las consultas filtran por UserId.
''' Las calorías se calculan al vuelo con el peso actual (CalorieEstimator.SurfMet).
''' </summary>
Public NotInheritable Class SurfService

    Private Sub New()
    End Sub

    Public Const MinMinutes As Integer = 5
    Public Const MaxMinutes As Integer = 600
    Public Const MaxSpotLength As Integer = 80
    Public Const MaxNotesLength As Integer = 300
    ''' <summary>Hasta cuántos días atrás se puede apuntar una sesión.</summary>
    Public Const MaxDaysBack As Integer = 365

    Public Shared Function GetBetween(userId As Integer, fromDate As Date, toDate As Date) As List(Of SurfSession)
        Dim table = Db.Query(
            "SELECT SurfSessionId, SessionDate, DurationMinutes, Intensity, Spot, Notes, CreatedAt FROM dbo.SurfSessions " &
            "WHERE UserId = @UserId AND SessionDate >= @From AND SessionDate < @To " &
            "ORDER BY SessionDate DESC, SurfSessionId DESC",
            Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@From", SqlDbType.Date) With {.Value = fromDate.Date},
            New SqlClient.SqlParameter("@To", SqlDbType.Date) With {.Value = toDate.Date})
        Dim user = UserService.GetById(userId)
        Dim weight = If(user IsNot Nothing, user.WeightKg, Nothing)
        Dim result As New List(Of SurfSession)
        For Each row As DataRow In table.Rows
            Dim session As New SurfSession With {
                .SurfSessionId = Db.IntValue(row, "SurfSessionId"),
                .SessionDate = Db.DateValue(row, "SessionDate"),
                .DurationMinutes = Db.IntValue(row, "DurationMinutes"),
                .Intensity = Db.IntValue(row, "Intensity", 2),
                .Spot = Db.StringValue(row, "Spot"),
                .Notes = Db.StringValue(row, "Notes"),
                .CreatedAt = Db.DateValue(row, "CreatedAt")
            }
            session.Calories = CalorieEstimator.Estimate(CalorieEstimator.SurfMet(session.Intensity), weight, session.DurationMinutes * 60)
            result.Add(session)
        Next
        Return result
    End Function

    ''' <summary>Apunta una sesión de surf. Devuelve el error o "".</summary>
    Public Shared Function Add(userId As Integer, sessionDate As Date, minutes As Integer, intensity As Integer, spot As String, notes As String) As String
        Dim target = sessionDate.Date
        If target > Date.Today Then Return "Solo se apuntan sesiones ya hechas: la fecha no puede ser futura."
        If target < Date.Today.AddDays(-MaxDaysBack) Then Return "La fecha no puede ser de hace más de un año."
        If minutes < MinMinutes OrElse minutes > MaxMinutes Then Return "La duración va de " & MinMinutes.ToString(CultureInfo.InvariantCulture) & " a " & MaxMinutes.ToString(CultureInfo.InvariantCulture) & " minutos."
        If intensity < 1 OrElse intensity > 3 Then Return "Elige la intensidad."
        Dim cleanSpot = If(spot, "").Trim()
        Dim cleanNotes = If(notes, "").Trim()
        If cleanSpot.Length > MaxSpotLength Then cleanSpot = cleanSpot.Substring(0, MaxSpotLength)
        If cleanNotes.Length > MaxNotesLength Then cleanNotes = cleanNotes.Substring(0, MaxNotesLength)

        Db.Execute(
            "INSERT INTO dbo.SurfSessions (UserId, SessionDate, DurationMinutes, Intensity, Spot, Notes) VALUES (@UserId, @Date, @Minutes, @Intensity, @Spot, @Notes)",
            Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@Date", SqlDbType.Date) With {.Value = target},
            Db.Param("@Minutes", minutes),
            Db.Param("@Intensity", intensity),
            Db.Param("@Spot", If(cleanSpot.Length = 0, Nothing, cleanSpot)),
            Db.Param("@Notes", If(cleanNotes.Length = 0, Nothing, cleanNotes)))
        Return ""
    End Function

    ''' <summary>Borra una sesión de surf del propio usuario.</summary>
    Public Shared Function Delete(userId As Integer, surfSessionId As Integer) As Boolean
        Return Db.Execute("DELETE FROM dbo.SurfSessions WHERE SurfSessionId = @Id AND UserId = @UserId",
                          Db.Param("@Id", surfSessionId), Db.Param("@UserId", userId)) > 0
    End Function

End Class

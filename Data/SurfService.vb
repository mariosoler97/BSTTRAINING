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
            "SELECT SurfSessionId, SessionDate, DurationMinutes, Intensity, Spot, SpotKey, SpotLatitude, SpotLongitude, Notes, CreatedAt FROM dbo.SurfSessions " &
            "WHERE UserId = @UserId AND SessionDate >= @From AND SessionDate < @To " &
            "ORDER BY SessionDate DESC, SurfSessionId DESC",
            Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@From", SqlDbType.Date) With {.Value = fromDate.Date},
            New SqlClient.SqlParameter("@To", SqlDbType.Date) With {.Value = toDate.Date})
        Dim user = UserService.GetById(userId)
        Dim weight = If(user IsNot Nothing, user.WeightKg, Nothing)
        Dim result As New List(Of SurfSession)
        Dim conditions = If(table.Rows.Count > 0, SurfConditionsService.GetForUser(userId, fromDate, toDate),
                            New Dictionary(Of Integer, SurfConditions))
        For Each row As DataRow In table.Rows
            Dim session As New SurfSession With {
                .SurfSessionId = Db.IntValue(row, "SurfSessionId"),
                .SessionDate = Db.DateValue(row, "SessionDate"),
                .DurationMinutes = Db.IntValue(row, "DurationMinutes"),
                .Intensity = Db.IntValue(row, "Intensity", 2),
                .Spot = Db.StringValue(row, "Spot"),
                .SpotKey = If(row.IsNull("SpotKey"), Nothing, CStr(row("SpotKey"))),
                .SpotLatitude = If(row.IsNull("SpotLatitude"), CType(Nothing, Double?), Convert.ToDouble(row("SpotLatitude"), CultureInfo.InvariantCulture)),
                .SpotLongitude = If(row.IsNull("SpotLongitude"), CType(Nothing, Double?), Convert.ToDouble(row("SpotLongitude"), CultureInfo.InvariantCulture)),
                .Notes = Db.StringValue(row, "Notes"),
                .CreatedAt = Db.DateValue(row, "CreatedAt")
            }
            Dim found As SurfConditions = Nothing
            If conditions.TryGetValue(session.SurfSessionId, found) Then session.Conditions = found
            session.Calories = CalorieEstimator.Estimate(CalorieEstimator.SurfMet(session.Intensity), weight, session.DurationMinutes * 60)
            result.Add(session)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Apunta una sesión de surf. Devuelve el error o "". El spot es una clave de SurfSpots (se guardan su
    ''' nombre y coordenadas) o SurfSpots.CustomKey con el nombre escrito y, si se marcó en el mapa, el punto.
    ''' </summary>
    Public Shared Function Add(userId As Integer, sessionDate As Date, minutes As Integer, intensity As Integer,
                               spotKey As String, customName As String, customLat As Double?, customLon As Double?,
                               notes As String) As String
        Dim target = sessionDate.Date
        If target > Date.Today Then Return "Solo se apuntan sesiones ya hechas: la fecha no puede ser futura."
        If target < Date.Today.AddDays(-MaxDaysBack) Then Return "La fecha no puede ser de hace más de un año."
        If minutes < MinMinutes OrElse minutes > MaxMinutes Then Return "La duración va de " & MinMinutes.ToString(CultureInfo.InvariantCulture) & " a " & MaxMinutes.ToString(CultureInfo.InvariantCulture) & " minutos."
        If intensity < 1 OrElse intensity > 3 Then Return "Elige la intensidad."
        Dim cleanSpot As String
        Dim savedKey As String = Nothing
        Dim lat As Double? = Nothing
        Dim lon As Double? = Nothing
        Dim listed = SurfSpots.Find(spotKey)
        If listed IsNot Nothing Then
            cleanSpot = listed.Name
            savedKey = listed.Key
            lat = listed.Latitude
            lon = listed.Longitude
        ElseIf String.Equals(spotKey, SurfSpots.CustomKey, StringComparison.OrdinalIgnoreCase) Then
            cleanSpot = If(customName, "").Trim()
            If cleanSpot.Length = 0 Then Return "Escribe el nombre del sitio donde surfeaste."
            If customLat.HasValue AndAlso customLon.HasValue Then
                If customLat.Value < -90 OrElse customLat.Value > 90 OrElse customLon.Value < -180 OrElse customLon.Value > 180 Then
                    Return "El punto marcado en el mapa no es válido."
                End If
                lat = Math.Round(customLat.Value, 5)
                lon = Math.Round(customLon.Value, 5)
            End If
        Else
            Return "Elige el spot."
        End If
        Dim cleanNotes = If(notes, "").Trim()
        If cleanSpot.Length > MaxSpotLength Then cleanSpot = cleanSpot.Substring(0, MaxSpotLength)
        If cleanNotes.Length > MaxNotesLength Then cleanNotes = cleanNotes.Substring(0, MaxNotesLength)

        Dim newId = Db.Scalar(Of Integer)(
            "INSERT INTO dbo.SurfSessions (UserId, SessionDate, DurationMinutes, Intensity, Spot, SpotKey, SpotLatitude, SpotLongitude, Notes) " &
            "OUTPUT INSERTED.SurfSessionId " &
            "VALUES (@UserId, @Date, @Minutes, @Intensity, @Spot, @SpotKey, @Lat, @Lon, @Notes)",
            Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@Date", SqlDbType.Date) With {.Value = target},
            Db.Param("@Minutes", minutes),
            Db.Param("@Intensity", intensity),
            Db.Param("@Spot", If(cleanSpot.Length = 0, Nothing, cleanSpot)),
            Db.Param("@SpotKey", savedKey),
            CoordParam("@Lat", lat),
            CoordParam("@Lon", lon),
            Db.Param("@Notes", If(cleanNotes.Length = 0, Nothing, cleanNotes)))
        ' Condiciones del día en el spot (Open-Meteo). Si no responde, se completan al volver a Surf.aspx.
        If lat.HasValue AndAlso newId > 0 Then SurfConditionsService.FetchAndSave(userId, newId)
        Return ""
    End Function

    Private Shared Function CoordParam(name As String, value As Double?) As SqlClient.SqlParameter
        Return New SqlClient.SqlParameter(name, SqlDbType.Decimal) With {
            .Precision = 8, .Scale = 5,
            .Value = If(value.HasValue, CObj(CDec(value.Value)), DBNull.Value)}
    End Function

    ''' <summary>Borra una sesión de surf del propio usuario.</summary>
    Public Shared Function Delete(userId As Integer, surfSessionId As Integer) As Boolean
        Return Db.Execute("DELETE FROM dbo.SurfSessions WHERE SurfSessionId = @Id AND UserId = @UserId",
                          Db.Param("@Id", surfSessionId), Db.Param("@UserId", userId)) > 0
    End Function

End Class

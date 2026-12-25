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
            "SELECT SurfSessionId, SessionDate, DurationMinutes, Spot, SpotKey, SpotLatitude, SpotLongitude, Notes, CreatedAt, WaveEnergy, WaveEnergySource FROM dbo.SurfSessions " &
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
                .Spot = Db.StringValue(row, "Spot"),
                .SpotKey = If(row.IsNull("SpotKey"), Nothing, CStr(row("SpotKey"))),
                .SpotLatitude = If(row.IsNull("SpotLatitude"), CType(Nothing, Double?), Convert.ToDouble(row("SpotLatitude"), CultureInfo.InvariantCulture)),
                .SpotLongitude = If(row.IsNull("SpotLongitude"), CType(Nothing, Double?), Convert.ToDouble(row("SpotLongitude"), CultureInfo.InvariantCulture)),
                .Notes = Db.StringValue(row, "Notes"),
                .CreatedAt = Db.DateValue(row, "CreatedAt"),
                .WaveEnergy = If(row.IsNull("WaveEnergy"), CType(Nothing, Integer?), Db.IntValue(row, "WaveEnergy")),
                .WaveEnergySource = Db.StringValue(row, "WaveEnergySource")
            }
            Dim found As SurfConditions = Nothing
            If conditions.TryGetValue(session.SurfSessionId, found) Then session.Conditions = found
            session.Calories = CalorieEstimator.Estimate(CalorieEstimator.SurfMet, weight, session.DurationMinutes * 60)
            result.Add(session)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Apunta una sesión de surf. Devuelve el error o "". El spot es una clave de SurfSpots (se guardan su
    ''' nombre y coordenadas) o SurfSpots.CustomKey con el nombre escrito y, si se marcó en el mapa, el punto.
    ''' Si la sesión es de hoy se copia la energía de Surf-Forecast de <paramref name="slot"/>; <paramref name="energy"/>
    ''' dice si se pudo y, si no, por qué.
    ''' </summary>
    Public Shared Function Add(userId As Integer, sessionDate As Date, minutes As Integer,
                               spotKey As String, customName As String, customLat As Double?, customLon As Double?,
                               notes As String, slot As String,
                               ByRef newId As Integer, ByRef energy As SurfEnergyResult) As String
        newId = 0
        energy = Nothing
        Dim target = sessionDate.Date
        If target > Date.Today Then Return "Solo se apuntan sesiones ya hechas: la fecha no puede ser futura."
        If target < Date.Today.AddDays(-MaxDaysBack) Then Return "La fecha no puede ser de hace más de un año."
        If minutes < MinMinutes OrElse minutes > MaxMinutes Then Return "La duración va de " & MinMinutes.ToString(CultureInfo.InvariantCulture) & " a " & MaxMinutes.ToString(CultureInfo.InvariantCulture) & " minutos."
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

        newId = Db.Scalar(Of Integer)(
            "INSERT INTO dbo.SurfSessions (UserId, SessionDate, DurationMinutes, Spot, SpotKey, SpotLatitude, SpotLongitude, Notes) " &
            "OUTPUT INSERTED.SurfSessionId " &
            "VALUES (@UserId, @Date, @Minutes, @Spot, @SpotKey, @Lat, @Lon, @Notes)",
            Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@Date", SqlDbType.Date) With {.Value = target},
            Db.Param("@Minutes", minutes),
            Db.Param("@Spot", If(cleanSpot.Length = 0, Nothing, cleanSpot)),
            Db.Param("@SpotKey", savedKey),
            CoordParam("@Lat", lat),
            CoordParam("@Lon", lon),
            Db.Param("@Notes", If(cleanNotes.Length = 0, Nothing, cleanNotes)))
        ' Condiciones del día en el spot (Open-Meteo). Si no responde, se completan al volver a Surf.aspx.
        ' La energía se pide a la vez, en otro hilo, para no sumar las dos esperas.
        Dim today = Date.Today
        Dim wantedSlot = SurfEnergyService.CleanSlot(slot, DateTime.Now)
        Dim energyTask = System.Threading.Tasks.Task.Run(Function() SurfEnergyService.Fetch(savedKey, target, today, wantedSlot))
        If lat.HasValue AndAlso newId > 0 Then SurfConditionsService.FetchAndSave(userId, newId)
        energy = energyTask.GetAwaiter().GetResult()
        If energy.Energy.HasValue Then SaveEnergy(userId, newId, energy.Energy, wantedSlot)
        Return ""
    End Function

    ''' <summary>Energía escrita a mano en una sesión del propio usuario (Nothing la quita). Devuelve el error o "".</summary>
    Public Shared Function SetEnergy(userId As Integer, surfSessionId As Integer, energy As Integer?) As String
        If energy.HasValue AndAlso (energy.Value < 0 OrElse energy.Value > SurfEnergyService.MaxEnergy) Then
            Return "La energía va de 0 a " & SurfEnergyService.MaxEnergy.ToString("N0", CultureInfo.GetCultureInfo("es-ES")) & " kJ."
        End If
        If Not SaveEnergy(userId, surfSessionId, energy, If(energy.HasValue, SurfEnergyService.SourceManual, Nothing)) Then
            Return "No se ha encontrado la sesión."
        End If
        Return ""
    End Function

    Private Shared Function SaveEnergy(userId As Integer, surfSessionId As Integer, energy As Integer?, source As String) As Boolean
        Return Db.Execute("UPDATE dbo.SurfSessions SET WaveEnergy = @Energy, WaveEnergySource = @Source WHERE SurfSessionId = @Id AND UserId = @UserId",
                          New SqlClient.SqlParameter("@Energy", SqlDbType.Int) With {.Value = If(energy.HasValue, CObj(energy.Value), DBNull.Value)},
                          New SqlClient.SqlParameter("@Source", SqlDbType.NVarChar, 10) With {.Value = If(source Is Nothing, CObj(DBNull.Value), source)},
                          Db.Param("@Id", surfSessionId), Db.Param("@UserId", userId)) > 0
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

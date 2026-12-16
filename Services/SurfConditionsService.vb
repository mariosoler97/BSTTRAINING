Imports System.Data
Imports System.Globalization
Imports System.IO
Imports System.Net
Imports System.Web.Script.Serialization

''' <summary>Pleamar o bajamar del día en el spot (hora local del spot).</summary>
Public Class SurfTide
    Public Property TideTime As DateTime
    ''' <summary>Altura sobre el nivel medio del mar (no sobre la bajamar más baja), en metros.</summary>
    Public Property HeightMeters As Double
    Public Property IsHigh As Boolean
End Class

''' <summary>Condiciones del día en el spot: resumen de las horas de luz (7-20 h, hora local) y mareas.</summary>
Public Class SurfConditions
    Public Property WaveHeight As Double?
    Public Property WaveHeightMax As Double?
    Public Property WavePeriod As Double?
    Public Property WaveDirection As Integer?
    Public Property SwellHeight As Double?
    Public Property SwellPeriod As Double?
    Public Property SwellDirection As Integer?
    ''' <summary>Viento medio a 10 m, km/h.</summary>
    Public Property WindSpeed As Double?
    ''' <summary>Racha máxima, km/h.</summary>
    Public Property WindGusts As Double?
    ''' <summary>De dónde viene el viento, en grados (0 = norte).</summary>
    Public Property WindDirection As Integer?
    ''' <summary>Dirección del viento en texto (N, NNE, NE… O, NO).</summary>
    Public Property WindDirectionText As String
    Public Property WaterTemperature As Double?
    Public Property Source As String = SurfConditionsService.SourceName
    Public Property Tides As New List(Of SurfTide)

    Public ReadOnly Property HasData As Boolean
        Get
            Return WaveHeight.HasValue OrElse WindSpeed.HasValue OrElse Tides.Count > 0
        End Get
    End Property
End Class

''' <summary>
''' Condiciones de una sesión de surf (0.58.0). Se piden a Open-Meteo (gratis, sin clave, uso no comercial con
''' atribución CC BY 4.0) al apuntar la sesión: olas y mareas de la API Marine y viento de la API de
''' previsiones históricas. Las mareas salen de la curva del nivel del mar (aproximadas: resolución de unos
''' 8 km, no sirven para navegar). Si Open-Meteo no responde, la sesión se guarda igual y se completa después.
''' </summary>
Public NotInheritable Class SurfConditionsService

    Private Sub New()
    End Sub

    Public Const SourceName As String = "Open-Meteo"
    Private Const MarineUrl As String = "https://marine-api.open-meteo.com/v1/marine"
    Private Const WindUrl As String = "https://historical-forecast-api.open-meteo.com/v1/forecast"
    Private Const TimeoutMs As Integer = 6000
    ''' <summary>Horas de luz que se resumen (hora local del spot, incluidas).</summary>
    Private Const FirstHour As Integer = 7
    Private Const LastHour As Integer = 20

    Private Shared ReadOnly Cardinals As String() =
        {"N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSO", "SO", "OSO", "O", "ONO", "NO", "NNO"}

    ''' <summary>Dirección en grados → texto de 16 rumbos en español (O = oeste).</summary>
    Public Shared Function CardinalOf(degrees As Integer) As String
        Dim index = CInt(Math.Floor(((degrees Mod 360 + 360) Mod 360) / 22.5 + 0.5)) Mod 16
        Return Cardinals(index)
    End Function

    ' ------------------------------------------------------------------ Guardar / leer

    ''' <summary>
    ''' Pide y guarda las condiciones de una sesión del usuario si tiene coordenadas y aún no las tiene.
    ''' Devuelve False si Open-Meteo no respondió (se reintentará).
    ''' </summary>
    Public Shared Function FetchAndSave(userId As Integer, surfSessionId As Integer) As Boolean
        Dim table = Db.Query(
            "SELECT SessionDate, SpotLatitude, SpotLongitude FROM dbo.SurfSessions s " &
            "WHERE s.SurfSessionId = @Id AND s.UserId = @UserId AND s.SpotLatitude IS NOT NULL " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.SurfConditions c WHERE c.SurfSessionId = s.SurfSessionId)",
            Db.Param("@Id", surfSessionId), Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then Return True
        Dim row = table.Rows(0)
        Dim conditions = Fetch(Convert.ToDouble(row("SpotLatitude"), CultureInfo.InvariantCulture),
                               Convert.ToDouble(row("SpotLongitude"), CultureInfo.InvariantCulture),
                               CDate(row("SessionDate")).Date)
        If conditions Is Nothing Then Return False
        Save(surfSessionId, conditions)
        Return True
    End Function

    ''' <summary>Completa como mucho <paramref name="max"/> sesiones del usuario que se quedaron sin condiciones.</summary>
    Public Shared Sub FillMissing(userId As Integer, fromDate As Date, toDate As Date, max As Integer)
        Dim table = Db.Query(
            "SELECT TOP (@Max) s.SurfSessionId FROM dbo.SurfSessions s " &
            "WHERE s.UserId = @UserId AND s.SpotLatitude IS NOT NULL AND s.SessionDate >= @From AND s.SessionDate < @To " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.SurfConditions c WHERE c.SurfSessionId = s.SurfSessionId) " &
            "ORDER BY s.SessionDate DESC",
            Db.Param("@Max", max), Db.Param("@UserId", userId),
            New SqlClient.SqlParameter("@From", SqlDbType.Date) With {.Value = fromDate.Date},
            New SqlClient.SqlParameter("@To", SqlDbType.Date) With {.Value = toDate.Date})
        For Each row As DataRow In table.Rows
            ' Si Open-Meteo no responde, no se insiste con las demás en esta visita.
            If Not FetchAndSave(userId, Db.IntValue(row, "SurfSessionId")) Then Exit For
        Next
    End Sub

    Private Shared Sub Save(surfSessionId As Integer, c As SurfConditions)
        Using connection = Db.OpenConnection()
            Using tx = connection.BeginTransaction()
                Using command As New SqlClient.SqlCommand(
                    "IF NOT EXISTS (SELECT 1 FROM dbo.SurfConditions WHERE SurfSessionId = @Id) " &
                    "INSERT INTO dbo.SurfConditions (SurfSessionId, WaveHeight, WaveHeightMax, WavePeriod, WaveDirection, " &
                    "SwellHeight, SwellPeriod, SwellDirection, WindSpeed, WindGusts, WindDirection, WindDirectionText, WaterTemperature, Source) " &
                    "VALUES (@Id, @WaveHeight, @WaveHeightMax, @WavePeriod, @WaveDirection, @SwellHeight, @SwellPeriod, @SwellDirection, " &
                    "@WindSpeed, @WindGusts, @WindDirection, @WindDirectionText, @WaterTemperature, @Source)", connection, tx)
                    Db.AddParameters(command, {
                        Db.Param("@Id", surfSessionId),
                        DecimalParam("@WaveHeight", c.WaveHeight, 4, 2),
                        DecimalParam("@WaveHeightMax", c.WaveHeightMax, 4, 2),
                        DecimalParam("@WavePeriod", c.WavePeriod, 4, 1),
                        Db.Param("@WaveDirection", NullableObj(c.WaveDirection)),
                        DecimalParam("@SwellHeight", c.SwellHeight, 4, 2),
                        DecimalParam("@SwellPeriod", c.SwellPeriod, 4, 1),
                        Db.Param("@SwellDirection", NullableObj(c.SwellDirection)),
                        DecimalParam("@WindSpeed", c.WindSpeed, 5, 1),
                        DecimalParam("@WindGusts", c.WindGusts, 5, 1),
                        Db.Param("@WindDirection", NullableObj(c.WindDirection)),
                        Db.Param("@WindDirectionText", c.WindDirectionText),
                        DecimalParam("@WaterTemperature", c.WaterTemperature, 4, 1),
                        Db.Param("@Source", c.Source)})
                    If command.ExecuteNonQuery() <= 0 Then
                        tx.Rollback()
                        Return
                    End If
                End Using
                For Each tide In c.Tides
                    Using command As New SqlClient.SqlCommand(
                        "INSERT INTO dbo.SurfTides (SurfSessionId, TideTime, HeightMeters, IsHigh) VALUES (@Id, @Time, @Height, @High)", connection, tx)
                        Db.AddParameters(command, {
                            Db.Param("@Id", surfSessionId),
                            New SqlClient.SqlParameter("@Time", SqlDbType.DateTime2) With {.Value = tide.TideTime},
                            DecimalParam("@Height", tide.HeightMeters, 4, 2),
                            Db.Param("@High", tide.IsHigh)})
                        command.ExecuteNonQuery()
                    End Using
                Next
                tx.Commit()
            End Using
        End Using
    End Sub

    ''' <summary>Condiciones guardadas de las sesiones del usuario entre dos fechas, por SurfSessionId.</summary>
    Public Shared Function GetForUser(userId As Integer, fromDate As Date, toDate As Date) As Dictionary(Of Integer, SurfConditions)
        Dim result As New Dictionary(Of Integer, SurfConditions)
        Dim fromParam = Function() New SqlClient.SqlParameter("@From", SqlDbType.Date) With {.Value = fromDate.Date}
        Dim toParam = Function() New SqlClient.SqlParameter("@To", SqlDbType.Date) With {.Value = toDate.Date}
        Dim rows = Db.Query(
            "SELECT c.* FROM dbo.SurfConditions c JOIN dbo.SurfSessions s ON s.SurfSessionId = c.SurfSessionId " &
            "WHERE s.UserId = @UserId AND s.SessionDate >= @From AND s.SessionDate < @To",
            Db.Param("@UserId", userId), fromParam(), toParam())
        For Each row As DataRow In rows.Rows
            result(Db.IntValue(row, "SurfSessionId")) = New SurfConditions With {
                .WaveHeight = NullableDouble(row, "WaveHeight"),
                .WaveHeightMax = NullableDouble(row, "WaveHeightMax"),
                .WavePeriod = NullableDouble(row, "WavePeriod"),
                .WaveDirection = Db.NullableInt(row, "WaveDirection"),
                .SwellHeight = NullableDouble(row, "SwellHeight"),
                .SwellPeriod = NullableDouble(row, "SwellPeriod"),
                .SwellDirection = Db.NullableInt(row, "SwellDirection"),
                .WindSpeed = NullableDouble(row, "WindSpeed"),
                .WindGusts = NullableDouble(row, "WindGusts"),
                .WindDirection = Db.NullableInt(row, "WindDirection"),
                .WindDirectionText = If(row.IsNull("WindDirectionText"), Nothing, CStr(row("WindDirectionText"))),
                .WaterTemperature = NullableDouble(row, "WaterTemperature"),
                .Source = Db.StringValue(row, "Source", SourceName)}
        Next
        If result.Count = 0 Then Return result
        Dim tides = Db.Query(
            "SELECT t.SurfSessionId, t.TideTime, t.HeightMeters, t.IsHigh FROM dbo.SurfTides t " &
            "JOIN dbo.SurfSessions s ON s.SurfSessionId = t.SurfSessionId " &
            "WHERE s.UserId = @UserId AND s.SessionDate >= @From AND s.SessionDate < @To ORDER BY t.TideTime",
            Db.Param("@UserId", userId), fromParam(), toParam())
        For Each row As DataRow In tides.Rows
            Dim owner As SurfConditions = Nothing
            If result.TryGetValue(Db.IntValue(row, "SurfSessionId"), owner) Then
                owner.Tides.Add(New SurfTide With {
                    .TideTime = Db.DateValue(row, "TideTime"),
                    .HeightMeters = Convert.ToDouble(row("HeightMeters"), CultureInfo.InvariantCulture),
                    .IsHigh = Db.BoolValue(row, "IsHigh")})
            End If
        Next
        Return result
    End Function

    ' ------------------------------------------------------------------ Open-Meteo

    ''' <summary>Pide las condiciones del día; Nothing si Open-Meteo no responde o la respuesta no se entiende.</summary>
    Public Shared Function Fetch(latitude As Double, longitude As Double, day As Date) As SurfConditions
        Dim inv = CultureInfo.InvariantCulture
        Dim coords = "latitude=" & latitude.ToString("0.#####", inv) & "&longitude=" & longitude.ToString("0.#####", inv)
        ' Mareas: del día anterior al siguiente para detectar pleamares y bajamares cerca de medianoche.
        Dim marine = GetJson(MarineUrl & "?" & coords &
            "&hourly=wave_height,wave_period,wave_direction,swell_wave_height,swell_wave_period,swell_wave_direction,sea_surface_temperature,sea_level_height_msl" &
            "&start_date=" & day.AddDays(-1).ToString("yyyy-MM-dd", inv) & "&end_date=" & day.AddDays(1).ToString("yyyy-MM-dd", inv) &
            "&timezone=auto&cell_selection=sea")
        Dim wind = GetJson(WindUrl & "?" & coords &
            "&hourly=wind_speed_10m,wind_direction_10m,wind_gusts_10m" &
            "&start_date=" & day.ToString("yyyy-MM-dd", inv) & "&end_date=" & day.ToString("yyyy-MM-dd", inv) & "&timezone=auto")
        If marine Is Nothing AndAlso wind Is Nothing Then Return Nothing

        Dim result As New SurfConditions()
        If marine IsNot Nothing Then
            Dim times = ReadTimes(marine)
            Dim daylight = HoursOf(times, day)
            result.WaveHeight = Round(Average(ReadSeries(marine, "wave_height"), daylight), 2)
            result.WaveHeightMax = Round(Max(ReadSeries(marine, "wave_height"), daylight), 2)
            result.WavePeriod = Round(Average(ReadSeries(marine, "wave_period"), daylight), 1)
            result.WaveDirection = MeanDirection(ReadSeries(marine, "wave_direction"), daylight)
            result.SwellHeight = Round(Average(ReadSeries(marine, "swell_wave_height"), daylight), 2)
            result.SwellPeriod = Round(Average(ReadSeries(marine, "swell_wave_period"), daylight), 1)
            result.SwellDirection = MeanDirection(ReadSeries(marine, "swell_wave_direction"), daylight)
            result.WaterTemperature = Round(Average(ReadSeries(marine, "sea_surface_temperature"), daylight), 1)
            result.Tides = FindTides(times, ReadSeries(marine, "sea_level_height_msl"), day)
        End If
        If wind IsNot Nothing Then
            Dim daylight = HoursOf(ReadTimes(wind), day)
            result.WindSpeed = Round(Average(ReadSeries(wind, "wind_speed_10m"), daylight), 1)
            result.WindGusts = Round(Max(ReadSeries(wind, "wind_gusts_10m"), daylight), 1)
            result.WindDirection = MeanDirection(ReadSeries(wind, "wind_direction_10m"), daylight)
            If result.WindDirection.HasValue Then result.WindDirectionText = CardinalOf(result.WindDirection.Value)
        End If
        ' Fuera de rango para las columnas (datos raros): se descarta el valor.
        If result.WaveHeight.HasValue AndAlso result.WaveHeight.Value >= 100 Then result.WaveHeight = Nothing
        If result.WaveHeightMax.HasValue AndAlso result.WaveHeightMax.Value >= 100 Then result.WaveHeightMax = Nothing
        If result.SwellHeight.HasValue AndAlso result.SwellHeight.Value >= 100 Then result.SwellHeight = Nothing
        result.Tides = result.Tides.Where(Function(t) Math.Abs(t.HeightMeters) < 100).ToList()
        Return result
    End Function

    Private Shared Function GetJson(url As String) As Dictionary(Of String, Object)
        Try
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            Dim request = CType(WebRequest.Create(url), HttpWebRequest)
            request.Method = "GET"
            request.Timeout = TimeoutMs
            request.ReadWriteTimeout = TimeoutMs
            request.UserAgent = "BSTTraining/" & AppVersion.Display
            request.Accept = "application/json"
            Using response = CType(request.GetResponse(), HttpWebResponse)
                Using reader As New StreamReader(response.GetResponseStream())
                    Dim serializer As New JavaScriptSerializer With {.MaxJsonLength = 4 * 1024 * 1024}
                    Return TryCast(serializer.DeserializeObject(reader.ReadToEnd()), Dictionary(Of String, Object))
                End Using
            End Using
        Catch ex As WebException
            Return Nothing
        Catch ex As IOException
            Return Nothing
        Catch ex As ArgumentException
            Return Nothing
        Catch ex As InvalidOperationException
            Return Nothing
        End Try
    End Function

    Private Shared Function Hourly(json As Dictionary(Of String, Object)) As Dictionary(Of String, Object)
        Dim value As Object = Nothing
        If json Is Nothing OrElse Not json.TryGetValue("hourly", value) Then Return Nothing
        Return TryCast(value, Dictionary(Of String, Object))
    End Function

    Private Shared Function ReadTimes(json As Dictionary(Of String, Object)) As List(Of DateTime)
        Dim result As New List(Of DateTime)
        Dim h = Hourly(json)
        Dim value As Object = Nothing
        If h Is Nothing OrElse Not h.TryGetValue("time", value) Then Return result
        For Each item In CType(value, IEnumerable)
            Dim parsed As DateTime
            If DateTime.TryParseExact(CStr(item), "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, parsed) Then
                result.Add(parsed)
            Else
                result.Add(DateTime.MinValue)
            End If
        Next
        Return result
    End Function

    Private Shared Function ReadSeries(json As Dictionary(Of String, Object), name As String) As List(Of Double?)
        Dim result As New List(Of Double?)
        Dim h = Hourly(json)
        Dim value As Object = Nothing
        If h Is Nothing OrElse Not h.TryGetValue(name, value) OrElse value Is Nothing Then Return result
        For Each item In CType(value, IEnumerable)
            If item Is Nothing Then
                result.Add(Nothing)
            Else
                Dim number = Convert.ToDouble(item, CultureInfo.InvariantCulture)
                result.Add(If(Double.IsNaN(number) OrElse Double.IsInfinity(number), CType(Nothing, Double?), number))
            End If
        Next
        Return result
    End Function

    ''' <summary>Índices de las horas de luz del día pedido.</summary>
    Private Shared Function HoursOf(times As List(Of DateTime), day As Date) As List(Of Integer)
        Dim result As New List(Of Integer)
        For i = 0 To times.Count - 1
            If times(i).Date = day.Date AndAlso times(i).Hour >= FirstHour AndAlso times(i).Hour <= LastHour Then result.Add(i)
        Next
        Return result
    End Function

    Private Shared Function Values(data As List(Of Double?), indexes As List(Of Integer)) As List(Of Double)
        Return indexes.Where(Function(i) i < data.Count AndAlso data(i).HasValue).Select(Function(i) data(i).Value).ToList()
    End Function

    Private Shared Function Average(data As List(Of Double?), indexes As List(Of Integer)) As Double?
        Dim list = Values(data, indexes)
        Return If(list.Count = 0, CType(Nothing, Double?), list.Average())
    End Function

    Private Shared Function Max(data As List(Of Double?), indexes As List(Of Integer)) As Double?
        Dim list = Values(data, indexes)
        Return If(list.Count = 0, CType(Nothing, Double?), list.Max())
    End Function

    ''' <summary>Media de direcciones con vectores (la media de 350° y 10° es 0°, no 180°).</summary>
    Private Shared Function MeanDirection(data As List(Of Double?), indexes As List(Of Integer)) As Integer?
        Dim list = Values(data, indexes)
        If list.Count = 0 Then Return Nothing
        Dim x = list.Sum(Function(d) Math.Sin(d * Math.PI / 180))
        Dim y = list.Sum(Function(d) Math.Cos(d * Math.PI / 180))
        If Math.Abs(x) < 0.000001 AndAlso Math.Abs(y) < 0.000001 Then Return Nothing
        Dim degrees = Math.Atan2(x, y) * 180 / Math.PI
        Return CInt(Math.Round((degrees + 360) Mod 360)) Mod 360
    End Function

    Private Shared Function Round(value As Double?, digits As Integer) As Double?
        Return If(value.HasValue, Math.Round(value.Value, digits), CType(Nothing, Double?))
    End Function

    ''' <summary>
    ''' Pleamares y bajamares del día: máximos y mínimos locales de la curva horaria del nivel del mar,
    ''' afinados con una parábola por los tres puntos (hora y altura aproximadas).
    ''' </summary>
    Private Shared Function FindTides(times As List(Of DateTime), level As List(Of Double?), day As Date) As List(Of SurfTide)
        Dim result As New List(Of SurfTide)
        Dim count = Math.Min(times.Count, level.Count)
        For i = 1 To count - 2
            If Not (level(i - 1).HasValue AndAlso level(i).HasValue AndAlso level(i + 1).HasValue) Then Continue For
            Dim a = level(i - 1).Value, b = level(i).Value, c = level(i + 1).Value
            Dim isHigh = b > a AndAlso b >= c
            Dim isLow = b < a AndAlso b <= c
            If Not isHigh AndAlso Not isLow Then Continue For
            Dim denominator = a - 2 * b + c
            Dim offset = If(Math.Abs(denominator) < 0.000001, 0.0, 0.5 * (a - c) / denominator)
            offset = Math.Max(-0.5, Math.Min(0.5, offset))
            Dim height = b - 0.25 * (a - c) * offset
            Dim at = times(i).AddMinutes(offset * 60)
            at = New DateTime(at.Year, at.Month, at.Day, at.Hour, at.Minute, 0)
            If at.Date <> day.Date Then Continue For
            result.Add(New SurfTide With {.TideTime = at, .HeightMeters = Math.Round(height, 2), .IsHigh = isHigh})
        Next
        Return result
    End Function

    Private Shared Function NullableDouble(row As DataRow, column As String) As Double?
        If row.IsNull(column) Then Return Nothing
        Return Convert.ToDouble(row(column), CultureInfo.InvariantCulture)
    End Function

    Private Shared Function NullableObj(value As Integer?) As Object
        Return If(value.HasValue, CObj(value.Value), Nothing)
    End Function

    Private Shared Function DecimalParam(name As String, value As Double?, precision As Byte, scale As Byte) As SqlClient.SqlParameter
        Return New SqlClient.SqlParameter(name, SqlDbType.Decimal) With {
            .Precision = precision, .Scale = scale,
            .Value = If(value.HasValue, CObj(Math.Round(CDec(value.Value), scale)), DBNull.Value)}
    End Function

End Class

Imports System.Globalization
Imports System.IO
Imports System.Net
Imports System.Text.RegularExpressions
Imports System.Web
Imports System.Web.Caching
Imports System.Web.Script.Serialization

''' <summary>Resultado de pedir la energía de las olas a Surf-Forecast.</summary>
Public Class SurfEnergyResult
    ''' <summary>Energía en kJ (Nothing si no se ha podido saber).</summary>
    Public Property Energy As Integer?
    ''' <summary>Vacío si es la de la franja pedida; si no, SurfEnergyService.Reason*.</summary>
    Public Property Reason As String = ""
    ''' <summary>Franja a la que corresponde la energía: la pedida o, si ya no está publicada, la siguiente de ese día.</summary>
    Public Property Slot As String
End Class

''' <summary>
''' Energía de las olas (kJ) de Surf-Forecast (0.169). Una sola petición al guardar una sesión de hoy; la web no tiene
''' API ni días pasados, y quita las franjas de la mañana al actualizarse. Es la suma de todos los mares de la franja
''' («sumEnergy» de data-swell-tooltip). Si algo falla, la sesión se queda sin energía y se avisa. Solo se envía el
''' nombre del spot, nunca datos del usuario. Obligatorio citar la fuente.
''' </summary>
Public NotInheritable Class SurfEnergyService

    Private Sub New()
    End Sub

    Public Const SlotMorning As String = "AM"
    Public Const SlotAfternoon As String = "PM"
    Public Const SlotNight As String = "Night"
    ''' <summary>Valor de SurfSessions.WaveEnergySource cuando la escribió el usuario (solo en la 0.169; ya no se puede).</summary>
    Public Const SourceManual As String = "manual"
    Public Const MaxEnergy As Integer = 99999

    Public Const ReasonPast As String = "past"
    Public Const ReasonSpot As String = "spot"
    Public Const ReasonSlotGone As String = "slot"
    Public Const ReasonFailed As String = "fail"

    Private Const TimeoutMs As Integer = 8000
    Private Const MaxPageChars As Integer = 3 * 1024 * 1024
    Private Const CacheMinutes As Integer = 20

    ''' <summary>Clave de SurfSpots → nombre del spot en Surf-Forecast (comprobados el 25/12/2026).</summary>
    Private Shared ReadOnly Breaks As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
        {"bakio", "Bakio"}, {"mundaka", "Mundaka"}, {"laga", "Playade-Laga"}, {"ogeia", "Playade-Ogeia"},
        {"lekeitio", "Playade-Karraspio"}, {"gorliz", "Plentzia"}, {"barrika", "Playade-Barrika"}, {"menakoz", "Menakoz"},
        {"sopela", "Playade-Arrietara"}, {"la-salvaje", "La-Salvaje"}, {"deba", "Deba"}, {"zumaia", "Zumaya"},
        {"zarautz", "Zarautz"}, {"zurriola", "Zurriola-hondartza"},
        {"berria", "Playade-Berria"}, {"somo", "Playade-Somo"}, {"liencres", "Liencres"}, {"los-locos", "Los-Locos"},
        {"oyambre", "Playade-Oyambre"},
        {"vega", "Playade-Vega_1"}, {"rodiles", "Rodiles"}, {"gijon", "Playade-San-Lorenzo"}, {"xago", "Playade-Xago"},
        {"salinas", "Salinas"}, {"tapia", "Tapiade-Casariego"},
        {"pantin", "Pantin"}, {"doninos", "Playade-Doninos"}, {"razo", "Playade-Razo"}, {"a-lanzada", "Playade-Lanzada"},
        {"patos", "Playade-Patos"}, {"el-palmar", "Playa-El-Palmar"}, {"tarifa", "Los-Lances"},
        {"hendaye", "Hendaye-Plage"}, {"guethary", "Parlementia"}, {"cote-des-basques", "Cotedes-Basques"},
        {"grande-plage", "Grande-Plage"}, {"anglet", "Anglet-Les-Cavaliers"}, {"capbreton", "Capbreton-La-Pointe"},
        {"hossegor", "La-Graviere"}, {"seignosse", "Les-Estagnots"}, {"lacanau", "Lacanau-Ocean"},
        {"espinho", "Espinho"}, {"matosinhos", "Matosinhos"}, {"nazare", "Nazare"}, {"baleal", "Praiado-Baleal"},
        {"supertubos", "Supertubos"}, {"coxos", "Coxos"}, {"ribeira-dilhas", "Ribeira-Dilhas"},
        {"carcavelos", "Carcavelos"}, {"caparica", "Costada-Caparica"}, {"arrifana", "Arrifana"}, {"sagres", "Tonel"},
        {"fistral", "Fistral_North"}, {"croyde", "Croyde"}, {"thurso", "Thurso-East"},
        {"bundoran", "Bundoran"}, {"mullaghmore", "Mullaghmore"}, {"lahinch", "Lahinch"},
        {"unstad", "Unstad"}, {"varazze", "Varazze"}, {"capo-mannu", "Capo-Mannu"}, {"safi", "Safi-Garden"}
    }

    ''' <summary>Página del spot en Surf-Forecast, o Nothing si no lo tenemos localizado allí.</summary>
    Public Shared Function PageUrl(spotKey As String) As String
        Dim name As String = Nothing
        If String.IsNullOrWhiteSpace(spotKey) OrElse Not Breaks.TryGetValue(spotKey.Trim(), name) Then Return Nothing
        Return "https://www.surf-forecast.com/breaks/" & name & "/forecasts/latest/six_day"
    End Function

    ''' <summary>Franja válida; si no llega ninguna, la de esa hora (Surf-Forecast: hacia las 10, las 16 y las 22 h).</summary>
    Public Shared Function CleanSlot(value As String, now As DateTime) As String
        If value = SlotMorning OrElse value = SlotAfternoon OrElse value = SlotNight Then Return value
        If now.Hour < 14 Then Return SlotMorning
        Return If(now.Hour < 21, SlotAfternoon, SlotNight)
    End Function

    ''' <summary>«por la mañana», «por la tarde» o «por la noche»; vacío si no es una franja.</summary>
    Public Shared Function SlotText(slot As String) As String
        Select Case slot
            Case SlotMorning : Return "por la mañana"
            Case SlotAfternoon : Return "por la tarde"
            Case SlotNight : Return "por la noche"
            Case Else : Return ""
        End Select
    End Function

    ''' <summary>Energía de ese día y franja. Nunca lanza una excepción: si no se puede, dice por qué.</summary>
    Public Shared Function Fetch(spotKey As String, day As Date, today As Date, slot As String) As SurfEnergyResult
        If day.Date <> today.Date Then Return New SurfEnergyResult With {.Reason = ReasonPast}
        Dim url = PageUrl(spotKey)
        If url Is Nothing Then Return New SurfEnergyResult With {.Reason = ReasonSpot}
        Return Pick(GetSlots(url), day, slot)
    End Function

    ''' <summary>Elige la franja pedida o, si la web ya la ha quitado, la siguiente de ese día (Reason = slot, para decirlo).</summary>
    Public Shared Function Pick(slots As Dictionary(Of String, Integer), day As Date, slot As String) As SurfEnergyResult
        Dim prefix = day.ToString("dddd d ", CultureInfo.InvariantCulture)
        Dim energy As Integer
        If slots Is Nothing Then Return New SurfEnergyResult With {.Reason = ReasonFailed}
        If slots.TryGetValue(prefix & slot, energy) Then Return New SurfEnergyResult With {.Energy = energy, .Slot = slot}
        For Each other In New String() {SlotMorning, SlotAfternoon, SlotNight}
            If slots.TryGetValue(prefix & other, energy) Then
                Return New SurfEnergyResult With {.Energy = energy, .Slot = other, .Reason = ReasonSlotGone}
            End If
        Next
        Return New SurfEnergyResult With {.Reason = ReasonFailed}
    End Function

    Private Shared Function GetSlots(url As String) As Dictionary(Of String, Integer)
        Dim cacheKey = "surf-energy:" & url
        Dim cached = TryCast(HttpRuntime.Cache.Get(cacheKey), Dictionary(Of String, Integer))
        If cached IsNot Nothing Then Return cached
        Dim found = Parse(Download(url))
        If found.Count = 0 Then Return Nothing
        HttpRuntime.Cache.Insert(cacheKey, found, Nothing, DateTime.UtcNow.AddMinutes(CacheMinutes), Cache.NoSlidingExpiration)
        Return found
    End Function

    ''' <summary>«Friday 25 AM» → kJ de cada franja de la página.</summary>
    Public Shared Function Parse(html As String) As Dictionary(Of String, Integer)
        Dim result As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
        If String.IsNullOrEmpty(html) Then Return result
        Dim serializer As New JavaScriptSerializer()
        For Each match As Match In Regex.Matches(html, "data-swell-tooltip=""([^""]*)""")
            Try
                Dim cell = TryCast(serializer.DeserializeObject(HttpUtility.HtmlDecode(match.Groups(1).Value)), Dictionary(Of String, Object))
                Dim label As Object = Nothing
                Dim sum As Object = Nothing
                If cell Is Nothing OrElse Not cell.TryGetValue("date", label) OrElse Not cell.TryGetValue("sumEnergy", sum) Then Continue For
                If label Is Nothing OrElse sum Is Nothing Then Continue For
                Dim value = Convert.ToDouble(sum, CultureInfo.InvariantCulture)
                If value < 0 OrElse value > MaxEnergy Then Continue For
                Dim key = Regex.Replace(CStr(label).Trim(), "\s+", " ")
                If Not result.ContainsKey(key) Then result(key) = CInt(Math.Round(value))
            Catch ex As ArgumentException
            Catch ex As InvalidOperationException
            Catch ex As InvalidCastException
            Catch ex As FormatException
            End Try
        Next
        Return result
    End Function

    Private Shared Function Download(url As String) As String
        Try
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            Dim request = CType(WebRequest.Create(url), HttpWebRequest)
            request.Timeout = TimeoutMs
            request.ReadWriteTimeout = TimeoutMs
            request.AllowAutoRedirect = False
            request.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
            request.UserAgent = "BSTTraining/" & AppVersion.Display
            Using response = CType(request.GetResponse(), HttpWebResponse)
                If response.StatusCode <> HttpStatusCode.OK Then Return Nothing
                Using reader As New StreamReader(response.GetResponseStream(), System.Text.Encoding.UTF8)
                    Dim text As New System.Text.StringBuilder()
                    Dim buffer(16383) As Char
                    Dim read = reader.Read(buffer, 0, buffer.Length)
                    While read > 0 AndAlso text.Length < MaxPageChars
                        text.Append(buffer, 0, read)
                        read = reader.Read(buffer, 0, buffer.Length)
                    End While
                    Return text.ToString()
                End Using
            End Using
        Catch ex As WebException
            Return Nothing
        Catch ex As IOException
            Return Nothing
        Catch ex As InvalidOperationException
            Return Nothing
        End Try
    End Function

End Class

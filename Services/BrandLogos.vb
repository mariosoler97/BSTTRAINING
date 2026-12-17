Imports System.Collections.Concurrent
Imports System.Globalization
Imports System.IO
Imports System.Net

''' <summary>
''' Logotipos de supermercados y marcas para la lista de alimentos de MA'S FOOD TRACKER.
''' · Lista cerrada y propia: marca (o marca propia de un supermercado, p. ej. Hacendado → Mercadona) → web oficial.
'''   Nunca se pide una web que no esté aquí (el cliente solo manda la clave).
''' · El icono es el que publica la propia marca en su web (apple-touch-icon o favicon). Lo descarga el servidor,
'''   lo comprueba (tiene que ser una imagen de verdad, máx. 300 KB) y lo sirve Food/BrandLogo.ashx desde
'''   memoria (7 días; si no hay, se recuerda 12 h). Al navegador nunca le llega una petición a otra web.
''' · Solo se envía a esas webs una petición anónima a su portada: nunca datos del usuario.
''' Los logotipos son marcas de sus titulares; solo identifican el producto.
''' </summary>
Public NotInheritable Class BrandLogos

    Private Sub New()
    End Sub

    Private Const TimeoutMs As Integer = 6000
    Private Const MaxHtmlBytes As Integer = 1024 * 1024
    Private Const MaxImageBytes As Integer = 300 * 1024
    Private Const MaxFetchPerMinute As Integer = 20
    ''' <summary>Súbelo si cambia la forma de elegir el icono, para que los navegadores no usen el anterior.</summary>
    Public Const Revision As String = "1"

    ''' <summary>Clave → dominio de la web oficial.</summary>
    Private Shared ReadOnly Domains As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"mercadona", "mercadona.es"}, {"carrefour", "carrefour.es"}, {"lidl", "lidl.es"}, {"dia", "dia.es"},
        {"eroski", "eroski.es"}, {"consum", "consum.es"}, {"alcampo", "alcampo.es"}, {"aldi", "aldi.es"},
        {"elcorteingles", "elcorteingles.es"}, {"bonarea", "bonarea.com"}, {"froiz", "froiz.com"}, {"gadis", "gadis.es"},
        {"ahorramas", "ahorramas.com"}, {"condis", "condis.es"},
        {"danone", "danone.es"}, {"pascual", "lechepascual.es"}, {"cla", "centrallecheraasturiana.es"}, {"kaiku", "kaiku.es"},
        {"campofrio", "campofrio.es"}, {"elpozo", "elpozo.com"}, {"argal", "argal.com"}, {"gallo", "pastasgallo.es"},
        {"ybarra", "ybarra.es"}, {"calvo", "calvo.es"}, {"cuetara", "cuetara.es"},
        {"gullon", "gullon.es"}, {"colacao", "colacao.es"}, {"nocilla", "nocilla.es"}, {"bimbo", "bimbo.es"},
        {"kelloggs", "kelloggs.es"}, {"mahou", "mahou.es"}, {"estrelladamm", "estrelladamm.com"},
        {"cruzcampo", "cruzcampo.es"}, {"pescanova", "pescanova.es"}, {"findus", "findus.es"}, {"garciabaquero", "garciabaquero.com"},
        {"alpro", "alpro.com"}, {"oatly", "oatly.com"}, {"milka", "milka.es"}, {"philadelphia", "philadelphia.es"},
        {"hochland", "hochland.es"}, {"heinz", "heinz.es"}, {"knorr", "knorr.es"}, {"gallinablanca", "gallinablanca.es"}
    }

    ''' <summary>
    ''' Icono conocido de las webs que bloquean las peticiones automáticas a su portada (se prueba primero;
    ''' si deja de funcionar, se busca en la portada como en las demás).
    ''' </summary>
    Private Shared ReadOnly KnownIcons As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"dia.es", "https://www.dia.es/resources/favicon.ico"},
        {"kelloggs.es", "https://www.kelloggs.es/content/dam/kelloggs-favicon/favicon.ico"}
    }

    ''' <summary>Nombre de la marca tal como lo escribe Open Food Facts (sin tildes, minúsculas) → clave.</summary>
    Private Shared ReadOnly Aliases As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"mercadona", "mercadona"}, {"hacendado", "mercadona"},
        {"carrefour", "carrefour"}, {"carrefour bio", "carrefour"}, {"carrefour classic", "carrefour"}, {"carrefour extra", "carrefour"},
        {"lidl", "lidl"}, {"milbona", "lidl"}, {"pikok", "lidl"}, {"chef select", "lidl"}, {"alesto", "lidl"}, {"solevita", "lidl"},
        {"cien", "lidl"}, {"freeway", "lidl"}, {"crownfield", "lidl"}, {"italiamo", "lidl"}, {"vitasia", "lidl"},
        {"bellarom", "lidl"}, {"fin carre", "lidl"}, {"snack day", "lidl"}, {"sondey", "lidl"}, {"baresa", "lidl"}, {"kania", "lidl"},
        {"dia", "dia"}, {"dia%", "dia"}, {"delicious dia", "dia"}, {"bonte", "dia"},
        {"eroski", "eroski"}, {"eroski basic", "eroski"}, {"eroski seleqtia", "eroski"}, {"seleqtia", "eroski"}, {"belle", "eroski"},
        {"consum", "consum"},
        {"alcampo", "alcampo"}, {"auchan", "alcampo"}, {"produccion controlada auchan", "alcampo"},
        {"aldi", "aldi"}, {"milsani", "aldi"}, {"gut bio", "aldi"}, {"el horno de aldi", "aldi"}, {"special de aldi", "aldi"},
        {"el corte ingles", "elcorteingles"}, {"hipercor", "elcorteingles"}, {"aliada", "elcorteingles"},
        {"bonarea", "bonarea"}, {"bon area", "bonarea"}, {"froiz", "froiz"}, {"gadis", "gadis"}, {"ahorramas", "ahorramas"},
        {"condis", "condis"},
        {"danone", "danone"}, {"activia", "danone"}, {"actimel", "danone"}, {"danonino", "danone"}, {"oikos", "danone"},
        {"pascual", "pascual"}, {"leche pascual", "pascual"}, {"bifrutas", "pascual"},
        {"central lechera asturiana", "cla"}, {"kaiku", "kaiku"},
        {"campofrio", "campofrio"}, {"elpozo", "elpozo"}, {"el pozo", "elpozo"}, {"argal", "argal"},
        {"gallo", "gallo"}, {"pastas gallo", "gallo"}, {"ybarra", "ybarra"}, {"calvo", "calvo"},
        {"cuetara", "cuetara"}, {"gullon", "gullon"}, {"cola cao", "colacao"}, {"colacao", "colacao"}, {"nocilla", "nocilla"},
        {"bimbo", "bimbo"}, {"kellogg s", "kelloggs"}, {"kelloggs", "kelloggs"}, {"kellogg", "kelloggs"},
        {"mahou", "mahou"}, {"estrella damm", "estrelladamm"}, {"damm", "estrelladamm"},
        {"cruzcampo", "cruzcampo"}, {"pescanova", "pescanova"}, {"findus", "findus"}, {"garcia baquero", "garciabaquero"},
        {"alpro", "alpro"}, {"oatly", "oatly"}, {"milka", "milka"}, {"philadelphia", "philadelphia"},
        {"hochland", "hochland"}, {"heinz", "heinz"}, {"knorr", "knorr"}, {"gallina blanca", "gallinablanca"}
    }

    ''' <summary>Alias ordenados de más largo a más corto («eroski basic» antes que «eroski»).</summary>
    Private Shared ReadOnly OrderedAliases As List(Of KeyValuePair(Of String, String)) =
        Aliases.OrderByDescending(Function(a) a.Key.Length).ToList()

    Private Shared ReadOnly FetchLock As New Object()
    Private Shared ReadOnly FetchCalls As New Queue(Of DateTime)
    Private Shared ReadOnly KeyLocks As New ConcurrentDictionary(Of String, Object)(StringComparer.Ordinal)

    Private Shared ReadOnly Property Store As System.Web.Caching.Cache
        Get
            Return HttpRuntime.Cache
        End Get
    End Property

    ''' <summary>Imagen ya comprobada, lista para servir.</summary>
    Public NotInheritable Class LogoImage
        Public Property Bytes As Byte()
        Public Property ContentType As String
    End Class

    ''' <summary>Clave del logotipo de una marca («Hacendado», «Milbona, Lidl»…) o Nothing si no la conocemos.</summary>
    Public Shared Function KeyFor(brand As String) As String
        If String.IsNullOrWhiteSpace(brand) Then Return Nothing
        For Each part In brand.Split(","c)
            Dim normalized = Regex.Replace(FoodText.Normalize(part), "[^a-z0-9%]+", " ").Trim()
            If normalized.Length = 0 Then Continue For
            Dim exact As String = Nothing
            If Aliases.TryGetValue(normalized, exact) Then Return exact
            ' «Hacendado Mercadona», «Carrefour Bio Organic»: alias largos como palabras completas dentro del nombre
            ' (los cortos, como «dia» o «hero», solo si son el nombre entero).
            Dim padded = " " & normalized & " "
            For Each item In OrderedAliases
                If item.Key.Length >= 6 AndAlso padded.Contains(" " & item.Key & " ") Then Return item.Value
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>URL (relativa a Food/) del logotipo de la marca, o "" si no lo hay.</summary>
    Public Shared Function UrlFor(brand As String) As String
        Dim key = KeyFor(brand)
        If key Is Nothing Then Return ""
        If Store("brandlogo:none:" & key) IsNot Nothing Then Return ""
        Return "BrandLogo.ashx?b=" & key & "&v=" & Revision
    End Function

    Public Shared Function IsKnownKey(key As String) As Boolean
        Return Not String.IsNullOrEmpty(key) AndAlso Domains.ContainsKey(key)
    End Function

    ''' <summary>Logotipo de una clave conocida (de memoria o descargado ahora). Nothing si la web no tiene uno válido.</summary>
    Public Shared Function GetLogo(key As String) As LogoImage
        If Not IsKnownKey(key) Then Return Nothing
        Dim cached = TryCast(Store("brandlogo:" & key), LogoImage)
        If cached IsNot Nothing Then Return cached
        If Store("brandlogo:none:" & key) IsNot Nothing Then Return Nothing

        SyncLock KeyLocks.GetOrAdd(key, Function(k) New Object())
            cached = TryCast(Store("brandlogo:" & key), LogoImage)
            If cached IsNot Nothing Then Return cached
            If Store("brandlogo:none:" & key) IsNot Nothing Then Return Nothing
            If Not TryTake() Then Return Nothing ' sin marcar: se probará más tarde

            Dim logo = Download(Domains(key))
            If logo Is Nothing Then
                Store.Insert("brandlogo:none:" & key, True, Nothing, DateTime.UtcNow.AddHours(12), System.Web.Caching.Cache.NoSlidingExpiration)
            Else
                Store.Insert("brandlogo:" & key, logo, Nothing, DateTime.UtcNow.AddDays(7), System.Web.Caching.Cache.NoSlidingExpiration)
            End If
            Return logo
        End SyncLock
    End Function

    ''' <summary>Lee la portada, elige el mejor icono que declara (apple-touch-icon, el más grande…) y lo comprueba.</summary>
    Private Shared Function Download(domain As String) As LogoImage
        Dim known As String = Nothing
        If KnownIcons.TryGetValue(domain, known) Then
            Dim direct = GetImage(New Uri(known))
            If direct IsNot Nothing Then Return direct
        End If
        Dim home As Uri = Nothing
        Dim html = GetText(New Uri("https://www." & domain & "/"), home)
        Dim candidates As New List(Of Tuple(Of Integer, Uri))
        If html IsNot Nothing Then
            For Each tag As Match In Regex.Matches(html, "<link\b[^>]*>", RegexOptions.IgnoreCase)
                Dim rel = Attribute(tag.Value, "rel").ToLowerInvariant()
                Dim href = WebUtility.HtmlDecode(Attribute(tag.Value, "href"))
                If Not rel.Contains("icon") OrElse rel.Contains("mask") OrElse String.IsNullOrWhiteSpace(href) Then Continue For
                Dim target As Uri = Nothing
                If Not Uri.TryCreate(home, href.Trim(), target) OrElse Not IsSafe(target) Then Continue For
                Dim size = 0
                Dim sizeMatch = Regex.Match(Attribute(tag.Value, "sizes"), "(\d{2,4})x\d{2,4}")
                If sizeMatch.Success Then size = Math.Min(512, Integer.Parse(sizeMatch.Groups(1).Value, CultureInfo.InvariantCulture))
                Dim score = If(rel.Contains("apple-touch-icon"), 1000 + If(size = 0, 180, size), If(size > 0, size, 40))
                If target.AbsolutePath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) Then score = Math.Max(score, 600)
                candidates.Add(Tuple.Create(score, target))
            Next
        End If
        Dim root = If(home, New Uri("https://www." & domain & "/"))
        candidates.Add(Tuple.Create(0, New Uri(root, "/favicon.ico")))

        For Each candidate In candidates.OrderByDescending(Function(c) c.Item1).Select(Function(c) c.Item2).Distinct().Take(4)
            Dim logo = GetImage(candidate)
            If logo IsNot Nothing Then Return logo
        Next
        Return Nothing
    End Function

    Private Shared Function Attribute(tag As String, name As String) As String
        Dim match = Regex.Match(tag, "\b" & name & "\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase)
        If Not match.Success Then Return ""
        Return match.Groups(1).Value & match.Groups(2).Value & match.Groups(3).Value
    End Function

    ''' <summary>Solo http/https y nombres de dominio (nada de IP ni localhost).</summary>
    Private Shared Function IsSafe(target As Uri) As Boolean
        If target Is Nothing OrElse Not target.IsAbsoluteUri Then Return False
        If target.Scheme <> Uri.UriSchemeHttps AndAlso target.Scheme <> Uri.UriSchemeHttp Then Return False
        If target.HostNameType <> UriHostNameType.Dns Then Return False
        Return Not target.IsLoopback AndAlso target.Host.Contains(".")
    End Function

    Private Shared Function NewRequest(target As Uri) As HttpWebRequest
        Dim request = CType(WebRequest.Create(target), HttpWebRequest)
        request.Method = "GET"
        request.Timeout = TimeoutMs
        request.ReadWriteTimeout = TimeoutMs
        request.AllowAutoRedirect = True
        request.MaximumAutomaticRedirections = 3
        request.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
        request.UserAgent = "Mozilla/5.0 (compatible; MasFoodTracker/" & AppVersion.Display & "; BST Training)"
        request.Accept = "text/html,image/*,*/*;q=0.5"
        Return request
    End Function

    Private Shared Function GetText(target As Uri, ByRef finalUri As Uri) As String
        finalUri = target
        Try
            Using response = CType(NewRequest(target).GetResponse(), HttpWebResponse)
                finalUri = response.ResponseUri
                If Not IsSafe(finalUri) Then Return Nothing
                Dim bytes = ReadLimited(response.GetResponseStream(), MaxHtmlBytes)
                Return Text.Encoding.UTF8.GetString(bytes)
            End Using
        Catch ex As Exception When TypeOf ex Is WebException OrElse TypeOf ex Is IOException OrElse TypeOf ex Is NotSupportedException
            Return Nothing
        End Try
    End Function

    Private Shared Function GetImage(target As Uri) As LogoImage
        Try
            Using response = CType(NewRequest(target).GetResponse(), HttpWebResponse)
                If Not IsSafe(response.ResponseUri) OrElse response.StatusCode <> HttpStatusCode.OK Then Return Nothing
                Dim bytes = ReadLimited(response.GetResponseStream(), MaxImageBytes + 1)
                If bytes.Length < 64 OrElse bytes.Length > MaxImageBytes Then Return Nothing
                Dim type = Sniff(bytes)
                If type Is Nothing Then Return Nothing
                Return New LogoImage With {.Bytes = bytes, .ContentType = type}
            End Using
        Catch ex As Exception When TypeOf ex Is WebException OrElse TypeOf ex Is IOException OrElse TypeOf ex Is NotSupportedException
            Return Nothing
        End Try
    End Function

    ''' <summary>Tipo real por los primeros bytes (nunca por la cabecera de la web): PNG, JPEG, GIF, WebP, ICO o SVG.</summary>
    Private Shared Function Sniff(b As Byte()) As String
        If b(0) = &H89 AndAlso b(1) = &H50 AndAlso b(2) = &H4E AndAlso b(3) = &H47 Then Return "image/png"
        If b(0) = &HFF AndAlso b(1) = &HD8 AndAlso b(2) = &HFF Then Return "image/jpeg"
        If b(0) = &H47 AndAlso b(1) = &H49 AndAlso b(2) = &H46 Then Return "image/gif"
        If b(0) = &H52 AndAlso b(1) = &H49 AndAlso b(2) = &H46 AndAlso b(3) = &H46 AndAlso b(8) = &H57 AndAlso b(9) = &H45 AndAlso b(10) = &H42 AndAlso b(11) = &H50 Then Return "image/webp"
        If b(0) = 0 AndAlso b(1) = 0 AndAlso b(2) = 1 AndAlso b(3) = 0 Then Return "image/x-icon"
        Dim head = Text.Encoding.UTF8.GetString(b, 0, Math.Min(b.Length, 1024)).TrimStart(ChrW(&HFEFF), " "c, ControlChars.Cr, ControlChars.Lf, ControlChars.Tab)
        If head.StartsWith("<svg", StringComparison.OrdinalIgnoreCase) OrElse
           (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) AndAlso head.IndexOf("<svg", StringComparison.OrdinalIgnoreCase) >= 0) Then
            Return "image/svg+xml"
        End If
        Return Nothing
    End Function

    Private Shared Function ReadLimited(stream As Stream, max As Integer) As Byte()
        Using buffer As New MemoryStream()
            Dim chunk(8191) As Byte
            Dim read As Integer
            Do
                read = stream.Read(chunk, 0, chunk.Length)
                If read <= 0 Then Exit Do
                buffer.Write(chunk, 0, read)
            Loop While buffer.Length < max
            Return buffer.ToArray()
        End Using
    End Function

    Private Shared Function TryTake() As Boolean
        SyncLock FetchLock
            Dim limit = DateTime.UtcNow.AddMinutes(-1)
            While FetchCalls.Count > 0 AndAlso FetchCalls.Peek() < limit
                FetchCalls.Dequeue()
            End While
            If FetchCalls.Count >= MaxFetchPerMinute Then Return False
            FetchCalls.Enqueue(DateTime.UtcNow)
            Return True
        End SyncLock
    End Function

End Class

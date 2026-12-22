Imports System.Globalization
Imports System.IO
Imports System.Net

Imports System.Web.Script.Serialization

''' <summary>
''' Productos de Open Food Facts (https://world.openfoodfacts.org): base de datos abierta y gratuita, sin clave,
''' licencia ODbL (atribución obligatoria: se muestra en el buscador). Se usa desde el servidor:
''' · búsqueda por texto con su buscador search-a-licious (search.openfoodfacts.org);
''' · producto por código de barras con la API v2.
''' Nunca se envían datos del usuario: solo el texto buscado o el código. Las respuestas se guardan en memoria
''' (búsquedas 6 h, productos 24 h) y hay un límite de peticiones por minuto para no abusar del servicio.
''' </summary>
Public NotInheritable Class OpenFoodFactsClient

    Private Sub New()
    End Sub

    Public Const Source As String = "off"
    Private Const SearchUrl As String = "https://search.openfoodfacts.org/search"
    Private Const ProductUrl As String = "https://world.openfoodfacts.org/api/v2/product/"
    Private Const Fields As String = "code,product_name,product_name_es,brands,nutriments,serving_quantity,serving_size"
    Private Const TimeoutMs As Integer = 8000
    Private Const MaxSearchPerMinute As Integer = 30
    Private Const MaxProductPerMinute As Integer = 60

    Private Shared ReadOnly Property Store As System.Web.Caching.Cache
        Get
            Return HttpRuntime.Cache
        End Get
    End Property
    Private Shared ReadOnly ThrottleLock As New Object()
    Private Shared ReadOnly SearchCalls As New Queue(Of DateTime)
    Private Shared ReadOnly ProductCalls As New Queue(Of DateTime)

    ''' <summary>True si el código parece un EAN/UPC (solo cifras, 6-14).</summary>
    Public Shared Function IsValidBarcode(code As String) As Boolean
        Return Not String.IsNullOrEmpty(code) AndAlso Regex.IsMatch(code, "^\d{6,14}$")
    End Function

    ''' <summary>
    ''' Supermercados de España y sus marcas propias: si el texto buscado nombra uno («yogur mercadona»,
    ''' «leche hacendado»), la palabra se quita del texto y se filtra por la tienda o la marca en Open Food Facts.
    ''' </summary>
    Private Shared ReadOnly Supermarkets As New Dictionary(Of String, String)(StringComparer.Ordinal) From {
        {"mercadona", "(stores:mercadona OR brands:""xx:hacendado"" OR brands:""xx:mercadona"")"},
        {"hacendado", "(brands:""xx:hacendado"" OR brands:""xx:mercadona"")"},
        {"carrefour", "(stores:carrefour OR brands:""xx:carrefour"")"},
        {"lidl", "(stores:lidl OR brands:""xx:lidl"" OR brands:""xx:milbona"")"},
        {"milbona", "brands:""xx:milbona"""},
        {"dia", "(stores:dia OR brands:""xx:dia"")"},
        {"eroski", "(stores:eroski OR brands:""xx:eroski"")"},
        {"consum", "(stores:consum OR brands:""xx:consum"")"},
        {"alcampo", "(stores:alcampo OR brands:""xx:auchan"" OR brands:""xx:alcampo"")"},
        {"auchan", "(stores:alcampo OR brands:""xx:auchan"")"},
        {"aldi", "(stores:aldi OR brands:""xx:aldi"")"},
        {"hipercor", "(stores:hipercor OR stores:""el-corte-ingles"" OR brands:""xx:el-corte-ingles"")"},
        {"bonarea", "(stores:bonarea OR brands:""xx:bonarea"")"},
        {"froiz", "(stores:froiz OR brands:""xx:froiz"")"},
        {"gadis", "(stores:gadis OR brands:""xx:gadis"")"},
        {"ahorramas", "(stores:ahorramas OR brands:""xx:ahorramas"")"},
        {"caprabo", "(stores:caprabo OR brands:""xx:caprabo"")"},
        {"condis", "(stores:condis OR brands:""xx:condis"")"},
        {"lupa", "(stores:lupa OR brands:""xx:lupa"")"}
    }
    Private Const CorteIngles As String = "(stores:""el-corte-ingles"" OR stores:hipercor OR brands:""xx:el-corte-ingles"")"
    Private Const InSpain As String = "countries:""en:spain"""
    Private Const SpainFirstMinimum As Integer = 12

    ''' <summary>
    ''' Busca productos, primero los que se venden en España y, si salen pocos, del resto del mundo.
    ''' Devuelve Nothing si el servicio no responde o se ha superado el límite
    ''' (el buscador sigue con la lista propia y los productos guardados).
    ''' </summary>
    Public Shared Function Search(query As String, take As Integer) As List(Of FoodProduct)
        ' Solo letras, cifras y espacios: el texto va dentro de la consulta del buscador.
        Dim normalized = Regex.Replace(FoodText.Normalize(If(query, "")), "[^a-z0-9 ]+", " ")
        normalized = Regex.Replace(normalized, "\s+", " ").Trim()
        If normalized.Length < 3 Then Return New List(Of FoodProduct)
        If normalized.Length > 80 Then normalized = normalized.Substring(0, 80).Trim()
        Dim cacheKey = "off:search:" & normalized
        Dim cached = TryCast(Store(cacheKey), List(Of FoodProduct))
        If cached IsNot Nothing Then Return cached.Take(take).ToList()

        Dim shop As String = Nothing
        Dim text = ExtractSupermarket(normalized, shop)
        Dim spainQuery = String.Join(" ", New String() {text, shop, InSpain}.Where(Function(p) Not String.IsNullOrEmpty(p)))

        Dim result As New List(Of FoodProduct)
        If Not TryTake(SearchCalls, MaxSearchPerMinute) Then Return Nothing
        If Not AddHits(spainQuery, result) Then Return Nothing

        ' Pocos de España (y sin supermercado concreto): se completa con los del resto del mundo.
        If result.Count < SpainFirstMinimum AndAlso shop Is Nothing AndAlso text.Length > 0 AndAlso TryTake(SearchCalls, MaxSearchPerMinute) Then
            AddHits(text, result)
        End If

        Store.Insert(cacheKey, result, Nothing, DateTime.UtcNow.AddHours(6), System.Web.Caching.Cache.NoSlidingExpiration)
        Return result.Take(take).ToList()
    End Function

    ''' <summary>Quita del texto el nombre de un supermercado y devuelve su filtro (o Nothing).</summary>
    Private Shared Function ExtractSupermarket(normalized As String, ByRef filter As String) As String
        filter = Nothing
        Dim text = " " & normalized & " "
        For Each phrase In New String() {" el corte ingles ", " corte ingles "}
            If text.Contains(phrase) Then
                filter = CorteIngles
                text = text.Replace(phrase, " ")
                Exit For
            End If
        Next
        If filter Is Nothing Then
            Dim words = normalized.Split(" "c)
            For Each word In words
                Dim found As String = Nothing
                If Supermarkets.TryGetValue(word, found) Then
                    filter = found
                    text = (" " & String.Join(" ", words.Where(Function(w) w <> word)) & " ")
                    Exit For
                End If
            Next
        End If
        Return Regex.Replace(text, "\s+", " ").Trim()
    End Function

    ''' <summary>Añade los resultados de una consulta (sin repetir). False si el servicio no responde.</summary>
    Private Shared Function AddHits(q As String, result As List(Of FoodProduct)) As Boolean
        Dim url = SearchUrl & "?q=" & Uri.EscapeDataString(q) & "&langs=es&page_size=30&fields=" & Fields
        Dim json = GetJson(url)
        If json Is Nothing Then Return False
        Dim hits = TryCast(Value(json, "hits"), Object())
        If hits Is Nothing Then Return True
        For Each hit In hits
            Dim product = MapProduct(TryCast(hit, Dictionary(Of String, Object)))
            If product IsNot Nothing AndAlso Not result.Any(Function(p) p.Barcode = product.Barcode) Then
                result.Add(product)
                Remember(product)
            End If
        Next
        Return True
    End Function

    ' ---------------------------------------------------------------- Catálogo (0.129, FoodCatalogSync)

    ''' <summary>Productos más escaneados en España (página de 1 a <see cref="CatalogMaxPage"/>). Nothing si el servicio no responde.</summary>
    Public Shared Function FetchPopularInSpain(page As Integer) As List(Of FoodProduct)
        Return FetchCatalog(InSpain, "-unique_scans_n", page)
    End Function

    ''' <summary>Productos de España añadidos hace poco a Open Food Facts. Nothing si el servicio no responde.</summary>
    Public Shared Function FetchNewestInSpain(page As Integer) As List(Of FoodProduct)
        Return FetchCatalog(InSpain, "-created_t", page)
    End Function

    ''' <summary>Varios productos por su código (como mucho <see cref="CatalogPageSize"/>). Nothing si el servicio no responde.</summary>
    Public Shared Function FetchByCodes(codes As IEnumerable(Of String)) As List(Of FoodProduct)
        Dim valid = codes.Where(AddressOf IsValidBarcode).Distinct().Take(CatalogPageSize).ToList()
        If valid.Count = 0 Then Return New List(Of FoodProduct)
        Return FetchCatalog("code:(" & String.Join(" OR ", valid) & ")", Nothing, 1)
    End Function

    ''' <summary>Tamaño de página del catálogo y última página (el buscador no pasa de 10.000 resultados).</summary>
    Public Const CatalogPageSize As Integer = 100
    Public Const CatalogMaxPage As Integer = 100

    ''' <summary>
    ''' Una página del buscador para el catálogo. No usa el límite por minuto de los usuarios (el catálogo
    ''' va despacio por su cuenta) ni la caché de búsquedas.
    ''' </summary>
    Private Shared Function FetchCatalog(q As String, sortBy As String, page As Integer) As List(Of FoodProduct)
        Dim url = SearchUrl & "?q=" & Uri.EscapeDataString(q) & "&langs=es&page_size=" & CatalogPageSize.ToString(CultureInfo.InvariantCulture) &
                  "&page=" & Math.Max(1, Math.Min(CatalogMaxPage, page)).ToString(CultureInfo.InvariantCulture) & "&fields=" & Fields
        If Not String.IsNullOrEmpty(sortBy) Then url &= "&sort_by=" & Uri.EscapeDataString(sortBy)
        Dim json = GetJson(url)
        If json Is Nothing OrElse json.ContainsKey("errors") Then Return Nothing
        Dim result As New List(Of FoodProduct)
        Dim hits = TryCast(Value(json, "hits"), Object())
        If hits Is Nothing Then Return result
        For Each hit In hits
            Dim product = MapProduct(TryCast(hit, Dictionary(Of String, Object)))
            If product IsNot Nothing AndAlso Not result.Any(Function(p) p.Barcode = product.Barcode) Then result.Add(product)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Producto por código de barras. found = False si Open Food Facts no lo tiene (o no tiene calorías);
    ''' Nothing con found = True no ocurre. Devuelve Nothing y available = False si el servicio no responde.
    ''' </summary>
    Public Shared Function Lookup(code As String, ByRef available As Boolean) As FoodProduct
        available = True
        If Not IsValidBarcode(code) Then Return Nothing
        Dim remembered = TryCast(Store("off:product:" & code), FoodProduct)
        If remembered IsNot Nothing Then Return remembered
        If Store("off:missing:" & code) IsNot Nothing Then Return Nothing
        If Not TryTake(ProductCalls, MaxProductPerMinute) Then
            available = False
            Return Nothing
        End If

        Dim json = GetJson(ProductUrl & code & ".json?fields=" & Fields)
        If json Is Nothing Then
            available = False
            Return Nothing
        End If
        Dim status = ToDecimal(Value(json, "status"))
        Dim product = If(status.HasValue AndAlso status.Value = 1D, MapProduct(TryCast(Value(json, "product"), Dictionary(Of String, Object))), Nothing)
        If product Is Nothing Then
            Store.Insert("off:missing:" & code, True, Nothing, DateTime.UtcNow.AddHours(1), System.Web.Caching.Cache.NoSlidingExpiration)
            Return Nothing
        End If
        Remember(product)
        Return product
    End Function

    ''' <summary>Producto visto en una búsqueda reciente (para apuntarlo sin volver a pedirlo).</summary>
    Public Shared Function Remembered(code As String) As FoodProduct
        If Not IsValidBarcode(code) Then Return Nothing
        Return TryCast(Store("off:product:" & code), FoodProduct)
    End Function

    Private Shared Sub Remember(product As FoodProduct)
        Store.Insert("off:product:" & product.Barcode, product, Nothing, DateTime.UtcNow.AddHours(24), System.Web.Caching.Cache.NoSlidingExpiration)
    End Sub

    ''' <summary>Convierte un producto de Open Food Facts. Nothing si le faltan nombre o calorías.</summary>
    Private Shared Function MapProduct(data As Dictionary(Of String, Object)) As FoodProduct
        If data Is Nothing Then Return Nothing
        Dim code = Convert.ToString(Value(data, "code"), CultureInfo.InvariantCulture)
        If Not IsValidBarcode(code) Then Return Nothing
        Dim name = Clean(Convert.ToString(Value(data, "product_name_es"), CultureInfo.InvariantCulture))
        If name.Length = 0 Then name = Clean(Convert.ToString(Value(data, "product_name"), CultureInfo.InvariantCulture))
        If name.Length = 0 Then Return Nothing

        Dim nutriments = TryCast(Value(data, "nutriments"), Dictionary(Of String, Object))
        If nutriments Is Nothing Then Return Nothing
        Dim kcal = ToDecimal(Value(nutriments, "energy-kcal_100g"))
        If Not kcal.HasValue Then
            Dim kj = ToDecimal(Value(nutriments, "energy-kj_100g"))
            If Not kj.HasValue Then kj = ToDecimal(Value(nutriments, "energy_100g"))
            If kj.HasValue Then kcal = kj.Value / 4.184D
        End If
        If Not kcal.HasValue OrElse kcal.Value < 0D OrElse kcal.Value > 900D Then Return Nothing

        Dim product As New FoodProduct With {
            .Key = Source & ":" & code,
            .Source = Source,
            .SourceKey = code,
            .Barcode = code,
            .Name = Truncate(name, 150),
            .Brand = Truncate(Brands(Value(data, "brands")), 100),
            .Kcal = Math.Round(kcal.Value, 1),
            .Protein = Macro(nutriments, "proteins_100g"),
            .Carbs = Macro(nutriments, "carbohydrates_100g"),
            .Fat = Macro(nutriments, "fat_100g"),
            .Sugar = OptionalMacro(nutriments, "sugars_100g"),
            .Fiber = OptionalMacro(nutriments, "fiber_100g"),
            .Salt = OptionalMacro(nutriments, "salt_100g"),
            .UpdatedAt = DateTime.Now
        }
        Dim serving = ToDecimal(Value(data, "serving_quantity"))
        If serving.HasValue AndAlso serving.Value > 0D AndAlso serving.Value <= 2000D Then
            product.ServingGrams = Math.Round(serving.Value, 1)
            Dim text = Clean(Convert.ToString(Value(data, "serving_size"), CultureInfo.InvariantCulture))
            product.ServingText = Truncate(If(text.Length > 0, "1 ración (" & text & ")", "1 ración"), 60)
        End If
        Return product
    End Function

    Private Shared Function Macro(nutriments As Dictionary(Of String, Object), key As String) As Decimal
        Return OptionalMacro(nutriments, key).GetValueOrDefault(0D)
    End Function

    Private Shared Function OptionalMacro(nutriments As Dictionary(Of String, Object), key As String) As Decimal?
        Dim number = ToDecimal(Value(nutriments, key))
        If Not number.HasValue OrElse number.Value < 0D OrElse number.Value > 100D Then Return Nothing
        Return Math.Round(number.Value, 1)
    End Function

    ''' <summary>Las marcas llegan como texto («Ferrero, Nutella») o como lista con prefijo («xx:danone»).</summary>
    Private Shared Function Brands(raw As Object) As String
        Dim items As New List(Of String)
        Dim list = TryCast(raw, Object())
        If list IsNot Nothing Then
            items.AddRange(list.Select(Function(o) Convert.ToString(o, CultureInfo.InvariantCulture)))
        ElseIf raw IsNot Nothing Then
            items.AddRange(Convert.ToString(raw, CultureInfo.InvariantCulture).Split(","c))
        End If
        Dim cleaned = items.Select(Function(b) Clean(Unslug(Regex.Replace(If(b, ""), "^[a-z]{2}:", "")))) _
                           .Where(Function(b) b.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Take(2) _
                           .Select(Function(b) Char.ToUpper(b(0), CultureInfo.GetCultureInfo("es-ES")) & b.Substring(1))
        Return String.Join(", ", cleaned)
    End Function

    ''' <summary>Las marcas en forma de etiqueta («el-corte-ingles») se muestran con espacios.</summary>
    Private Shared Function Unslug(value As String) As String
        If String.IsNullOrEmpty(value) OrElse value.Contains(" ") OrElse Not value.Contains("-") Then Return If(value, "")
        Return value.Replace("-"c, " "c)
    End Function

    Private Shared Function Clean(value As String) As String
        If String.IsNullOrWhiteSpace(value) Then Return ""
        Return Regex.Replace(value, "\s+", " ").Trim()
    End Function

    Private Shared Function Truncate(value As String, max As Integer) As String
        If String.IsNullOrEmpty(value) Then Return If(value, "")
        Return If(value.Length > max, value.Substring(0, max).Trim(), value)
    End Function

    Private Shared Function Value(data As Dictionary(Of String, Object), key As String) As Object
        Dim result As Object = Nothing
        If data Is Nothing OrElse Not data.TryGetValue(key, result) Then Return Nothing
        Return result
    End Function

    Private Shared Function ToDecimal(raw As Object) As Decimal?
        If raw Is Nothing Then Return Nothing
        Try
            If TypeOf raw Is String Then
                Dim parsed As Decimal
                If Decimal.TryParse(CStr(raw).Replace(","c, "."c), NumberStyles.Float, CultureInfo.InvariantCulture, parsed) Then Return parsed
                Return Nothing
            End If
            Return Convert.ToDecimal(raw, CultureInfo.InvariantCulture)
        Catch ex As FormatException
            Return Nothing
        Catch ex As InvalidCastException
            Return Nothing
        Catch ex As OverflowException
            Return Nothing
        End Try
    End Function

    ''' <summary>Ventana deslizante de un minuto: True si aún se puede hacer otra petición.</summary>
    Private Shared Function TryTake(calls As Queue(Of DateTime), max As Integer) As Boolean
        SyncLock ThrottleLock
            Dim now = DateTime.UtcNow
            While calls.Count > 0 AndAlso (now - calls.Peek()).TotalSeconds >= 60
                calls.Dequeue()
            End While
            If calls.Count >= max Then Return False
            calls.Enqueue(now)
            Return True
        End SyncLock
    End Function

    Private Shared Function GetJson(url As String) As Dictionary(Of String, Object)
        Try
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            Dim request = CType(WebRequest.Create(url), HttpWebRequest)
            request.Method = "GET"
            request.Timeout = TimeoutMs
            request.ReadWriteTimeout = TimeoutMs
            ' Open Food Facts pide identificar la aplicación; no se envía ningún dato del usuario.
            request.UserAgent = "MasFoodTracker/" & AppVersion.Display & " (BST Training)"
            request.Accept = "application/json"
            request.AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
            Using response = CType(request.GetResponse(), HttpWebResponse)
                Using reader As New StreamReader(response.GetResponseStream())
                    Dim serializer As New JavaScriptSerializer With {.MaxJsonLength = 8 * 1024 * 1024}
                    Return TryCast(serializer.DeserializeObject(reader.ReadToEnd()), Dictionary(Of String, Object))
                End Using
            End Using
        Catch ex As WebException
            ' La API v2 responde 404 (con {"status":0} en el cuerpo) cuando no tiene el producto:
            ' eso es «no lo conocemos», no un fallo del servicio.
            Dim failed = TryCast(ex.Response, HttpWebResponse)
            If failed IsNot Nothing AndAlso failed.StatusCode = HttpStatusCode.NotFound Then
                failed.Dispose()
                Return New Dictionary(Of String, Object) From {{"status", 0}}
            End If
            Return Nothing
        Catch ex As IOException
            Return Nothing
        Catch ex As ArgumentException
            Return Nothing
        Catch ex As InvalidOperationException
            Return Nothing
        End Try
    End Function

End Class

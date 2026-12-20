Imports System.Globalization
Imports System.Web.Script.Services
Imports System.Web.Services

''' <summary>
''' Diario de MA'S FOOD TRACKER (?d=yyyy-MM-dd): objetivo, comido, ejercicio de BST Training y restantes;
''' macros del día y las cuatro comidas. Buscar, escanear, crear y apuntar alimentos va por PageMethods
''' (Scripts/food-diary.js), que devuelven { ok, message, ... } y filtran siempre por el usuario de la sesión.
''' </summary>
Public Class FoodDiaryPage
    Inherits Page

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Protected Property Day As Date = Date.Today
    Protected Property Goal As New FoodGoal
    Protected Property Entries As New List(Of FoodEntry)
    Protected Property Totals As New FoodTotals
    Protected Property Exercise As New List(Of FoodExerciseItem)
    Protected Property IsCheat As Boolean
    Private _previousEntries As New List(Of FoodEntry)

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim userId = CurrentUser.Id
        Dim requested As Date
        If Date.TryParseExact(If(Request.QueryString("d"), ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, requested) _
           AndAlso FoodService.IsAllowedDate(requested) Then
            Day = requested.Date
        End If
        Goal = FoodService.GetGoal(userId)
        Entries = FoodService.GetEntries(userId, Day)
        IsCheat = FoodService.IsCheatDay(userId, Day)
        For Each entry In Entries
            Totals.Add(entry)
        Next
        Dim exerciseByDay = FoodService.GetExercise(userId, Day, Day.AddDays(1))
        If exerciseByDay.ContainsKey(Day) Then Exercise = exerciseByDay(Day)
        If FoodService.IsAllowedDate(Day.AddDays(-1)) Then _previousEntries = FoodService.GetEntries(userId, Day.AddDays(-1))
    End Sub

    ' ---------------------------------------------------------------- Datos para el marcado

    Protected ReadOnly Property DayKey As String
        Get
            Return Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected ReadOnly Property IsToday As Boolean
        Get
            Return Day = Date.Today
        End Get
    End Property

    Protected ReadOnly Property DayTitle As String
        Get
            Dim diff = (Day - Date.Today).Days
            If diff = 0 Then Return "Hoy"
            If diff = -1 Then Return "Ayer"
            If diff = 1 Then Return "Mañana"
            Return Es.TextInfo.ToTitleCase(Day.ToString("dddd", Es))
        End Get
    End Property

    Protected ReadOnly Property DaySubtitle As String
        Get
            Return Day.ToString(If(Day.Year = Date.Today.Year, "d 'de' MMMM", "d 'de' MMMM 'de' yyyy"), Es)
        End Get
    End Property

    Protected Function DayUrl(offset As Integer) As String
        Dim target = Day.AddDays(offset)
        If Not FoodService.IsAllowedDate(target) Then Return ""
        Return ResolveUrl("~/Food/Default.aspx") & "?d=" & target.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function

    Protected ReadOnly Property CalendarUrl As String
        Get
            Return ResolveUrl("~/Food/Calendar.aspx") & "?m=" & Day.ToString("yyyy-MM", CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected ReadOnly Property OpenAdd As Boolean
        Get
            Return Request.QueryString("add") = "1"
        End Get
    End Property

    ''' <summary>Comida en la que se abre el buscador desde el botón «+» (según la hora si es hoy).</summary>
    Protected ReadOnly Property DefaultMeal As Integer
        Get
            Return If(IsToday, FoodMeals.ForHour(DateTime.Now.Hour), FoodMeals.Breakfast)
        End Get
    End Property

    Protected ReadOnly Property ExerciseKcal As Integer
        Get
            Return Exercise.Sum(Function(x) x.Calories)
        End Get
    End Property

    ''' <summary>Calorías del ejercicio que se suman al objetivo (0 si el usuario no lo quiere; en un cheat day, siempre).</summary>
    Protected ReadOnly Property ExerciseCredit As Integer
        Get
            Return If(Goal.SubtractExercise OrElse IsCheat, ExerciseKcal, 0)
        End Get
    End Property

    Protected ReadOnly Property Budget As Integer
        Get
            Return Goal.DailyKcal + ExerciseCredit
        End Get
    End Property

    ''' <summary>Gato de cada ejercicio (0.106): surfeando si es surf; levantando la barra si es de BST Training.</summary>
    Protected Shared Function ExerciseCatUrl(item As FoodExerciseItem) As String
        Return AppAssets.Url(If(item.Kind = "surf", "~/Content/Images/food-cat-surf.png", "~/Content/Images/food-cat-lifting.png"))
    End Function

    Protected ReadOnly Property CheatCatUrl As String
        Get
            Return AppAssets.Url("~/Content/Images/food-cheat-cat.png")
        End Get
    End Property

    ''' <summary>Lo que cuenta como comido: lo apuntado o, si es cheat day, FoodService.CheatDayKcal.</summary>
    Protected ReadOnly Property ConsumedKcal As Integer
        Get
            Return If(IsCheat, FoodService.CheatDayKcal, CInt(Math.Round(Totals.Kcal)))
        End Get
    End Property

    Protected ReadOnly Property Remaining As Integer
        Get
            Return Budget - ConsumedKcal
        End Get
    End Property

    Protected ReadOnly Property IsOver As Boolean
        Get
            Return Remaining < 0
        End Get
    End Property

    ''' <summary>Longitud del arco del anillo (0-1).</summary>
    Protected ReadOnly Property RingProgress As Double
        Get
            If Budget <= 0 Then Return 0
            Return Math.Min(1.0, CDbl(ConsumedKcal) / Budget)
        End Get
    End Property

    Protected Function RingDash(radius As Double) As String
        Dim circumference = 2 * Math.PI * radius
        Return (circumference * RingProgress).ToString("0.##", CultureInfo.InvariantCulture) & " " &
               circumference.ToString("0.##", CultureInfo.InvariantCulture)
    End Function

    Protected Function EntriesOf(meal As Integer) As List(Of FoodEntry)
        Return Entries.Where(Function(x) x.Meal = meal).ToList()
    End Function

    Protected Function MealKcal(meal As Integer) As Decimal
        Return EntriesOf(meal).Sum(Function(x) x.Kcal)
    End Function

    Protected Function CanCopyPrevious(meal As Integer) As Boolean
        Return _previousEntries.Any(Function(x) x.Meal = meal)
    End Function

    Protected ReadOnly Property PreviousDayKey As String
        Get
            Return Day.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    ''' <summary>Porcentaje (0-100) de un macro respecto a su objetivo, para la barra.</summary>
    Protected Shared Function Percent(value As Decimal, target As Integer) As String
        If target <= 0 Then Return "0"
        Return Math.Min(100D, Math.Round(value / target * 100D)).ToString("0", CultureInfo.InvariantCulture)
    End Function

    Protected Shared Function Kcal(value As Decimal) As String
        Return FoodFormat.Kcal(value)
    End Function

    Protected Shared Function Kcal(value As Integer) As String
        Return FoodFormat.Kcal(value)
    End Function

    Protected Shared Function Macro(value As Decimal) As String
        Return FoodFormat.Macro(value)
    End Function

    Protected Shared Function Inv(value As Decimal) As String
        Return value.ToString("0.#", CultureInfo.InvariantCulture)
    End Function

    Protected Shared Function EntryDetail(entry As FoodEntry) As String
        Dim parts As New List(Of String)
        If Not String.IsNullOrWhiteSpace(entry.Brand) Then parts.Add(entry.Brand)
        parts.Add(entry.GramsText)
        Return String.Join(" · ", parts)
    End Function

    ' ---------------------------------------------------------------- PageMethods

    ''' <summary>Busca en los alimentos propios y guardados, en la lista de básicos y en Open Food Facts.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Search(query As String) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim text = If(query, "").Trim()
        If text.Length > 80 Then text = text.Substring(0, 80)
        If text.Length < 2 Then Return New With {.ok = True, .message = "", .items = New List(Of Object)(), .notice = ""}

        ' Orden: 1) lo que el usuario ya ha apuntado (más usado primero); 2) sus alimentos propios y productos
        ' guardados; 3) alimentos básicos; 4) Open Food Facts. Sin repetir el mismo producto.
        Dim items As New List(Of FoodProduct)
        Dim seenIds As New HashSet(Of Integer)
        Dim seenGeneric As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim seenBarcodes As New HashSet(Of String)
        Dim addItem = Sub(product As FoodProduct)
                          If product.FoodProductId > 0 AndAlso Not seenIds.Add(product.FoodProductId) Then Return
                          If product.Source = GenericFoods.Source AndAlso Not seenGeneric.Add(product.SourceKey) Then Return
                          If Not String.IsNullOrEmpty(product.Barcode) AndAlso Not seenBarcodes.Add(product.Barcode) Then Return
                          items.Add(product)
                      End Sub
        FoodService.SearchUsed(userId, text, 15).ForEach(addItem)
        FoodService.SearchSaved(userId, text, 10).ForEach(addItem)
        GenericFoods.Search(text, 8).ForEach(addItem)
        Dim notice = ""
        Dim remote = OpenFoodFactsClient.Search(text, 25)
        If remote Is Nothing Then
            notice = "Open Food Facts no responde ahora: se muestran solo los alimentos básicos y los que ya has usado."
        Else
            remote.ForEach(addItem)
        End If
        Dim shown = items.Take(45).ToList()
        FoodService.FillLastGrams(userId, shown)
        Return New With {.ok = True, .message = "", .items = shown.Select(AddressOf ToJson).ToList(), .notice = notice}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Recent() As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim products = FoodService.GetRecent(userId, 25)
        FoodService.FillLastGrams(userId, products)
        Return New With {.ok = True, .message = "", .items = products.Select(AddressOf ToJson).ToList()}
    End Function

    ''' <summary>Producto por código de barras (alimento propio, copia guardada u Open Food Facts).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Lookup(code As String) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim clean = Regex.Replace(If(code, ""), "\D", "")
        If Not OpenFoodFactsClient.IsValidBarcode(clean) Then
            Return New With {.ok = False, .message = "El código de barras tiene que tener entre 6 y 14 cifras.", .item = CObj(Nothing), .code = clean}
        End If
        Dim product = FoodService.FindByBarcode(userId, clean)
        If product Is Nothing Then
            Dim available As Boolean
            product = OpenFoodFactsClient.Lookup(clean, available)
            If product Is Nothing AndAlso Not available Then
                Return New With {.ok = False, .message = "Open Food Facts no responde ahora. Prueba otra vez en un momento.", .item = CObj(Nothing), .code = clean}
            End If
        End If
        If product Is Nothing Then
            Return New With {.ok = False, .message = "No conocemos este producto. Puedes crearlo con los datos de su etiqueta.", .item = CObj(Nothing), .code = clean}
        End If
        FoodService.FillLastGrams(userId, {product})
        Return New With {.ok = True, .message = "", .item = ToJson(product), .code = clean}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function AddEntry(day As String, meal As Integer, key As String, grams As Decimal) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim target As Date
        If Not Date.TryParseExact(If(day, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, target) Then
            Return New With {.ok = False, .message = "Fecha no válida."}
        End If
        Dim product = ResolveProduct(userId, key)
        If product Is Nothing Then Return New With {.ok = False, .message = "No se ha encontrado el alimento. Búscalo otra vez."}
        Dim problem = FoodService.AddEntry(userId, target, meal, product, grams)
        Return New With {.ok = problem.Length = 0, .message = If(problem.Length = 0, product.Name & " apuntado en " & FoodMeals.Name(meal).ToLowerInvariant() & ".", problem)}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function UpdateEntry(entryId As Integer, grams As Decimal, meal As Integer) As Object
        Dim problem = FoodService.UpdateEntry(FoodAccess.RequireUserId(), entryId, grams, meal)
        Return New With {.ok = problem.Length = 0, .message = If(problem.Length = 0, "Cambios guardados.", problem)}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DeleteEntry(entryId As Integer) As Object
        Dim problem = FoodService.DeleteEntry(FoodAccess.RequireUserId(), entryId)
        Return New With {.ok = problem.Length = 0, .message = If(problem.Length = 0, "Quitado del diario.", problem)}
    End Function

    ''' <summary>Marca o desmarca el día como cheat day (cuenta como 3.500 kcal y sin macros).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetCheatDay(day As String, isCheat As Boolean) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim target As Date
        If Not Date.TryParseExact(If(day, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, target) Then
            Return New With {.ok = False, .message = "Fecha no válida."}
        End If
        Dim problem = FoodService.SetCheatDay(userId, target, isCheat)
        If problem.Length > 0 Then Return New With {.ok = False, .message = problem}
        Return New With {.ok = True, .message = If(isCheat, "¡Cheat day! El día cuenta como " & FoodFormat.Kcal(FoodService.CheatDayKcal) & " kcal.", "Ya no es cheat day: vuelven a contar tus comidas.")}
    End Function

    ''' <summary>Repite en este día lo que se apuntó en la misma comida del día anterior.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CopyMeal(fromDay As String, toDay As String, meal As Integer) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim source, target As Date
        If Not Date.TryParseExact(If(fromDay, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, source) OrElse
           Not Date.TryParseExact(If(toDay, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, target) Then
            Return New With {.ok = False, .message = "Fecha no válida."}
        End If
        If FoodService.IsCheatDay(userId, target) Then Return New With {.ok = False, .message = FoodService.CheatDayNoEntries}
        Dim copied = FoodService.CopyMeal(userId, source, target, meal)
        Return New With {.ok = copied > 0, .message = If(copied > 0, copied.ToString(Es) & If(copied = 1, " alimento copiado.", " alimentos copiados."), "No había nada que copiar.")}
    End Function

    ''' <summary>Crea un alimento propio con los datos de la etiqueta (por 100 g).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CreateFood(name As String, brand As String, barcode As String, kcal As Decimal, protein As Decimal,
                                      carbs As Decimal, fat As Decimal, servingGrams As Decimal?) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim product As New FoodProduct With {
            .Name = name, .Brand = brand, .Barcode = Regex.Replace(If(barcode, ""), "\D", ""),
            .Kcal = kcal, .Protein = protein, .Carbs = carbs, .Fat = fat,
            .ServingGrams = If(servingGrams.HasValue AndAlso servingGrams.Value > 0D, servingGrams, Nothing)}
        Dim created As FoodProduct = Nothing
        Dim problem = FoodService.CreateCustom(userId, product, created)
        Return New With {.ok = problem.Length = 0, .message = If(problem.Length = 0, "Alimento creado.", problem), .item = If(created Is Nothing, Nothing, ToJson(created))}
    End Function

    ''' <summary>Producto a partir de la clave del cliente; los valores salen siempre del servidor.</summary>
    Private Shared Function ResolveProduct(userId As Integer, key As String) As FoodProduct
        Dim value = If(key, "").Trim()
        Dim separator = value.IndexOf(":"c)
        If separator <= 0 Then Return Nothing
        Dim kind = value.Substring(0, separator)
        Dim id = value.Substring(separator + 1)
        Select Case kind
            Case "p"
                Dim productId As Integer
                If Not Integer.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, productId) Then Return Nothing
                Return FoodService.GetProduct(userId, productId)
            Case "g"
                Dim generic = GenericFoods.Find(id)
                Return If(generic Is Nothing, Nothing, FoodService.SaveShared(generic))
            Case OpenFoodFactsClient.Source
                If Not OpenFoodFactsClient.IsValidBarcode(id) Then Return Nothing
                Dim product = OpenFoodFactsClient.Remembered(id)
                If product Is Nothing Then
                    Dim available As Boolean
                    product = OpenFoodFactsClient.Lookup(id, available)
                End If
                Return If(product Is Nothing, Nothing, FoodService.SaveShared(product))
            Case Else
                Return Nothing
        End Select
    End Function

    Private Shared Function ToJson(product As FoodProduct) As Object
        Return New With {
            .key = product.Key,
            .name = product.Name,
            .brand = If(product.Brand, ""),
            .source = product.Source,
            .kcal = product.Kcal,
            .protein = product.Protein,
            .carbs = product.Carbs,
            .fat = product.Fat,
            .servingGrams = product.ServingGrams,
            .servingText = If(product.ServingText, ""),
            .used = product.UseCount,
            .lastGrams = product.LastGrams,
            .logo = If(product.Source = GenericFoods.Source, "", BrandLogos.UrlFor(product.Brand))
        }
    End Function

End Class

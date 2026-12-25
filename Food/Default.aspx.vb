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
        ' Resumen de la semana con consejos (0.127): hoy domingo, la semana que acaba; hoy lunes, la pasada.
        If Day = Date.Today AndAlso (Day.DayOfWeek = DayOfWeek.Sunday OrElse Day.DayOfWeek = DayOfWeek.Monday) Then
            Dim monday = AppDates.GetMondayOfWeek(If(Day.DayOfWeek = DayOfWeek.Monday, Day.AddDays(-1), Day))
            WeekSummary = FoodService.Summarize(FoodService.GetDays(userId, Goal, monday, monday.AddDays(7)))
            If WeekSummary.LoggedDays > 0 Then WeekTips = FoodWeekTips.Build(userId, Goal, monday)
            WeekIsPast = Day.DayOfWeek = DayOfWeek.Monday
        End If
    End Sub

    ''' <summary>Semana del resumen del domingo o del lunes (0.127); WeekTips vacía si no toca.</summary>
    Protected Property WeekSummary As New FoodPeriodSummary
    Protected Property WeekTips As New List(Of FoodTip)
    Protected Property WeekIsPast As Boolean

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

    ''' <summary>Animación de fotogramas (0.122): Content/Images/food-anim-&lt;nombre&gt;.png (tira de 6).</summary>
    Protected Shared Function AnimUrl(name As String) As String
        Return AppAssets.Url("~/Content/Images/food-anim-" & name & ".png")
    End Function

    ''' <summary>Gato de cada ejercicio (0.122, animado): surfeando o levantando la barra (BST Training).</summary>
    Protected Shared Function ExerciseAnimUrl(item As FoodExerciseItem) As String
        Return AnimUrl(If(item.Kind = "surf", "surf", "lift"))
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

    ''' <summary>Cara del gato del anillo (0.110): sleepy (nada apuntado), worried (te has pasado) o happy.</summary>
    Protected ReadOnly Property CatMood As String
        Get
            If Totals.EntryCount = 0 Then Return "sleepy"
            Return If(IsOver, "worried", "happy")
        End Get
    End Property

    Protected ReadOnly Property CatMoodText As String
        Get
            Select Case CatMood
                Case "sleepy" : Return "El gato se aburre: aún no has apuntado nada."
                Case "worried" : Return "El gato se preocupa: te has pasado del objetivo."
                Case Else : Return "El gato está contento: vas dentro de tu objetivo."
            End Select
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

    ''' <summary>Día que se propone copiar (0.111): el último anterior con algo apuntado o, si no hay, el de antes.</summary>
    Protected ReadOnly Property CopySourceKey As String
        Get
            Dim last = FoodService.LastLoggedDayBefore(CurrentUser.Id, Day)
            Return If(last, Day.AddDays(-1)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected Shared ReadOnly Property MinDateKey As String
        Get
            Return Date.Today.AddDays(-FoodService.MaxDaysBack).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected Shared ReadOnly Property MaxDateKey As String
        Get
            Return Date.Today.AddDays(FoodService.MaxDaysAhead).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Get
    End Property

    ''' <summary>Pregunta del botón de ideas según la comida (0.112).</summary>
    Protected Shared Function IdeaQuestion(meal As Integer) As String
        Select Case meal
            Case FoodMeals.Breakfast : Return "¿Qué desayuno?"
            Case FoodMeals.Lunch : Return "¿Qué como?"
            Case FoodMeals.Dinner : Return "¿Qué ceno?"
            Case Else : Return "¿Qué picoteo?"
        End Select
    End Function

    ''' <summary>Referencias diarias (0.114): fibra, al menos 25 g (EFSA); azúcares, no más de unos 50 g; sal, menos de 5 g (OMS).</summary>
    Protected Shared ReadOnly Property FiberGoal As Integer = 25
    Protected Shared ReadOnly Property SugarLimit As Integer = 50
    Protected Shared ReadOnly Property SaltLimit As Integer = 5

    Protected Shared Function SaltText(value As Decimal) As String
        Return Math.Round(value, 1).ToString("0.#", Es)
    End Function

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
    Public Shared Function Search(query As String, meal As Integer) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim text = If(query, "").Trim()
        If text.Length > 80 Then text = text.Substring(0, 80)
        If text.Length < 2 Then Return New With {.ok = True, .message = "", .items = New List(Of Object)(), .notice = ""}

        ' Orden: 1) lo que el usuario ya ha apuntado (más usado primero); 2) sus alimentos propios; 3) alimentos
        ' básicos; 4) productos de Open Food Facts guardados (usados por alguien o del catálogo semanal, 0.129);
        ' 5) Open Food Facts en directo. Sin repetir el mismo producto.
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
        FoodService.SearchUsed(userId, text, 15, meal).ForEach(addItem)
        FoodService.SearchSaved(userId, text, 10).ForEach(addItem)
        GenericFoods.Search(text, 8).ForEach(addItem)
        FoodService.SearchSaved(userId, text, 15, catalog:=True).ForEach(addItem)
        Dim notice = ""
        Dim remote = OpenFoodFactsClient.Search(text, 25)
        If remote Is Nothing Then
            notice = "Open Food Facts no responde ahora: se muestran los alimentos básicos y los productos ya guardados."
        Else
            remote.ForEach(addItem)
        End If
        Dim shown = items.Take(45).ToList()
        FoodService.FillLastGrams(userId, shown)
        Return New With {.ok = True, .message = "", .items = shown.Select(AddressOf ToJson).ToList(), .notice = notice}
    End Function

    ''' <summary>Lo que el usuario suele tomar en esa comida (0.109), con los gramos de la última vez en ella.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Usual(meal As Integer) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim products = FoodService.GetUsual(userId, meal, 8)
        Return New With {.ok = True, .message = "", .items = products.Select(AddressOf ToJson).ToList()}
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

    ''' <summary>Cuánto hay apuntado en un día, para enseñarlo antes de copiarlo (0.111).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DayPreview(day As String) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim source As Date
        If Not Date.TryParseExact(If(day, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, source) OrElse Not FoodService.IsAllowedDate(source) Then
            Return New With {.ok = False, .message = "Esa fecha no está disponible.", .count = 0}
        End If
        Dim totals = FoodService.GetDailyTotals(userId, source, source.AddDays(1))
        If Not totals.ContainsKey(source) Then Return New With {.ok = True, .message = "Ese día no tiene nada apuntado.", .count = 0}
        Dim t = totals(source)
        Return New With {.ok = True, .count = t.EntryCount,
                         .message = t.EntryCount.ToString(Es) & If(t.EntryCount = 1, " alimento · ", " alimentos · ") & FoodFormat.Kcal(t.Kcal) & " kcal · P " & FoodFormat.Macro(t.Protein) & " · H " & FoodFormat.Macro(t.Carbs) & " · G " & FoodFormat.Macro(t.Fat)}
    End Function

    ''' <summary>Copia un día entero a este (0.111); lo que ya hubiera apuntado se queda.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CopyDay(fromDay As String, toDay As String) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim source, target As Date
        If Not Date.TryParseExact(If(fromDay, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, source) OrElse
           Not Date.TryParseExact(If(toDay, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, target) Then
            Return New With {.ok = False, .message = "Fecha no válida."}
        End If
        If source = target Then Return New With {.ok = False, .message = "Elige otro día distinto de este."}
        If Not FoodService.IsAllowedDate(source) OrElse Not FoodService.IsAllowedDate(target) Then Return New With {.ok = False, .message = "Esa fecha no está disponible."}
        If FoodService.IsCheatDay(userId, target) Then Return New With {.ok = False, .message = FoodService.CheatDayNoEntries}
        Dim copied = FoodService.CopyDay(userId, source, target)
        Return New With {.ok = copied > 0, .message = If(copied > 0, copied.ToString(Es) & If(copied = 1, " alimento copiado.", " alimentos copiados."), "Ese día no tiene nada apuntado.")}
    End Function

    ''' <summary>«¿Qué ceno?» (0.112): ideas con lo que ya sueles comer que caben en lo que te queda del día.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Suggest(day As String, meal As Integer) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim target As Date
        If Not Date.TryParseExact(If(day, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, target) OrElse Not FoodService.IsAllowedDate(target) Then
            Return New With {.ok = False, .message = "Fecha no válida.", .target = 0, .ideas = New List(Of Object)()}
        End If
        If Not FoodMeals.IsValid(meal) Then Return New With {.ok = False, .message = "Elige una comida.", .target = 0, .ideas = New List(Of Object)()}
        If FoodService.IsCheatDay(userId, target) Then Return New With {.ok = False, .message = FoodService.CheatDayNoEntries, .target = 0, .ideas = New List(Of Object)()}

        ' Lo que queda del día, como en el resumen: objetivo (+ ejercicio si se resta) − lo apuntado.
        Dim goal = FoodService.GetGoal(userId)
        Dim entries = FoodService.GetEntries(userId, target)
        Dim totals As New FoodTotals
        entries.ForEach(Sub(x) totals.Add(x))
        Dim exercise = FoodService.GetExercise(userId, target, target.AddDays(1))
        Dim exerciseKcal = If(exercise.ContainsKey(target), exercise(target).Sum(Function(x) x.Calories), 0)
        Dim remaining = goal.DailyKcal + If(goal.SubtractExercise, exerciseKcal, 0) - CDbl(totals.Kcal)
        Dim share = FoodIdeas.Share(meal, entries)
        ' Sin pasar de 1,5 veces lo normal de esa comida (si solo queda la cena, no toca todo el día de golpe).
        Dim kcal = Math.Min(remaining * share, goal.DailyKcal * FoodIdeas.Weight(meal) * 1.5)
        Dim portion = If(remaining > 0, kcal / remaining, 0)
        Dim mealName = FoodMeals.Name(meal).ToLowerInvariant()
        If kcal < FoodIdeas.MinKcal Then
            Return New With {.ok = True, .target = 0, .ideas = New List(Of Object)(),
                             .message = If(remaining < FoodIdeas.MinKcal, "Ya casi no te queda margen hoy: si tienes hambre, algo ligero de verdura o fruta.", "Para " & mealName & " te queda poco margen.")}
        End If
        Dim ideas = FoodIdeas.Suggest(userId, target, meal, kcal,
                                      Math.Max(0D, goal.ProteinGrams - totals.Protein) * portion,
                                      Math.Max(0D, goal.CarbsGrams - totals.Carbs) * portion,
                                      Math.Max(0D, goal.FatGrams - totals.Fat) * portion, 4)
        Dim message = If(ideas.Count = 0, "Aún no hay ideas: cuando lleves unos días apuntando " & If(meal = FoodMeals.Snacks, "los aperitivos", If(meal = FoodMeals.Breakfast, "el ", "la ") & mealName) & ", te propondré combinaciones con lo que sueles tomar.", "")
        Return New With {.ok = True, .message = message, .target = CInt(Math.Round(kcal)),
                         .ideas = ideas.Select(Function(i) New With {
                             .title = i.Title,
                             .kcal = Math.Round(i.Kcal), .protein = Math.Round(i.Protein, 1), .carbs = Math.Round(i.Carbs, 1), .fat = Math.Round(i.Fat, 1),
                             .items = i.Items.Select(Function(x) New With {.key = x.Product.Key, .name = x.Product.Name, .brand = If(x.Product.Brand, ""),
                                                                            .grams = x.Grams, .kcal = Math.Round(x.Kcal)}).ToList()}).ToList()}
    End Function

    ''' <summary>Apunta de una vez los alimentos de una idea (0.112). Solo productos guardados que ve el usuario; los valores, del servidor.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function AddIdea(day As String, meal As Integer, keys As String(), grams As Decimal()) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim target As Date
        If Not Date.TryParseExact(If(day, ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, target) Then
            Return New With {.ok = False, .message = "Fecha no válida."}
        End If
        If keys Is Nothing OrElse grams Is Nothing OrElse keys.Length = 0 OrElse keys.Length <> grams.Length OrElse keys.Length > 6 Then
            Return New With {.ok = False, .message = "La idea no es válida."}
        End If
        If FoodService.IsCheatDay(userId, target) Then Return New With {.ok = False, .message = FoodService.CheatDayNoEntries}
        ' Primero se comprueba todo, para no apuntar media idea.
        Dim products As New List(Of FoodProduct)
        For i = 0 To keys.Length - 1
            Dim key = If(keys(i), "")
            Dim id As Integer
            If Not key.StartsWith("p:", StringComparison.Ordinal) OrElse Not Integer.TryParse(key.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, id) Then
                Return New With {.ok = False, .message = "La idea no es válida."}
            End If
            Dim product = FoodService.GetProduct(userId, id)
            If product Is Nothing Then Return New With {.ok = False, .message = "No se ha encontrado uno de los alimentos."}
            If grams(i) < FoodService.MinGrams OrElse grams(i) > FoodService.MaxGrams Then Return New With {.ok = False, .message = "La cantidad tiene que estar entre 1 y 5.000 g."}
            products.Add(product)
        Next
        For i = 0 To products.Count - 1
            Dim problem = FoodService.AddEntry(userId, target, meal, products(i), grams(i))
            If problem.Length > 0 Then Return New With {.ok = False, .message = problem}
        Next
        Return New With {.ok = True, .message = "Idea apuntada en " & FoodMeals.Name(meal).ToLowerInvariant() & "."}
    End Function

    ''' <summary>Crea un alimento propio con los datos de la etiqueta (por 100 g).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CreateFood(name As String, brand As String, barcode As String, kcal As Decimal, protein As Decimal,
                                      carbs As Decimal, fat As Decimal, servingGrams As Decimal?, fiber As Decimal?, sugar As Decimal?, salt As Decimal?) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim product As New FoodProduct With {
            .Name = name, .Brand = brand, .Barcode = Regex.Replace(If(barcode, ""), "\D", ""),
            .Kcal = kcal, .Protein = protein, .Carbs = carbs, .Fat = fat,
            .Fiber = fiber, .Sugar = sugar, .Salt = salt,
            .ServingGrams = If(servingGrams.HasValue AndAlso servingGrams.Value > 0D, servingGrams, Nothing)}
        Dim created As FoodProduct = Nothing
        Dim problem = FoodService.CreateCustom(userId, product, created)
        Return New With {.ok = problem.Length = 0, .message = If(problem.Length = 0, "Alimento creado.", problem), .item = If(created Is Nothing, Nothing, ToJson(created))}
    End Function

    ''' <summary>Alimentos creados por el usuario (0.124), para editarlos o borrarlos en «Crear».</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function MyFoods() As Object
        Dim userId = FoodAccess.RequireUserId()
        Return New With {.ok = True, .items = FoodService.GetCustomFoods(userId).Select(Function(p) ToJson(p)).ToList()}
    End Function

    ''' <summary>Cambia un alimento propio (0.124); lo ya apuntado conserva sus valores.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function UpdateFood(id As Integer, name As String, brand As String, barcode As String, kcal As Decimal, protein As Decimal,
                                      carbs As Decimal, fat As Decimal, servingGrams As Decimal?, fiber As Decimal?, sugar As Decimal?, salt As Decimal?) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim product As New FoodProduct With {
            .Name = name, .Brand = brand, .Barcode = Regex.Replace(If(barcode, ""), "\D", ""),
            .Kcal = kcal, .Protein = protein, .Carbs = carbs, .Fat = fat,
            .Fiber = fiber, .Sugar = sugar, .Salt = salt,
            .ServingGrams = If(servingGrams.HasValue AndAlso servingGrams.Value > 0D, servingGrams, Nothing)}
        Dim saved As FoodProduct = Nothing
        Dim problem = FoodService.UpdateCustom(userId, id, product, saved)
        Return New With {.ok = problem.Length = 0, .message = If(problem.Length = 0, "Alimento guardado.", problem), .item = If(saved Is Nothing, Nothing, ToJson(saved))}
    End Function

    ''' <summary>Borra un alimento propio (0.124); lo ya apuntado se queda en el diario.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function DeleteFood(id As Integer) As Object
        Dim userId = FoodAccess.RequireUserId()
        Dim done = FoodService.DeleteCustom(userId, id)
        Return New With {.ok = done, .message = If(done, "Alimento eliminado.", "No se ha encontrado ese alimento.")}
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
            .id = If(product.Source = FoodService.CustomSource, product.FoodProductId, 0),
            .barcode = If(product.Source = FoodService.CustomSource, If(product.Barcode, ""), ""),
            .name = product.Name,
            .brand = If(product.Brand, ""),
            .source = product.Source,
            .kcal = product.Kcal,
            .protein = product.Protein,
            .carbs = product.Carbs,
            .fat = product.Fat,
            .fiber = product.Fiber,
            .sugar = product.Sugar,
            .salt = product.Salt,
            .servingGrams = product.ServingGrams,
            .servingText = If(product.ServingText, ""),
            .used = product.UseCount,
            .lastGrams = product.LastGrams,
            .logo = If(product.Source = GenericFoods.Source, "", BrandLogos.UrlFor(product.Brand))
        }
    End Function

End Class

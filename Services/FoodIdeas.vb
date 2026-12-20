Imports System.Data
Imports System.Globalization

''' <summary>Alimento de una idea de comida: producto guardado (FoodProducts) y cantidad propuesta.</summary>
Public Class FoodIdeaItem
    Public Property Product As FoodProduct
    Public Property Grams As Decimal

    Public ReadOnly Property Kcal As Decimal
        Get
            Return Product.Kcal * Grams / 100D
        End Get
    End Property

    Public ReadOnly Property Protein As Decimal
        Get
            Return Product.Protein * Grams / 100D
        End Get
    End Property

    Public ReadOnly Property Carbs As Decimal
        Get
            Return Product.Carbs * Grams / 100D
        End Get
    End Property

    Public ReadOnly Property Fat As Decimal
        Get
            Return Product.Fat * Grams / 100D
        End Get
    End Property
End Class

''' <summary>Idea de comida (0.112): una comida que el usuario ya hizo o una combinación de lo que suele tomar.</summary>
Public Class FoodIdea
    Public Property Title As String
    Public Property Items As New List(Of FoodIdeaItem)
    Public Property Score As Double

    Public ReadOnly Property Kcal As Decimal
        Get
            Return Items.Sum(Function(i) i.Kcal)
        End Get
    End Property

    Public ReadOnly Property Protein As Decimal
        Get
            Return Items.Sum(Function(i) i.Protein)
        End Get
    End Property

    Public ReadOnly Property Carbs As Decimal
        Get
            Return Items.Sum(Function(i) i.Carbs)
        End Get
    End Property

    Public ReadOnly Property Fat As Decimal
        Get
            Return Items.Sum(Function(i) i.Fat)
        End Get
    End Property
End Class

''' <summary>
''' «¿Qué ceno?» (0.112): ideas para una comida con lo que el usuario ya come, ajustadas a lo que le queda del día.
''' Parte de sus propias comidas de los últimos 90 días hasta hoy (las mismas cosas, con las cantidades escaladas) y, si
''' hay pocas, de combinaciones de lo que suele tomar en esa comida. Todo en el servidor y solo con sus datos:
''' no se consulta ningún servicio externo.
''' </summary>
Public NotInheritable Class FoodIdeas

    Private Sub New()
    End Sub

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    ''' <summary>Por debajo de esto no se proponen ideas (ya casi no queda margen).</summary>
    Public Const MinKcal As Integer = 120

    ''' <summary>Orden de las comidas en el día y su peso en el reparto de lo que queda.</summary>
    Private Shared ReadOnly DayOrder As Integer() = {FoodMeals.Breakfast, FoodMeals.Lunch, FoodMeals.Snacks, FoodMeals.Dinner}

    Public Shared Function Weight(meal As Integer) As Double
        Select Case meal
            Case FoodMeals.Breakfast : Return 0.25
            Case FoodMeals.Lunch : Return 0.35
            Case FoodMeals.Dinner : Return 0.3
            Case Else : Return 0.1
        End Select
    End Function

    ''' <summary>
    ''' Parte de lo que queda que le toca a esta comida: lo que queda × su peso entre el de las comidas que faltan
    ''' (esta y las siguientes del día sin nada apuntado). Para la última comida del día, todo lo que queda.
    ''' </summary>
    Public Shared Function Share(meal As Integer, entries As IEnumerable(Of FoodEntry)) As Double
        Dim logged = New HashSet(Of Integer)(entries.Select(Function(e) e.Meal))
        Dim position = Array.IndexOf(DayOrder, meal)
        If position < 0 Then Return 1.0
        Dim pending = DayOrder.Skip(position).Where(Function(m) m = meal OrElse Not logged.Contains(m)).Sum(Function(m) Weight(m))
        Return If(pending <= 0, 1.0, Weight(meal) / pending)
    End Function

    ''' <summary>Hasta <paramref name="take"/> ideas para la comida, las que mejor encajan primero.</summary>
    Public Shared Function Suggest(userId As Integer, day As Date, meal As Integer, targetKcal As Double,
                                   targetProtein As Double, targetCarbs As Double, targetFat As Double, take As Integer) As List(Of FoodIdea)
        Dim result As New List(Of FoodIdea)
        If targetKcal < MinKcal OrElse Not FoodMeals.IsValid(meal) Then Return result
        Dim candidates As New List(Of FoodIdea)

        ' 1) Comidas que ya hizo (misma comida, últimos 90 días, sin contar este día).
        For Each idea In PastMeals(userId, day, meal)
            candidates.Add(idea)
        Next
        ' 2) Si hay pocas, parejas de lo que suele tomar en esa comida.
        If candidates.Count < take * 2 Then
            Dim usual = FoodService.GetUsual(userId, meal, 8).Where(Function(p) p.LastGrams.HasValue AndAlso p.Kcal > 0D).ToList()
            For i = 0 To usual.Count - 1
                For j = i + 1 To usual.Count - 1
                    Dim idea As New FoodIdea With {.Title = "Con lo que sueles tomar"}
                    idea.Items.Add(New FoodIdeaItem With {.Product = usual(i), .Grams = usual(i).LastGrams.Value})
                    idea.Items.Add(New FoodIdeaItem With {.Product = usual(j), .Grams = usual(j).LastGrams.Value})
                    candidates.Add(idea)
                Next
                If usual.Count = 1 Then
                    Dim alone As New FoodIdea With {.Title = "Con lo que sueles tomar"}
                    alone.Items.Add(New FoodIdeaItem With {.Product = usual(0), .Grams = usual(0).LastGrams.Value})
                    candidates.Add(alone)
                End If
            Next
        End If

        Dim seen As New HashSet(Of String)
        For Each idea In candidates
            If idea.Kcal <= 0D Then Continue For
            ScaleTo(idea, targetKcal)
            idea.Score = ScoreOf(idea, targetKcal, targetProtein, targetCarbs, targetFat)
        Next
        For Each idea In candidates.Where(Function(c) c.Kcal > 0D).OrderBy(Function(c) c.Score)
            Dim signature = String.Join(",", idea.Items.Select(Function(i) i.Product.FoodProductId).OrderBy(Function(id) id))
            If Not seen.Add(signature) Then Continue For
            result.Add(idea)
            If result.Count >= take Then Exit For
        Next
        Return result
    End Function

    ''' <summary>Escala las cantidades (del 60 % al 140 %) para acercarse a las kcal objetivo; de 5 en 5 g.</summary>
    Private Shared Sub ScaleTo(idea As FoodIdea, targetKcal As Double)
        Dim factor = Math.Max(0.6, Math.Min(1.4, targetKcal / CDbl(idea.Kcal)))
        For Each item In idea.Items
            Dim grams = Math.Round(CDbl(item.Grams) * factor / 5.0) * 5.0
            item.Grams = CDec(Math.Max(5.0, Math.Min(CDbl(FoodService.MaxGrams), grams)))
        Next
    End Sub

    ''' <summary>Menos es mejor: lo que se aleja de las kcal objetivo y de las macros que le tocan a la comida.</summary>
    Private Shared Function ScoreOf(idea As FoodIdea, targetKcal As Double, targetProtein As Double, targetCarbs As Double, targetFat As Double) As Double
        Dim kcalOff = Math.Abs(CDbl(idea.Kcal) - targetKcal) / targetKcal
        ' Pasarse cuenta el doble que quedarse corto.
        If CDbl(idea.Kcal) > targetKcal * 1.05 Then kcalOff *= 2
        Dim macroOff = (Math.Abs(CDbl(idea.Protein) - targetProtein) * 4 +
                        Math.Abs(CDbl(idea.Carbs) - targetCarbs) * 4 +
                        Math.Abs(CDbl(idea.Fat) - targetFat) * 9) / targetKcal
        Return kcalOff + macroOff * 0.5
    End Function

    ''' <summary>Las comidas de ese tipo de los últimos 90 días, solo con productos guardados que puede ver el usuario.</summary>
    Private Shared Function PastMeals(userId As Integer, day As Date, meal As Integer) As List(Of FoodIdea)
        Dim table = Db.Query(
            "SELECT e.EntryDate, e.FoodProductId, e.Grams FROM dbo.FoodEntries e " &
            "WHERE e.UserId = @UserId AND e.Meal = @Meal AND e.EntryDate >= @Since AND e.EntryDate <= @Today AND e.EntryDate <> @Day " &
            "AND NOT EXISTS (SELECT 1 FROM dbo.FoodCheatDays c WHERE c.UserId = e.UserId AND c.CheatDate = e.EntryDate) " &
            "ORDER BY e.EntryDate DESC, e.FoodEntryId",
            Db.Param("@UserId", userId), Db.Param("@Meal", CByte(meal)),
            New SqlClient.SqlParameter("@Since", SqlDbType.Date) With {.Value = Date.Today.AddDays(-90)},
            New SqlClient.SqlParameter("@Today", SqlDbType.Date) With {.Value = Date.Today},
            New SqlClient.SqlParameter("@Day", SqlDbType.Date) With {.Value = day.Date})
        Dim byDay As New List(Of KeyValuePair(Of Date, List(Of DataRow)))
        For Each group In table.AsEnumerable().GroupBy(Function(r) Db.DateValue(r, "EntryDate").Date)
            byDay.Add(New KeyValuePair(Of Date, List(Of DataRow))(group.Key, group.ToList()))
        Next
        Dim products As New Dictionary(Of Integer, FoodProduct)
        Dim result As New List(Of FoodIdea)
        For Each pair In byDay.Take(40)
            ' Una comida con algo sin producto guardado (o de más de 6 cosas) no se propone.
            If pair.Value.Count > 6 OrElse pair.Value.Any(Function(r) r.IsNull("FoodProductId")) Then Continue For
            Dim idea As New FoodIdea With {.Title = TitleFor(pair.Key, Date.Today)}
            Dim complete = True
            For Each row In pair.Value
                Dim id = CInt(row("FoodProductId"))
                Dim product As FoodProduct = Nothing
                If Not products.TryGetValue(id, product) Then
                    product = FoodService.GetProduct(userId, id)
                    products(id) = product
                End If
                If product Is Nothing Then complete = False : Exit For
                idea.Items.Add(New FoodIdeaItem With {.Product = product, .Grams = CDec(row("Grams"))})
            Next
            If complete AndAlso idea.Items.Count > 0 Then result.Add(idea)
        Next
        Return result
    End Function

    Private Shared Function TitleFor(source As Date, day As Date) As String
        Dim diff = (day.Date - source.Date).Days
        If diff = 0 Then Return "Como hoy"
        If diff = 1 Then Return "Como ayer"
        If diff = 2 Then Return "Como anteayer"
        If diff > 0 AndAlso diff < 7 Then Return "Como el " & source.ToString("dddd", Es)
        Return "Como el " & source.ToString("dddd d 'de' MMMM", Es)
    End Function

End Class

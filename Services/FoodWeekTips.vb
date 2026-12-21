Imports System.Globalization

''' <summary>Un consejo del resumen de la semana (0.127).</summary>
Public Class FoodTip
    ''' <summary>protein, over, under, fiber, sugar, salt, few o great (clase CSS e icono).</summary>
    Public Property Kind As String
    Public Property Icon As String
    Public Property Text As String
    ''' <summary>Idea con lo que el usuario ya suele comer; vacía si no hay.</summary>
    Public Property Idea As String = ""
End Class

''' <summary>
''' Consejos de la semana de MA'S FOOD TRACKER (0.127): qué ha fallado más (proteínas, kcal, fibra, azúcares, sal o
''' pocos días apuntados) y, si se puede, una idea con alimentos que el propio usuario ya apunta. Solo sus datos y
''' sin servicios externos. Como mucho 3, por orden de importancia.
''' </summary>
Public NotInheritable Class FoodWeekTips

    Private Sub New()
    End Sub

    Public Const FiberGoal As Integer = 25
    Public Const SugarLimit As Integer = 50
    Public Const SaltLimit As Integer = 5
    Public Const MaxTips As Integer = 3

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    ''' <summary>Consejos para la semana que empieza el lunes indicado (solo los días hasta hoy).</summary>
    Public Shared Function Build(userId As Integer, goal As FoodGoal, monday As Date) As List(Of FoodTip)
        Dim tips As New List(Of FoodTip)
        Dim lastDay = If(monday.AddDays(6) < Date.Today, monday.AddDays(6), Date.Today)
        If lastDay < monday Then Return tips
        Dim days = FoodService.GetDays(userId, goal, monday, lastDay.AddDays(1))
        Dim logged = days.Where(Function(d) d.HasEntries).ToList()
        If logged.Count = 0 Then Return tips
        Dim normal = logged.Where(Function(d) Not d.IsCheat).ToList()
        Dim normalDates = New HashSet(Of Date)(normal.Select(Function(d) d.CellDate))

        ' Por día y comida: kcal y, si hay datos, fibra, azúcares y sal (los cheat days no cuentan).
        Dim table = Db.Query(
            "SELECT EntryDate, Meal, SUM(Kcal) AS Kcal, SUM(Fiber) AS Fiber, SUM(Sugar) AS Sugar, SUM(Salt) AS Salt, " &
            "       COUNT(Fiber) AS FiberRows, COUNT(Sugar) AS SugarRows, COUNT(Salt) AS SaltRows " &
            "FROM dbo.FoodEntries WHERE UserId = @UserId AND EntryDate >= @From AND EntryDate <= @To GROUP BY EntryDate, Meal",
            Db.Param("@UserId", userId), Db.Param("@From", monday), Db.Param("@To", lastDay))
        Dim rows = (From row In table.AsEnumerable()
                    Let d = Db.DateValue(row, "EntryDate").Date
                    Where normalDates.Contains(d)
                    Select New With {.Day = d, .Meal = Db.IntValue(row, "Meal"), .Kcal = ToDec(row("Kcal")),
                                     .Fiber = ToDec(row("Fiber")), .Sugar = ToDec(row("Sugar")), .Salt = ToDec(row("Salt")),
                                     .FiberRows = Db.IntValue(row, "FiberRows"), .SugarRows = Db.IntValue(row, "SugarRows"),
                                     .SaltRows = Db.IntValue(row, "SaltRows")}).ToList()

        ' 1. Proteínas: días por debajo del 80 % del objetivo.
        If goal.ProteinGrams > 0 AndAlso normal.Count > 0 Then
            Dim shortDays = normal.Where(Function(d) d.Protein < goal.ProteinGrams * 0.8D).Count()
            If shortDays >= Math.Max(2, CInt(Math.Ceiling(normal.Count / 2.0))) Then
                tips.Add(New FoodTip With {
                    .Kind = "protein", .Icon = "🥩",
                    .Text = "Te faltaron proteínas " & DaysText(shortDays, normal.Count) & ": " & Grams(normal.Average(Function(d) d.Protein)) &
                            " de media para " & goal.ProteinGrams.ToString(Es) & " g.",
                    .Idea = IdeaText(FavouriteFoods(userId, "p.Protein >= 15"), "pollo, huevos, atún, yogur griego o legumbres")})
            End If
        End If

        ' 2. Kcal de más: en qué comida se fue más.
        Dim overDays = normal.Where(Function(d) d.Status = "high").ToList()
        If overDays.Count >= 2 Then
            Dim overDates = New HashSet(Of Date)(overDays.Select(Function(d) d.CellDate))
            Dim heaviest = rows.Where(Function(r) overDates.Contains(r.Day)).GroupBy(Function(r) r.Meal) _
                               .Select(Function(g) New With {.Meal = g.Key, .Kcal = g.Sum(Function(r) r.Kcal) / overDays.Count}) _
                               .OrderByDescending(Function(m) m.Kcal).FirstOrDefault()
            tips.Add(New FoodTip With {
                .Kind = "over", .Icon = "🔥",
                .Text = "Te pasaste de kcal " & DaysText(overDays.Count, normal.Count) & "." &
                        If(heaviest Is Nothing, "", " Esos días, lo que más sumó fue " & MealName(heaviest.Meal) &
                           " (" & Math.Round(heaviest.Kcal).ToString("N0", Es) & " kcal de media)."),
                .Idea = "Mira «¿Qué ceno?»: te propone algo que ya comes ajustado a lo que te queda."})
        End If

        ' 3. Fibra baja (solo con datos de fibra).
        Dim fiberDays = rows.Where(Function(r) r.FiberRows > 0).GroupBy(Function(r) r.Day).Select(Function(g) g.Sum(Function(r) r.Fiber)).ToList()
        If fiberDays.Count >= 2 AndAlso fiberDays.Average() < FiberGoal * 0.7D Then
            tips.Add(New FoodTip With {
                .Kind = "fiber", .Icon = "🥦",
                .Text = "Poca fibra: " & Grams(fiberDays.Average()) & " de media al día (mejor 25 g o más).",
                .Idea = IdeaText(FavouriteFoods(userId, "p.Fiber >= 5"), "legumbres, fruta con piel, verdura, frutos secos o pan integral")})
        End If

        ' 4. Muy por debajo del objetivo.
        Dim lowDays = normal.Where(Function(d) d.Status = "low").Count()
        If lowDays >= 3 Then
            tips.Add(New FoodTip With {
                .Kind = "under", .Icon = "🍽️",
                .Text = DaysText(lowDays, normal.Count) & " te quedaste muy por debajo de tu objetivo. Si no apuntaste todo, el resumen engaña; si sí, comer muy poco cuesta mantenerlo."})
        End If

        ' 5 y 6. Azúcares y sal altos.
        Dim sugarDays = rows.Where(Function(r) r.SugarRows > 0).GroupBy(Function(r) r.Day).Select(Function(g) g.Sum(Function(r) r.Sugar)).ToList()
        If sugarDays.Count >= 2 AndAlso sugarDays.Average() > SugarLimit Then
            tips.Add(New FoodTip With {
                .Kind = "sugar", .Icon = "🍬",
                .Text = "Azúcares altos: " & Grams(sugarDays.Average()) & " de media al día (mejor no pasar de 50 g)."})
        End If
        Dim saltDays = rows.Where(Function(r) r.SaltRows > 0).GroupBy(Function(r) r.Day).Select(Function(g) g.Sum(Function(r) r.Salt)).ToList()
        If saltDays.Count >= 2 AndAlso saltDays.Average() > SaltLimit Then
            tips.Add(New FoodTip With {
                .Kind = "salt", .Icon = "🧂",
                .Text = "Mucha sal: " & Math.Round(saltDays.Average(), 1).ToString("0.#", Es) & " g de media al día (mejor menos de 5 g)."})
        End If

        ' 7. Pocos días apuntados (con la semana ya avanzada).
        Dim elapsed = CInt((lastDay - monday).TotalDays) + 1
        If logged.Count < 3 AndAlso elapsed >= 4 Then
            tips.Add(New FoodTip With {
                .Kind = "few", .Icon = "📝",
                .Text = "Solo has apuntado " & logged.Count.ToString(Es) & If(logged.Count = 1, " día", " días") & " de " & elapsed.ToString(Es) & ": con más días el resumen te dirá más."})
        End If

        If tips.Count = 0 AndAlso logged.Count >= 3 Then
            tips.Add(New FoodTip With {.Kind = "great", .Icon = "🏆", .Text = "¡Semana redonda! Ni proteínas cortas ni excesos: sigue así."})
        End If
        Return tips.Take(MaxTips).ToList()
    End Function

    ''' <summary>Hasta 3 alimentos que el usuario apunta a menudo (90 días) y que cumplen la condición.</summary>
    Private Shared Function FavouriteFoods(userId As Integer, condition As String) As List(Of String)
        ' La condición es una de las constantes de arriba, nunca un dato del usuario.
        Dim table = Db.Query(
            "SELECT TOP (3) p.Name FROM dbo.FoodEntries e " &
            "JOIN dbo.FoodProducts p ON p.FoodProductId = e.FoodProductId AND (p.UserId IS NULL OR p.UserId = @UserId) " &
            "WHERE e.UserId = @UserId AND e.EntryDate >= @Since AND " & condition & " " &
            "GROUP BY p.FoodProductId, p.Name ORDER BY COUNT(*) DESC, MAX(e.EntryDate) DESC",
            Db.Param("@UserId", userId), Db.Param("@Since", Date.Today.AddDays(-90)))
        Return (From row In table.AsEnumerable() Select CStr(row("Name"))).ToList()
    End Function

    Private Shared Function IdeaText(favourites As List(Of String), fallback As String) As String
        If favourites.Count = 0 Then Return "Ideas: " & fallback & "."
        Dim names = favourites.Select(Function(n) "«" & n & "»").ToList()
        Dim joined = If(names.Count = 1, names(0), String.Join(", ", names.Take(names.Count - 1)) & " o " & names.Last())
        Return "Con lo que ya comes: " & joined & "."
    End Function

    Private Shared Function MealName(meal As Integer) As String
        Select Case meal
            Case FoodMeals.Breakfast : Return "el desayuno"
            Case FoodMeals.Lunch : Return "la comida"
            Case FoodMeals.Dinner : Return "la cena"
            Case Else : Return "los aperitivos"
        End Select
    End Function

    Private Shared Function DaysText(count As Integer, total As Integer) As String
        Return count.ToString(Es) & " de " & total.ToString(Es) & If(total = 1, " día", " días")
    End Function

    Private Shared Function Grams(value As Decimal) As String
        Return Math.Round(value).ToString("N0", Es) & " g"
    End Function

    Private Shared Function ToDec(value As Object) As Decimal
        Return If(value Is Nothing OrElse IsDBNull(value), 0D, Convert.ToDecimal(value, CultureInfo.InvariantCulture))
    End Function

End Class

Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization

''' <summary>
''' Datos de MA'S FOOD TRACKER: comidas apuntadas (FoodEntries), objetivo diario (FoodGoals) y productos
''' guardados (FoodProducts: copias de Open Food Facts y de la lista propia, y alimentos creados por cada usuario).
''' Todas las consultas de comidas y objetivos filtran por UserId; los alimentos propios (Source = custom)
''' solo los ve quien los creó.
''' </summary>
Public NotInheritable Class FoodService

    Private Sub New()
    End Sub

    Public Const CustomSource As String = "custom"
    Public Const MinGrams As Decimal = 1D
    Public Const MaxGrams As Decimal = 5000D
    Public Const MinGoalKcal As Integer = 1000
    Public Const MaxGoalKcal As Integer = 6000
    Public Const MaxNameLength As Integer = 150
    Public Const MaxBrandLength As Integer = 100
    ''' <summary>Días hacia atrás y hacia delante que se pueden consultar o apuntar.</summary>
    Public Const MaxDaysBack As Integer = 730
    Public Const MaxDaysAhead As Integer = 60

    Public Shared Function IsAllowedDate(value As Date) As Boolean
        Dim today = Date.Today
        Return value.Date >= today.AddDays(-MaxDaysBack) AndAlso value.Date <= today.AddDays(MaxDaysAhead)
    End Function

    ' ---------------------------------------------------------------- Objetivo diario

    ''' <summary>Objetivo del usuario; si no lo ha configurado, uno calculado con su perfil (IsDefault = True).</summary>
    Public Shared Function GetGoal(userId As Integer) As FoodGoal
        Dim table = Db.Query(
            "SELECT DailyKcal, ProteinPct, CarbsPct, FatPct, SubtractExercise FROM dbo.FoodGoals WHERE UserId = @UserId",
            Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then
            Dim suggested = FoodGoalCalculator.Suggest(UserService.GetById(userId), FoodGoalCalculator.DefaultActivity, FoodGoalCalculator.DefaultPlan)
            Return New FoodGoal With {.DailyKcal = If(suggested > 0, suggested, 2000), .IsDefault = True}
        End If
        Dim row = table.Rows(0)
        Return New FoodGoal With {
            .DailyKcal = Db.IntValue(row, "DailyKcal", 2000),
            .ProteinPct = Db.IntValue(row, "ProteinPct", 25),
            .CarbsPct = Db.IntValue(row, "CarbsPct", 50),
            .FatPct = Db.IntValue(row, "FatPct", 25),
            .SubtractExercise = Db.BoolValue(row, "SubtractExercise", True)
        }
    End Function

    ''' <summary>Guarda el objetivo. Devuelve el error o "".</summary>
    Public Shared Function SaveGoal(userId As Integer, dailyKcal As Integer, proteinPct As Integer, carbsPct As Integer, fatPct As Integer, subtractExercise As Boolean) As String
        If dailyKcal < MinGoalKcal OrElse dailyKcal > MaxGoalKcal Then
            Return "El objetivo tiene que estar entre " & MinGoalKcal.ToString("N0", CultureInfo.GetCultureInfo("es-ES")) & " y " & MaxGoalKcal.ToString("N0", CultureInfo.GetCultureInfo("es-ES")) & " kcal."
        End If
        If proteinPct < 5 OrElse proteinPct > 70 OrElse carbsPct < 5 OrElse carbsPct > 80 OrElse fatPct < 5 OrElse fatPct > 70 Then
            Return "Cada macro tiene que estar entre el 5 % y el 70 % (hidratos hasta el 80 %)."
        End If
        If proteinPct + carbsPct + fatPct <> 100 Then Return "Proteínas, hidratos y grasas tienen que sumar 100 %."
        Db.Execute(
            "MERGE dbo.FoodGoals AS target USING (SELECT @UserId AS UserId) AS source ON target.UserId = source.UserId " &
            "WHEN MATCHED THEN UPDATE SET DailyKcal = @Kcal, ProteinPct = @P, CarbsPct = @C, FatPct = @F, SubtractExercise = @Sub, UpdatedAt = SYSDATETIME() " &
            "WHEN NOT MATCHED THEN INSERT (UserId, DailyKcal, ProteinPct, CarbsPct, FatPct, SubtractExercise) VALUES (@UserId, @Kcal, @P, @C, @F, @Sub);",
            Db.Param("@UserId", userId), Db.Param("@Kcal", dailyKcal), Db.Param("@P", proteinPct),
            Db.Param("@C", carbsPct), Db.Param("@F", fatPct), Db.Param("@Sub", subtractExercise))
        Return ""
    End Function

    ' ---------------------------------------------------------------- Comidas apuntadas

    Public Shared Function GetEntries(userId As Integer, day As Date) As List(Of FoodEntry)
        Dim table = Db.Query(
            "SELECT FoodEntryId, EntryDate, Meal, FoodProductId, Name, Brand, Grams, Kcal, Protein, Carbs, Fat, Fiber, Sugar, Salt " &
            "FROM dbo.FoodEntries WHERE UserId = @UserId AND EntryDate = @Day ORDER BY Meal, FoodEntryId",
            Db.Param("@UserId", userId), DateParam("@Day", day))
        Return (From row In table.AsEnumerable() Select MapEntry(row)).ToList()
    End Function

    ''' <summary>Totales por día entre dos fechas (fin exclusivo).</summary>
    Public Shared Function GetDailyTotals(userId As Integer, fromDate As Date, toDateExclusive As Date) As Dictionary(Of Date, FoodTotals)
        Dim table = Db.Query(
            "SELECT EntryDate, SUM(Kcal) AS Kcal, SUM(Protein) AS Protein, SUM(Carbs) AS Carbs, SUM(Fat) AS Fat, COUNT(*) AS Entries " &
            "FROM dbo.FoodEntries WHERE UserId = @UserId AND EntryDate >= @From AND EntryDate < @To GROUP BY EntryDate",
            Db.Param("@UserId", userId), DateParam("@From", fromDate), DateParam("@To", toDateExclusive))
        Dim result As New Dictionary(Of Date, FoodTotals)
        For Each row As DataRow In table.Rows
            result(Db.DateValue(row, "EntryDate").Date) = New FoodTotals With {
                .Kcal = Dec(row, "Kcal"), .Protein = Dec(row, "Protein"), .Carbs = Dec(row, "Carbs"), .Fat = Dec(row, "Fat"),
                .EntryCount = Db.IntValue(row, "Entries")}
        Next
        Return result
    End Function

    ' ---------------------------------------------------------------- Cheat days (0.105)

    ''' <summary>Lo que cuenta como comido un cheat day, sea lo que sea lo apuntado (y sin macros).</summary>
    Public Const CheatDayKcal As Integer = 3500

    Public Const CheatDayNoEntries As String = "Es cheat day: no se pueden añadir comidas. Quita el cheat day si quieres apuntar algo."

    Public Shared Function IsCheatDay(userId As Integer, day As Date) As Boolean
        Return Db.Scalar(Of Integer)(
            "SELECT COUNT(*) FROM dbo.FoodCheatDays WHERE UserId = @UserId AND CheatDate = @Day",
            Db.Param("@UserId", userId), DateParam("@Day", day)) > 0
    End Function

    ''' <summary>Cheat days del usuario entre dos fechas (fin exclusivo).</summary>
    Public Shared Function GetCheatDays(userId As Integer, fromDate As Date, toDateExclusive As Date) As HashSet(Of Date)
        Dim table = Db.Query(
            "SELECT CheatDate FROM dbo.FoodCheatDays WHERE UserId = @UserId AND CheatDate >= @From AND CheatDate < @To",
            Db.Param("@UserId", userId), DateParam("@From", fromDate), DateParam("@To", toDateExclusive))
        Return New HashSet(Of Date)(From row In table.AsEnumerable() Select Db.DateValue(row, "CheatDate").Date)
    End Function

    ''' <summary>Marca o desmarca un día como cheat day. Devuelve el error o "".</summary>
    Public Shared Function SetCheatDay(userId As Integer, day As Date, isCheat As Boolean) As String
        If Not IsAllowedDate(day) Then Return "Esa fecha no está disponible."
        If isCheat Then
            Db.Execute(
                "IF NOT EXISTS (SELECT 1 FROM dbo.FoodCheatDays WHERE UserId = @UserId AND CheatDate = @Day) " &
                "  INSERT INTO dbo.FoodCheatDays (UserId, CheatDate) VALUES (@UserId, @Day);",
                Db.Param("@UserId", userId), DateParam("@Day", day))
        Else
            Db.Execute("DELETE FROM dbo.FoodCheatDays WHERE UserId = @UserId AND CheatDate = @Day",
                       Db.Param("@UserId", userId), DateParam("@Day", day))
        End If
        Return ""
    End Function

    ' ---------------------------------------------------------------- Días, resúmenes y racha (0.107, 0.108)

    ''' <summary>
    ''' Un FoodCalendarCell por día entre dos fechas (fin exclusivo): kcal (un cheat day cuenta CheatDayKcal y sin
    ''' macros), ejercicio y objetivo del día (con el ejercicio si el usuario lo resta; en un cheat day, siempre).
    ''' </summary>
    Public Shared Function GetDays(userId As Integer, goal As FoodGoal, fromDate As Date, toDateExclusive As Date) As List(Of FoodCalendarCell)
        Dim totals = GetDailyTotals(userId, fromDate, toDateExclusive)
        Dim exercise = GetExercise(userId, fromDate, toDateExclusive)
        Dim cheatDays = GetCheatDays(userId, fromDate, toDateExclusive)
        Dim today = Date.Today
        Dim result As New List(Of FoodCalendarCell)
        Dim day = fromDate.Date
        While day < toDateExclusive
            Dim cell As New FoodCalendarCell With {.CellDate = day, .InMonth = True, .IsToday = day = today, .IsFuture = day > today}
            Dim found As FoodTotals = Nothing
            If totals.TryGetValue(day, found) AndAlso found.EntryCount > 0 Then
                cell.HasEntries = True
                cell.Kcal = CInt(Math.Round(found.Kcal))
                cell.Protein = found.Protein
                cell.Carbs = found.Carbs
                cell.Fat = found.Fat
            End If
            If cheatDays.Contains(day) Then
                cell.IsCheat = True
                cell.HasEntries = True
                cell.Kcal = CheatDayKcal
                cell.Protein = 0D
                cell.Carbs = 0D
                cell.Fat = 0D
            End If
            If exercise.ContainsKey(day) Then cell.ExerciseKcal = exercise(day).Sum(Function(x) x.Calories)
            cell.Budget = goal.DailyKcal + If(goal.SubtractExercise OrElse cell.IsCheat, cell.ExerciseKcal, 0)
            result.Add(cell)
            day = day.AddDays(1)
        End While
        Return result
    End Function

    ''' <summary>Medias y recuentos de unos días; las macros solo de los días apuntados que no son cheat day.</summary>
    Public Shared Function Summarize(days As IEnumerable(Of FoodCalendarCell)) As FoodPeriodSummary
        Dim list = days.ToList()
        Dim logged = list.Where(Function(c) c.HasEntries).ToList()
        Dim macroDays = logged.Where(Function(c) Not c.IsCheat).ToList()
        Dim summary As New FoodPeriodSummary With {
            .LoggedDays = logged.Count,
            .CheatDays = logged.Where(Function(c) c.IsCheat).Count(),
            .DaysOnTarget = logged.Where(Function(c) c.Status = "ok").Count(),
            .DaysOver = logged.Where(Function(c) c.Status = "high").Count(),
            .MacroDays = macroDays.Count,
            .ExerciseKcal = list.Sum(Function(c) c.ExerciseKcal)}
        If logged.Count > 0 Then summary.AverageKcal = CInt(Math.Round(logged.Average(Function(c) c.Kcal)))
        If macroDays.Count > 0 Then
            summary.AverageProtein = macroDays.Average(Function(c) c.Protein)
            summary.AverageCarbs = macroDays.Average(Function(c) c.Carbs)
            summary.AverageFat = macroDays.Average(Function(c) c.Fat)
        End If
        If logged.Count = 0 Then
            summary.Mood = "empty"
        ElseIf logged.Count >= 3 AndAlso summary.DaysOnTarget >= Math.Ceiling(logged.Count * 0.7) Then
            summary.Mood = "great"
        ElseIf summary.CheatDays >= 2 OrElse summary.DaysOver * 2 > logged.Count Then
            summary.Mood = "sweet"
        ElseIf summary.ExerciseKcal >= 1500 Then
            summary.Mood = "active"
        Else
            summary.Mood = "ok"
        End If
        Return summary
    End Function

    ''' <summary>Racha de días seguidos con algo apuntado o cheat day, y la mejor de los dos últimos años.</summary>
    Public Shared Function GetStreak(userId As Integer) As FoodStreak
        Dim today = Date.Today
        Dim table = Db.Query(
            "SELECT EntryDate AS D FROM dbo.FoodEntries WHERE UserId = @UserId AND EntryDate >= @From AND EntryDate <= @Today " &
            "UNION SELECT CheatDate FROM dbo.FoodCheatDays WHERE UserId = @UserId AND CheatDate >= @From AND CheatDate <= @Today",
            Db.Param("@UserId", userId), DateParam("@From", today.AddDays(-MaxDaysBack)), DateParam("@Today", today))
        Dim days As New HashSet(Of Date)(From row In table.AsEnumerable() Select Db.DateValue(row, "D").Date)
        Dim result As New FoodStreak With {.TodayLogged = days.Contains(today)}
        ' Hoy sin apuntar todavía no rompe la racha: se cuenta hasta ayer.
        Dim cursor = If(result.TodayLogged, today, today.AddDays(-1))
        While days.Contains(cursor)
            result.Current += 1
            cursor = cursor.AddDays(-1)
        End While
        Dim run = 0
        For Each d In days.OrderBy(Function(x) x)
            run = If(days.Contains(d.AddDays(-1)), run + 1, 1)
            If run > result.Best Then result.Best = run
        Next
        Return result
    End Function

    ''' <summary>Apunta una cantidad de un producto. Devuelve el error o "".</summary>
    Public Shared Function AddEntry(userId As Integer, day As Date, meal As Integer, product As FoodProduct, grams As Decimal) As String
        If product Is Nothing Then Return "No se ha encontrado el alimento."
        If Not IsAllowedDate(day) Then Return "Esa fecha no está disponible."
        If IsCheatDay(userId, day) Then Return CheatDayNoEntries
        If Not FoodMeals.IsValid(meal) Then Return "Elige desayuno, comida, cena o aperitivos."
        If grams < MinGrams OrElse grams > MaxGrams Then Return "La cantidad tiene que estar entre 1 y 5.000 g."
        Dim factor = grams / 100D
        Db.Execute(
            "INSERT INTO dbo.FoodEntries (UserId, EntryDate, Meal, FoodProductId, Name, Brand, Grams, Kcal, Protein, Carbs, Fat, Fiber, Sugar, Salt) " &
            "VALUES (@UserId, @Day, @Meal, @ProductId, @Name, @Brand, @Grams, @Kcal, @P, @C, @F, @Fiber, @Sugar, @Salt)",
            Db.Param("@UserId", userId), DateParam("@Day", day), Db.Param("@Meal", CByte(meal)),
            Db.Param("@ProductId", If(product.FoodProductId > 0, CObj(product.FoodProductId), Nothing)),
            Db.Param("@Name", Truncate(product.Name, MaxNameLength)),
            Db.Param("@Brand", NullIfEmpty(Truncate(product.Brand, MaxBrandLength))),
            Db.Param("@Grams", Math.Round(grams, 1)),
            Db.Param("@Kcal", Math.Round(product.Kcal * factor, 1)),
            Db.Param("@P", Math.Round(product.Protein * factor, 1)),
            Db.Param("@C", Math.Round(product.Carbs * factor, 1)),
            Db.Param("@F", Math.Round(product.Fat * factor, 1)),
            Db.Param("@Fiber", Scaled(product.Fiber, factor, 1)),
            Db.Param("@Sugar", Scaled(product.Sugar, factor, 1)),
            Db.Param("@Salt", Scaled(product.Salt, factor, 2)))
        Return ""
    End Function

    ''' <summary>Cambia la cantidad o la comida de lo apuntado (valores en proporción). Devuelve el error o "".</summary>
    Public Shared Function UpdateEntry(userId As Integer, entryId As Integer, grams As Decimal, meal As Integer) As String
        If Not FoodMeals.IsValid(meal) Then Return "Elige desayuno, comida, cena o aperitivos."
        If grams < MinGrams OrElse grams > MaxGrams Then Return "La cantidad tiene que estar entre 1 y 5.000 g."
        Dim changed = Db.Execute(
            "UPDATE dbo.FoodEntries SET Meal = @Meal, " &
            "Kcal = ROUND(Kcal * @Grams / Grams, 1), Protein = ROUND(Protein * @Grams / Grams, 1), " &
            "Carbs = ROUND(Carbs * @Grams / Grams, 1), Fat = ROUND(Fat * @Grams / Grams, 1), " &
            "Fiber = ROUND(Fiber * @Grams / Grams, 1), Sugar = ROUND(Sugar * @Grams / Grams, 1), Salt = ROUND(Salt * @Grams / Grams, 2), Grams = @Grams " &
            "WHERE FoodEntryId = @Id AND UserId = @UserId",
            Db.Param("@Meal", CByte(meal)), Db.Param("@Grams", Math.Round(grams, 1)),
            Db.Param("@Id", entryId), Db.Param("@UserId", userId))
        Return If(changed = 1, "", "No se ha encontrado lo apuntado.")
    End Function

    Public Shared Function DeleteEntry(userId As Integer, entryId As Integer) As String
        Dim changed = Db.Execute("DELETE FROM dbo.FoodEntries WHERE FoodEntryId = @Id AND UserId = @UserId",
                                 Db.Param("@Id", entryId), Db.Param("@UserId", userId))
        Return If(changed = 1, "", "No se ha encontrado lo apuntado.")
    End Function

    ''' <summary>Copia lo apuntado en una comida de otro día a la misma comida de este. Devuelve cuántos se copian.</summary>
    Public Shared Function CopyMeal(userId As Integer, fromDay As Date, toDay As Date, meal As Integer) As Integer
        If Not FoodMeals.IsValid(meal) OrElse Not IsAllowedDate(toDay) OrElse IsCheatDay(userId, toDay) Then Return 0
        Return Db.Execute(
            "INSERT INTO dbo.FoodEntries (UserId, EntryDate, Meal, FoodProductId, Name, Brand, Grams, Kcal, Protein, Carbs, Fat, Fiber, Sugar, Salt) " &
            "SELECT UserId, @To, Meal, FoodProductId, Name, Brand, Grams, Kcal, Protein, Carbs, Fat, Fiber, Sugar, Salt FROM dbo.FoodEntries " &
            "WHERE UserId = @UserId AND EntryDate = @From AND Meal = @Meal ORDER BY FoodEntryId",
            Db.Param("@UserId", userId), DateParam("@From", fromDay), DateParam("@To", toDay), Db.Param("@Meal", CByte(meal)))
    End Function

    ''' <summary>
    ''' Copia todo lo apuntado en un día (las cuatro comidas) a otro (0.111). No copia a un cheat day ni al mismo día.
    ''' Devuelve cuántos alimentos se copian (0 si no se puede o no había nada).
    ''' </summary>
    Public Shared Function CopyDay(userId As Integer, fromDay As Date, toDay As Date) As Integer
        If fromDay.Date = toDay.Date OrElse Not IsAllowedDate(fromDay) OrElse Not IsAllowedDate(toDay) OrElse IsCheatDay(userId, toDay) Then Return 0
        Return Db.Execute(
            "INSERT INTO dbo.FoodEntries (UserId, EntryDate, Meal, FoodProductId, Name, Brand, Grams, Kcal, Protein, Carbs, Fat, Fiber, Sugar, Salt) " &
            "SELECT UserId, @To, Meal, FoodProductId, Name, Brand, Grams, Kcal, Protein, Carbs, Fat, Fiber, Sugar, Salt FROM dbo.FoodEntries " &
            "WHERE UserId = @UserId AND EntryDate = @From ORDER BY Meal, FoodEntryId",
            Db.Param("@UserId", userId), DateParam("@From", fromDay), DateParam("@To", toDay))
    End Function

    ''' <summary>Último día anterior a este con algo apuntado (para proponerlo al copiar un día, 0.111).</summary>
    Public Shared Function LastLoggedDayBefore(userId As Integer, day As Date) As Date?
        Dim value = Db.Scalar(Of Object)(
            "SELECT MAX(EntryDate) FROM dbo.FoodEntries WHERE UserId = @UserId AND EntryDate < @Day AND EntryDate >= @Min",
            Db.Param("@UserId", userId), DateParam("@Day", day), DateParam("@Min", Date.Today.AddDays(-MaxDaysBack)))
        If value Is Nothing OrElse IsDBNull(value) Then Return Nothing
        Return CDate(value).Date
    End Function

    ' ---------------------------------------------------------------- Productos

    ''' <summary>Últimos productos distintos que ha apuntado el usuario.</summary>
    Public Shared Function GetRecent(userId As Integer, take As Integer) As List(Of FoodProduct)
        Dim table = Db.Query(
            "SELECT TOP (@Take) " & ProductColumns("p") & " FROM dbo.FoodProducts p " &
            "INNER JOIN (SELECT FoodProductId, MAX(FoodEntryId) AS LastEntry FROM dbo.FoodEntries " &
            "            WHERE UserId = @UserId AND FoodProductId IS NOT NULL GROUP BY FoodProductId) r ON r.FoodProductId = p.FoodProductId " &
            "WHERE p.UserId IS NULL OR p.UserId = @UserId ORDER BY r.LastEntry DESC",
            Db.Param("@Take", take), Db.Param("@UserId", userId))
        Return (From row In table.AsEnumerable() Select MapProduct(row)).ToList()
    End Function

    ''' <summary>
    ''' Lo que el usuario suele tomar en una comida (0.109): productos apuntados en esa comida en los últimos
    ''' 120 días, los más repetidos primero, con los gramos de la última vez en esa comida y UseCount = veces en ella.
    ''' </summary>
    Public Shared Function GetUsual(userId As Integer, meal As Integer, take As Integer) As List(Of FoodProduct)
        If Not FoodMeals.IsValid(meal) Then Return New List(Of FoodProduct)
        Dim table = Db.Query(
            "SELECT TOP (@Take) " & ProductColumns("p") & ", u.Uses, last.Grams AS LastMealGrams FROM dbo.FoodProducts p " &
            "INNER JOIN (SELECT FoodProductId, COUNT(*) AS Uses, MAX(FoodEntryId) AS LastEntry FROM dbo.FoodEntries " &
            "            WHERE UserId = @UserId AND Meal = @Meal AND FoodProductId IS NOT NULL AND EntryDate >= @Since " &
            "            GROUP BY FoodProductId) u ON u.FoodProductId = p.FoodProductId " &
            "INNER JOIN dbo.FoodEntries last ON last.FoodEntryId = u.LastEntry " &
            "WHERE p.UserId IS NULL OR p.UserId = @UserId ORDER BY u.Uses DESC, u.LastEntry DESC",
            Db.Param("@Take", take), Db.Param("@UserId", userId), Db.Param("@Meal", CByte(meal)),
            DateParam("@Since", Date.Today.AddDays(-120)))
        Return (From row In table.AsEnumerable()
                Let product = WithUses(MapProduct(row), Db.IntValue(row, "Uses"))
                Select WithGrams(product, NullableDec(row, "LastMealGrams"))).ToList()
    End Function

    Private Shared Function WithGrams(product As FoodProduct, grams As Decimal?) As FoodProduct
        product.LastGrams = grams
        Return product
    End Function

    ''' <summary>
    ''' Productos que el usuario ya ha apuntado alguna vez y cuyo nombre o marca contiene todas las palabras
    ''' (sin distinguir tildes ni mayúsculas): los más usados primero y, a igualdad, los más recientes.
    ''' Solo cuenta sus propias entradas.
    ''' </summary>
    Public Shared Function SearchUsed(userId As Integer, query As String, take As Integer, Optional meal As Integer = 0) As List(Of FoodProduct)
        Dim words = If(query, "").Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries).Where(Function(w) w.Length >= 2).Take(5).ToList()
        If words.Count = 0 Then Return New List(Of FoodProduct)
        Dim parameters As New List(Of SqlParameter) From {Db.Param("@UserId", userId), Db.Param("@Take", take), Db.Param("@Meal", meal)}
        Dim conditions As New List(Of String)
        For i = 0 To words.Count - 1
            Dim name = "@W" & i.ToString(CultureInfo.InvariantCulture)
            conditions.Add("((p.Name + N' ' + ISNULL(p.Brand, N'')) COLLATE Latin1_General_CI_AI LIKE " & name & " ESCAPE N'\')")
            parameters.Add(Db.Param(name, "%" & EscapeLike(words(i)) & "%"))
        Next
        Dim table = Db.Query(
            "SELECT TOP (@Take) " & ProductColumns("p") & ", u.Uses FROM dbo.FoodProducts p " &
            "INNER JOIN (SELECT FoodProductId, COUNT(*) AS Uses, SUM(CASE WHEN Meal = @Meal THEN 1 ELSE 0 END) AS MealUses, MAX(FoodEntryId) AS LastEntry FROM dbo.FoodEntries " &
            "            WHERE UserId = @UserId AND FoodProductId IS NOT NULL GROUP BY FoodProductId) u ON u.FoodProductId = p.FoodProductId " &
            "WHERE (p.UserId IS NULL OR p.UserId = @UserId) AND " & String.Join(" AND ", conditions) & " " &
            "ORDER BY u.MealUses DESC, u.Uses DESC, u.LastEntry DESC",
            parameters.ToArray())
        Return (From row In table.AsEnumerable()
                Let product = MapProduct(row)
                Select WithUses(product, Db.IntValue(row, "Uses"))).ToList()
    End Function

    ''' <summary>
    ''' Gramos de la última vez que el usuario apuntó cada producto (su entrada más reciente; si la editó, la cantidad
    ''' editada), para proponerlos por defecto la próxima vez. Claves de <see cref="LastGramsKeys"/>. Solo sus entradas.
    ''' </summary>
    Public Shared Function GetLastGrams(userId As Integer) As Dictionary(Of String, Decimal)
        Dim table = Db.Query(
            "SELECT p.FoodProductId, p.Source, p.SourceKey, p.Barcode, e.Grams FROM ( " &
            "  SELECT FoodProductId, Grams, ROW_NUMBER() OVER (PARTITION BY FoodProductId ORDER BY FoodEntryId DESC) AS Position " &
            "  FROM dbo.FoodEntries WHERE UserId = @UserId AND FoodProductId IS NOT NULL) e " &
            "INNER JOIN dbo.FoodProducts p ON p.FoodProductId = e.FoodProductId " &
            "WHERE e.Position = 1 AND (p.UserId IS NULL OR p.UserId = @UserId)",
            Db.Param("@UserId", userId))
        Dim result As New Dictionary(Of String, Decimal)(StringComparer.OrdinalIgnoreCase)
        For Each row As DataRow In table.Rows
            Dim product As New FoodProduct With {
                .FoodProductId = CInt(row("FoodProductId")),
                .Source = Convert.ToString(row("Source"), CultureInfo.InvariantCulture),
                .SourceKey = If(IsDBNull(row("SourceKey")), "", CStr(row("SourceKey"))),
                .Barcode = If(IsDBNull(row("Barcode")), "", CStr(row("Barcode")))}
            Dim grams = CDec(row("Grams"))
            For Each key In LastGramsKeys(product)
                If Not result.ContainsKey(key) Then result(key) = grams
            Next
        Next
        Return result
    End Function

    ''' <summary>
    ''' Claves con las que se reconoce un producto aunque llegue de otra fuente (p. ej. el mismo alimento básico
    ''' desde la lista en memoria o el mismo código de barras desde Open Food Facts).
    ''' </summary>
    Public Shared Function LastGramsKeys(product As FoodProduct) As List(Of String)
        Dim keys As New List(Of String)
        If product.FoodProductId > 0 Then keys.Add("id:" & product.FoodProductId.ToString(CultureInfo.InvariantCulture))
        If product.Source = GenericFoods.Source AndAlso Not String.IsNullOrEmpty(product.SourceKey) Then keys.Add("generic:" & product.SourceKey)
        If Not String.IsNullOrEmpty(product.Barcode) Then keys.Add("barcode:" & product.Barcode)
        Return keys
    End Function

    ''' <summary>Pone en cada producto los gramos de la última vez que el usuario lo apuntó (si lo ha hecho).</summary>
    Public Shared Sub FillLastGrams(userId As Integer, products As IEnumerable(Of FoodProduct))
        Dim list = products.Where(Function(p) p IsNot Nothing).ToList()
        If list.Count = 0 Then Return
        Dim last = GetLastGrams(userId)
        If last.Count = 0 Then Return
        For Each product In list
            For Each key In LastGramsKeys(product)
                Dim grams As Decimal
                If last.TryGetValue(key, grams) Then product.LastGrams = grams : Exit For
            Next
        Next
    End Sub

    Private Shared Function WithUses(product As FoodProduct, uses As Integer) As FoodProduct
        product.UseCount = uses
        Return product
    End Function

    ''' <summary>
    ''' Productos guardados cuyo nombre o marca contiene las palabras: los propios del usuario o, con catalog = True,
    ''' las copias de Open Food Facts (las ya usadas por alguien y las del catálogo semanal, FoodCatalogSync, 0.129).
    ''' </summary>
    Public Shared Function SearchSaved(userId As Integer, query As String, take As Integer, Optional catalog As Boolean = False) As List(Of FoodProduct)
        Dim words = If(query, "").Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries).Where(Function(w) w.Length >= 2).Take(5).ToList()
        If words.Count = 0 Then Return New List(Of FoodProduct)
        Dim parameters As New List(Of SqlParameter) From {Db.Param("@UserId", userId), Db.Param("@Take", take)}
        Dim conditions As New List(Of String)
        For i = 0 To words.Count - 1
            Dim name = "@W" & i.ToString(CultureInfo.InvariantCulture)
            ' Sin distinguir tildes ni mayúsculas, y con los comodines del texto escapados.
            conditions.Add("((p.Name + N' ' + ISNULL(p.Brand, N'')) COLLATE Latin1_General_CI_AI LIKE " & name & " ESCAPE N'\')")
            parameters.Add(Db.Param(name, "%" & EscapeLike(words(i)) & "%"))
        Next
        Dim table = Db.Query(
            "SELECT TOP (@Take) " & ProductColumns("p") & " FROM dbo.FoodProducts p " &
            "WHERE " & If(catalog, "p.Source = N'off'", "p.UserId = @UserId") & " AND " & String.Join(" AND ", conditions) & " " &
            "ORDER BY LEN(p.Name)",
            parameters.ToArray())
        Return (From row In table.AsEnumerable() Select MapProduct(row)).ToList()
    End Function

    ''' <summary>Copias de Open Food Facts guardadas: código de barras → última actualización (para el catálogo semanal).</summary>
    Public Shared Function GetSharedOffStamps() As Dictionary(Of String, DateTime)
        Dim table = Db.Query("SELECT SourceKey, UpdatedAt FROM dbo.FoodProducts WHERE Source = N'off'")
        Dim result As New Dictionary(Of String, DateTime)(StringComparer.Ordinal)
        For Each row As DataRow In table.Rows
            result(CStr(row("SourceKey"))) = CDate(row("UpdatedAt"))
        Next
        Return result
    End Function

    ''' <summary>Copias de Open Food Facts sin actualizar desde esa fecha, las más antiguas primero.</summary>
    Public Shared Function GetStaleOffCodes(olderThan As DateTime, take As Integer) As List(Of String)
        Dim table = Db.Query(
            "SELECT TOP (@Take) SourceKey FROM dbo.FoodProducts WHERE Source = N'off' AND UpdatedAt < @Before ORDER BY UpdatedAt",
            Db.Param("@Take", take), New SqlParameter("@Before", SqlDbType.DateTime2) With {.Value = olderThan})
        Return (From row In table.AsEnumerable() Select CStr(row("SourceKey"))).ToList()
    End Function

    ''' <summary>Producto guardado que puede ver el usuario (los propios de otros, no).</summary>
    Public Shared Function GetProduct(userId As Integer, productId As Integer) As FoodProduct
        Dim table = Db.Query(
            "SELECT " & ProductColumns("p") & " FROM dbo.FoodProducts p WHERE p.FoodProductId = @Id AND (p.UserId IS NULL OR p.UserId = @UserId)",
            Db.Param("@Id", productId), Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then Return Nothing
        Dim product = MapProduct(table.Rows(0))
        ' Las copias de alimentos básicos guardadas antes de la 0.114 no tenían azúcares ni sal: se ponen al día.
        If product.Source = GenericFoods.Source AndAlso (Not product.Sugar.HasValue OrElse Not product.Salt.HasValue) Then
            Dim fresh = GenericFoods.Find(product.SourceKey)
            If fresh IsNot Nothing AndAlso fresh.Sugar.HasValue Then Return SaveShared(fresh)
        End If
        Return product
    End Function

    ''' <summary>Producto por código de barras: primero un alimento propio del usuario, luego la copia de Open Food Facts.</summary>
    Public Shared Function FindByBarcode(userId As Integer, code As String) As FoodProduct
        Dim table = Db.Query(
            "SELECT TOP (1) " & ProductColumns("p") & " FROM dbo.FoodProducts p " &
            "WHERE p.Barcode = @Code AND (p.UserId = @UserId OR p.Source = N'off') " &
            "ORDER BY CASE WHEN p.UserId = @UserId THEN 0 ELSE 1 END, p.UpdatedAt DESC",
            Db.Param("@Code", code), Db.Param("@UserId", userId))
        Return If(table.Rows.Count = 0, Nothing, MapProduct(table.Rows(0)))
    End Function

    ''' <summary>
    ''' Guarda (o actualiza) la copia de un producto de Open Food Facts o de la lista propia y devuelve
    ''' el producto con su FoodProductId. No guarda nada del usuario.
    ''' </summary>
    Public Shared Function SaveShared(product As FoodProduct) As FoodProduct
        If product Is Nothing OrElse String.IsNullOrEmpty(product.SourceKey) OrElse product.Source = CustomSource Then Return product
        Dim id = Db.Scalar(Of Integer)(
            "DECLARE @Id INT = (SELECT FoodProductId FROM dbo.FoodProducts WITH (UPDLOCK, HOLDLOCK) WHERE Source = @Source AND SourceKey = @Key); " &
            "IF @Id IS NULL " &
            "BEGIN " &
            "  INSERT INTO dbo.FoodProducts (Source, SourceKey, Barcode, Name, Brand, Kcal, Protein, Carbs, Fat, Sugar, Fiber, Salt, ServingGrams, ServingText) " &
            "  VALUES (@Source, @Key, @Barcode, @Name, @Brand, @Kcal, @P, @C, @F, @Sugar, @Fiber, @Salt, @Serving, @ServingText); " &
            "  SET @Id = SCOPE_IDENTITY(); " &
            "END " &
            "ELSE " &
            "  UPDATE dbo.FoodProducts SET Barcode = @Barcode, Name = @Name, Brand = @Brand, Kcal = @Kcal, Protein = @P, Carbs = @C, Fat = @F, " &
            "    Sugar = @Sugar, Fiber = @Fiber, Salt = @Salt, ServingGrams = @Serving, ServingText = @ServingText, UpdatedAt = SYSDATETIME() " &
            "  WHERE FoodProductId = @Id; " &
            "SELECT @Id;",
            ProductParameters(product, Db.Param("@Source", product.Source), Db.Param("@Key", product.SourceKey)))
        Return Copy(product, id)
    End Function

    ''' <summary>Crea un alimento propio del usuario (solo lo ve él). Devuelve el error o "" y el producto creado.</summary>
    Public Shared Function CreateCustom(userId As Integer, product As FoodProduct, ByRef created As FoodProduct) As String
        created = Nothing
        Dim problem = ValidateCustom(product)
        If problem.Length > 0 Then Return problem
        Dim count = Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.FoodProducts WHERE UserId = @UserId", Db.Param("@UserId", userId))
        If count >= 500 Then Return "Ya tienes 500 alimentos propios."
        Dim id = Db.Scalar(Of Integer)(
            "INSERT INTO dbo.FoodProducts (Source, SourceKey, UserId, Barcode, Name, Brand, Kcal, Protein, Carbs, Fat, Sugar, Fiber, Salt, ServingGrams, ServingText) " &
            "VALUES (N'custom', @Key, @UserId, @Barcode, @Name, @Brand, @Kcal, @P, @C, @F, @Sugar, @Fiber, @Salt, @Serving, @ServingText); " &
            "SELECT CAST(SCOPE_IDENTITY() AS INT);",
            ProductParameters(product, Db.Param("@UserId", userId), Db.Param("@Key", Guid.NewGuid().ToString("N"))))
        product.Source = CustomSource
        created = Copy(product, id)
        Return ""
    End Function

    ''' <summary>Alimentos propios del usuario (0.124), por nombre.</summary>
    Public Shared Function GetCustomFoods(userId As Integer) As List(Of FoodProduct)
        Dim table = Db.Query(
            "SELECT " & ProductColumns("p") & " FROM dbo.FoodProducts p WHERE p.UserId = @UserId AND p.Source = N'custom' ORDER BY p.Name",
            Db.Param("@UserId", userId))
        Return (From row In table.AsEnumerable() Select MapProduct(row)).ToList()
    End Function

    ''' <summary>
    ''' Cambia un alimento propio (0.124). Lo ya apuntado no cambia: cada entrada guarda su copia de los valores.
    ''' Devuelve el error o "" y el producto guardado.
    ''' </summary>
    Public Shared Function UpdateCustom(userId As Integer, productId As Integer, product As FoodProduct, ByRef saved As FoodProduct) As String
        saved = Nothing
        Dim problem = ValidateCustom(product)
        If problem.Length > 0 Then Return problem
        Dim changed = Db.Execute(
            "UPDATE dbo.FoodProducts SET Barcode = @Barcode, Name = @Name, Brand = @Brand, Kcal = @Kcal, Protein = @P, Carbs = @C, Fat = @F, " &
            "  Sugar = @Sugar, Fiber = @Fiber, Salt = @Salt, ServingGrams = @Serving, ServingText = @ServingText, UpdatedAt = SYSDATETIME() " &
            "WHERE FoodProductId = @Id AND UserId = @UserId AND Source = N'custom'",
            ProductParameters(product, Db.Param("@Id", productId), Db.Param("@UserId", userId)))
        If changed = 0 Then Return "No se ha encontrado ese alimento."
        product.Source = CustomSource
        saved = Copy(product, productId)
        Return ""
    End Function

    ''' <summary>Borra un alimento propio (0.124). Lo ya apuntado se queda en el diario con su copia.</summary>
    Public Shared Function DeleteCustom(userId As Integer, productId As Integer) As Boolean
        Return Db.Execute("DELETE FROM dbo.FoodProducts WHERE FoodProductId = @Id AND UserId = @UserId AND Source = N'custom'",
                          Db.Param("@Id", productId), Db.Param("@UserId", userId)) > 0
    End Function

    Private Shared Function ValidateCustom(product As FoodProduct) As String
        If product Is Nothing Then Return "Faltan los datos del alimento."
        product.Name = If(product.Name, "").Trim()
        product.Brand = If(product.Brand, "").Trim()
        product.Barcode = If(product.Barcode, "").Trim()
        If product.Name.Length < 2 Then Return "Escribe el nombre del alimento."
        If product.Name.Length > MaxNameLength Then Return "El nombre es demasiado largo."
        If product.Brand.Length > MaxBrandLength Then Return "La marca es demasiado larga."
        If product.Barcode.Length > 0 AndAlso Not OpenFoodFactsClient.IsValidBarcode(product.Barcode) Then Return "El código de barras solo puede tener cifras (de 6 a 14)."
        If product.Kcal < 0D OrElse product.Kcal > 900D Then Return "Las calorías por 100 g tienen que estar entre 0 y 900."
        If product.Protein < 0D OrElse product.Protein > 100D OrElse product.Carbs < 0D OrElse product.Carbs > 100D OrElse product.Fat < 0D OrElse product.Fat > 100D Then
            Return "Cada macro por 100 g tiene que estar entre 0 y 100 g."
        End If
        If product.Protein + product.Carbs + product.Fat > 100D Then Return "Proteínas, hidratos y grasas no pueden pasar de 100 g en 100 g."
        If product.ServingGrams.HasValue AndAlso (product.ServingGrams.Value < 1D OrElse product.ServingGrams.Value > 2000D) Then Return "La ración tiene que estar entre 1 y 2.000 g."
        ' Fibra, azúcares y sal (0.125): opcionales (Nothing = sin dato), por 100 g como el resto.
        For Each value In {product.Fiber, product.Sugar, product.Salt}
            If value.HasValue AndAlso (value.Value < 0D OrElse value.Value > 100D) Then Return "Fibra, azúcares y sal por 100 g tienen que estar entre 0 y 100 g."
        Next
        If product.Sugar.HasValue AndAlso product.Sugar.Value > product.Carbs + 0.05D Then Return "Los azúcares forman parte de los hidratos: no pueden ser más."
        product.ServingText = If(product.ServingGrams.HasValue, "1 ración", Nothing)
        Return ""
    End Function

    ' ---------------------------------------------------------------- Ejercicio de BST Training

    ''' <summary>Entrenamientos y surf del usuario por día (fin exclusivo), con las calorías estimadas de BST Training.</summary>
    Public Shared Function GetExercise(userId As Integer, fromDate As Date, toDateExclusive As Date) As Dictionary(Of Date, List(Of FoodExerciseItem))
        Dim result As New Dictionary(Of Date, List(Of FoodExerciseItem))
        Dim addItem = Sub(day As Date, item As FoodExerciseItem)
                          If Not result.ContainsKey(day) Then result(day) = New List(Of FoodExerciseItem)
                          result(day).Add(item)
                      End Sub
        For Each session In TrainingService.GetSessionsBetween(userId, fromDate, toDateExclusive)
            addItem(session.CompletedAt.Date, New FoodExerciseItem With {
                .Kind = "workout", .Title = If(String.IsNullOrWhiteSpace(session.Title), "Entrenamiento", session.Title),
                .Minutes = CInt(Math.Round(session.DurationSeconds / 60.0)), .Calories = session.Calories})
        Next
        For Each surf In SurfService.GetBetween(userId, fromDate, toDateExclusive)
            addItem(surf.SessionDate.Date, New FoodExerciseItem With {
                .Kind = "surf", .Title = "Surf" & If(String.IsNullOrWhiteSpace(surf.Spot), "", " · " & surf.Spot),
                .Minutes = surf.DurationMinutes, .Calories = surf.Calories})
        Next
        Return result
    End Function

    ' ---------------------------------------------------------------- Ayudas

    Private Shared Function ProductColumns(prefix As String) As String
        Return String.Join(", ", {"FoodProductId", "Source", "SourceKey", "Barcode", "Name", "Brand", "Kcal", "Protein", "Carbs", "Fat",
                                  "Sugar", "Fiber", "Salt", "ServingGrams", "ServingText", "UpdatedAt"}.Select(Function(c) prefix & "." & c))
    End Function

    Private Shared Function ProductParameters(product As FoodProduct, ParamArray extra As SqlParameter()) As SqlParameter()
        Dim list As New List(Of SqlParameter) From {
            Db.Param("@Barcode", NullIfEmpty(product.Barcode)),
            Db.Param("@Name", Truncate(product.Name, MaxNameLength)),
            Db.Param("@Brand", NullIfEmpty(Truncate(product.Brand, MaxBrandLength))),
            Db.Param("@Kcal", Math.Round(Clamp(product.Kcal, 0D, 900D), 1)),
            Db.Param("@P", Math.Round(Clamp(product.Protein, 0D, 100D), 1)),
            Db.Param("@C", Math.Round(Clamp(product.Carbs, 0D, 100D), 1)),
            Db.Param("@F", Math.Round(Clamp(product.Fat, 0D, 100D), 1)),
            Db.Param("@Sugar", If(product.Sugar.HasValue, CObj(Math.Round(Clamp(product.Sugar.Value, 0D, 100D), 1)), Nothing)),
            Db.Param("@Fiber", If(product.Fiber.HasValue, CObj(Math.Round(Clamp(product.Fiber.Value, 0D, 100D), 1)), Nothing)),
            Db.Param("@Salt", If(product.Salt.HasValue, CObj(Math.Round(Clamp(product.Salt.Value, 0D, 100D), 2)), Nothing)),
            Db.Param("@Serving", If(product.ServingGrams.HasValue, CObj(Math.Round(product.ServingGrams.Value, 1)), Nothing)),
            Db.Param("@ServingText", NullIfEmpty(Truncate(product.ServingText, 60)))
        }
        list.AddRange(extra)
        Return list.ToArray()
    End Function

    Private Shared Function MapProduct(row As DataRow) As FoodProduct
        Dim id = Db.IntValue(row, "FoodProductId")
        Return New FoodProduct With {
            .Key = "p:" & id.ToString(CultureInfo.InvariantCulture),
            .FoodProductId = id,
            .Source = Db.StringValue(row, "Source"),
            .SourceKey = Db.StringValue(row, "SourceKey"),
            .Barcode = Db.StringValue(row, "Barcode"),
            .Name = Db.StringValue(row, "Name"),
            .Brand = Db.StringValue(row, "Brand"),
            .Kcal = Dec(row, "Kcal"), .Protein = Dec(row, "Protein"), .Carbs = Dec(row, "Carbs"), .Fat = Dec(row, "Fat"),
            .Sugar = NullableDec(row, "Sugar"), .Fiber = NullableDec(row, "Fiber"), .Salt = NullableDec(row, "Salt"),
            .ServingGrams = NullableDec(row, "ServingGrams"),
            .ServingText = Db.StringValue(row, "ServingText"),
            .UpdatedAt = Db.DateValue(row, "UpdatedAt")
        }
    End Function

    Private Shared Function MapEntry(row As DataRow) As FoodEntry
        Return New FoodEntry With {
            .FoodEntryId = Db.IntValue(row, "FoodEntryId"),
            .EntryDate = Db.DateValue(row, "EntryDate").Date,
            .Meal = Db.IntValue(row, "Meal"),
            .FoodProductId = Db.NullableInt(row, "FoodProductId"),
            .Name = Db.StringValue(row, "Name"),
            .Brand = Db.StringValue(row, "Brand"),
            .Grams = Dec(row, "Grams"), .Kcal = Dec(row, "Kcal"), .Protein = Dec(row, "Protein"), .Carbs = Dec(row, "Carbs"), .Fat = Dec(row, "Fat"),
            .Fiber = NullableDec(row, "Fiber"), .Sugar = NullableDec(row, "Sugar"), .Salt = NullableDec(row, "Salt")
        }
    End Function

    Private Shared Function Copy(product As FoodProduct, id As Integer) As FoodProduct
        Return New FoodProduct With {
            .Key = "p:" & id.ToString(CultureInfo.InvariantCulture), .FoodProductId = id,
            .Source = product.Source, .SourceKey = product.SourceKey, .Barcode = product.Barcode,
            .Name = product.Name, .Brand = product.Brand,
            .Kcal = product.Kcal, .Protein = product.Protein, .Carbs = product.Carbs, .Fat = product.Fat,
            .Sugar = product.Sugar, .Fiber = product.Fiber, .Salt = product.Salt,
            .ServingGrams = product.ServingGrams, .ServingText = product.ServingText, .UpdatedAt = DateTime.Now}
    End Function

    ''' <summary>Valor por 100 g × factor, redondeado; DBNull (Nothing) si el producto no lo tiene.</summary>
    Private Shared Function Scaled(value As Decimal?, factor As Decimal, decimals As Integer) As Object
        If Not value.HasValue Then Return Nothing
        Return Math.Round(value.Value * factor, decimals)
    End Function

    Private Shared Function DateParam(name As String, value As Date) As SqlParameter
        Return New SqlParameter(name, SqlDbType.Date) With {.Value = value.Date}
    End Function

    Private Shared Function Dec(row As DataRow, column As String) As Decimal
        Return NullableDec(row, column).GetValueOrDefault(0D)
    End Function

    Private Shared Function NullableDec(row As DataRow, column As String) As Decimal?
        If row Is Nothing OrElse Not row.Table.Columns.Contains(column) OrElse row.IsNull(column) Then Return Nothing
        Return Convert.ToDecimal(row(column), CultureInfo.InvariantCulture)
    End Function

    Private Shared Function Clamp(value As Decimal, min As Decimal, max As Decimal) As Decimal
        Return Math.Min(max, Math.Max(min, value))
    End Function

    Private Shared Function Truncate(value As String, max As Integer) As String
        If String.IsNullOrEmpty(value) Then Return If(value, "")
        Dim trimmed = value.Trim()
        Return If(trimmed.Length > max, trimmed.Substring(0, max), trimmed)
    End Function

    Private Shared Function NullIfEmpty(value As String) As Object
        Return If(String.IsNullOrWhiteSpace(value), Nothing, value)
    End Function

    Private Shared Function EscapeLike(value As String) As String
        Return value.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_").Replace("[", "\[")
    End Function

End Class

''' <summary>
''' Calorías diarias sugeridas: metabolismo basal de Mifflin-St Jeor × nivel de actividad diaria (sin contar
''' el ejercicio, que se suma aparte desde BST Training) ± el ajuste del objetivo. Orientativo.
''' </summary>
Public NotInheritable Class FoodGoalCalculator

    Private Sub New()
    End Sub

    Public Const DefaultActivity As String = "light"
    Public Const DefaultPlan As String = "maintain"

    Public Shared ReadOnly Activities As New Dictionary(Of String, Tuple(Of String, Double)) From {
        {"sedentary", Tuple.Create("Sedentaria (oficina, poco movimiento)", 1.2)},
        {"light", Tuple.Create("Ligera (de pie o caminando a ratos)", 1.375)},
        {"active", Tuple.Create("Activa (trabajo físico)", 1.55)},
        {"very_active", Tuple.Create("Muy activa (trabajo físico duro)", 1.725)}
    }

    Public Shared ReadOnly Plans As New Dictionary(Of String, Tuple(Of String, Integer)) From {
        {"lose", Tuple.Create("Perder peso (≈ −0,5 kg/semana)", -500)},
        {"lose_slow", Tuple.Create("Perder poco a poco (≈ −0,25 kg/semana)", -250)},
        {"maintain", Tuple.Create("Mantener el peso", 0)},
        {"gain", Tuple.Create("Ganar músculo (≈ +0,25 kg/semana)", 250)}
    }

    ''' <summary>True si el perfil tiene peso, altura y fecha de nacimiento.</summary>
    Public Shared Function HasProfileData(user As AppUser) As Boolean
        Return user IsNot Nothing AndAlso user.WeightKg.HasValue AndAlso user.HeightCm.HasValue AndAlso user.BirthDate.HasValue
    End Function

    Public Shared Function AgeOf(user As AppUser) As Integer
        If user Is Nothing OrElse Not user.BirthDate.HasValue Then Return 0
        Dim today = Date.Today
        Dim age = today.Year - user.BirthDate.Value.Year
        If user.BirthDate.Value.Date > today.AddYears(-age) Then age -= 1
        Return age
    End Function

    ''' <summary>Metabolismo basal (kcal/día) o 0 si faltan datos.</summary>
    Public Shared Function Bmr(user As AppUser) As Double
        If Not HasProfileData(user) Then Return 0
        Dim sexOffset As Double
        Select Case If(user.Sex, "")
            Case "male" : sexOffset = 5
            Case "female" : sexOffset = -161
            Case Else : sexOffset = -78
        End Select
        Return 10.0 * CDbl(user.WeightKg.Value) + 6.25 * user.HeightCm.Value - 5.0 * AgeOf(user) + sexOffset
    End Function

    ''' <summary>Calorías sugeridas redondeadas a 50, o 0 si faltan datos del perfil.</summary>
    Public Shared Function Suggest(user As AppUser, activity As String, plan As String) As Integer
        Dim basal = Bmr(user)
        If basal <= 0 Then Return 0
        Dim factor = If(Activities.ContainsKey(If(activity, "")), Activities(activity).Item2, 1.375)
        Dim delta = If(Plans.ContainsKey(If(plan, "")), Plans(plan).Item2, 0)
        Dim kcal = CInt(Math.Round((basal * factor + delta) / 50.0)) * 50
        Return Math.Min(FoodService.MaxGoalKcal, Math.Max(FoodService.MinGoalKcal, kcal))
    End Function

End Class

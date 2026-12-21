Imports System.Globalization
Imports System.IO
Imports System.Web.Hosting

''' <summary>Gato de la colección (0.113): un logro de MA'S FOOD TRACKER con su progreso.</summary>
Public Class FoodCat
    Public Property Key As String
    ''' <summary>Apartado de la colección (0.118): food, surf o sport.</summary>
    Public Property Group As String
    Public Property Name As String
    Public Property Description As String
    ''' <summary>Imagen del gato (~/Content/Images/...).</summary>
    Public Property Image As String
    ''' <summary>Emoji que distingue a gatos con la misma imagen.</summary>
    Public Property Badge As String
    Public Property Progress As Integer
    Public Property Target As Integer
    ''' <summary>Unidad del progreso (0.118: «min», «kcal»); vacía si son veces o días.</summary>
    Public Property Unit As String = ""

    ''' <summary>
    ''' Medallas (0.123): los 4 umbrales de bronce, plata, oro y diamante (de menor a mayor); Nothing en un gato normal.
    ''' En un gato con medallas, Progress es el valor real y Target el umbral de la medalla siguiente (o el de diamante).
    ''' </summary>
    Public Property Tiers As Integer()

    Public Shared ReadOnly TierKeys As String() = {"bronze", "silver", "gold", "diamond"}
    Public Shared ReadOnly TierNames As String() = {"Bronce", "Plata", "Oro", "Diamante"}
    Public Shared ReadOnly TierBadges As String() = {"🥉", "🥈", "🥇", "💎"}

    Public ReadOnly Property IsTiered As Boolean
        Get
            Return Tiers IsNot Nothing AndAlso Tiers.Length = 4
        End Get
    End Property

    ''' <summary>Medallas conseguidas: 0 (ninguna) a 4 (diamante).</summary>
    Public ReadOnly Property Level As Integer
        Get
            If Not IsTiered Then Return If(Progress >= Target, 1, 0)
            Return Tiers.Where(Function(t) Progress >= t).Count()
        End Get
    End Property

    ''' <summary>bronze, silver, gold o diamond (vacía sin medalla).</summary>
    Public ReadOnly Property TierKey As String
        Get
            Return If(IsTiered AndAlso Level > 0, TierKeys(Level - 1), "")
        End Get
    End Property

    Public ReadOnly Property TierName As String
        Get
            Return If(IsTiered AndAlso Level > 0, TierNames(Level - 1), "")
        End Get
    End Property

    ''' <summary>Nombre de la medalla siguiente («Plata»), vacío si ya es diamante.</summary>
    Public ReadOnly Property NextTierName As String
        Get
            Return If(IsTiered AndAlso Level < 4, TierNames(Level), "")
        End Get
    End Property

    ''' <summary>«4.020 / 10.000 kcal».</summary>
    Public ReadOnly Property ProgressText As String
        Get
            Dim es = CultureInfo.GetCultureInfo("es-ES")
            Return Progress.ToString("N0", es) & " / " & Target.ToString("N0", es) & If(Unit = "", "", " " & Unit)
        End Get
    End Property

    ''' <summary>Umbral de cada medalla con su unidad («150 días»).</summary>
    Public Function TierTargetText(index As Integer) As String
        Return Tiers(index).ToString("N0", CultureInfo.GetCultureInfo("es-ES")) & If(Unit = "", "", " " & Unit)
    End Function

    Public Function WithUnit(value As String) As FoodCat
        Unit = value
        Return Me
    End Function

    Public ReadOnly Property Unlocked As Boolean
        Get
            Return Level > 0
        End Get
    End Property

    ''' <summary>Porcentaje (0-100) para la barra; con medallas, el camino desde la medalla actual hasta la siguiente.</summary>
    Public ReadOnly Property Percent As Integer
        Get
            If Target <= 0 Then Return 100
            If IsTiered Then
                If Level >= 4 Then Return 100
                Dim from = If(Level = 0, 0, Tiers(Level - 1))
                Return CInt(Math.Max(0.0, Math.Min(100.0, Math.Floor((Progress - from) * 100.0 / Math.Max(1, Target - from)))))
            End If
            Return CInt(Math.Min(100.0, Math.Floor(Progress * 100.0 / Target)))
        End Get
    End Property
End Class

''' <summary>
''' Colección de gatos de MA'S FOOD TRACKER (0.113): logros calculados al vuelo con los datos del propio usuario
''' de los dos últimos años (como las insignias de BST Training: sin tabla). Nunca mira datos de otros usuarios.
''' Desde la 0.118 también hay logros de surf y de entreno de BST Training (aunque no se apunte la comida).
''' </summary>
Public NotInheritable Class FoodCats

    Private Sub New()
    End Sub

    Public Shared ReadOnly Groups As String() = {"medals", "food", "surf", "sport"}

    ''' <summary>Logros para saber si hay algo nuevo (food-cats.js): 1 por gato conseguido y 1 por cada medalla.</summary>
    Public Shared Function Score(cats As IEnumerable(Of FoodCat)) As Integer
        Return cats.Sum(Function(c) c.Level)
    End Function

    Public Shared Function GroupTitle(group As String) As String
        Select Case group
            Case "medals" : Return "Medallas"
            Case "surf" : Return "Surf"
            Case "sport" : Return "Entreno"
            Case Else : Return "Comida"
        End Select
    End Function

    Private Const CatLogo As String = "~/Content/Images/logo-food-truck.png"
    Private Const CatLifting As String = "~/Content/Images/food-cat-lifting.png"
    Private Const CatSushi As String = "~/Content/Images/food-cheat-cat.png"
    Private Const CatSurf As String = "~/Content/Images/food-cat-surf.png"

    ''' <summary>Agua fría (°C) y olas grandes (m) para los logros de surf.</summary>
    Public Const ColdWater As Double = 14
    Public Const BigWave As Double = 2

    ''' <summary>La colección del usuario; se calcula una vez por petición (0.126: la usan la cabecera y la página a la vez).</summary>
    Public Shared Function Compute(userId As Integer) As List(Of FoodCat)
        Dim context = System.Web.HttpContext.Current
        Dim cacheKey = "ft-cats-" & userId.ToString(CultureInfo.InvariantCulture)
        If context IsNot Nothing AndAlso TypeOf context.Items(cacheKey) Is List(Of FoodCat) Then Return DirectCast(context.Items(cacheKey), List(Of FoodCat))
        Dim result = Calculate(userId)
        If context IsNot Nothing Then context.Items(cacheKey) = result
        Return result
    End Function

    ''' <summary>Mejor medalla conseguida (0.126): la de más nivel; Nothing si no hay ninguna.</summary>
    Public Shared Function BestMedal(cats As IEnumerable(Of FoodCat)) As FoodCat
        Return cats.Where(Function(c) c.IsTiered AndAlso c.Level > 0).OrderByDescending(Function(c) c.Level).ThenByDescending(Function(c) c.Percent).FirstOrDefault()
    End Function

    Private Shared Function Calculate(userId As Integer) As List(Of FoodCat)
        Dim today = Date.Today
        Dim fromDate = today.AddDays(-FoodService.MaxDaysBack)
        Dim toDate = today.AddDays(1)
        Dim goal = FoodService.GetGoal(userId)
        Dim days = FoodService.GetDays(userId, goal, fromDate, toDate)
        Dim logged = days.Where(Function(d) d.HasEntries).ToList()
        Dim byDay = logged.ToDictionary(Function(d) d.CellDate)
        Dim streak = FoodService.GetStreak(userId)
        Dim surfs = SurfService.GetBetween(userId, fromDate, toDate)
        Dim workouts = TrainingService.GetSessionsBetween(userId, fromDate, toDate)

        Dim surfDates = New HashSet(Of Date)(surfs.Select(Function(s) s.SessionDate.Date))
        Dim workoutDates = New HashSet(Of Date)(workouts.Select(Function(w) w.CompletedAt.Date))
        Dim surfDays = surfDates.Where(Function(d) byDay.ContainsKey(d)).Count()
        Dim workoutDays = workoutDates.Where(Function(d) byDay.ContainsKey(d)).Count()
        Dim proteinDays = logged.Where(Function(d) Not d.IsCheat AndAlso goal.ProteinGrams > 0 AndAlso d.Protein >= goal.ProteinGrams).Count()
        Dim onTarget = logged.Where(Function(d) d.Status = "ok").Count()
        Dim greatWeeks = days.GroupBy(Function(d) AppDates.GetMondayOfWeek(d.CellDate)) _
                             .Where(Function(g) g.Key.AddDays(7) <= toDate) _
                             .Select(Function(g) FoodService.Summarize(g)) _
                             .Where(Function(s) s.Mood = "great").Count()
        Dim counts = Db.Query(
            "SELECT (SELECT COUNT(*) FROM dbo.FoodProducts WHERE UserId = @UserId) AS Custom, " &
            "       (SELECT COUNT(DISTINCT FoodProductId) FROM dbo.FoodEntries WHERE UserId = @UserId AND FoodProductId IS NOT NULL) AS DistinctProducts, " &
            "       (SELECT COUNT(*) FROM (SELECT EntryDate FROM dbo.FoodEntries WHERE UserId = @UserId AND EntryDate >= @From " &
            "                              GROUP BY EntryDate HAVING SUM(Fiber) >= @Fiber) AS f) AS FiberDays, " &
            "       (SELECT COUNT(DISTINCT EntryDate) FROM dbo.FoodEntries WHERE UserId = @UserId AND Meal = 1 AND EntryDate >= @From) AS BreakfastDays",
            Db.Param("@UserId", userId), Db.Param("@From", fromDate), Db.Param("@Fiber", 25)).Rows(0)
        Dim custom = Db.IntValue(counts, "Custom")
        Dim distinct = Db.IntValue(counts, "DistinctProducts")
        Dim fiberDays = Db.IntValue(counts, "FiberDays")
        Dim breakfastDays = Db.IntValue(counts, "BreakfastDays")

        ' Surf: spots distintos (por clave; «Otro sitio» por su nombre), olas grandes, agua fría y sesiones largas.
        Dim spots = surfs.Select(Function(s) If(String.IsNullOrEmpty(s.SpotKey) OrElse s.SpotKey = "custom",
                                                 "custom:" & If(s.Spot, "").Trim().ToLowerInvariant(), s.SpotKey)) _
                         .Distinct().Count()
        Dim bigWaves = surfs.Where(Function(s) s.Conditions IsNot Nothing AndAlso
                                               If(s.Conditions.WaveHeightMax, s.Conditions.WaveHeight).GetValueOrDefault() >= BigWave).Count()
        Dim coldSessions = surfs.Where(Function(s) s.Conditions IsNot Nothing AndAlso s.Conditions.WaterTemperature.HasValue AndAlso
                                                s.Conditions.WaterTemperature.Value < ColdWater).Count()
        Dim longestSurf = If(surfs.Count = 0, 0, surfs.Max(Function(s) s.DurationMinutes))

        ' Entreno: semana con más entrenos, kcal de ejercicio, surf y entreno el mismo día, semanas seguidas con ejercicio.
        Dim bestWeek = If(workouts.Count = 0, 0,
                          workouts.GroupBy(Function(w) AppDates.GetMondayOfWeek(w.CompletedAt.Date)).Max(Function(g) g.Count()))
        Dim exerciseKcal = surfs.Sum(Function(s) s.Calories) + workouts.Sum(Function(w) w.Calories)
        Dim doubleDays = surfDates.Where(Function(d) workoutDates.Contains(d)).Count()
        Dim steadyWeeks = BestWeekRun(surfDates.Concat(workoutDates))

        Dim surfHours = surfs.Sum(Function(s) s.DurationMinutes) \ 60

        Return New List(Of FoodCat) From {
            Medal("m-days", "Gato fiel", "Días con la comida apuntada.", Pic("hundred", CatLogo), logged.Count, {30, 100, 250, 500}, "días"),
            Medal("m-streak", "Gato imparable", "Tu mejor racha apuntando.", Pic("streak100", CatLogo), streak.Best, {7, 30, 100, 365}, "días"),
            Medal("m-target", "Gato en su punto", "Días dentro de tu objetivo de kcal.", Pic("balance", CatLogo), onTarget, {10, 50, 150, 300}, "días"),
            Medal("m-protein", "Gato musculitos", "Días llegando a tu objetivo de proteínas.", Pic("protein", CatLogo), proteinDays, {10, 50, 150, 300}, "días"),
            Medal("m-surf", "Gato de agua salada", "Sesiones de surf.", Pic("surf-sea", CatSurf), surfs.Count, {10, 50, 150, 300}, "sesiones"),
            Medal("m-surf-hours", "Gato anfibio", "Horas surfeando.", Pic("surf-long", CatSurf), surfHours, {10, 50, 150, 300}, "h"),
            Medal("m-workouts", "Gato forzudo", "Entrenos de BST Training.", Pic("workout-50", CatLifting), workouts.Count, {10, 50, 150, 300}, "entrenos"),
            Medal("m-kcal", "Gato volcán", "Kcal quemadas entre surf y entrenos.", Pic("kcal", CatLifting), exerciseKcal, {10000, 50000, 150000, 300000}, "kcal"),
            Cat("first", "food", "Primer bocado", "Apunta tu primera comida.", Pic("first", CatLogo), "🍜", logged.Count, 1),
            Cat("streak7", "food", "Siete vidas", "Apunta 7 días seguidos.", Pic("streak7", CatLogo), "🔥", streak.Best, 7),
            Cat("great", "food", "Semanaza", "Una semana con casi todos los días en tu objetivo.", Pic("great", CatLogo), "🏆", greatWeeks, 1),
            Cat("cheat", "food", "Gato goloso", "Date tu primer cheat day.", CatSushi, "🍣", logged.Where(Function(d) d.IsCheat).Count(), 1),
            Cat("protein", "food", "Gato proteico", "Llega a tu objetivo de proteínas 7 días.", Pic("protein", CatLogo), "🥩", proteinDays, 7),
            Cat("balance", "food", "Gato equilibrista", "20 días dentro de tu objetivo de kcal.", Pic("balance", CatLogo), "⚖️", onTarget, 20),
            Cat("chef", "food", "Gato chef", "Crea 3 alimentos propios.", Pic("chef", CatLogo), "🧑‍🍳", custom, 3),
            Cat("explorer", "food", "Gato explorador", "Apunta 40 alimentos distintos.", Pic("explorer", CatLogo), "🧭", distinct, 40),
            Cat("fiber", "food", "Gato verde", "7 días con al menos 25 g de fibra.", Pic("fiber", CatLogo), "🥦", fiberDays, 7),
            Cat("breakfast", "food", "Gato desayunador", "Apunta el desayuno 30 días.", Pic("breakfast", CatLogo), "☕", breakfastDays, 30),
            Cat("streak30", "food", "Gato de hierro", "Apunta 30 días seguidos.", Pic("iron", CatLifting), "🛡️", streak.Best, 30),
            Cat("hundred", "food", "Gato centenario", "100 días apuntados.", Pic("hundred", CatLogo), "💯", logged.Count, 100),
            Cat("streak100", "food", "Gato leyenda", "Apunta 100 días seguidos.", Pic("streak100", CatLogo), "👑", streak.Best, 100),
            Cat("year", "food", "Gato del año", "365 días apuntados.", Pic("year", CatLogo), "🎉", logged.Count, 365),
            Cat("surf-first", "surf", "Primera ola", "Apunta tu primera sesión de surf.", Pic("surf-first", CatSurf), "🌊", surfs.Count, 1),
            Cat("surf", "surf", "Gato surfero", "5 días de surf con la comida apuntada.", CatSurf, "🏄", surfDays, 5),
            Cat("surf-sea", "surf", "Gato del mar", "25 sesiones de surf.", Pic("surf-sea", CatSurf), "🐚", surfs.Count, 25),
            Cat("surf-spots", "surf", "Gato viajero", "Surfea en 5 spots distintos.", Pic("surf-spots", CatSurf), "🗺️", spots, 5),
            Cat("surf-big", "surf", "Gato valiente", "Surfea un día con olas de 2 m o más.", Pic("surf-big", CatSurf), "🌪️", bigWaves, 1),
            Cat("surf-cold", "surf", "Gato friolero", "Surfea con el agua por debajo de 14 °C.", Pic("surf-cold", CatSurf), "🥶", coldSessions, 1),
            Cat("surf-long", "surf", "Gato incansable", "Una sesión de surf de 3 horas o más.", Pic("surf-long", CatSurf), "⏱️", longestSurf, 180).WithUnit("min"),
            Cat("workout-first", "sport", "Primer sudor", "Completa tu primer entreno de BST Training.", Pic("workout-first", CatLifting), "💦", workouts.Count, 1),
            Cat("workout", "sport", "Gato atleta", "10 días de entreno de BST Training con la comida apuntada.", CatLifting, "💪", workoutDays, 10),
            Cat("workout-50", "sport", "Gato de gimnasio", "50 entrenos de BST Training.", Pic("workout-50", CatLifting), "🏋️", workouts.Count, 50),
            Cat("workout-week", "sport", "Gato a tope", "4 entrenos en una misma semana.", Pic("workout-week", CatLifting), "⚡", bestWeek, 4),
            Cat("double", "sport", "Gato doblete", "Surf y entreno el mismo día.", Pic("double", CatLifting), "✌️", doubleDays, 1),
            Cat("steady", "sport", "Gato constante", "8 semanas seguidas con surf o entreno.", Pic("steady", CatLifting), "📅", steadyWeeks, 8),
            Cat("kcal", "sport", "Gato quemacalorías", "Quema 10.000 kcal entre surf y entrenos.", Pic("kcal", CatLifting), "🔥", exerciseKcal, 10000).WithUnit("kcal")
        }
    End Function

    ''' <summary>Mayor número de semanas (lunes-domingo) seguidas con alguna de esas fechas.</summary>
    Private Shared Function BestWeekRun(dates As IEnumerable(Of Date)) As Integer
        Dim weeks = dates.Select(Function(d) AppDates.GetMondayOfWeek(d)).Distinct().OrderBy(Function(d) d).ToList()
        Dim best = 0, run = 0
        Dim previous As Date = Date.MinValue
        For Each week In weeks
            run = If(previous <> Date.MinValue AndAlso week = previous.AddDays(7), run + 1, 1)
            best = Math.Max(best, run)
            previous = week
        Next
        Return best
    End Function

    ''' <summary>Dibujo propio del gato (food-cat-clave.png) o, mientras no exista, el que se indica.</summary>
    Private Shared Function Pic(name As String, fallback As String) As String
        Dim path = "~/Content/Images/food-cat-" & name & ".png"
        Dim physical = HostingEnvironment.MapPath(path)
        If physical IsNot Nothing AndAlso File.Exists(physical) Then Return path
        Return fallback
    End Function

    Private Shared Function Cat(key As String, group As String, name As String, description As String, image As String, badge As String,
                                progress As Integer, target As Integer) As FoodCat
        Return New FoodCat With {.Key = key, .Group = group, .Name = name, .Description = description, .Image = image, .Badge = badge,
                                 .Progress = Math.Min(progress, target), .Target = target}
    End Function

    ''' <summary>Gato con medallas (0.123): bronce, plata, oro y diamante según los 4 umbrales.</summary>
    Private Shared Function Medal(key As String, name As String, description As String, image As String,
                                  value As Integer, tiers As Integer(), unit As String) As FoodCat
        Dim result = New FoodCat With {.Key = key, .Group = "medals", .Name = name, .Description = description, .Image = image,
                                       .Progress = Math.Max(0, value), .Tiers = tiers, .Unit = unit}
        Dim nextTier = tiers.FirstOrDefault(Function(t) value < t)
        result.Target = If(nextTier > 0, nextTier, tiers(3))
        result.Badge = If(result.Level > 0, FoodCat.TierBadges(result.Level - 1), "")
        Return result
    End Function

End Class

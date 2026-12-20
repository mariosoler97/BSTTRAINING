Imports System.Globalization

''' <summary>Gato de la colección (0.113): un logro de MA'S FOOD TRACKER con su progreso.</summary>
Public Class FoodCat
    Public Property Key As String
    Public Property Name As String
    Public Property Description As String
    ''' <summary>Imagen del gato (~/Content/Images/...).</summary>
    Public Property Image As String
    ''' <summary>Emoji que distingue a gatos con la misma imagen.</summary>
    Public Property Badge As String
    Public Property Progress As Integer
    Public Property Target As Integer

    Public ReadOnly Property Unlocked As Boolean
        Get
            Return Progress >= Target
        End Get
    End Property

    ''' <summary>Porcentaje (0-100) para la barra.</summary>
    Public ReadOnly Property Percent As Integer
        Get
            If Target <= 0 Then Return 100
            Return CInt(Math.Min(100.0, Math.Floor(Progress * 100.0 / Target)))
        End Get
    End Property
End Class

''' <summary>
''' Colección de gatos de MA'S FOOD TRACKER (0.113): logros calculados al vuelo con los datos del propio usuario
''' de los dos últimos años (como las insignias de BST Training: sin tabla). Nunca mira datos de otros usuarios.
''' </summary>
Public NotInheritable Class FoodCats

    Private Sub New()
    End Sub

    Private Const CatLifting As String = "~/Content/Images/food-cat-lifting.png"
    Private Const CatSushi As String = "~/Content/Images/food-cheat-cat.png"
    Private Const CatSurf As String = "~/Content/Images/food-cat-surf.png"
    Private Const Img As String = "~/Content/Images/food-cat-{0}.png"

    Public Shared Function Compute(userId As Integer) As List(Of FoodCat)
        Dim today = Date.Today
        Dim fromDate = today.AddDays(-FoodService.MaxDaysBack)
        Dim toDate = today.AddDays(1)
        Dim goal = FoodService.GetGoal(userId)
        Dim days = FoodService.GetDays(userId, goal, fromDate, toDate)
        Dim logged = days.Where(Function(d) d.HasEntries).ToList()
        Dim byDay = logged.ToDictionary(Function(d) d.CellDate)
        Dim exercise = FoodService.GetExercise(userId, fromDate, toDate)
        Dim streak = FoodService.GetStreak(userId)

        Dim surfDays = exercise.Where(Function(p) byDay.ContainsKey(p.Key) AndAlso p.Value.Any(Function(x) x.Kind = "surf")).Count()
        Dim workoutDays = exercise.Where(Function(p) byDay.ContainsKey(p.Key) AndAlso p.Value.Any(Function(x) x.Kind <> "surf")).Count()
        Dim proteinDays = logged.Where(Function(d) Not d.IsCheat AndAlso goal.ProteinGrams > 0 AndAlso d.Protein >= goal.ProteinGrams).Count()
        Dim onTarget = logged.Where(Function(d) d.Status = "ok").Count()
        Dim greatWeeks = days.GroupBy(Function(d) AppDates.GetMondayOfWeek(d.CellDate)) _
                             .Where(Function(g) g.Key.AddDays(7) <= toDate) _
                             .Select(Function(g) FoodService.Summarize(g)) _
                             .Where(Function(s) s.Mood = "great").Count()
        Dim counts = Db.Query(
            "SELECT (SELECT COUNT(*) FROM dbo.FoodProducts WHERE UserId = @UserId) AS Custom, " &
            "       (SELECT COUNT(DISTINCT FoodProductId) FROM dbo.FoodEntries WHERE UserId = @UserId AND FoodProductId IS NOT NULL) AS DistinctProducts",
            Db.Param("@UserId", userId)).Rows(0)
        Dim custom = Db.IntValue(counts, "Custom")
        Dim distinct = Db.IntValue(counts, "DistinctProducts")

        Return New List(Of FoodCat) From {
            Cat("first", "Primer bocado", "Apunta tu primera comida.", String.Format(Img, "first"), "🍜", logged.Count, 1),
            Cat("streak7", "Siete vidas", "Apunta 7 días seguidos.", String.Format(Img, "streak7"), "🔥", streak.Best, 7),
            Cat("great", "Semanaza", "Una semana con casi todos los días en tu objetivo.", String.Format(Img, "great"), "🏆", greatWeeks, 1),
            Cat("cheat", "Gato goloso", "Date tu primer cheat day.", CatSushi, "🍣", logged.Where(Function(d) d.IsCheat).Count(), 1),
            Cat("surf", "Gato surfero", "5 días de surf con la comida apuntada.", CatSurf, "🏄", surfDays, 5),
            Cat("workout", "Gato atleta", "10 días de entreno de BST Training con la comida apuntada.", CatLifting, "💪", workoutDays, 10),
            Cat("protein", "Gato proteico", "Llega a tu objetivo de proteínas 7 días.", String.Format(Img, "protein"), "🥩", proteinDays, 7),
            Cat("balance", "Gato equilibrista", "20 días dentro de tu objetivo de kcal.", String.Format(Img, "balance"), "⚖️", onTarget, 20),
            Cat("chef", "Gato chef", "Crea 3 alimentos propios.", String.Format(Img, "chef"), "🧑‍🍳", custom, 3),
            Cat("explorer", "Gato explorador", "Apunta 40 alimentos distintos.", String.Format(Img, "explorer"), "🧭", distinct, 40),
            Cat("streak30", "Gato de hierro", "Apunta 30 días seguidos.", String.Format(Img, "iron"), "🛡️", streak.Best, 30),
            Cat("hundred", "Gato centenario", "100 días apuntados.", String.Format(Img, "hundred"), "💯", logged.Count, 100)
        }
    End Function

    Private Shared Function Cat(key As String, name As String, description As String, image As String, badge As String,
                                progress As Integer, target As Integer) As FoodCat
        Return New FoodCat With {.Key = key, .Name = name, .Description = description, .Image = image, .Badge = badge,
                                 .Progress = Math.Min(progress, target), .Target = target}
    End Function

End Class

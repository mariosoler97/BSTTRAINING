Imports System.Globalization

''' <summary>
''' Calendario de MA'S FOOD TRACKER (?m=yyyy-MM): kcal comidas cada día frente al objetivo (con el ejercicio
''' de BST Training sumado si el usuario lo resta) y medias del mes. Tocar un día abre su diario.
''' </summary>
Public Class FoodCalendarPage
    Inherits Page

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Protected Property ShownMonth As Date = New Date(Date.Today.Year, Date.Today.Month, 1)
    Protected Property Cells As New List(Of FoodCalendarCell)
    Protected Property Goal As New FoodGoal
    Protected Property LoggedDays As Integer
    Protected Property AverageKcal As Integer
    Protected Property AverageProtein As Decimal
    Protected Property AverageCarbs As Decimal
    Protected Property AverageFat As Decimal
    Protected Property DaysOnTarget As Integer
    Protected Property TotalExerciseKcal As Integer
    Protected Property CheatDayCount As Integer
    ''' <summary>Días del mes con algo apuntado que no son cheat day (los que cuentan en la media de macros).</summary>
    Protected Property MacroDayCount As Integer

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim userId = CurrentUser.Id
        Dim requested As Date
        If Date.TryParseExact(If(Request.QueryString("m"), ""), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, requested) Then
            Dim first = New Date(requested.Year, requested.Month, 1)
            If FoodService.IsAllowedDate(first) OrElse FoodService.IsAllowedDate(first.AddMonths(1).AddDays(-1)) Then ShownMonth = first
        End If
        Goal = FoodService.GetGoal(userId)

        Dim gridStart = AppDates.GetMondayOfWeek(ShownMonth)
        Dim gridEnd = AppDates.GetMondayOfWeek(ShownMonth.AddMonths(1).AddDays(-1)).AddDays(7)
        Dim totals = FoodService.GetDailyTotals(userId, gridStart, gridEnd)
        Dim exercise = FoodService.GetExercise(userId, gridStart, gridEnd)
        Dim cheatDays = FoodService.GetCheatDays(userId, gridStart, gridEnd)

        Dim day = gridStart
        While day < gridEnd
            Dim cell As New FoodCalendarCell With {
                .CellDate = day, .InMonth = day.Month = ShownMonth.Month, .IsToday = day = Date.Today, .IsFuture = day > Date.Today}
            Dim found As FoodTotals = Nothing
            If totals.TryGetValue(day, found) Then
                cell.Kcal = CInt(Math.Round(found.Kcal))
                cell.HasEntries = found.EntryCount > 0
            End If
            ' Un cheat day cuenta como FoodService.CheatDayKcal, haya lo que haya apuntado.
            If cheatDays.Contains(day) Then
                cell.IsCheat = True
                cell.HasEntries = True
                cell.Kcal = FoodService.CheatDayKcal
            End If
            If exercise.ContainsKey(day) Then cell.ExerciseKcal = exercise(day).Sum(Function(x) x.Calories)
            cell.Budget = Goal.DailyKcal + If(Goal.SubtractExercise OrElse cell.IsCheat, cell.ExerciseKcal, 0)
            Cells.Add(cell)
            day = day.AddDays(1)
        End While

        ' Medias del mes (solo días con algo apuntado o cheat days). Los cheat days cuentan en las kcal
        ' (como CheatDayKcal) pero no en las macros, que ese día no se cuentan.
        Dim monthEnd = ShownMonth.AddMonths(1)
        Dim loggedCells = Cells.Where(Function(c) c.InMonth AndAlso c.HasEntries).ToList()
        LoggedDays = loggedCells.Count
        If LoggedDays > 0 Then AverageKcal = CInt(Math.Round(loggedCells.Average(Function(c) c.Kcal)))
        Dim macroDays = totals.Where(Function(p) p.Key >= ShownMonth AndAlso p.Key < monthEnd AndAlso p.Value.EntryCount > 0 AndAlso Not cheatDays.Contains(p.Key)).ToList()
        MacroDayCount = macroDays.Count
        If macroDays.Count > 0 Then
            AverageProtein = macroDays.Average(Function(p) p.Value.Protein)
            AverageCarbs = macroDays.Average(Function(p) p.Value.Carbs)
            AverageFat = macroDays.Average(Function(p) p.Value.Fat)
        End If
        CheatDayCount = loggedCells.Where(Function(c) c.IsCheat).Count()
        DaysOnTarget = Cells.Where(Function(c) c.InMonth AndAlso c.HasEntries).Count(Function(c) Status(c) = "ok")
        TotalExerciseKcal = Cells.Where(Function(c) c.InMonth).Sum(Function(c) c.ExerciseKcal)
    End Sub

    Protected ReadOnly Property MonthTitle As String
        Get
            Return Es.TextInfo.ToTitleCase(ShownMonth.ToString("MMMM yyyy", Es))
        End Get
    End Property

    Protected Function MonthUrl(offset As Integer) As String
        Dim target = ShownMonth.AddMonths(offset)
        If Not FoodService.IsAllowedDate(target) AndAlso Not FoodService.IsAllowedDate(target.AddMonths(1).AddDays(-1)) Then Return ""
        Return ResolveUrl("~/Food/Calendar.aspx") & "?m=" & target.ToString("yyyy-MM", CultureInfo.InvariantCulture)
    End Function

    Protected Function DayUrl(cell As FoodCalendarCell) As String
        If Not FoodService.IsAllowedDate(cell.CellDate) Then Return ""
        Return ResolveUrl("~/Food/Default.aspx") & "?d=" & cell.CellDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>ok: dentro del objetivo (±10 %); low: muy por debajo; high: por encima.</summary>
    Protected Shared Function Status(cell As FoodCalendarCell) As String
        If Not cell.HasEntries OrElse cell.Budget <= 0 Then Return ""
        Dim ratio = cell.Kcal / CDbl(cell.Budget)
        If ratio > 1.1 Then Return "high"
        If ratio < 0.6 Then Return "low"
        Return "ok"
    End Function

    Protected Shared Function CellCss(cell As FoodCalendarCell) As String
        Dim css As New List(Of String) From {"ft-cal-cell"}
        If Not cell.InMonth Then css.Add("is-out")
        If cell.IsToday Then css.Add("is-today")
        If cell.IsFuture Then css.Add("is-future")
        If cell.IsCheat Then css.Add("is-cheat")
        Dim s = Status(cell)
        If s.Length > 0 Then css.Add("is-" & s)
        Return String.Join(" ", css)
    End Function

    Protected Shared Function CellLabel(cell As FoodCalendarCell) As String
        Dim text = cell.CellDate.ToString("dddd d 'de' MMMM", Es)
        If cell.IsCheat Then text &= ": cheat day, " & FoodFormat.Kcal(cell.Kcal) & " kcal"
        If cell.HasEntries AndAlso Not cell.IsCheat Then text &= ": " & FoodFormat.Kcal(cell.Kcal) & " de " & FoodFormat.Kcal(cell.Budget) & " kcal"
        If cell.ExerciseKcal > 0 Then text &= ", ejercicio " & FoodFormat.Kcal(cell.ExerciseKcal) & " kcal"
        Return text
    End Function

    ''' <summary>Relleno del anillo de la casilla (0-100).</summary>
    Protected Shared Function Fill(cell As FoodCalendarCell) As String
        If Not cell.HasEntries OrElse cell.Budget <= 0 Then Return "0"
        Return Math.Min(100, CInt(Math.Round(cell.Kcal * 100.0 / cell.Budget))).ToString(CultureInfo.InvariantCulture)
    End Function

    Protected ReadOnly Property CheatCatUrl As String
        Get
            Return AppAssets.Url("~/Content/Images/food-cheat-cat.png")
        End Get
    End Property

    Protected Shared Function Kcal(value As Integer) As String
        Return FoodFormat.Kcal(value)
    End Function

    Protected Shared Function Macro(value As Decimal) As String
        Return FoodFormat.Macro(value)
    End Function

End Class

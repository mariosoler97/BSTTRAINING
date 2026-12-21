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

        ' Rejilla del mes (de lunes a domingo) y, en la misma consulta, la semana actual y la anterior (0.107).
        Dim gridStart = AppDates.GetMondayOfWeek(ShownMonth)
        Dim gridEnd = AppDates.GetMondayOfWeek(ShownMonth.AddMonths(1).AddDays(-1)).AddDays(7)
        Dim thisMonday = AppDates.GetMondayOfWeek(Date.Today)
        Dim fromDate = If(thisMonday.AddDays(-7) < gridStart, thisMonday.AddDays(-7), gridStart)
        Dim toDate = If(thisMonday.AddDays(7) > gridEnd, thisMonday.AddDays(7), gridEnd)
        Dim days = FoodService.GetDays(userId, Goal, fromDate, toDate)

        Cells = days.Where(Function(c) c.CellDate >= gridStart AndAlso c.CellDate < gridEnd).ToList()
        For Each cell In Cells
            cell.InMonth = cell.CellDate.Month = ShownMonth.Month
        Next
        ThisWeek = FoodService.Summarize(days.Where(Function(c) c.CellDate >= thisMonday AndAlso c.CellDate < thisMonday.AddDays(7)))
        ' Consejos (0.127): los de esta semana o, si aún no hay (p. ej. el lunes), los de la pasada.
        WeekTips = FoodWeekTips.Build(userId, Goal, thisMonday)
        If WeekTips.Count = 0 Then
            WeekTips = FoodWeekTips.Build(userId, Goal, thisMonday.AddDays(-7))
            WeekTipsTitle = "Consejos de la semana pasada"
        End If
        LastWeek = FoodService.Summarize(days.Where(Function(c) c.CellDate >= thisMonday.AddDays(-7) AndAlso c.CellDate < thisMonday))

        ' Medias del mes (solo días con algo apuntado o cheat days; las macros, sin los cheat days).
        Dim month = FoodService.Summarize(Cells.Where(Function(c) c.InMonth))
        LoggedDays = month.LoggedDays
        AverageKcal = month.AverageKcal
        AverageProtein = month.AverageProtein
        AverageCarbs = month.AverageCarbs
        AverageFat = month.AverageFat
        MacroDayCount = month.MacroDays
        CheatDayCount = month.CheatDays
        DaysOnTarget = month.DaysOnTarget
        TotalExerciseKcal = month.ExerciseKcal
    End Sub

    ''' <summary>Colección de gatos (0.113) para la tarjeta del calendario.</summary>
    Private _cats As List(Of FoodCat)

    Protected ReadOnly Property AllCats As List(Of FoodCat)
        Get
            If _cats Is Nothing Then _cats = FoodCats.Compute(CurrentUser.Id)
            Return _cats
        End Get
    End Property

    Protected ReadOnly Property CatsUnlocked As List(Of FoodCat)
        Get
            Return AllCats.Where(Function(c) c.Unlocked).ToList()
        End Get
    End Property

    ''' <summary>Hasta 4 miniaturas: los conseguidos y, si faltan, el siguiente que está más cerca.</summary>
    Protected ReadOnly Property CatsPreview As List(Of FoodCat)
        Get
            Dim shown = CatsUnlocked.Take(3).ToList()
            shown.AddRange(AllCats.Where(Function(c) Not c.Unlocked).OrderByDescending(Function(c) c.Percent).Take(4 - shown.Count))
            Return shown
        End Get
    End Property

    ''' <summary>Peso (0.128) para su tarjeta: las pesadas de los últimos 30 días y la última.</summary>
    Private _weights As List(Of FoodWeight)

    Protected ReadOnly Property RecentWeights As List(Of FoodWeight)
        Get
            If _weights Is Nothing Then _weights = FoodWeightService.GetRecent(CurrentUser.Id, 60)
            Return _weights
        End Get
    End Property

    Protected ReadOnly Property WeightLine As String
        Get
            Dim es = CultureInfo.GetCultureInfo("es-ES")
            If RecentWeights.Count = 0 Then Return "Apunta tu peso y míralo junto a lo que comes."
            Dim latest = RecentWeights(0)
            Dim text = latest.WeightKg.ToString("0.0", es) & " kg"
            Dim monthAgo = RecentWeights.FirstOrDefault(Function(w) w.WeighDate <= latest.WeighDate.AddDays(-25))
            If monthAgo IsNot Nothing Then
                Dim change = latest.WeightKg - monthAgo.WeightKg
                text &= If(change = 0D, " · igual que hace un mes", " · " & If(change > 0D, "+", "−") & Math.Abs(change).ToString("0.0", es) & " kg en un mes")
            End If
            Return text
        End Get
    End Property

    ''' <summary>Consejos de la semana (0.127, FoodWeekTips).</summary>
    Protected Property WeekTips As New List(Of FoodTip)
    Protected Property WeekTipsTitle As String = "Consejos de esta semana"

    ''' <summary>Resumen de la semana actual y de la anterior (0.107).</summary>
    Protected Property ThisWeek As New FoodPeriodSummary
    Protected Property LastWeek As New FoodPeriodSummary

    ''' <summary>Gato y frase de la semana según cómo ha ido.</summary>
    Protected Function WeekCatUrl(summary As FoodPeriodSummary) As String
        Select Case summary.Mood
            Case "great" : Return AppAssets.Url("~/Content/Images/food-cat-lifting.png")
            Case "sweet" : Return AppAssets.Url("~/Content/Images/food-cheat-cat.png")
            Case "active" : Return AppAssets.Url("~/Content/Images/food-cat-surf.png")
            Case "empty" : Return AppAssets.Url("~/Content/Images/food-cat-sleepy.png")
            Case Else : Return AppAssets.Url("~/Content/Images/food-cat-happy.png")
        End Select
    End Function

    Protected Shared Function WeekHeadline(summary As FoodPeriodSummary) As String
        Select Case summary.Mood
            Case "empty" : Return "Aún no has apuntado nada esta semana."
            Case "great" : Return "¡Semanaza! Vas clavando tu objetivo."
            Case "sweet" : Return "Semana golosa. La próxima, a por ello."
            Case "active" : Return "Mucho movimiento esta semana."
            Case Else : Return "Vas bien: sigue apuntando."
        End Select
    End Function

    Protected Shared Function WeekLine(summary As FoodPeriodSummary) As String
        If summary.LoggedDays = 0 Then Return "Sin días apuntados."
        Dim parts As New List(Of String) From {
            "media de " & FoodFormat.Kcal(summary.AverageKcal) & " kcal",
            summary.DaysOnTarget.ToString(Es) & " de " & summary.LoggedDays.ToString(Es) & If(summary.LoggedDays = 1, " día", " días") & " en tu objetivo"}
        If summary.CheatDays > 0 Then parts.Add(summary.CheatDays.ToString(Es) & If(summary.CheatDays = 1, " cheat day", " cheat days"))
        Return String.Join(" · ", parts)
    End Function

    Protected ReadOnly Property ThisWeekTitle As String
        Get
            Dim monday = AppDates.GetMondayOfWeek(Date.Today)
            Return "Del " & monday.ToString("d 'de' MMMM", Es) & " al " & monday.AddDays(6).ToString("d 'de' MMMM", Es)
        End Get
    End Property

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

    Protected Shared Function CellCss(cell As FoodCalendarCell) As String
        Dim css As New List(Of String) From {"ft-cal-cell"}
        If Not cell.InMonth Then css.Add("is-out")
        If cell.IsToday Then css.Add("is-today")
        If cell.IsFuture Then css.Add("is-future")
        If cell.IsCheat Then css.Add("is-cheat")
        Dim s = cell.Status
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

Imports System.Globalization

''' <summary>
''' Peso de MA'S FOOD TRACKER (0.128): apuntar una pesada por día, la gráfica (Services/FoodWeightChart.vb) de los
''' últimos 3, 6 o 12 meses (?r=) y el mes a mes con las kcal frente a lo que tocaba. Solo datos del propio usuario.
''' </summary>
Public Class FoodWeightPage
    Inherits Page

    Public Shared ReadOnly RangeOptions As Integer() = {3, 6, 12}
    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Protected Property RangeMonths As Integer = 6
    Protected Property Points As New List(Of FoodWeight)
    Protected Property Months As New List(Of FoodWeightMonth)
    Protected Property Recent As New List(Of FoodWeight)
    Protected Property Latest As FoodWeight
    Protected Property ChartSvg As String = ""

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim requested As Integer
        If Integer.TryParse(Request.QueryString("r"), NumberStyles.None, CultureInfo.InvariantCulture, requested) AndAlso RangeOptions.Contains(requested) Then
            RangeMonths = requested
        End If
        txtDate.Attributes("max") = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        txtDate.Attributes("min") = Date.Today.AddDays(-FoodService.MaxDaysBack).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        If Not IsPostBack Then txtDate.Text = Date.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
    End Sub

    ''' <summary>Los datos se cargan al final, después de guardar o borrar.</summary>
    Protected Sub Page_PreRender(ByVal sender As Object, ByVal e As EventArgs) Handles Me.PreRender
        Dim userId = CurrentUser.Id
        Recent = FoodWeightService.GetRecent(userId, 30)
        Latest = Recent.FirstOrDefault()
        rptRecent.DataSource = Recent
        rptRecent.DataBind()
        If Recent.Count = 0 Then Return
        Dim fromDate = Date.Today.AddMonths(-RangeMonths)
        Points = FoodWeightService.GetBetween(userId, fromDate, Date.Today)
        ChartSvg = FoodWeightChart.Render(Points, fromDate, Date.Today)
        Months = FoodWeightService.GetMonths(userId, FoodService.GetGoal(userId), RangeMonths)
        If Latest IsNot Nothing Then txtKg.Attributes("placeholder") = KgText(Latest.WeightKg)
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim kg As Decimal
        Dim day As Date
        If Not Decimal.TryParse(txtKg.Text.Trim().Replace(","c, "."c), NumberStyles.Number, CultureInfo.InvariantCulture, kg) Then
            ShowMessage("Escribe tu peso en kilos (por ejemplo, 72,5).", True)
            Return
        End If
        If Not Date.TryParseExact(txtDate.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, day) Then
            ShowMessage("Elige el día de la pesada.", True)
            Return
        End If
        Dim problem = FoodWeightService.Save(CurrentUser.Id, day, kg)
        If problem.Length > 0 Then
            ShowMessage(problem, True)
            Return
        End If
        txtKg.Text = ""
        ShowMessage("Peso guardado: " & KgText(Math.Round(kg, 1)) & " kg " & If(day.Date >= Date.Today.AddDays(-1), DateText(day), "el " & DateText(day)) & ".", False)
    End Sub

    Protected Sub rptRecent_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        If e.CommandName <> "delete" Then Return
        Dim day As Date
        If Not Date.TryParseExact(CStr(e.CommandArgument), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, day) Then Return
        If FoodWeightService.Delete(CurrentUser.Id, day) Then ShowMessage("Pesada del " & DateText(day) & " borrada.", False)
    End Sub

    Private Sub ShowMessage(text As String, isError As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "ft-message" & If(isError, " is-error", "")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

    ' ---------------------------------------------------------------- Textos

    ''' <summary>Cambio en el periodo de la gráfica (de la primera a la última pesada).</summary>
    Protected ReadOnly Property ChangeKg As Decimal
        Get
            If Points.Count < 2 Then Return 0D
            Return Points.Last().WeightKg - Points.First().WeightKg
        End Get
    End Property

    Protected ReadOnly Property ChangeText As String
        Get
            If ChangeKg = 0D Then Return "Igual"
            Return SignedKg(ChangeKg)
        End Get
    End Property

    Protected ReadOnly Property ChangeClass As String
        Get
            Return ChangeCss(ChangeKg)
        End Get
    End Property

    Protected Shared Function ChangeCss(value As Decimal?) As String
        If Not value.HasValue OrElse value.Value = 0D Then Return ""
        Return If(value.Value < 0D, "is-down", "is-up")
    End Function

    Protected Shared Function SignedKg(value As Decimal?) As String
        If Not value.HasValue Then Return "—"
        If value.Value = 0D Then Return "0 kg"
        Return If(value.Value > 0D, "+", "−") & Math.Abs(value.Value).ToString("0.0", Es) & " kg"
    End Function

    Protected Shared Function SignedKcal(value As Integer) As String
        If value = 0 Then Return "0"
        Return If(value > 0, "+", "−") & Math.Abs(value).ToString("N0", Es)
    End Function

    Protected Shared Function Kcal(value As Integer) As String
        Return FoodFormat.Kcal(value)
    End Function

    Protected Shared Function KgText(value As Decimal) As String
        Return value.ToString("0.0", Es)
    End Function

    Protected Shared Function DateText(value As Date) As String
        If value = Date.Today Then Return "hoy"
        If value = Date.Today.AddDays(-1) Then Return "ayer"
        Return value.ToString(If(value.Year = Date.Today.Year, "d MMM", "d MMM yyyy"), Es)
    End Function

    Protected Shared Function MonthText(value As Date) As String
        Dim text = value.ToString(If(value.Year = Date.Today.Year, "MMMM", "MMM yyyy"), Es)
        Return Char.ToUpper(text(0), Es) & text.Substring(1)
    End Function

End Class

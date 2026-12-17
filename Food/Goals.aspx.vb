Imports System.Globalization

''' <summary>
''' Objetivos de MA'S FOOD TRACKER: calorías diarias, reparto de macros y si se suma el ejercicio de BST Training.
''' La calculadora (Mifflin-St Jeor × actividad ± objetivo) usa el peso, la altura, la edad y el sexo del perfil
''' del propio usuario; el cálculo en vivo lo hace Scripts/food-goals.js.
''' </summary>
Public Class FoodGoalsPage
    Inherits Page

    Protected Property ProfileUser As AppUser
    Protected Property Saved As Boolean

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        ProfileUser = UserService.GetById(CurrentUser.Id)
        If IsPostBack Then Return
        Dim goal = FoodService.GetGoal(CurrentUser.Id)
        txtKcal.Text = goal.DailyKcal.ToString(CultureInfo.InvariantCulture)
        txtProtein.Text = goal.ProteinPct.ToString(CultureInfo.InvariantCulture)
        txtCarbs.Text = goal.CarbsPct.ToString(CultureInfo.InvariantCulture)
        txtFat.Text = goal.FatPct.ToString(CultureInfo.InvariantCulture)
        chkSubtract.Checked = goal.SubtractExercise
        If goal.IsDefault Then ShowMessage("Aún no has guardado tu objetivo: te proponemos uno calculado con tu perfil.", False)
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim kcal, protein, carbs, fat As Integer
        If Not Integer.TryParse(txtKcal.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, kcal) OrElse
           Not Integer.TryParse(txtProtein.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, protein) OrElse
           Not Integer.TryParse(txtCarbs.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, carbs) OrElse
           Not Integer.TryParse(txtFat.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, fat) Then
            ShowMessage("Escribe números enteros en las calorías y en los porcentajes.", True)
            Return
        End If
        Dim problem = FoodService.SaveGoal(CurrentUser.Id, kcal, protein, carbs, fat, chkSubtract.Checked)
        If problem.Length > 0 Then
            ShowMessage(problem, True)
            Return
        End If
        ShowMessage("Objetivo guardado.", False)
        Saved = True
    End Sub

    Private Sub ShowMessage(text As String, isError As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "ft-message" & If(isError, " is-error", "")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

    Protected ReadOnly Property HasProfileData As Boolean
        Get
            Return FoodGoalCalculator.HasProfileData(ProfileUser)
        End Get
    End Property

    Protected ReadOnly Property BmrText As String
        Get
            Return Math.Round(FoodGoalCalculator.Bmr(ProfileUser)).ToString("0", CultureInfo.InvariantCulture)
        End Get
    End Property

    Protected ReadOnly Property ProfileSummary As String
        Get
            If Not HasProfileData Then Return ""
            Dim es = CultureInfo.GetCultureInfo("es-ES")
            Return ProfileUser.WeightKg.Value.ToString("0.#", es) & " kg · " & ProfileUser.HeightCm.Value.ToString(es) & " cm · " &
                   FoodGoalCalculator.AgeOf(ProfileUser).ToString(es) & " años"
        End Get
    End Property

    Protected Shared Function Inv(value As Double) As String
        Return value.ToString("0.###", CultureInfo.InvariantCulture)
    End Function

End Class

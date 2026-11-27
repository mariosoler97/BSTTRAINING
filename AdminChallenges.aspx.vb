Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

''' <summary>Administración de los retos del club (dbo.Challenges).</summary>
Public Class AdminChallenges
    Inherits AdminPage

    Private Shared ReadOnly Invariant As CultureInfo = CultureInfo.InvariantCulture

    Private Property EditingId As Integer
        Get
            Return If(ViewState("EditingId") Is Nothing, 0, CInt(ViewState("EditingId")))
        End Get
        Set(value As Integer)
            ViewState("EditingId") = value
        End Set
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return
        ResetForm()
        BindList()
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim target As Integer
        Dim startDate As Date
        Dim endDate As Date
        If Not Integer.TryParse(txtTarget.Text, NumberStyles.Integer, Invariant, target) Then target = 0
        If Not Date.TryParseExact(txtStart.Text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, startDate) OrElse
           Not Date.TryParseExact(txtEnd.Text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, endDate) Then
            ShowMessage("Indica las fechas de inicio y fin.", True)
            Return
        End If

        Dim item As New Challenge With {
            .ChallengeId = EditingId,
            .Title = txtTitle.Text,
            .Description = txtDescription.Text,
            .Metric = ddlMetric.SelectedValue,
            .Target = target,
            .StartDate = startDate,
            .EndDate = endDate
        }
        Try
            Dim isNew = EditingId <= 0
            ChallengeService.Save(item, AdminUser.UserId)
            ShowMessage(If(isNew, "Reto creado. Ya se ve en Comunidad mientras esté en curso.", "Reto guardado."), False)
            ResetForm()
            BindList()
        Catch ex As ArgumentException
            ShowMessage(ex.Message, True)
        Catch ex As InvalidOperationException
            ShowMessage(ex.Message, True)
        End Try
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        ResetForm()
    End Sub

    Protected Sub rptChallenges_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, Invariant), NumberStyles.None, Invariant, id) Then Return
        Dim item = ChallengeService.GetById(id)
        If item Is Nothing Then
            ShowMessage("Ese reto ya no existe.", True)
            BindList()
            Return
        End If

        Select Case e.CommandName
            Case "Edit"
                EditingId = item.ChallengeId
                txtTitle.Text = item.Title
                txtDescription.Text = item.Description
                ddlMetric.SelectedValue = item.Metric
                txtTarget.Text = item.Target.ToString(Invariant)
                txtStart.Text = item.StartDate.ToString("yyyy-MM-dd", Invariant)
                txtEnd.Text = item.EndDate.ToString("yyyy-MM-dd", Invariant)
                litFormTitle.Text = "Editar " & HttpUtility.HtmlEncode(item.Title)
                btnSave.Text = "Guardar cambios"
                btnCancel.Visible = True
                pnlMessage.Visible = False
            Case "Deactivate"
                ChallengeService.SetActive(id, False)
                ShowMessage("Reto desactivado: ya no se muestra en Comunidad.", False)
            Case "Activate"
                ChallengeService.SetActive(id, True)
                ShowMessage("Reto activado.", False)
        End Select
        BindList()
    End Sub

    Private Sub BindList()
        Dim items = ChallengeService.GetAll(AdminUser.UserId)
        rptChallenges.DataSource = items
        rptChallenges.DataBind()
        pnlEmpty.Visible = items.Count = 0
        Dim running = items.Where(Function(c) c.IsActive AndAlso c.StartDate <= Date.Today AndAlso c.EndDate >= Date.Today).Count()
        litCount.Text = HttpUtility.HtmlEncode(items.Count.ToString(Invariant) & If(items.Count = 1, " reto", " retos") & " · " & running.ToString(Invariant) & " en curso.")
    End Sub

    Private Sub ResetForm()
        EditingId = 0
        txtTitle.Text = ""
        txtDescription.Text = ""
        ddlMetric.SelectedValue = "sessions"
        txtTarget.Text = "100"
        Dim first = New Date(Date.Today.Year, Date.Today.Month, 1)
        txtStart.Text = Date.Today.ToString("yyyy-MM-dd", Invariant)
        txtEnd.Text = first.AddMonths(1).AddDays(-1).ToString("yyyy-MM-dd", Invariant)
        litFormTitle.Text = "Nuevo reto"
        btnSave.Text = "Crear reto"
        btnCancel.Visible = False
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

Public Class AdminEquipment
    Inherits AdminPage

    Private Property EditingId As Integer
        Get
            Return If(ViewState("EditingId") Is Nothing, 0, CInt(ViewState("EditingId")))
        End Get
        Set(value As Integer)
            ViewState("EditingId") = value
        End Set
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then BindList()
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Try
            If EditingId > 0 Then
                Dim order As Integer
                If Not Integer.TryParse(txtSortOrder.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, order) Then order = 0
                EquipmentService.Update(EditingId, txtName.Text, txtDescription.Text, order)
                ShowMessage("Material guardado.", False)
            Else
                EquipmentService.Create(txtName.Text, txtDescription.Text)
                ShowMessage("Material añadido. Ya aparece al crear una semana; asígnalo a los ejercicios que lo necesiten.", False)
            End If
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

    Protected Sub rptEquipment_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.None, CultureInfo.InvariantCulture, id) Then Return
        Dim item = EquipmentService.GetById(id)
        If item Is Nothing Then
            ShowMessage("Ese material ya no existe.", True)
            BindList()
            Return
        End If

        Select Case e.CommandName
            Case "Edit"
                EditingId = item.EquipmentId
                txtName.Text = item.Name
                txtDescription.Text = item.Description
                txtSortOrder.Text = item.SortOrder.ToString(CultureInfo.InvariantCulture)
                pnlSortOrder.Visible = True
                litFormTitle.Text = "Editar " & HttpUtility.HtmlEncode(item.Name)
                btnSave.Text = "Guardar cambios"
                btnCancel.Visible = True
                pnlMessage.Visible = False
            Case "Deactivate"
                EquipmentService.SetActive(id, False)
                ShowMessage(item.Name & " desactivado.", False)
            Case "Activate"
                EquipmentService.SetActive(id, True)
                ShowMessage(item.Name & " activado.", False)
        End Select
        BindList()
    End Sub

    Private Sub BindList()
        Dim items = EquipmentService.GetAllWithUsage()
        rptEquipment.DataSource = items
        rptEquipment.DataBind()
        Dim active = items.Where(Function(i) i.IsActive).Count()
        litCount.Text = HttpUtility.HtmlEncode(items.Count.ToString(CultureInfo.InvariantCulture) & " tipos · " & active.ToString(CultureInfo.InvariantCulture) & " activos. Sin material se usan siempre los ejercicios de peso corporal.")
    End Sub

    Private Sub ResetForm()
        EditingId = 0
        txtName.Text = ""
        txtDescription.Text = ""
        txtSortOrder.Text = ""
        pnlSortOrder.Visible = False
        litFormTitle.Text = "Nuevo material"
        btnSave.Text = "Añadir material"
        btnCancel.Visible = False
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

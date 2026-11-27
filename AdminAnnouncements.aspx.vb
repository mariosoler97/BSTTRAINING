Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

''' <summary>Administración de los avisos del club (dbo.Announcements).</summary>
Public Class AdminAnnouncements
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
        Dim startDate As Date
        If Not Date.TryParseExact(txtStart.Text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, startDate) Then
            ShowMessage("Indica desde qué día se publica.", True)
            Return
        End If
        Dim endsAt As DateTime? = Nothing
        If Not String.IsNullOrWhiteSpace(txtEnd.Text) Then
            Dim endDate As Date
            If Not Date.TryParseExact(txtEnd.Text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, endDate) Then
                ShowMessage("La fecha «Visible hasta» no es válida.", True)
                Return
            End If
            endsAt = endDate.Date.AddDays(1) ' Se ve todo el último día.
        End If

        ' Publicar hoy = ya mismo (no a medianoche, que ya pasó; tampoco espera al día siguiente).
        Dim startsAt As DateTime = If(startDate.Date = Date.Today, DateTime.Now.AddSeconds(-1), startDate.Date)
        If EditingId > 0 Then
            Dim existing = AnnouncementService.GetById(EditingId)
            If existing IsNot Nothing AndAlso existing.StartsAt.Date = startDate.Date Then startsAt = existing.StartsAt
        End If

        Dim item As New Announcement With {
            .AnnouncementId = EditingId,
            .Title = txtTitle.Text,
            .Body = txtBody.Text,
            .StartsAt = startsAt,
            .EndsAt = endsAt
        }
        Try
            Dim isNew = EditingId <= 0
            AnnouncementService.Save(item, AdminUser.UserId)
            ShowMessage(If(isNew, "Aviso publicado. Cada usuario lo verá la próxima vez que entre.", "Aviso guardado."), False)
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

    Protected Sub rptAnnouncements_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, Invariant), NumberStyles.None, Invariant, id) Then Return
        Dim item = AnnouncementService.GetById(id)
        If item Is Nothing Then
            ShowMessage("Ese aviso ya no existe.", True)
            BindList()
            Return
        End If

        Select Case e.CommandName
            Case "Edit"
                EditingId = item.AnnouncementId
                txtTitle.Text = item.Title
                txtBody.Text = item.Body
                txtStart.Text = item.StartsAt.ToString("yyyy-MM-dd", Invariant)
                txtEnd.Text = If(item.EndsAt.HasValue, item.EndsAt.Value.AddDays(-1).ToString("yyyy-MM-dd", Invariant), "")
                litFormTitle.Text = "Editar aviso"
                btnSave.Text = "Guardar cambios"
                btnCancel.Visible = True
                pnlMessage.Visible = False
            Case "Deactivate"
                AnnouncementService.SetActive(id, False)
                ShowMessage("Aviso retirado: ya no se muestra.", False)
            Case "Activate"
                AnnouncementService.SetActive(id, True)
                ShowMessage("Aviso publicado de nuevo.", False)
        End Select
        BindList()
    End Sub

    Private Sub BindList()
        Dim items = AnnouncementService.GetAll()
        rptAnnouncements.DataSource = items
        rptAnnouncements.DataBind()
        pnlEmpty.Visible = items.Count = 0
        Dim current = items.Where(Function(a) a.IsCurrent).Count()
        litCount.Text = HttpUtility.HtmlEncode(items.Count.ToString(Invariant) & If(items.Count = 1, " aviso", " avisos") & " · " & current.ToString(Invariant) & " vigentes.")
    End Sub

    Private Sub ResetForm()
        EditingId = 0
        txtTitle.Text = ""
        txtBody.Text = ""
        txtStart.Text = Date.Today.ToString("yyyy-MM-dd", Invariant)
        txtEnd.Text = ""
        litFormTitle.Text = "Nuevo aviso"
        btnSave.Text = "Publicar aviso"
        btnCancel.Visible = False
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

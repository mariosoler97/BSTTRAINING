Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

''' <summary>Administración de los eventos del club (dbo.ClubEvents).</summary>
Public Class AdminEvents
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

    Private Shared Function ParseDate(text As String) As Date?
        Dim value As Date
        If Date.TryParseExact(If(text, "").Trim(), "yyyy-MM-dd", Invariant, DateTimeStyles.None, value) Then Return value
        Return Nothing
    End Function

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim startDate = ParseDate(txtStart.Text)
        Dim endDate = ParseDate(txtEnd.Text)
        If Not startDate.HasValue OrElse Not endDate.HasValue Then
            ShowMessage("Indica las fechas del evento.", True)
            Return
        End If
        Dim notifyOn As Date? = Nothing
        If chkNotify.Checked Then
            notifyOn = ParseDate(txtNotify.Text)
            If Not notifyOn.HasValue Then
                ShowMessage("Indica qué día se avisa a los usuarios (o desmarca «Avisar a todos»).", True)
                Return
            End If
        End If

        Dim item As New ClubEvent With {
            .EventId = EditingId,
            .Title = txtTitle.Text,
            .Description = txtDescription.Text,
            .StartDate = startDate.Value,
            .EndDate = endDate.Value,
            .VenueReserved = chkReserved.Checked,
            .NotifyOn = notifyOn
        }
        Try
            Dim isNew = EditingId <= 0
            ClubEventService.Save(item, AdminUser.UserId)
            ShowMessage(If(isNew, "Evento añadido al calendario de todos." & If(notifyOn.HasValue, " Se avisará a partir del " & notifyOn.Value.ToString("d/M", Invariant) & ".", ""), "Evento guardado."), False)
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

    Protected Sub rptEvents_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, Invariant), NumberStyles.None, Invariant, id) Then Return
        Dim item = ClubEventService.GetById(id)
        If item Is Nothing Then
            ShowMessage("Ese evento ya no existe.", True)
            BindList()
            Return
        End If

        Select Case e.CommandName
            Case "Edit"
                EditingId = item.EventId
                txtTitle.Text = item.Title
                txtDescription.Text = item.Description
                txtStart.Text = item.StartDate.ToString("yyyy-MM-dd", Invariant)
                txtEnd.Text = item.EndDate.ToString("yyyy-MM-dd", Invariant)
                chkReserved.Checked = item.VenueReserved
                chkNotify.Checked = item.NotifyOn.HasValue
                txtNotify.Text = If(item.NotifyOn.HasValue, item.NotifyOn.Value.ToString("yyyy-MM-dd", Invariant), Date.Today.ToString("yyyy-MM-dd", Invariant))
                litFormTitle.Text = "Editar " & HttpUtility.HtmlEncode(item.Title)
                btnSave.Text = "Guardar cambios"
                btnCancel.Visible = True
                pnlMessage.Visible = False
            Case "Deactivate"
                ClubEventService.SetActive(id, False)
                ShowMessage("Evento desactivado: ya no sale en el calendario y su aviso se retira.", False)
            Case "Activate"
                ClubEventService.SetActive(id, True)
                ShowMessage("Evento activado.", False)
        End Select
        BindList()
    End Sub

    Private Sub BindList()
        Dim items = ClubEventService.GetAll()
        rptEvents.DataSource = items
        rptEvents.DataBind()
        pnlEmpty.Visible = items.Count = 0
        Dim upcoming = items.Where(Function(i) i.IsActive AndAlso i.EndDate >= Date.Today).Count()
        litCount.Text = HttpUtility.HtmlEncode(items.Count.ToString(Invariant) & If(items.Count = 1, " evento", " eventos") & " · " & upcoming.ToString(Invariant) & " activos o próximos.")
    End Sub

    Private Sub ResetForm()
        EditingId = 0
        txtTitle.Text = ""
        txtDescription.Text = ""
        txtStart.Text = Date.Today.AddDays(7).ToString("yyyy-MM-dd", Invariant)
        txtEnd.Text = Date.Today.AddDays(7).ToString("yyyy-MM-dd", Invariant)
        txtNotify.Text = Date.Today.ToString("yyyy-MM-dd", Invariant)
        chkReserved.Checked = True
        chkNotify.Checked = True
        litFormTitle.Text = "Nuevo evento"
        btnSave.Text = "Añadir evento"
        btnCancel.Visible = False
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

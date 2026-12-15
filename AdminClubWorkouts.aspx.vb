Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

''' <summary>Administración de los entrenamientos del club (dbo.ClubWorkouts).</summary>
Public Class AdminClubWorkouts
    Inherits AdminPage

    Private Shared ReadOnly Invariant As CultureInfo = CultureInfo.InvariantCulture
    Private Shared ReadOnly Groups As (Category As String, Label As String)() = {
        ("Calentamiento", "Calentamiento"), ("Fuerza", "Fuerza"), ("Metabolico", "Metabólico"), ("Core", "Core"), ("Boxeo", "Boxeo")}

    Private _catalog As List(Of ExerciseCatalogItem)
    Private _selected As New HashSet(Of Integer)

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

    Private Function Catalog() As List(Of ExerciseCatalogItem)
        If _catalog Is Nothing Then _catalog = CatalogService.Search("", "", "active")
        Return _catalog
    End Function

    Private Sub BindPicker()
        Dim data = Groups.Select(Function(g)
                                     Dim count = Catalog().Where(Function(x) String.Equals(x.Category, g.Category, StringComparison.OrdinalIgnoreCase)).Count()
                                     Dim chosen = Catalog().Where(Function(x) String.Equals(x.Category, g.Category, StringComparison.OrdinalIgnoreCase) AndAlso _selected.Contains(x.ExerciseId)).Count()
                                     Return New With {.Category = g.Category, .Label = g.Label,
                                                      .CountText = If(chosen > 0, chosen.ToString(Invariant) & " de " & count.ToString(Invariant), count.ToString(Invariant) & " ejercicios"),
                                                      .Open = chosen > 0 OrElse (_selected.Count = 0 AndAlso g.Category = "Fuerza")}
                                 End Function).ToList()
        rptGroups.DataSource = data
        rptGroups.DataBind()
    End Sub

    Protected Sub rptGroups_ItemDataBound(sender As Object, e As RepeaterItemEventArgs)
        If e.Item.ItemType <> ListItemType.Item AndAlso e.Item.ItemType <> ListItemType.AlternatingItem Then Return
        Dim category = CStr(DataBinder.Eval(e.Item.DataItem, "Category"))
        Dim list = CType(e.Item.FindControl("cblExercises"), CheckBoxList)
        For Each item In Catalog().Where(Function(x) String.Equals(x.Category, category, StringComparison.OrdinalIgnoreCase)).OrderBy(Function(x) x.Name)
            Dim equipment = If(item.EquipmentMask = 0, "", " · " & item.EquipmentText)
            Dim li As New ListItem(item.Name & equipment, item.ExerciseId.ToString(Invariant))
            li.Selected = _selected.Contains(item.ExerciseId)
            list.Items.Add(li)
        Next
    End Sub

    Private Function SelectedIds() As List(Of Integer)
        Dim ids As New List(Of Integer)
        For Each item As RepeaterItem In rptGroups.Items
            Dim list = CType(item.FindControl("cblExercises"), CheckBoxList)
            For Each li As ListItem In list.Items
                Dim id As Integer
                If li.Selected AndAlso Integer.TryParse(li.Value, NumberStyles.None, Invariant, id) Then ids.Add(id)
            Next
        Next
        Return ids
    End Function

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim day As Date
        If Not Date.TryParseExact(txtDate.Text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, day) Then
            ShowMessage("Indica el día del entrenamiento.", True)
            Return
        End If
        Dim sets As Integer
        If Not Integer.TryParse(ddlSets.SelectedValue, NumberStyles.None, Invariant, sets) Then sets = 3
        Dim rest As Integer
        Dim restValue As Integer? = If(Integer.TryParse(ddlRest.SelectedValue, NumberStyles.None, Invariant, rest), CType(rest, Integer?), Nothing)
        Dim item As New ClubWorkout With {
            .ClubWorkoutId = EditingId,
            .WorkoutDate = day,
            .Title = txtTitle.Text,
            .Description = txtDescription.Text,
            .Sets = sets,
            .RestSeconds = restValue,
            .ExerciseIds = SelectedIds()
        }
        Try
            Dim isNew = EditingId <= 0
            ClubWorkoutService.Save(item, AdminUser.UserId)
            ShowMessage(If(isNew, "Entrenamiento propuesto. El " & day.ToString("d/M", Invariant) & " les saldrá a todos en el inicio.", "Entrenamiento guardado."), False)
            ResetForm()
            BindList()
        Catch ex As ArgumentException
            ShowMessage(ex.Message, True)
        End Try
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        ResetForm()
    End Sub

    Protected Sub rptWorkouts_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, Invariant), NumberStyles.None, Invariant, id) Then Return
        Dim item = ClubWorkoutService.GetById(id)
        If item Is Nothing Then
            ShowMessage("Ese entrenamiento ya no existe.", True)
            BindList()
            Return
        End If
        Select Case e.CommandName
            Case "Edit"
                EditingId = item.ClubWorkoutId
                txtDate.Text = item.WorkoutDate.ToString("yyyy-MM-dd", Invariant)
                txtTitle.Text = item.Title
                txtDescription.Text = item.Description
                ddlSets.SelectedValue = Math.Max(1, Math.Min(5, item.Sets)).ToString(Invariant)
                SelectRest(item.RestSeconds)
                _selected = New HashSet(Of Integer)(item.ExerciseIds)
                BindPicker()
                litFormTitle.Text = "Editar " & HttpUtility.HtmlEncode(item.Title)
                btnSave.Text = "Guardar cambios"
                btnCancel.Visible = True
                pnlMessage.Visible = False
            Case "Deactivate"
                ClubWorkoutService.SetActive(id, False)
                ShowMessage("Entrenamiento retirado: ya no se propone.", False)
            Case "Activate"
                ClubWorkoutService.SetActive(id, True)
                ShowMessage("Entrenamiento propuesto de nuevo.", False)
        End Select
        BindList()
    End Sub

    Private Sub BindList()
        Dim items = ClubWorkoutService.GetAll()
        rptWorkouts.DataSource = items
        rptWorkouts.DataBind()
        pnlEmpty.Visible = items.Count = 0
        Dim upcoming = items.Where(Function(w) w.IsActive AndAlso w.WorkoutDate >= Date.Today).Count()
        litCount.Text = HttpUtility.HtmlEncode(items.Count.ToString(Invariant) & If(items.Count = 1, " entrenamiento", " entrenamientos") & " · " & upcoming.ToString(Invariant) & " de hoy en adelante.")
    End Sub

    Private Sub ResetForm()
        EditingId = 0
        txtDate.Text = Date.Today.ToString("yyyy-MM-dd", Invariant)
        txtTitle.Text = ""
        txtDescription.Text = ""
        ddlSets.SelectedValue = "3"
        SelectRest(Nothing)
        _selected = New HashSet(Of Integer)
        BindPicker()
        litFormTitle.Text = "Nuevo entrenamiento"
        btnSave.Text = "Proponer entrenamiento"
        btnCancel.Visible = False
    End Sub

    ' Si el descanso guardado no está en la lista (p. ej. 25 s), se añade para no perderlo al guardar.
    Private Sub SelectRest(value As Integer?)
        Dim key = If(value.HasValue, value.Value.ToString(Invariant), "")
        If ddlRest.Items.FindByValue(key) Is Nothing Then ddlRest.Items.Add(New ListItem(key & " s", key))
        ddlRest.ClearSelection()
        ddlRest.Items.FindByValue(key).Selected = True
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

Imports System.Globalization
Imports System.Web
Imports System.Web.Script.Services
Imports System.Web.Services
Imports System.Web.UI.WebControls

Public Class AdminExercises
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
        If IsPostBack Then Return

        ddlType.Items.Clear()
        ddlFilterType.Items.Clear()
        ddlFilterType.Items.Add(New ListItem("Todos los tipos", ""))
        For Each type In ExerciseTypes.All
            ddlType.Items.Add(New ListItem(type.Label, type.Key))
            ddlFilterType.Items.Add(New ListItem(type.Label, type.Key))
        Next
        ' Material: «sin material» = peso corporal (máscara 0); el resto, los que ese ejercicio necesita.
        ddlFilterEquipment.Items.Clear()
        ddlFilterEquipment.Items.Add(New ListItem("Todo el material", ""))
        ddlFilterEquipment.Items.Add(New ListItem("Sin material", "0"))
        For Each equipment In EquipmentInfo.All()
            ddlFilterEquipment.Items.Add(New ListItem(equipment.Name & If(equipment.IsActive, "", " (inactivo)"),
                                                      equipment.Mask.ToString(CultureInfo.InvariantCulture)))
        Next
        BindList()
    End Sub

    Protected Sub btnNew_Click(sender As Object, e As EventArgs)
        OpenForm(New ExerciseCatalogItem With {
            .Category = "Fuerza", .FocusArea = "Tren inferior", .MetricType = "reps",
            .DefaultSets = 3, .DefaultReps = 10, .DefaultSeconds = 30, .DefaultRestSeconds = 60,
            .Difficulty = 2, .IsActive = True
        })
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs)
        CloseForm()
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim type = ExerciseTypes.Find(ddlType.SelectedValue)
        Dim item As New ExerciseCatalogItem With {
            .ExerciseId = EditingId,
            .Name = txtName.Text,
            .Category = If(type Is Nothing, "", type.Category),
            .FocusArea = If(type Is Nothing, "", type.FocusArea),
            .EquipmentMask = SelectedMask(),
            .MetricType = ddlMetric.SelectedValue,
            .DefaultSets = ReadInt(txtSets.Text, 0),
            .DefaultReps = ReadNullable(txtReps.Text),
            .DefaultSeconds = ReadNullable(txtSeconds.Text),
            .DefaultRestSeconds = ReadInt(txtRest.Text, -1),
            .Difficulty = ReadInt(ddlDifficulty.SelectedValue, 2),
            .Instructions = txtInstructions.Text,
            .MediaUrl = txtMediaUrl.Text,
            .IsActive = chkActive.Checked
        }

        Try
            Dim isNew = EditingId <= 0
            CatalogService.Save(item)
            CloseForm()
            ShowMessage(If(isNew, "Ejercicio creado: " & item.Name & ". Ya puede salir en los planes nuevos.", "Ejercicio guardado: " & item.Name & "."), False)
            BindList()
        Catch ex As ArgumentException
            ShowFormMessage(ex.Message)
        Catch ex As InvalidOperationException
            ShowFormMessage(ex.Message)
        End Try
    End Sub

    Protected Sub rptExercises_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim id As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.None, CultureInfo.InvariantCulture, id) Then Return
        Dim item = CatalogService.GetById(id)
        If item Is Nothing Then
            ShowMessage("Ese ejercicio ya no existe.", True)
            BindList()
            Return
        End If

        Select Case e.CommandName
            Case "Edit"
                OpenForm(item)
                Return
        End Select
        BindList()
    End Sub

    ' ---- Llamadas de Scripts/admin-exercises.js (sin recargar la página ni perder el scroll).

    ''' <summary>True si quien llama es un administrador activo (las PageMethods no pasan por AdminPage).</summary>
    Private Shared Function IsAdminRequest() As Boolean
        Dim user = UserService.GetById(CurrentUser.RequireId())
        Return user IsNot Nothing AndAlso user.IsAdmin AndAlso Not user.IsDisabled
    End Function

    ''' <summary>Activa o desactiva un ejercicio. Devuelve { ok, message, active }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SetActive(exerciseId As Integer, active As Boolean) As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = "No tienes permiso para hacer esto.", .active = Not active}
        Dim item = CatalogService.GetById(exerciseId)
        If item Is Nothing Then Return New With {.ok = False, .message = "Ese ejercicio ya no existe.", .active = Not active}
        CatalogService.SetActive(exerciseId, active)
        Return New With {
            .ok = True,
            .message = item.Name & If(active, " activado.", " desactivado. No saldrá en los planes nuevos."),
            .active = active
        }
    End Function

    ''' <summary>Elimina el ejercicio del catálogo; los planes que lo tenían no cambian. Devuelve { ok, message }.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function Delete(exerciseId As Integer) As Object
        If Not IsAdminRequest() Then Return New With {.ok = False, .message = "No tienes permiso para hacer esto."}
        Dim item = CatalogService.GetById(exerciseId)
        If item Is Nothing Then Return New With {.ok = False, .message = "Ese ejercicio ya no existe."}
        Try
            Dim plans = CatalogService.Delete(exerciseId, CurrentUser.RequireId())
            Dim kept = If(plans = 0, "", If(plans = 1, " Se queda en el plan donde ya estaba.",
                " Se queda en los " & plans.ToString(CultureInfo.InvariantCulture) & " planes donde ya estaba."))
            Return New With {.ok = True, .message = item.Name & " eliminado del catálogo." & kept}
        Catch ex As InvalidOperationException
            Return New With {.ok = False, .message = ex.Message}
        End Try
    End Function

    Private Sub OpenForm(item As ExerciseCatalogItem)
        EditingId = item.ExerciseId
        BindEquipment(item.EquipmentMask)
        txtName.Text = item.Name
        Dim key = ExerciseTypes.KeyFor(item.Category, item.FocusArea)
        If ddlType.Items.FindByValue(key) IsNot Nothing Then ddlType.SelectedValue = key
        ddlMetric.SelectedValue = If(String.Equals(item.MetricType, "time", StringComparison.OrdinalIgnoreCase), "time", "reps")
        txtSets.Text = item.DefaultSets.ToString(CultureInfo.InvariantCulture)
        txtReps.Text = If(item.DefaultReps.HasValue, item.DefaultReps.Value.ToString(CultureInfo.InvariantCulture), "10")
        txtSeconds.Text = If(item.DefaultSeconds.HasValue, item.DefaultSeconds.Value.ToString(CultureInfo.InvariantCulture), "30")
        txtRest.Text = WorkoutGenerator.ClampRest(item.DefaultRestSeconds).ToString(CultureInfo.InvariantCulture)
        ddlDifficulty.SelectedValue = Math.Max(1, Math.Min(3, item.Difficulty)).ToString(CultureInfo.InvariantCulture)
        txtInstructions.Text = item.Instructions
        txtMediaUrl.Text = If(item.MediaUrl, "")
        chkActive.Checked = item.IsActive

        Dim isNew = item.ExerciseId <= 0
        litFormTitle.Text = If(isNew, "Nuevo ejercicio", "Editar " & HttpUtility.HtmlEncode(item.Name))
        litFormNote.Text = HttpUtility.HtmlEncode(If(isNew,
            "Elige bien el tipo: el generador reparte los ejercicios por tipo (calentamiento, fuerza, metabólico, core y boxeo).",
            If(item.IsSeeded,
               "Es del catálogo inicial. Al guardarlo, tus cambios se conservan aunque se actualice la aplicación.",
               "Creado por un administrador.") & " Los planes ya creados no cambian."))
        btnSave.Text = If(isNew, "Crear ejercicio", "Guardar cambios")
        pnlFormMessage.Visible = False
        pnlMessage.Visible = False
        pnlForm.Visible = True
        btnNew.Visible = False
        txtName.Focus()
    End Sub

    Private Sub CloseForm()
        EditingId = 0
        pnlForm.Visible = False
        btnNew.Visible = True
    End Sub

    Private Sub BindEquipment(mask As Integer)
        cblEquipment.Items.Clear()
        For Each equipment In EquipmentInfo.All()
            Dim selected = (mask And equipment.Mask) = equipment.Mask
            ' Material inactivo: solo se lista si el ejercicio ya lo usa, para no perderlo al guardar.
            If Not equipment.IsActive AndAlso Not selected Then Continue For
            Dim text = equipment.Name & If(equipment.IsActive, "", " (inactivo)")
            cblEquipment.Items.Add(New ListItem(text, equipment.Mask.ToString(CultureInfo.InvariantCulture)) With {.Selected = selected})
        Next
    End Sub

    Private Function SelectedMask() As Integer
        Dim mask = 0
        For Each item As ListItem In cblEquipment.Items
            Dim value As Integer
            If item.Selected AndAlso Integer.TryParse(item.Value, NumberStyles.None, CultureInfo.InvariantCulture, value) Then mask = mask Or value
        Next
        Return mask
    End Function

    Private Sub BindList()
        ' Se listan todos: los filtros (nombre, tipo, material, estado) los aplica Scripts/admin-exercises.js al momento.
        Dim items = CatalogService.Search("", "", "")
        rptExercises.DataSource = items
        rptExercises.DataBind()
        pnlEmpty.Visible = items.Count = 0
        Dim inactive = items.Where(Function(i) Not i.IsActive).Count()
        litCount.Text = HttpUtility.HtmlEncode(items.Count.ToString(CultureInfo.InvariantCulture) & " ejercicios" &
            If(inactive > 0, " · " & inactive.ToString(CultureInfo.InvariantCulture) & " inactivos", ""))
    End Sub

    ''' <summary>Clave del tipo (ExerciseTypes) para el filtro de la lista.</summary>
    Protected Shared Function TypeKey(dataItem As Object) As String
        Dim item = TryCast(dataItem, ExerciseCatalogItem)
        Return If(item Is Nothing, "", ExerciseTypes.KeyFor(item.Category, item.FocusArea))
    End Function

    Private Shared Function ReadInt(text As String, fallback As Integer) As Integer
        Dim value As Integer
        If Integer.TryParse(If(text, "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, value) Then Return value
        Return fallback
    End Function

    Private Shared Function ReadNullable(text As String) As Integer?
        Dim value As Integer
        If Integer.TryParse(If(text, "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, value) Then Return value
        Return Nothing
    End Function

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

    Private Sub ShowFormMessage(text As String)
        pnlFormMessage.Visible = True
        litFormMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

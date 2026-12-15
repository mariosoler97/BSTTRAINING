Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

Public Class ProfilePage
    Inherits Page

    Private Shared ReadOnly Invariant As CultureInfo = CultureInfo.InvariantCulture

    Private ReadOnly Property IsWelcome As Boolean
        Get
            Dim user = LoadUser()
            Return user IsNot Nothing AndAlso Not user.ProfileCompleted
        End Get
    End Property

    Private _user As AppUser

    Private Function LoadUser() As AppUser
        If _user Is Nothing Then _user = UserService.GetById(CurrentUser.Id)
        Return _user
    End Function

    ' ---------------------------------------------------------------- Token de la API

    ''' <summary>Token recién generado (solo en la respuesta de «Generar»; no se guarda en claro).</summary>
    Protected Property NewToken As String = ""

    Protected ReadOnly Property ApiUrl As String
        Get
            Return Request.Url.GetLeftPart(UriPartial.Authority) & ResolveUrl("~/Api/Sessions.ashx")
        End Get
    End Property

    Private Sub LoadApiPanel(user As AppUser)
        pnlApi.Visible = user IsNot Nothing AndAlso user.ProfileCompleted AndAlso Not IsWelcome AndAlso Not IsForcedPasswordChange
        If Not pnlApi.Visible Then Return
        Dim info = ApiTokenService.GetInfo(user.UserId)
        Dim es = CultureInfo.GetCultureInfo("es-ES")
        If info.HasToken Then
            litApiStatus.Text = HttpUtility.HtmlEncode("Tienes un token activo, creado el " & info.CreatedAt.Value.ToString("d 'de' MMMM 'de' yyyy", es) &
                If(info.LastUsedAt.HasValue, " · último uso: " & info.LastUsedAt.Value.ToString("d MMM yyyy, HH:mm", es), " · todavía sin usar") & ".")
        Else
            litApiStatus.Text = "Todavía no tienes ningún token."
        End If
        btnApiGenerate.Text = If(info.HasToken, "Generar uno nuevo", "Generar token")
        btnApiGenerate.OnClientClick = If(info.HasToken, "return confirm('¿Generar un token nuevo? El actual dejará de funcionar.');", "")
        btnApiRevoke.Visible = info.HasToken
    End Sub

    Protected Sub btnApiGenerate_Click(sender As Object, e As EventArgs)
        Dim userId = CurrentUser.Id
        If userId = 0 Then Return
        NewToken = ApiTokenService.Generate(userId)
        ' La respuesta con el token no se guarda en caché.
        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        Response.Cache.SetNoStore()
        pnlApiToken.Visible = True
        LoadApiPanel(UserService.GetById(userId))
    End Sub

    Protected Sub btnApiRevoke_Click(sender As Object, e As EventArgs)
        Dim userId = CurrentUser.Id
        If userId = 0 Then Return
        ApiTokenService.Revoke(userId)
        pnlApiToken.Visible = False
        LoadApiPanel(UserService.GetById(userId))
        ClientScript.RegisterStartupScript(Me.GetType(), "apiRevoked", "document.addEventListener('DOMContentLoaded',function(){if(window.forjaToast){window.forjaToast('Token revocado.');}});", True)
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Dim user = LoadUser()
        If user Is Nothing Then Return ' El master ya redirige.

        ApplyMode()
        lnkAdmin.Visible = user.IsAdmin AndAlso user.ProfileCompleted
        If IsPostBack Then Return

        FillOptions()
        litEmail.Text = HttpUtility.HtmlEncode(user.Email)
        txtDisplayName.Text = user.DisplayName
        SelectValue(ddlLevel, user.FitnessLevel)
        SelectValue(ddlGoal, user.Goal)
        SelectValue(ddlSex, user.Sex)
        If user.BirthDate.HasValue Then txtBirthDate.Text = user.BirthDate.Value.ToString("yyyy-MM-dd", Invariant)
        If user.HeightCm.HasValue Then txtHeight.Text = user.HeightCm.Value.ToString(Invariant)
        If user.WeightKg.HasValue Then txtWeight.Text = user.WeightKg.Value.ToString("0.#", Invariant)
        chkShare.Checked = user.ShareProgress
        txtBirthDate.Attributes("max") = Date.Today.ToString("yyyy-MM-dd", Invariant)

        pnlSaved.Visible = Request.QueryString("saved") = "1"
        LoadApiPanel(user)

        ' Insignias: no en el alta (todavía no hay sesiones) ni mientras haya que cambiar la contraseña.
        If Not IsWelcome AndAlso user.ProfileCompleted AndAlso Not IsForcedPasswordChange Then
            Dim badges = BadgeService.GetBadges(user.UserId)
            Dim earned = badges.Where(Function(b) b.Earned).Count()
            pnlBadges.Visible = True
            litBadgesSummary.Text = HttpUtility.HtmlEncode(earned.ToString(Invariant) & " de " & badges.Count.ToString(Invariant) & " conseguidas. Se ganan entrenando.")
            rptBadges.DataSource = badges.OrderByDescending(Function(b) b.Earned).ThenByDescending(Function(b) b.ProgressPercent).ToList()
            rptBadges.DataBind()
        End If
    End Sub

    ''' <summary>Entró con una contraseña temporal del administrador (y ya tiene el perfil completo).</summary>
    Private ReadOnly Property IsForcedPasswordChange As Boolean
        Get
            Dim user = LoadUser()
            Return user IsNot Nothing AndAlso user.ProfileCompleted AndAlso user.MustChangePassword
        End Get
    End Property

    Private Sub ApplyMode()
        Dim welcome = IsWelcome
        If IsForcedPasswordChange Then
            Title = "Nueva contraseña"
            litEyebrow.Text = "Contraseña temporal"
            litTitle.Text = "Elige tu contraseña"
            litLead.Text = HttpUtility.HtmlEncode("Has entrado con una contraseña temporal que te ha dado un administrador. Cámbiala por una tuya para seguir usando la app.")
            pnlProfile.Visible = False
            pnlPassword.Visible = True
            pnlPassword.CssClass = "panel password-forced"
            litPasswordHint.Text = "Contraseña actual: la temporal que te han dado."
            lnkWelcomeLogout.Visible = True
            Return
        End If
        Title = If(welcome, "Datos básicos", "Mi perfil")
        litEyebrow.Text = If(welcome, "Paso 2 de 3", "Cuenta")
        litTitle.Text = If(welcome, "Cuéntanos un poco sobre ti", "Mi perfil")
        litLead.Text = HttpUtility.HtmlEncode(If(welcome,
            "Con estos datos ajustamos tus entrenamientos y te presentamos en la comunidad. Podrás cambiarlos cuando quieras.",
            "Actualiza tus datos básicos y decide si compartes tu progreso con otros usuarios."))
        btnSave.Text = If(welcome, "Guardar y continuar", "Guardar cambios")
        pnlPassword.Visible = Not welcome
        lnkWelcomeLogout.Visible = welcome
    End Sub

    Private Sub FillOptions()
        Bind(ddlLevel, UserProfileOptions.Levels, "Elige tu nivel")
        Bind(ddlGoal, UserProfileOptions.Goals, "Elige un objetivo")
        Bind(ddlSex, UserProfileOptions.Sexes, "Prefiero no decirlo")
    End Sub

    Private Shared Sub Bind(list As DropDownList, options As Dictionary(Of String, String), placeholder As String)
        list.Items.Clear()
        list.Items.Add(New ListItem(placeholder, ""))
        For Each pair In options
            list.Items.Add(New ListItem(pair.Value, pair.Key))
        Next
    End Sub

    Private Shared Sub SelectValue(list As DropDownList, value As String)
        If String.IsNullOrEmpty(value) Then Return
        Dim item = list.Items.FindByValue(value)
        If item IsNot Nothing Then list.SelectedValue = value
    End Sub

    Protected Sub btnSave_Click(sender As Object, e As EventArgs)
        Dim user = LoadUser()
        If user Is Nothing Then Return
        Dim wasWelcome = Not user.ProfileCompleted

        Dim problems As New List(Of String)
        Dim name = txtDisplayName.Text.Trim()
        If name.Length < 2 Then problems.Add("tu nombre (mínimo 2 caracteres)")
        If name.Length > 80 Then name = name.Substring(0, 80)

        Dim level = ddlLevel.SelectedValue
        If Not UserProfileOptions.Levels.ContainsKey(level) Then problems.Add("tu nivel")
        Dim goal = ddlGoal.SelectedValue
        If Not UserProfileOptions.Goals.ContainsKey(goal) Then problems.Add("tu objetivo")
        Dim sex = ddlSex.SelectedValue
        If Not String.IsNullOrEmpty(sex) AndAlso Not UserProfileOptions.Sexes.ContainsKey(sex) Then sex = ""

        Dim birth As Date? = Nothing
        If Not String.IsNullOrWhiteSpace(txtBirthDate.Text) Then
            Dim parsed As Date
            If Date.TryParseExact(txtBirthDate.Text, "yyyy-MM-dd", Invariant, DateTimeStyles.None, parsed) AndAlso
               parsed <= Date.Today.AddYears(-10) AndAlso parsed >= Date.Today.AddYears(-110) Then
                birth = parsed
            Else
                problems.Add("una fecha de nacimiento válida")
            End If
        End If

        Dim height As Integer? = Nothing
        If Not String.IsNullOrWhiteSpace(txtHeight.Text) Then
            Dim parsed As Integer
            If Integer.TryParse(txtHeight.Text, NumberStyles.Integer, Invariant, parsed) AndAlso parsed >= 100 AndAlso parsed <= 250 Then
                height = parsed
            Else
                problems.Add("una altura entre 100 y 250 cm")
            End If
        End If

        Dim weight As Decimal? = Nothing
        If Not String.IsNullOrWhiteSpace(txtWeight.Text) Then
            Dim parsed As Decimal
            Dim raw = txtWeight.Text.Replace(","c, "."c)
            If Decimal.TryParse(raw, NumberStyles.Number, Invariant, parsed) AndAlso parsed >= 30D AndAlso parsed <= 300D Then
                weight = Math.Round(parsed, 1)
            Else
                problems.Add("un peso entre 30 y 300 kg")
            End If
        End If

        If problems.Count > 0 Then
            ShowError("Revisa: " & String.Join(", ", problems) & ".")
            Return
        End If

        user.DisplayName = name
        user.FitnessLevel = level
        user.Goal = goal
        user.Sex = sex
        user.BirthDate = birth
        user.HeightCm = height
        user.WeightKg = weight
        user.ShareProgress = chkShare.Checked
        UserService.UpdateProfile(user)

        Response.Redirect(If(wasWelcome, "~/Default.aspx?welcome=1", "~/Profile.aspx?saved=1"), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Protected Sub btnChangePassword_Click(sender As Object, e As EventArgs)
        Dim newPassword = txtNewPassword.Text
        If Not String.Equals(newPassword, txtConfirmPassword.Text, StringComparison.Ordinal) Then
            ShowPasswordMessage("Las contraseñas nuevas no coinciden.", False)
            Return
        End If

        Try
            Dim wasForced = IsForcedPasswordChange
            If UserService.ChangePassword(CurrentUser.RequireId(), txtCurrentPassword.Text, newPassword) Then
                If wasForced Then
                    Response.Redirect("~/Default.aspx?pwchanged=1", False)
                    Context.ApplicationInstance.CompleteRequest()
                    Return
                End If
                ShowPasswordMessage("Contraseña actualizada.", True)
            Else
                ShowPasswordMessage("La contraseña actual no es correcta.", False)
            End If
        Catch ex As ArgumentException
            ShowPasswordMessage(ex.Message, False)
        End Try
    End Sub

    Protected Sub lnkWelcomeLogout_Click(sender As Object, e As EventArgs)
        CurrentUser.SignOut()
        Response.Redirect("~/Login.aspx?out=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub ShowError(text As String)
        pnlMessage.Visible = True
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

    Private Sub ShowPasswordMessage(text As String, success As Boolean)
        pnlPasswordMessage.Visible = True
        pnlPasswordMessage.CssClass = "form-message is-visible" & If(success, " is-success", "")
        litPasswordMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

Imports System.Globalization
Imports System.Web

Public Class Login
    Inherits Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        ' Forms Authentication manda aquí también las páginas de MA'S FOOD TRUCKER sin sesión:
        ' esas tienen su propio inicio de sesión (para no salir de la app instalada en el móvil).
        Dim returnUrl = Request.QueryString("ReturnUrl")
        If Not String.IsNullOrEmpty(returnUrl) AndAlso returnUrl.StartsWith("/Food/", StringComparison.OrdinalIgnoreCase) Then
            Response.Redirect(FoodMaster.LoginUrl(FoodLoginPage.SafeReturnUrl(returnUrl).Replace("~/", "/")), False)
            Context.ApplicationInstance.CompleteRequest()
            Return
        End If

        If Request.QueryString("out") = "1" Then
            ShowInfo("Has cerrado sesión.")

        ElseIf Not String.IsNullOrEmpty(Request.QueryString("ReturnUrl")) Then
            ShowInfo("Inicia sesión para continuar.")
        End If
    End Sub

    Protected Sub btnLogin_Click(sender As Object, e As EventArgs)
        pnlInfo.Visible = False
        Dim email = txtEmail.Text
        Dim password = txtPassword.Text

        If String.IsNullOrWhiteSpace(email) OrElse String.IsNullOrEmpty(password) Then
            ShowError("Escribe tu email y tu contraseña.")
            Return
        End If

        Dim result = UserService.Authenticate(email, password)
        Select Case result.Status
            Case LoginStatus.Success
                CurrentUser.SignIn(result.User.UserId, chkRemember.Checked)
                Dim target = If(result.User.ProfileCompleted,
                                CurrentUser.SafeReturnUrl(Request.QueryString("ReturnUrl")),
                                "~/Profile.aspx?welcome=1")
                Response.Redirect(target, False)
                Context.ApplicationInstance.CompleteRequest()

            Case LoginStatus.LockedOut
                Dim minutes = 1
                If result.LockoutUntil.HasValue Then
                    minutes = Math.Max(1, CInt(Math.Ceiling((result.LockoutUntil.Value - Date.Now).TotalMinutes)))
                End If
                ShowError("Demasiados intentos fallidos. Vuelve a intentarlo en " & minutes.ToString(CultureInfo.InvariantCulture) & " min.")

            Case LoginStatus.Disabled
                ShowError("Tu cuenta está desactivada. Habla con un administrador del club.")

            Case Else
                ShowError("Email o contraseña incorrectos.")
        End Select
    End Sub

    Private Sub ShowError(text As String)
        pnlMessage.Visible = True
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

    Private Sub ShowInfo(text As String)
        pnlInfo.Visible = True
        litInfo.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

Imports System.Globalization

''' <summary>
''' Inicio de sesión propio de MA'S FOOD TRUCKER (pública). Usa la misma cuenta que BST Training
''' (UserService.Authenticate: mismas contraseñas, bloqueo tras 5 intentos y cuentas desactivadas),
''' pero no sale de la app: así se puede instalar en la pantalla de inicio del móvil y entrar desde ella.
''' «Recordarme» viene marcado: en el iPhone la app instalada guarda su propia sesión.
''' </summary>
Public Class FoodLoginPage
    Inherits Page

    ''' <summary>Vuelta segura dentro de Food/ (nunca a otro sitio ni al propio login).</summary>
    Public Shared Function SafeReturnUrl(raw As String) As String
        Const Fallback As String = "~/Food/Default.aspx"
        If String.IsNullOrWhiteSpace(raw) Then Return Fallback
        If Not raw.StartsWith("/Food/", StringComparison.OrdinalIgnoreCase) OrElse raw.StartsWith("//", StringComparison.Ordinal) OrElse raw.Contains("\") Then Return Fallback
        If raw.StartsWith("/Food/Login.aspx", StringComparison.OrdinalIgnoreCase) Then Return Fallback
        Return raw
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return
        chkRemember.Checked = True
        If Request.QueryString("out") = "1" Then
            ShowMessage("Has cerrado sesión.", False)
        ElseIf Request.IsAuthenticated Then
            ' Sesión de BST Training sin acceso a esta app (el master redirige si lo tiene).
            ShowMessage("Tu cuenta todavía no tiene acceso a " & FoodAccess.AppName & ".", True)
        End If
    End Sub

    Protected Sub btnLogin_Click(sender As Object, e As EventArgs)
        Dim email = txtEmail.Text
        Dim password = txtPassword.Text
        If String.IsNullOrWhiteSpace(email) OrElse String.IsNullOrEmpty(password) Then
            ShowMessage("Escribe tu email y tu contraseña.", True)
            Return
        End If

        Dim result = UserService.Authenticate(email, password)
        Select Case result.Status
            Case LoginStatus.Success
                Dim user = result.User
                ' Datos básicos o contraseña temporal pendientes: se completan en BST Training.
                If Not user.ProfileCompleted OrElse user.MustChangePassword Then
                    CurrentUser.SignIn(user.UserId, chkRemember.Checked)
                    Response.Redirect(If(user.ProfileCompleted, "~/Profile.aspx?changepw=1", "~/Profile.aspx?welcome=1"), False)
                    Context.ApplicationInstance.CompleteRequest()
                    Return
                End If
                If Not FoodAccess.CanUse(user) Then
                    ShowMessage("Tu cuenta todavía no tiene acceso a " & FoodAccess.AppName & ".", True)
                    Return
                End If
                CurrentUser.SignIn(user.UserId, chkRemember.Checked)
                Response.Redirect(SafeReturnUrl(Request.QueryString("ReturnUrl")), False)
                Context.ApplicationInstance.CompleteRequest()

            Case LoginStatus.LockedOut
                Dim minutes = 1
                If result.LockoutUntil.HasValue Then
                    minutes = Math.Max(1, CInt(Math.Ceiling((result.LockoutUntil.Value - Date.Now).TotalMinutes)))
                End If
                ShowMessage("Demasiados intentos fallidos. Vuelve a intentarlo en " & minutes.ToString(CultureInfo.InvariantCulture) & " min.", True)

            Case LoginStatus.Disabled
                ShowMessage("Tu cuenta está desactivada. Habla con un administrador del club.", True)

            Case Else
                ShowMessage("Email o contraseña incorrectos.", True)
        End Select
    End Sub

    Private Sub ShowMessage(text As String, isError As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "ft-message" & If(isError, " is-error", "")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

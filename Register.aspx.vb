Imports System.Globalization
Imports System.Web

Public Class Register
    Inherits Page

    Protected Sub btnRegister_Click(sender As Object, e As EventArgs)
        Dim email = UserService.NormalizeEmail(txtEmail.Text)
        Dim password = txtPassword.Text
        Dim confirm = txtConfirm.Text

        If Not UserService.IsValidEmail(email) Then
            ShowError("Escribe un email válido.")
            Return
        End If
        If password.Length < PasswordHasher.MinLength Then
            ShowError("La contraseña debe tener al menos " & PasswordHasher.MinLength.ToString(CultureInfo.InvariantCulture) & " caracteres.")
            Return
        End If
        If Not String.Equals(password, confirm, StringComparison.Ordinal) Then
            ShowError("Las contraseñas no coinciden.")
            Return
        End If
        If UserService.EmailExists(email) Then
            ShowError("Ya existe una cuenta con ese email. ¿Quieres iniciar sesión?")
            Return
        End If

        Dim userId As Integer
        Try
            userId = UserService.Register(email, password)
        Catch ex As InvalidOperationException
            ShowError(ex.Message)
            Return
        Catch ex As ArgumentException
            ShowError(ex.Message)
            Return
        End Try

        CurrentUser.SignIn(userId, True) ' 0.122.1: recordada, como «Recordarme» del inicio de sesión.
        Response.Redirect("~/Profile.aspx?welcome=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private Sub ShowError(text As String)
        pnlMessage.Visible = True
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

Imports System.Globalization
Imports System.Web
Imports System.Web.UI.WebControls

Public Class AdminUsers
    Inherits AdminPage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then BindUsers()
    End Sub

    Protected Sub btnSearch_Click(sender As Object, e As EventArgs)
        BindUsers()
    End Sub

    Protected Sub rptUsers_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        Dim userId As Integer
        If Not Integer.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.None, CultureInfo.InvariantCulture, userId) Then Return
        Dim actorId = AdminUser.UserId
        Dim target = UserService.GetById(userId)
        If target Is Nothing Then
            ShowMessage("Ese usuario ya no existe.", True)
            BindUsers()
            Return
        End If
        Dim name = target.NameOrEmail

        Try
            Select Case e.CommandName
                Case "GrantAdmin"
                    UserService.SetAdmin(actorId, userId, True)
                    ShowMessage(name & " ahora es administrador.", False)
                Case "RevokeAdmin"
                    UserService.SetAdmin(actorId, userId, False)
                    ShowMessage(name & " ya no es administrador.", False)
                Case "Disable"
                    UserService.SetDisabled(actorId, userId, True)
                    ShowMessage("Cuenta de " & name & " desactivada. Su sesión se cerrará en su próxima visita.", False)
                Case "Enable"
                    UserService.SetDisabled(actorId, userId, False)
                    ShowMessage("Cuenta de " & name & " reactivada.", False)
                Case "Unlock"
                    UserService.Unlock(userId)
                    ShowMessage("Cuenta de " & name & " desbloqueada.", False)
                Case "ResetPassword"
                    Dim temporary = UserService.ResetPassword(actorId, userId)
                    pnlMessage.Visible = True
                    pnlMessage.CssClass = "form-message is-visible is-success"
                    litMessage.Text = "Contraseña temporal de <strong>" & HttpUtility.HtmlEncode(name) & "</strong>: " &
                        "<code class=""temp-password"">" & HttpUtility.HtmlEncode(temporary) & "</code><br />" &
                        "Dásela en persona; solo se muestra ahora. Al entrar con ella podrá cambiarla en <em>Mi perfil → Cambiar contraseña</em>."
            End Select
        Catch ex As InvalidOperationException
            ShowMessage(ex.Message, True)
        End Try

        BindUsers()
    End Sub

    Private Sub BindUsers()
        Dim users = UserService.GetAdminUsers(AdminUser.UserId, txtSearch.Text)
        rptUsers.DataSource = users
        rptUsers.DataBind()
        pnlEmpty.Visible = users.Count = 0

        Dim admins = users.Where(Function(u) u.IsAdmin).Count()
        Dim disabled = users.Where(Function(u) u.IsDisabled).Count()
        Dim parts As New List(Of String) From {
            users.Count.ToString(CultureInfo.InvariantCulture) & If(users.Count = 1, " usuario", " usuarios"),
            admins.ToString(CultureInfo.InvariantCulture) & If(admins = 1, " admin", " admins")
        }
        If disabled > 0 Then parts.Add(disabled.ToString(CultureInfo.InvariantCulture) & If(disabled = 1, " desactivada", " desactivadas"))
        litCount.Text = HttpUtility.HtmlEncode(String.Join(" · ", parts))
    End Sub

    Private Sub ShowMessage(text As String, warning As Boolean)
        pnlMessage.Visible = True
        pnlMessage.CssClass = "form-message is-visible" & If(warning, " is-warning", " is-success")
        litMessage.Text = HttpUtility.HtmlEncode(text)
    End Sub

End Class

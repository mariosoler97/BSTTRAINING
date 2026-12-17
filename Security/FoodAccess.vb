''' <summary>
''' Quién puede usar MA'S FOOD TRUCKER (carpeta Food/). Mientras está en pruebas, solo los administradores;
''' para abrirlo a todos basta con poner AdminOnly = False. La cuenta (registro, login, perfil) es la de BST Training.
''' </summary>
Public NotInheritable Class FoodAccess

    Private Sub New()
    End Sub

    Public Const AppName As String = "MA'S FOOD TRUCKER"

    ''' <summary>True: solo administradores (Users.IsAdmin = 1).</summary>
    Public Shared ReadOnly AdminOnly As Boolean = True

    Public Shared Function CanUse(user As AppUser) As Boolean
        If user Is Nothing OrElse user.IsDisabled OrElse Not user.ProfileCompleted OrElse user.MustChangePassword Then Return False
        Return user.IsAdmin OrElse Not AdminOnly
    End Function

    ''' <summary>UserId para los PageMethods de Food/; lanza excepción si no hay sesión o no tiene acceso.</summary>
    Public Shared Function RequireUserId() As Integer
        Dim id = CurrentUser.RequireId()
        If Not CanUse(UserService.GetById(id)) Then Throw New UnauthorizedAccessException("No tienes acceso a " & AppName & ".")
        Return id
    End Function

End Class

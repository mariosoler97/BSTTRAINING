Imports System.Globalization
Imports System.Web
Imports System.Web.Security

''' <summary>
''' Acceso al usuario autenticado (Forms Authentication).
''' El nombre de la identidad es el UserId en texto.
''' </summary>
Public NotInheritable Class CurrentUser

    ''' <summary>UserId del usuario autenticado, o 0 si no hay sesión iniciada.</summary>
    Public Shared ReadOnly Property Id As Integer
        Get
            Dim context = HttpContext.Current
            If context Is Nothing OrElse context.User Is Nothing OrElse context.User.Identity Is Nothing Then Return 0
            If Not context.User.Identity.IsAuthenticated Then Return 0
            Dim value As Integer
            If Integer.TryParse(context.User.Identity.Name, NumberStyles.None, CultureInfo.InvariantCulture, value) Then Return value
            Return 0
        End Get
    End Property

    ''' <summary>Igual que <see cref="Id"/>, pero lanza excepción si no hay sesión (para PageMethods).</summary>
    Public Shared Function RequireId() As Integer
        Dim value = Id
        If value <= 0 Then Throw New UnauthorizedAccessException("Tu sesión ha caducado. Vuelve a iniciar sesión.")
        Return value
    End Function

    Public Shared Sub SignIn(userId As Integer, rememberMe As Boolean)
        FormsAuthentication.SetAuthCookie(userId.ToString(CultureInfo.InvariantCulture), rememberMe)
    End Sub

    Public Shared Sub SignOut()
        FormsAuthentication.SignOut()
        Dim context = HttpContext.Current
        If context IsNot Nothing AndAlso context.Session IsNot Nothing Then context.Session.Abandon()
    End Sub

    ''' <summary>Devuelve una URL de retorno local y segura, o la página de inicio.</summary>
    Public Shared Function SafeReturnUrl(raw As String) As String
        If String.IsNullOrWhiteSpace(raw) Then Return "~/Default.aspx"
        If Not raw.StartsWith("/", StringComparison.Ordinal) OrElse raw.StartsWith("//", StringComparison.Ordinal) OrElse raw.Contains("\") Then
            Return "~/Default.aspx"
        End If
        Return raw
    End Function

End Class

Imports System.Web
Imports System.Web.Services
Imports System.Web.Script.Services

''' <summary>
''' Mando del proyector (página pública, también sin iniciar sesión): el móvil escribe el código de 4 cifras
''' que muestra el proyector y pulsa sus botones. Los métodos de esta página los usan los dos lados:
''' el proyector (Scripts/remote-link.js: OpenLink, SyncLink, CloseLink) y el móvil
''' (Scripts/remote-control.js: GetRemoteState, SendRemoteCommand). Ver RemoteControl; nada va a la BD.
''' </summary>
Public Class RemotePage
    Inherits Page

    ' ---- Proyector ----

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function OpenLink(code As String, token As String) As Object
        Dim result = RemoteControl.Open(code, token)
        Return New With {.code = result.Code, .token = result.Token}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SyncLink(code As String, token As String, state As String) As Object
        Dim result = RemoteControl.Sync(code, token, state)
        Return New With {.ok = result.Ok, .commands = result.Commands, .remote = result.RemoteConnected, .login = result.Login}
    End Function

    ''' <summary>
    ''' El proyector recoge el inicio de sesión pedido desde el móvil y queda con esa cuenta (cookie de sesión,
    ''' no persistente: al cerrar el navegador del proyector se cierra). Devuelve la página a la que ir.
    ''' </summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function ClaimLogin(code As String, token As String) As Object
        Dim userId = RemoteControl.ClaimLogin(code, token)
        Dim user = If(userId > 0, UserService.GetById(userId), Nothing)
        If user Is Nothing OrElse user.IsDisabled Then Return New With {.ok = False, .url = ""}
        CurrentUser.SignIn(user.UserId, False)
        Return New With {.ok = True, .url = VirtualPathUtility.ToAbsolute("~/Default.aspx")}
    End Function

    ''' <summary>El proyector cierra su sesión porque se lo han pedido desde el móvil (orden «logout»).</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SignOutProjector() As Object
        CurrentUser.SignOut()
        Return New With {.url = VirtualPathUtility.ToAbsolute("~/Login.aspx")}
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function CloseLink(code As String, token As String) As String
        RemoteControl.Close(code, token)
        Return "ok"
    End Function

    ' ---- Móvil ----

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function GetRemoteState(code As String) As Object
        Return ToJson(RemoteControl.GetState(code, ClientKey()))
    End Function

    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function SendRemoteCommand(code As String, command As String) As Object
        Return ToJson(RemoteControl.SendCommand(code, command, ClientKey()))
    End Function

    ''' <summary>El móvil, con su sesión iniciada, inicia la misma cuenta en el proyector.</summary>
    <WebMethod(EnableSession:=False)>
    <ScriptMethod(ResponseFormat:=ResponseFormat.Json)>
    Public Shared Function LoginProjector(code As String) As Object
        Dim userId = CurrentUser.Id
        Dim user = If(userId > 0, UserService.GetById(userId), Nothing)
        If user Is Nothing OrElse user.IsDisabled Then
            Return New With {.ok = False, .reason = "auth", .online = False, .state = ""}
        End If
        Return ToJson(RemoteControl.RequestLogin(code, user.UserId, ClientKey()))
    End Function

    ' ---- Página ----

    ''' <summary>Nombre de la cuenta del móvil (vacío si no ha iniciado sesión).</summary>
    Protected ReadOnly Property SignedInName As String
        Get
            Dim userId = CurrentUser.Id
            If userId <= 0 Then Return ""
            Dim user = UserService.GetById(userId)
            Return If(user Is Nothing, "", user.NameOrEmail)
        End Get
    End Property

    ''' <summary>Inicio de sesión en el móvil que vuelve aquí para iniciarla también en el proyector.</summary>
    Protected ReadOnly Property LoginUrl As String
        Get
            Return ResolveUrl("~/Login.aspx") & "?ReturnUrl=" & HttpUtility.UrlEncode(ResolveUrl("~/Remote.aspx") & "?login=1")
        End Get
    End Property

    Private Shared Function ToJson(state As RemoteControl.RemoteState) As Object
        Return New With {.ok = state.Ok, .reason = state.Error, .online = state.Online, .state = state.State}
    End Function

    ''' <summary>Dirección del cliente, solo para frenar intentos de código al azar (se queda en memoria unos minutos).</summary>
    Private Shared Function ClientKey() As String
        Dim context = HttpContext.Current
        Return If(context Is Nothing, "", If(context.Request.UserHostAddress, ""))
    End Function

End Class

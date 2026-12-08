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
        Return New With {.ok = result.Ok, .commands = result.Commands, .remote = result.RemoteConnected}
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

    Private Shared Function ToJson(state As RemoteControl.RemoteState) As Object
        Return New With {.ok = state.Ok, .reason = state.Error, .online = state.Online, .state = state.State}
    End Function

    ''' <summary>Dirección del cliente, solo para frenar intentos de código al azar (se queda en memoria unos minutos).</summary>
    Private Shared Function ClientKey() As String
        Dim context = HttpContext.Current
        Return If(context Is Nothing, "", If(context.Request.UserHostAddress, ""))
    End Function

End Class

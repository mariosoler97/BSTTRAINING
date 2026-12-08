Imports System.Collections.Concurrent
Imports System.Security.Cryptography

''' <summary>
''' Mando a distancia del modo proyector: el proyector abre una sesión con un código de 4 cifras, publica
''' cada segundo el estado de su temporizador y recoge las órdenes; el móvil (Remote.aspx, sin iniciar
''' sesión) se conecta con el código, ve el estado y envía órdenes (los botones del reproductor).
''' Todo vive solo en memoria y caduca solo: no se guarda nada en la base de datos. Si la aplicación se
''' reinicia, el proyector vuelve a registrar el mismo código en su siguiente sincronización.
''' </summary>
Public NotInheritable Class RemoteControl

    ''' <summary>Botones del reproductor que el móvil puede pulsar (el proyector solo pulsa los que tiene visibles).</summary>
    Public Shared ReadOnly AllowedCommands As New HashSet(Of String)(StringComparer.Ordinal) From {
        "startWorkout", "wpPause", "wpSkip", "wpSkipExercise", "wpSkipBlock", "wpStop", "wpDone",
        "itStart", "itPause", "itSkip", "itStop", "itRestart",
        "logout"
    }

    Private Const MaxStateLength As Integer = 4000
    Private Const MaxQueuedCommands As Integer = 10
    Private Const MaxSessions As Integer = 2000
    Private Shared ReadOnly SessionLifetime As TimeSpan = TimeSpan.FromMinutes(30)
    Private Shared ReadOnly ProjectorOnlineWindow As TimeSpan = TimeSpan.FromSeconds(8)
    Private Shared ReadOnly RemoteOnlineWindow As TimeSpan = TimeSpan.FromSeconds(6)
    ''' <summary>Tiempo que tiene el proyector para recoger un inicio de sesión pedido desde el móvil.</summary>
    Private Shared ReadOnly LoginGrantWindow As TimeSpan = TimeSpan.FromSeconds(60)

    ' Intentos fallidos de código por dirección: solo en memoria y solo para frenar a quien pruebe códigos al azar.
    Private Const MaxFailedAttempts As Integer = 15
    Private Shared ReadOnly FailedWindow As TimeSpan = TimeSpan.FromMinutes(10)

    Private NotInheritable Class Session
        Public Code As String
        Public Token As String
        Public State As String = ""
        Public ReadOnly Commands As New Queue(Of String)
        Public LastProjectorUtc As DateTime
        Public LastRemoteUtc As DateTime = DateTime.MinValue
        ''' <summary>Usuario que ha pedido desde el móvil iniciar sesión en el proyector (0 = ninguno).</summary>
        Public PendingLoginUserId As Integer
        Public PendingLoginUtc As DateTime
    End Class

    Private NotInheritable Class Attempts
        Public Count As Integer
        Public WindowStartUtc As DateTime
    End Class

    Private Shared ReadOnly Sessions As New ConcurrentDictionary(Of String, Session)(StringComparer.Ordinal)
    Private Shared ReadOnly Failures As New ConcurrentDictionary(Of String, Attempts)(StringComparer.Ordinal)
    Private Shared ReadOnly Random As RandomNumberGenerator = RandomNumberGenerator.Create()

    Public Class OpenResult
        Public Property Code As String
        Public Property Token As String
    End Class

    Public Class SyncResult
        Public Property Ok As Boolean
        Public Property Commands As New List(Of String)
        Public Property RemoteConnected As Boolean
        ''' <summary>Hay un inicio de sesión pendiente: el proyector debe recogerlo con ClaimLogin.</summary>
        Public Property Login As Boolean
    End Class

    Public Class RemoteState
        Public Property Ok As Boolean
        ''' <summary>"code" (código incorrecto o caducado) o "limit" (demasiados intentos).</summary>
        Public Property [Error] As String
        Public Property Online As Boolean
        Public Property State As String
    End Class

    ' ---------------------------------------------------------------- Proyector

    ''' <summary>
    ''' Abre (o recupera) la sesión del proyector. Si trae un código y su clave y el código está libre o es
    ''' suyo, lo conserva (cambio de página o reinicio de la aplicación); si no, recibe un código nuevo.
    ''' </summary>
    Public Shared Function Open(code As String, token As String) As OpenResult
        Sweep()
        Dim now = DateTime.UtcNow
        If IsValidCode(code) AndAlso IsValidToken(token) Then
            Dim existing As Session = Nothing
            If Sessions.TryGetValue(code, existing) Then
                If String.Equals(existing.Token, token, StringComparison.Ordinal) Then
                    SyncLock existing
                        existing.LastProjectorUtc = now
                    End SyncLock
                    Return New OpenResult With {.Code = code, .Token = token}
                End If
            ElseIf Sessions.TryAdd(code, New Session With {.Code = code, .Token = token, .LastProjectorUtc = now}) Then
                Return New OpenResult With {.Code = code, .Token = token}
            End If
        End If

        If Sessions.Count >= MaxSessions Then Throw New InvalidOperationException("Hay demasiadas sesiones de mando abiertas.")
        Dim newToken = RandomHex(16)
        For attempt = 1 To 200
            Dim candidate = RandomCode()
            If Sessions.TryAdd(candidate, New Session With {.Code = candidate, .Token = newToken, .LastProjectorUtc = now}) Then
                Return New OpenResult With {.Code = candidate, .Token = newToken}
            End If
        Next
        Throw New InvalidOperationException("No hay códigos libres.")
    End Function

    ''' <summary>El proyector publica su estado y recoge las órdenes pendientes.</summary>
    Public Shared Function Sync(code As String, token As String, state As String) As SyncResult
        Dim session As Session = Nothing
        If Not IsValidCode(code) OrElse Not Sessions.TryGetValue(code, session) OrElse
           Not String.Equals(session.Token, token, StringComparison.Ordinal) Then
            Return New SyncResult With {.Ok = False}
        End If
        Dim result As New SyncResult With {.Ok = True}
        SyncLock session
            session.LastProjectorUtc = DateTime.UtcNow
            If state IsNot Nothing AndAlso state.Length <= MaxStateLength Then session.State = state
            While session.Commands.Count > 0
                result.Commands.Add(session.Commands.Dequeue())
            End While
            result.RemoteConnected = DateTime.UtcNow - session.LastRemoteUtc < RemoteOnlineWindow
            result.Login = HasFreshLogin(session)
        End SyncLock
        Return result
    End Function

    ''' <summary>El proyector cierra la sesión (al desactivar el modo proyector).</summary>
    Public Shared Sub Close(code As String, token As String)
        Dim session As Session = Nothing
        If IsValidCode(code) AndAlso Sessions.TryGetValue(code, session) AndAlso
           String.Equals(session.Token, token, StringComparison.Ordinal) Then
            Sessions.TryRemove(code, session)
        End If
    End Sub

    ''' <summary>
    ''' El proyector recoge el inicio de sesión pedido desde el móvil: devuelve el UserId (una sola vez y solo
    ''' durante LoginGrantWindow) o 0. Solo lo puede recoger quien tiene la clave secreta del proyector.
    ''' </summary>
    Public Shared Function ClaimLogin(code As String, token As String) As Integer
        Dim session As Session = Nothing
        If Not IsValidCode(code) OrElse Not Sessions.TryGetValue(code, session) OrElse
           Not String.Equals(session.Token, token, StringComparison.Ordinal) Then
            Return 0
        End If
        SyncLock session
            Dim userId = If(HasFreshLogin(session), session.PendingLoginUserId, 0)
            session.PendingLoginUserId = 0
            Return userId
        End SyncLock
    End Function

    Private Shared Function HasFreshLogin(session As Session) As Boolean
        Return session.PendingLoginUserId > 0 AndAlso DateTime.UtcNow - session.PendingLoginUtc < LoginGrantWindow
    End Function

    ' ---------------------------------------------------------------- Móvil

    ''' <summary>Estado del proyector para el móvil. Cuenta como intento fallido si el código no existe.</summary>
    Public Shared Function GetState(code As String, clientKey As String) As RemoteState
        If IsBlocked(clientKey) Then Return New RemoteState With {.Ok = False, .Error = "limit"}
        Dim session As Session = Nothing
        If Not IsValidCode(code) OrElse Not Sessions.TryGetValue(code, session) Then
            RegisterFailure(clientKey)
            Return New RemoteState With {.Ok = False, .Error = "code"}
        End If
        SyncLock session
            session.LastRemoteUtc = DateTime.UtcNow
            Return New RemoteState With {
                .Ok = True,
                .Online = DateTime.UtcNow - session.LastProjectorUtc < ProjectorOnlineWindow,
                .State = session.State
            }
        End SyncLock
    End Function

    ''' <summary>El móvil envía una orden (uno de AllowedCommands).</summary>
    Public Shared Function SendCommand(code As String, command As String, clientKey As String) As RemoteState
        If IsBlocked(clientKey) Then Return New RemoteState With {.Ok = False, .Error = "limit"}
        Dim session As Session = Nothing
        If Not IsValidCode(code) OrElse Not Sessions.TryGetValue(code, session) Then
            RegisterFailure(clientKey)
            Return New RemoteState With {.Ok = False, .Error = "code"}
        End If
        If command Is Nothing OrElse Not AllowedCommands.Contains(command) Then
            Return New RemoteState With {.Ok = False, .Error = "command"}
        End If
        SyncLock session
            session.LastRemoteUtc = DateTime.UtcNow
            If session.Commands.Count < MaxQueuedCommands Then session.Commands.Enqueue(command)
            Return New RemoteState With {.Ok = True, .Online = DateTime.UtcNow - session.LastProjectorUtc < ProjectorOnlineWindow, .State = session.State}
        End SyncLock
    End Function

    ''' <summary>
    ''' El móvil, con la sesión iniciada, pide iniciar la misma sesión en el proyector. El UserId sale siempre
    ''' de la sesión autenticada del móvil (nunca de lo que envía el navegador).
    ''' </summary>
    Public Shared Function RequestLogin(code As String, userId As Integer, clientKey As String) As RemoteState
        If IsBlocked(clientKey) Then Return New RemoteState With {.Ok = False, .Error = "limit"}
        Dim session As Session = Nothing
        If Not IsValidCode(code) OrElse Not Sessions.TryGetValue(code, session) Then
            RegisterFailure(clientKey)
            Return New RemoteState With {.Ok = False, .Error = "code"}
        End If
        If userId <= 0 Then Return New RemoteState With {.Ok = False, .Error = "auth"}
        SyncLock session
            session.LastRemoteUtc = DateTime.UtcNow
            session.PendingLoginUserId = userId
            session.PendingLoginUtc = DateTime.UtcNow
            Return New RemoteState With {.Ok = True, .Online = DateTime.UtcNow - session.LastProjectorUtc < ProjectorOnlineWindow, .State = session.State}
        End SyncLock
    End Function

    ' ---------------------------------------------------------------- Ayudantes

    Private Shared Function IsValidCode(code As String) As Boolean
        Return code IsNot Nothing AndAlso code.Length = 4 AndAlso code.All(Function(c) c >= "0"c AndAlso c <= "9"c)
    End Function

    Private Shared Function IsValidToken(token As String) As Boolean
        Return token IsNot Nothing AndAlso token.Length = 32 AndAlso token.All(Function(c) Uri.IsHexDigit(c))
    End Function

    Private Shared Function RandomCode() As String
        Dim bytes(3) As Byte
        SyncLock Random
            Random.GetBytes(bytes)
        End SyncLock
        ' 1000-9999: sin ceros a la izquierda, más fácil de dictar.
        Return (1000 + CInt(BitConverter.ToUInt32(bytes, 0) Mod 9000UI)).ToString(Globalization.CultureInfo.InvariantCulture)
    End Function

    Private Shared Function RandomHex(byteCount As Integer) As String
        Dim bytes(byteCount - 1) As Byte
        SyncLock Random
            Random.GetBytes(bytes)
        End SyncLock
        Return String.Concat(bytes.Select(Function(b) b.ToString("x2", Globalization.CultureInfo.InvariantCulture)))
    End Function

    Private Shared Function IsBlocked(clientKey As String) As Boolean
        Dim entry As Attempts = Nothing
        If String.IsNullOrEmpty(clientKey) OrElse Not Failures.TryGetValue(clientKey, entry) Then Return False
        SyncLock entry
            If DateTime.UtcNow - entry.WindowStartUtc > FailedWindow Then Return False
            Return entry.Count >= MaxFailedAttempts
        End SyncLock
    End Function

    Private Shared Sub RegisterFailure(clientKey As String)
        If String.IsNullOrEmpty(clientKey) Then Return
        Dim entry = Failures.GetOrAdd(clientKey, Function(k) New Attempts With {.WindowStartUtc = DateTime.UtcNow})
        SyncLock entry
            If DateTime.UtcNow - entry.WindowStartUtc > FailedWindow Then
                entry.WindowStartUtc = DateTime.UtcNow
                entry.Count = 0
            End If
            entry.Count += 1
        End SyncLock
    End Sub

    ''' <summary>Quita las sesiones sin actividad del proyector y los contadores de intentos viejos.</summary>
    Private Shared Sub Sweep()
        Dim now = DateTime.UtcNow
        For Each pair In Sessions
            If now - pair.Value.LastProjectorUtc > SessionLifetime Then
                Dim removed As Session = Nothing
                Sessions.TryRemove(pair.Key, removed)
            End If
        Next
        For Each pair In Failures
            If now - pair.Value.WindowStartUtc > FailedWindow Then
                Dim removed As Attempts = Nothing
                Failures.TryRemove(pair.Key, removed)
            End If
        Next
    End Sub

End Class

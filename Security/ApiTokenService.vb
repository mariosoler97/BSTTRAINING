Imports System.Collections.Concurrent
Imports System.Data
Imports System.Security.Cryptography
Imports System.Text

''' <summary>Fecha de creación y último uso del token de la API de un usuario.</summary>
Public Class ApiTokenInfo
    Public Property CreatedAt As DateTime?
    Public Property LastUsedAt As DateTime?

    Public ReadOnly Property HasToken As Boolean
        Get
            Return CreatedAt.HasValue
        End Get
    End Property
End Class

''' <summary>
''' Tokens de la API (Api/Sessions.ashx). De momento solo para administradores: cada admin tiene como mucho
''' uno, lo genera en AdminApi.aspx, se muestra una sola vez y solo se guarda su hash SHA-256
''' (Users.ApiTokenHash). Es aleatorio de 256 bits, así que basta un hash rápido (no es una contraseña).
''' El token identifica al admin; el correo indica qué usuario se consulta. Si deja de ser admin o se
''' desactiva, el token deja de valer. Los intentos fallidos se limitan por IP (solo en memoria).
''' </summary>
Public NotInheritable Class ApiTokenService

    Private Sub New()
    End Sub

    Public Const Prefix As String = "bst_"
    Private Const MaxFailures As Integer = 10
    Private Shared ReadOnly FailureWindow As TimeSpan = TimeSpan.FromMinutes(10)
    Private Shared ReadOnly Failures As New ConcurrentDictionary(Of String, Tuple(Of Integer, DateTime))(StringComparer.Ordinal)

    ''' <summary>Crea un token nuevo (el anterior deja de valer) y lo devuelve en claro: no se puede recuperar después.</summary>
    Public Shared Function Generate(userId As Integer) As String
        Dim user = UserService.GetById(userId)
        If user Is Nothing OrElse Not user.IsAdmin Then Throw New UnauthorizedAccessException("Solo los administradores pueden tener un token de la API.")
        Dim bytes(31) As Byte
        Using rng = RandomNumberGenerator.Create()
            rng.GetBytes(bytes)
        End Using
        Dim token = Prefix & Convert.ToBase64String(bytes).TrimEnd("="c).Replace("+"c, "-"c).Replace("/"c, "_"c)
        Db.Execute("UPDATE dbo.Users SET ApiTokenHash = @Hash, ApiTokenCreatedAt = SYSDATETIME(), ApiTokenLastUsedAt = NULL WHERE UserId = @UserId",
                   New SqlClient.SqlParameter("@Hash", SqlDbType.VarBinary, 32) With {.Value = Hash(token)},
                   Db.Param("@UserId", userId))
        Return token
    End Function

    Public Shared Sub Revoke(userId As Integer)
        Db.Execute("UPDATE dbo.Users SET ApiTokenHash = NULL, ApiTokenCreatedAt = NULL, ApiTokenLastUsedAt = NULL WHERE UserId = @UserId",
                   Db.Param("@UserId", userId))
    End Sub

    Public Shared Function GetInfo(userId As Integer) As ApiTokenInfo
        Dim table = Db.Query("SELECT ApiTokenCreatedAt, ApiTokenLastUsedAt FROM dbo.Users WHERE UserId = @UserId AND ApiTokenHash IS NOT NULL",
                             Db.Param("@UserId", userId))
        Dim info As New ApiTokenInfo
        If table.Rows.Count > 0 Then
            Dim row = table.Rows(0)
            If Not Convert.IsDBNull(row("ApiTokenCreatedAt")) Then info.CreatedAt = Convert.ToDateTime(row("ApiTokenCreatedAt"))
            If Not Convert.IsDBNull(row("ApiTokenLastUsedAt")) Then info.LastUsedAt = Convert.ToDateTime(row("ApiTokenLastUsedAt"))
        End If
        Return info
    End Function

    ''' <summary>UserId del administrador (activo) dueño del token; 0 si el token no vale.</summary>
    Public Shared Function ValidateAdmin(token As String) As Integer
        Dim cleanToken = If(token, "").Trim()
        If Not cleanToken.StartsWith(Prefix, StringComparison.Ordinal) OrElse cleanToken.Length > 100 Then Return 0
        Dim given = Hash(cleanToken)
        Dim table = Db.Query(
            "SELECT UserId, ApiTokenHash FROM dbo.Users WHERE ApiTokenHash = @Hash AND IsAdmin = 1 AND IsDisabled = 0",
            New SqlClient.SqlParameter("@Hash", SqlDbType.VarBinary, 32) With {.Value = given})
        If table.Rows.Count <> 1 Then Return 0
        Dim row = table.Rows(0)
        If Not FixedTimeEquals(given, DirectCast(row("ApiTokenHash"), Byte())) Then Return 0

        Dim userId = Db.IntValue(row, "UserId")
        Db.Execute("UPDATE dbo.Users SET ApiTokenLastUsedAt = SYSDATETIME() WHERE UserId = @UserId", Db.Param("@UserId", userId))
        Return userId
    End Function

    ''' <summary>UserId del usuario con ese correo (cualquiera, también desactivado); 0 si no existe.</summary>
    Public Shared Function FindUserId(email As String) As Integer
        Dim cleanEmail = UserService.NormalizeEmail(email)
        If cleanEmail.Length = 0 Then Return 0
        Return Db.Scalar(Of Integer)("SELECT ISNULL(MAX(UserId), 0) FROM dbo.Users WHERE Email = @Email", Db.Param("@Email", cleanEmail))
    End Function

    ''' <summary>Demasiados intentos fallidos desde esta IP en los últimos 10 minutos.</summary>
    Public Shared Function IsBlocked(ip As String) As Boolean
        Dim entry As Tuple(Of Integer, DateTime) = Nothing
        If Not Failures.TryGetValue(If(ip, ""), entry) Then Return False
        If DateTime.UtcNow - entry.Item2 > FailureWindow Then
            Failures.TryRemove(If(ip, ""), entry)
            Return False
        End If
        Return entry.Item1 >= MaxFailures
    End Function

    Public Shared Sub RegisterFailure(ip As String)
        Dim now = DateTime.UtcNow
        Failures.AddOrUpdate(If(ip, ""), Tuple.Create(1, now),
                             Function(key, old) If(now - old.Item2 > FailureWindow, Tuple.Create(1, now), Tuple.Create(old.Item1 + 1, old.Item2)))
        ' Limpieza ocasional para que el diccionario no crezca sin límite.
        If Failures.Count > 5000 Then
            For Each pair In Failures.Where(Function(p) now - p.Value.Item2 > FailureWindow).ToList()
                Dim removed As Tuple(Of Integer, DateTime) = Nothing
                Failures.TryRemove(pair.Key, removed)
            Next
        End If
    End Sub

    Public Shared Sub ClearFailures(ip As String)
        Dim removed As Tuple(Of Integer, DateTime) = Nothing
        Failures.TryRemove(If(ip, ""), removed)
    End Sub

    Private Shared Function Hash(token As String) As Byte()
        Using sha = SHA256.Create()
            Return sha.ComputeHash(Encoding.UTF8.GetBytes(token))
        End Using
    End Function

    Private Shared Function FixedTimeEquals(a As Byte(), b As Byte()) As Boolean
        If a Is Nothing OrElse b Is Nothing OrElse a.Length <> b.Length Then Return False
        Dim diff = 0
        For i = 0 To a.Length - 1
            diff = diff Or (CInt(a(i)) Xor CInt(b(i)))
        Next
        Return diff = 0
    End Function

End Class

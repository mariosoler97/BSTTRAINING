Imports System.Globalization
Imports System.Security.Cryptography

''' <summary>
''' Hash de contraseñas con PBKDF2-SHA256 y sal aleatoria.
''' Formato guardado: PBKDF2-SHA256$iteraciones$salBase64$hashBase64
''' </summary>
Public NotInheritable Class PasswordHasher

    Private Const Prefix As String = "PBKDF2-SHA256"
    Private Const Iterations As Integer = 120000
    Private Const SaltSize As Integer = 16
    Private Const HashSize As Integer = 32

    Public Const MinLength As Integer = 8

    ''' <summary>Contraseña temporal aleatoria de 12 caracteres, sin caracteres ambiguos (0/O, 1/l/I).</summary>
    Public Shared Function GenerateTemporaryPassword() As String
        Const Alphabet As String = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789"
        Dim bytes(11) As Byte
        Using rng = RandomNumberGenerator.Create()
            rng.GetBytes(bytes)
        End Using
        Dim chars(11) As Char
        For index = 0 To 11
            chars(index) = Alphabet(bytes(index) Mod Alphabet.Length)
        Next
        Return New String(chars)
    End Function

    Public Shared Function Hash(password As String) As String
        If password Is Nothing Then Throw New ArgumentNullException(NameOf(password))
        Dim salt(SaltSize - 1) As Byte
        Using rng = RandomNumberGenerator.Create()
            rng.GetBytes(salt)
        End Using
        Dim derived = Derive(password, salt, Iterations)
        Return Prefix & "$" & Iterations.ToString(CultureInfo.InvariantCulture) & "$" &
               Convert.ToBase64String(salt) & "$" & Convert.ToBase64String(derived)
    End Function

    Public Shared Function Verify(password As String, stored As String) As Boolean
        If password Is Nothing OrElse String.IsNullOrEmpty(stored) Then Return False
        Dim parts = stored.Split("$"c)
        If parts.Length <> 4 OrElse parts(0) <> Prefix Then Return False

        Dim iterationCount As Integer
        If Not Integer.TryParse(parts(1), NumberStyles.None, CultureInfo.InvariantCulture, iterationCount) OrElse iterationCount < 1 Then Return False

        Dim salt As Byte()
        Dim expected As Byte()
        Try
            salt = Convert.FromBase64String(parts(2))
            expected = Convert.FromBase64String(parts(3))
        Catch ex As FormatException
            Return False
        End Try

        Dim actual = Derive(password, salt, iterationCount, expected.Length)
        Return FixedTimeEquals(actual, expected)
    End Function

    ''' <summary>Hash ficticio para igualar el tiempo de respuesta cuando el email no existe.</summary>
    Public Shared ReadOnly DummyHash As String = Hash(Guid.NewGuid().ToString("N"))

    Private Shared Function Derive(password As String, salt As Byte(), iterationCount As Integer, Optional size As Integer = HashSize) As Byte()
        Using pbkdf2 As New Rfc2898DeriveBytes(password, salt, iterationCount, HashAlgorithmName.SHA256)
            Return pbkdf2.GetBytes(size)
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

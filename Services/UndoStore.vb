Imports System.Web
Imports System.Web.Caching

''' <summary>
''' «Deshacer» (0.163): guarda en memoria, dos minutos y para un solo uso, cómo recuperar lo que el usuario acaba de quitar.
''' El navegador solo recibe una clave al azar, nunca los datos, y la clave solo sirve al mismo usuario. No usa la BD: si la
''' aplicación se reinicia en ese rato, ya no se puede deshacer.
''' </summary>
Public NotInheritable Class UndoStore
    Private Sub New()
    End Sub

    Private Const Minutes As Integer = 2

    ''' <summary>Guarda la acción que lo deshace (devuelve el error o "") y devuelve su clave.</summary>
    Public Shared Function Save(userId As Integer, restore As Func(Of String)) As String
        Dim token = Guid.NewGuid().ToString("N")
        HttpRuntime.Cache.Insert(KeyOf(userId, token), restore, Nothing, Date.UtcNow.AddMinutes(Minutes), Cache.NoSlidingExpiration)
        Return token
    End Function

    ''' <summary>Deshace. Devuelve el error o "".</summary>
    Public Shared Function Run(userId As Integer, token As String) As String
        ' Remove lo saca de la caché: dos pulsaciones no lo recuperan dos veces.
        Dim restore = TryCast(HttpRuntime.Cache.Remove(KeyOf(userId, If(token, ""))), Func(Of String))
        If restore Is Nothing Then Return "Ya no se puede deshacer."
        Return restore()
    End Function

    Private Shared Function KeyOf(userId As Integer, token As String) As String
        Return "undo:" & userId.ToString(System.Globalization.CultureInfo.InvariantCulture) & ":" & token
    End Function
End Class

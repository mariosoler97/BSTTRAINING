Imports System.Globalization
Imports System.IO
Imports System.Web
Imports System.Web.Hosting

''' <summary>
''' URLs de archivos estáticos con versión (?v=fecha de modificación) para que el navegador
''' descargue la nueva versión de CSS/JS en cuanto cambian, en lugar de usar la copia en caché.
''' La fecha se consulta en cada petición (es una lectura de metadatos muy barata), así que
''' también funciona si en producción se sustituye solo el archivo sin reiniciar la aplicación.
''' </summary>
Public NotInheritable Class AppAssets

    Private Shared ReadOnly StartupVersion As String = Date.UtcNow.Ticks.ToString("x", CultureInfo.InvariantCulture)

    Public Shared Function Url(virtualPath As String) As String
        Return VirtualPathUtility.ToAbsolute(virtualPath) & "?v=" & ComputeVersion(virtualPath)
    End Function

    Private Shared Function ComputeVersion(virtualPath As String) As String
        Try
            Dim physical = HostingEnvironment.MapPath(virtualPath)
            If physical IsNot Nothing AndAlso File.Exists(physical) Then
                Return File.GetLastWriteTimeUtc(physical).Ticks.ToString("x", CultureInfo.InvariantCulture)
            End If
        Catch ex As Exception
            ' Si no se puede leer la fecha, se usa una versión fija por arranque.
        End Try
        Return StartupVersion
    End Function

End Class

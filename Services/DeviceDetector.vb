Imports System.Text.RegularExpressions
Imports System.Web

''' <summary>
''' Decide si una petición viene de un móvil (modo "mobile") o no (modo "desktop").
''' No usa Request.Browser.IsMobileDevice: con las definiciones de navegador de .NET 4.8 falla
''' con muchos móviles actuales. Las tabletas se tratan como escritorio.
''' </summary>
Public NotInheritable Class DeviceDetector

    Public Const Mobile As String = "mobile"
    Public Const Desktop As String = "desktop"

    ''' <summary>Cookie (de sesión, legible por JS) con la detección hecha en el navegador.</summary>
    Public Const ClientHintCookie As String = "forja_view_auto"

    ' Teléfonos: iPhone/iPod, Android con "Mobile" (las tabletas Android no lo llevan) y otros.
    Private Shared ReadOnly PhonePattern As New Regex(
        "iPhone|iPod|Android.+Mobile|Windows Phone|IEMobile|BlackBerry|BB10|Opera Mini|webOS|Mobi",
        RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant Or RegexOptions.Compiled)

    ' Tabletas que llevan "Mobi" en el agente de usuario pero deben verse en escritorio.
    Private Shared ReadOnly TabletPattern As New Regex(
        "iPad|Tablet|PlayBook|Silk|Kindle",
        RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant Or RegexOptions.Compiled)

    ''' <summary>Modo detectado para la petición: primero lo que midió el navegador, luego las cabeceras.</summary>
    Public Shared Function Detect(request As HttpRequest) As String
        If request Is Nothing Then Return Desktop

        Dim fromClient = request.Cookies(ClientHintCookie)
        If fromClient IsNot Nothing AndAlso IsValidMode(fromClient.Value) Then Return fromClient.Value

        ' Client Hint estándar de Chrome/Edge/Opera: "?1" en móviles, "?0" en el resto.
        Dim hint = request.Headers("Sec-CH-UA-Mobile")
        If hint = "?1" Then Return Mobile
        If hint = "?0" Then Return Desktop

        Return FromUserAgent(request.UserAgent)
    End Function

    Public Shared Function FromUserAgent(userAgent As String) As String
        If String.IsNullOrWhiteSpace(userAgent) Then Return Desktop
        If TabletPattern.IsMatch(userAgent) Then Return Desktop
        Return If(PhonePattern.IsMatch(userAgent), Mobile, Desktop)
    End Function

    Public Shared Function IsValidMode(value As String) As Boolean
        Return value = Mobile OrElse value = Desktop
    End Function

End Class

Imports System.Web

''' <summary>
''' GET Food/BrandLogo.ashx?b=clave: logotipo de un supermercado o marca (BrandLogos) servido desde este servidor,
''' así el navegador no pide nada a otras webs. Solo claves de la lista cerrada; requiere sesión (carpeta Food/).
''' Los logotipos no son datos personales: se pueden guardar en caché 7 días. Un SVG se sirve con una CSP
''' «sandbox» para que, abierto directamente, no pueda ejecutar nada.
''' </summary>
Public Class BrandLogoHandler
    Implements IHttpHandler

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return True
        End Get
    End Property

    Public Sub ProcessRequest(context As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim response = context.Response
        response.SuppressFormsAuthenticationRedirect = True
        response.AddHeader("X-Content-Type-Options", "nosniff")
        response.AddHeader("Content-Security-Policy", "default-src 'none'; style-src 'unsafe-inline'; sandbox")

        If Not context.Request.IsAuthenticated Then
            response.StatusCode = 401
            Return
        End If
        Dim key = If(context.Request.QueryString("b"), "").Trim().ToLowerInvariant()
        Dim logo = If(BrandLogos.IsKnownKey(key), BrandLogos.GetLogo(key), Nothing)
        If logo Is Nothing Then
            ' Sin logotipo: la lista enseña la inicial. El navegador recuerda la respuesta un rato.
            response.StatusCode = 404
            response.TrySkipIisCustomErrors = True
            response.ContentType = "text/plain"
            response.Cache.SetCacheability(HttpCacheability.Private)
            response.Cache.SetMaxAge(TimeSpan.FromHours(6))
            Return
        End If
        response.ContentType = logo.ContentType
        response.Cache.SetCacheability(HttpCacheability.Private)
        response.Cache.SetMaxAge(TimeSpan.FromDays(7))
        response.BinaryWrite(logo.Bytes)
    End Sub

End Class

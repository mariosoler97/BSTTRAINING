Imports System.Globalization
Imports System.Web

''' <summary>Token de la API del administrador (ApiTokenService): generar, ver una vez y revocar.</summary>
Public Class AdminApi
    Inherits AdminPage

    ''' <summary>Token recién generado (solo en la respuesta de «Generar»; no se guarda en claro).</summary>
    Protected Property NewToken As String = ""

    Protected ReadOnly Property ApiUrl As String
        Get
            Return Request.Url.GetLeftPart(UriPartial.Authority) & ResolveUrl("~/Api/Sessions.ashx")
        End Get
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then LoadPanel()
    End Sub

    Private Sub LoadPanel()
        Dim info = ApiTokenService.GetInfo(AdminUser.UserId)
        Dim es = CultureInfo.GetCultureInfo("es-ES")
        If info.HasToken Then
            litApiStatus.Text = HttpUtility.HtmlEncode("Tienes un token activo, creado el " & info.CreatedAt.Value.ToString("d 'de' MMMM 'de' yyyy", es) &
                If(info.LastUsedAt.HasValue, " · último uso: " & info.LastUsedAt.Value.ToString("d MMM yyyy, HH:mm", es), " · todavía sin usar") & ".")
        Else
            litApiStatus.Text = "Todavía no tienes ningún token."
        End If
        btnApiGenerate.Text = If(info.HasToken, "Generar uno nuevo", "Generar token")
        btnApiGenerate.OnClientClick = If(info.HasToken, "return confirm('¿Generar un token nuevo? El actual dejará de funcionar.');", "")
        btnApiRevoke.Visible = info.HasToken
    End Sub

    Protected Sub btnApiGenerate_Click(sender As Object, e As EventArgs)
        NewToken = ApiTokenService.Generate(AdminUser.UserId)
        ' La respuesta con el token no se guarda en caché.
        Response.Cache.SetCacheability(HttpCacheability.NoCache)
        Response.Cache.SetNoStore()
        pnlApiToken.Visible = True
        LoadPanel()
    End Sub

    Protected Sub btnApiRevoke_Click(sender As Object, e As EventArgs)
        ApiTokenService.Revoke(AdminUser.UserId)
        pnlApiToken.Visible = False
        LoadPanel()
        ClientScript.RegisterStartupScript(Me.GetType(), "apiRevoked", "document.addEventListener('DOMContentLoaded',function(){if(window.forjaToast){window.forjaToast('Token revocado.');}});", True)
    End Sub

End Class

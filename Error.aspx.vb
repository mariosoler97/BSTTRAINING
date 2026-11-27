''' <summary>Página de error para los usuarios (customErrors en Web.config). El detalle queda en AdminErrors.aspx.</summary>
Public Class ErrorPage
    Inherits Page

    Private _notFound As Boolean

    Public ReadOnly Property Heading As String
        Get
            Return If(_notFound, "No encontramos esa página", "Algo ha fallado")
        End Get
    End Property

    Public ReadOnly Property Text As String
        Get
            Return If(_notFound,
                "Puede que el enlace haya cambiado o que la página ya no exista.",
                "Ha ocurrido un error inesperado. Ya lo hemos registrado para revisarlo. Vuelve a intentarlo en un momento.")
        End Get
    End Property

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        _notFound = Request.QueryString("c") = "404"
        Response.StatusCode = If(_notFound, 404, 500)
        Response.TrySkipIisCustomErrors = True
    End Sub

End Class

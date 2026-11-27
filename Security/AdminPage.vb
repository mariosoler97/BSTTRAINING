Imports System.Web

''' <summary>
''' Página base del panel de administración. Solo entran usuarios con Users.IsAdmin = 1;
''' al resto se les responde 404 para no revelar que la página existe.
''' </summary>
Public Class AdminPage
    Inherits Page

    ''' <summary>Administrador que está usando la página.</summary>
    Protected ReadOnly Property AdminUser As AppUser
        Get
            Dim layout = TryCast(Master, SiteMaster)
            Return If(layout Is Nothing, Nothing, layout.CurrentAppUser)
        End Get
    End Property

    ' El Init del master (que resuelve el usuario y redirige al login) ya se ha ejecutado aquí.
    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)
        Dim user = AdminUser
        If user Is Nothing OrElse Not user.IsAdmin Then
            Throw New HttpException(404, "Página no encontrada.")
        End If
    End Sub

End Class

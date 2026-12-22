''' <summary>
''' Ajustes de MA'S FOOD TRACKER (0.132): tema y animaciones (en el dispositivo, Scripts/food-app.js), instalar la app,
''' cerrar la sesión y la información de los datos. No guarda nada en la base de datos.
''' </summary>
Public Class FoodSettingsPage
    Inherits Page

    Protected ReadOnly Property FoodMasterPage As FoodMaster
        Get
            Return DirectCast(Master, FoodMaster)
        End Get
    End Property

    ''' <summary>Cierra la sesión y vuelve al inicio de sesión de la app (no al de BST Training).</summary>
    Protected Sub btnLogout_Click(sender As Object, e As EventArgs)
        CurrentUser.SignOut()
        Response.Redirect("~/Food/Login.aspx?out=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

End Class

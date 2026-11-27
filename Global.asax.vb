Imports System.Web.Optimization

Public Class Global_asax
    Inherits HttpApplication

    Sub Application_Start(sender As Object, e As EventArgs)
        ' Se desencadena al iniciar la aplicación
        RouteConfig.RegisterRoutes(RouteTable.Routes)
        BundleConfig.RegisterBundles(BundleTable.Bundles)

        Try
            DatabaseInitializer.EnsureCreated()
            Application("DatabaseReady") = True
            Application("DatabaseError") = Nothing
        Catch ex As Exception
            Application("DatabaseReady") = False
            Application("DatabaseError") = ex.Message
            Diagnostics.Trace.TraceError("No se pudo inicializar la base de datos: " & ex.ToString())
        End Try
    End Sub
End Class
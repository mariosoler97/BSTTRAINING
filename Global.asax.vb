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
        ErrorLogService.Cleanup()
    End Sub

    ' Errores no controlados: se registran en dbo.ErrorLog (AdminErrors.aspx); el usuario ve Error.aspx.
    ' Los 404 (páginas inexistentes o de admin para quien no lo es) no se registran.
    Sub Application_Error(sender As Object, e As EventArgs)
        Dim ex = Server.GetLastError()
        Dim http = TryCast(ex, HttpException)
        If http IsNot Nothing AndAlso http.GetHttpCode() = 404 Then Return
        ErrorLogService.Log(ex, Context)
    End Sub
End Class
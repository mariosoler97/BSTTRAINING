Imports System.Web.Routing

Public Module RouteConfig
    Sub RegisterRoutes(ByVal routes As RouteCollection)
        ' Las URLs se sirven con su nombre de archivo .aspx para que los PageMethods
        ' (por ejemplo Day.aspx/CompleteWorkout) funcionen correctamente en IIS.
        ' No se habilitan URLs amigables ni redirecciones automáticas.
    End Sub
End Module

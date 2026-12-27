Imports System.IO
Imports System.Web.Hosting
Imports System.Web.Script.Serialization

''' <summary>
''' Animación 3D de cada ejercicio (0.174). Content/ejercicios-3d/mapa.json dice qué modelo usa cada uno
''' (nombre del catálogo → movimiento); se genera con Tools/ejercicios-3d a partir de un proyecto MIT.
''' Un ejercicio sin modelo sigue con su GIF (Exercises.MediaUrl).
''' </summary>
Public NotInheritable Class Exercise3D

    Private Const MapPath As String = "~/Content/ejercicios-3d/mapa.json"

    Private Shared ReadOnly Map As New Lazy(Of Dictionary(Of String, String))(AddressOf LoadMap)

    ''' <summary>Modelo por la clave del catálogo (no cambia si un admin renombra el ejercicio) o por el nombre; "" si no tiene.</summary>
    Public Shared Function ModelFor(seedKey As String, name As String) As String
        Dim model As String = Nothing
        If Not String.IsNullOrEmpty(seedKey) Then
            Return If(Map.Value.TryGetValue(seedKey, model), model, "")
        End If
        Return If(Map.Value.TryGetValue(If(name, "").Trim(), model), model, "")
    End Function

    ''' <summary>Cuerpo que se dibuja: el del sexo del perfil (sin indicar u otro, el masculino).</summary>
    Public Shared Function BodyFor(sex As String) As String
        Return If(sex = "female", "female", "male")
    End Function

    Private Shared Function LoadMap() As Dictionary(Of String, String)
        Try
            Dim data = New JavaScriptSerializer().Deserialize(Of Dictionary(Of String, String))(File.ReadAllText(HostingEnvironment.MapPath(MapPath)))
            Return New Dictionary(Of String, String)(data, StringComparer.OrdinalIgnoreCase)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidOperationException
            Return New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) ' sin mapa, los GIF de siempre
        End Try
    End Function

End Class

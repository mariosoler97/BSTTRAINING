''' <summary>
''' Vídeo o imagen de demostración de un ejercicio (Exercises.MediaUrl). Solo se aceptan enlaces
''' http(s) absolutos; las imágenes (gif, jpg, png, webp) se muestran en la página y el resto
''' (YouTube, Instagram…) como enlace que se abre en otra pestaña.
''' </summary>
Public NotInheritable Class ExerciseMedia

    Public Const MaxLength As Integer = 400

    Private Shared ReadOnly ImageExtensions As String() = {".gif", ".jpg", ".jpeg", ".png", ".webp"}

    ''' <summary>Devuelve la URL limpia, Nothing si está vacía, o lanza ArgumentException si no es válida.</summary>
    Public Shared Function Normalize(value As String) As String
        Dim text = If(value, "").Trim()
        If text.Length = 0 Then Return Nothing
        If text.Length > MaxLength Then Throw New ArgumentException("El enlace del vídeo o imagen es demasiado largo (máximo " & MaxLength & " caracteres).")
        If Not IsSafe(text) Then Throw New ArgumentException("El enlace del vídeo o imagen debe empezar por https:// (o http://).")
        Return text
    End Function

    ''' <summary>True si es una URL absoluta http(s) (lo único que se pinta en las páginas).</summary>
    Public Shared Function IsSafe(value As String) As Boolean
        If String.IsNullOrWhiteSpace(value) Then Return False
        Dim uri As Uri = Nothing
        If Not Uri.TryCreate(value.Trim(), UriKind.Absolute, uri) Then Return False
        Return (uri.Scheme = Uri.UriSchemeHttps OrElse uri.Scheme = Uri.UriSchemeHttp) AndAlso Not String.IsNullOrEmpty(uri.Host)
    End Function

    Public Shared Function IsImage(value As String) As Boolean
        If Not IsSafe(value) Then Return False
        Dim path = New Uri(value.Trim()).AbsolutePath.ToLowerInvariant()
        Return ImageExtensions.Any(Function(ext) path.EndsWith(ext, StringComparison.Ordinal))
    End Function

End Class

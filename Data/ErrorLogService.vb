Imports System.Web

''' <summary>Error registrado (dbo.ErrorLog).</summary>
Public Class ErrorLogEntry
    Public Property ErrorId As Integer
    Public Property OccurredAt As DateTime
    Public Property Url As String
    Public Property HttpMethod As String
    Public Property StatusCode As Integer
    Public Property ExceptionType As String
    Public Property Message As String
    Public Property Details As String
    Public Property UserId As Integer?

    Public ReadOnly Property WhenText As String
        Get
            Return OccurredAt.ToString("d MMM yyyy · HH:mm:ss", System.Globalization.CultureInfo.GetCultureInfo("es-ES"))
        End Get
    End Property

    Public ReadOnly Property UserText As String
        Get
            Return If(UserId.HasValue, "Usuario " & UserId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), "Sin sesión")
        End Get
    End Property
End Class

''' <summary>
''' Registro de errores de la aplicación (Application_Error y PageMethods), para verlos en AdminErrors.aspx.
''' Nunca lanza excepciones: si no se puede escribir en la base de datos, se usa Trace.
''' No guarda datos de formularios, cookies ni IP; solo la URL (sin parámetros), el usuario y el error.
''' </summary>
Public NotInheritable Class ErrorLogService

    Private Const RetentionDays As Integer = 90

    Public Shared Sub Log(ex As Exception, Optional context As HttpContext = Nothing, Optional source As String = Nothing)
        If ex Is Nothing Then Return
        Try
            Dim ctx = If(context, HttpContext.Current)
            Dim root = ex
            While TypeOf root Is HttpUnhandledException AndAlso root.InnerException IsNot Nothing
                root = root.InnerException
            End While

            Dim url = ""
            Dim method = ""
            Dim status = 500
            Dim userId As Integer? = Nothing
            If ctx IsNot Nothing Then
                Try
                    url = ctx.Request.Url.GetLeftPart(UriPartial.Path)
                    method = ctx.Request.HttpMethod
                Catch
                End Try
                Dim id = CurrentUser.Id
                If id > 0 Then userId = id
            End If
            Dim http = TryCast(ex, HttpException)
            If http IsNot Nothing Then status = http.GetHttpCode()
            If Not String.IsNullOrEmpty(source) Then url = If(url.Length > 0, url & " · " & source, source)

            ' La validación de ASP.NET copia en su mensaje parte del valor enviado (podría ser una contraseña):
            ' se guarda sin ese valor.
            Dim message = root.Message
            Dim details = root.ToString()
            If TypeOf root Is HttpRequestValidationException Then
                Dim field = System.Text.RegularExpressions.Regex.Match(root.Message, "\(([^=\s]+)=").Groups(1).Value
                message = "Petición rechazada: un campo contenía HTML o código (validación de ASP.NET)" & If(field.Length > 0, ". Campo: " & field, ".")
                details = root.GetType().FullName & ": " & message & vbCrLf & root.StackTrace
            End If

            Db.Execute(
                "INSERT INTO dbo.ErrorLog (OccurredAt, Url, HttpMethod, StatusCode, ExceptionType, Message, Details, UserId) " &
                "VALUES (SYSDATETIME(), @Url, @Method, @Status, @Type, @Message, @Details, @UserId)",
                Db.Param("@Url", Cut(url, 500)),
                Db.Param("@Method", Cut(method, 10)),
                Db.Param("@Status", status),
                Db.Param("@Type", Cut(root.GetType().FullName, 200)),
                Db.Param("@Message", Cut(message, 1000)),
                Db.Param("@Details", Cut(details, 8000)),
                Db.Param("@UserId", If(userId.HasValue, CObj(userId.Value), Nothing)))
        Catch logError As Exception
            Diagnostics.Trace.TraceError("No se pudo registrar el error: " & logError.Message & " · Error original: " & ex.ToString())
        End Try
    End Sub

    ''' <summary>Borra los errores de más de 90 días (se llama al arrancar).</summary>
    Public Shared Sub Cleanup()
        Try
            Db.Execute("DELETE FROM dbo.ErrorLog WHERE OccurredAt < DATEADD(DAY, -@Days, SYSDATETIME())", Db.Param("@Days", RetentionDays))
        Catch ex As Exception
            Diagnostics.Trace.TraceError("No se pudo limpiar ErrorLog: " & ex.Message)
        End Try
    End Sub

    Public Shared Function GetRecent(limit As Integer, days As Integer) As List(Of ErrorLogEntry)
        Dim table = Db.Query(
            "SELECT TOP (@Limit) ErrorId, OccurredAt, Url, HttpMethod, StatusCode, ExceptionType, Message, Details, UserId FROM dbo.ErrorLog " &
            "WHERE OccurredAt >= DATEADD(DAY, -@Days, SYSDATETIME()) ORDER BY OccurredAt DESC, ErrorId DESC",
            Db.Param("@Limit", Math.Max(1, Math.Min(500, limit))), Db.Param("@Days", Math.Max(1, days)))
        Dim result As New List(Of ErrorLogEntry)
        For Each row As DataRow In table.Rows
            result.Add(New ErrorLogEntry With {
                .ErrorId = Db.IntValue(row, "ErrorId"),
                .OccurredAt = Db.DateValue(row, "OccurredAt"),
                .Url = Db.StringValue(row, "Url"),
                .HttpMethod = Db.StringValue(row, "HttpMethod"),
                .StatusCode = Db.IntValue(row, "StatusCode"),
                .ExceptionType = Db.StringValue(row, "ExceptionType"),
                .Message = Db.StringValue(row, "Message"),
                .Details = Db.StringValue(row, "Details"),
                .UserId = Db.NullableInt(row, "UserId")
            })
        Next
        Return result
    End Function

    Public Shared Function CountSince(days As Integer) As Integer
        Return Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.ErrorLog WHERE OccurredAt >= DATEADD(DAY, -@Days, SYSDATETIME())", Db.Param("@Days", days))
    End Function

    Public Shared Sub ClearAll()
        Db.Execute("DELETE FROM dbo.ErrorLog")
    End Sub

    Private Shared Function Cut(value As String, max As Integer) As String
        Dim text = If(value, "")
        Return If(text.Length > max, text.Substring(0, max), text)
    End Function

End Class

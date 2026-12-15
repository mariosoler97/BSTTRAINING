Imports System.Globalization
Imports System.Web
Imports System.Web.Script.Serialization

''' <summary>
''' API de solo lectura (de momento solo para administradores): entrenamientos completados y sesiones de surf
''' de un usuario, con título, duración y calorías aproximadas. GET /Api/Sessions.ashx
'''   Cabeceras: Authorization: Bearer &lt;token del admin&gt; (o X-Api-Token) y X-User-Email (o ?email=)
'''   con el correo del usuario que se consulta.
'''   El token nunca va en la URL (quedaría en registros e historiales).
'''   Opcional: ?from=yyyy-MM-dd&amp;to=yyyy-MM-dd (por defecto, los últimos 90 días; máximo 366) y
'''   ?type=all|workout|surf.
''' Pública en Web.config (no usa la cookie de sesión): se autentica solo con correo + token (ApiTokenService).
''' </summary>
Public Class SessionsApi
    Implements IHttpHandler

    Private Const DefaultDays As Integer = 90
    Private Const MaxDays As Integer = 366

    Public ReadOnly Property IsReusable As Boolean Implements IHttpHandler.IsReusable
        Get
            Return True
        End Get
    End Property

    Public Sub ProcessRequest(context As HttpContext) Implements IHttpHandler.ProcessRequest
        Dim request = context.Request
        Dim response = context.Response
        response.SuppressFormsAuthenticationRedirect = True
        response.ContentType = "application/json"
        response.ContentEncoding = Text.Encoding.UTF8
        response.Cache.SetCacheability(HttpCacheability.NoCache)
        response.Cache.SetNoStore()
        response.AddHeader("X-Content-Type-Options", "nosniff")

        If Not String.Equals(request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase) Then
            response.AddHeader("Allow", "GET")
            Fail(context, 405, "method_not_allowed", "Usa GET.")
            Return
        End If

        Dim ip = If(request.UserHostAddress, "")
        If ApiTokenService.IsBlocked(ip) Then
            response.AddHeader("Retry-After", "600")
            Fail(context, 429, "too_many_attempts", "Demasiados intentos fallidos. Espera 10 minutos.")
            Return
        End If

        If Not String.IsNullOrEmpty(request.QueryString("token")) Then
            Fail(context, 400, "token_in_url", "Envía el token en la cabecera Authorization: Bearer <token>, nunca en la URL.")
            Return
        End If

        Dim email = FirstNonEmpty(request.Headers("X-User-Email"), request.QueryString("email"))
        Dim token = request.Headers("X-Api-Token")
        Dim authorization = If(request.Headers("Authorization"), "")
        If authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) Then token = authorization.Substring(7).Trim()

        If String.IsNullOrWhiteSpace(token) Then
            Fail(context, 401, "missing_token", "Falta el token (Authorization: Bearer <token>).")
            Return
        End If

        Dim adminId = ApiTokenService.ValidateAdmin(token)
        If adminId = 0 Then
            ApiTokenService.RegisterFailure(ip)
            Fail(context, 401, "invalid_token", "Token no válido.")
            Return
        End If
        ApiTokenService.ClearFailures(ip)

        If String.IsNullOrWhiteSpace(email) Then
            Fail(context, 400, "missing_email", "Falta el correo del usuario (X-User-Email).")
            Return
        End If
        Dim userId = ApiTokenService.FindUserId(email)
        If userId = 0 Then
            Fail(context, 404, "user_not_found", "No hay ningún usuario con ese correo.")
            Return
        End If

        ' Fechas (incluidas las dos).
        Dim toDate = Date.Today
        Dim fromDate As Date
        If Not TryReadDate(request.QueryString("to"), toDate, Date.Today) OrElse Not TryReadDate(request.QueryString("from"), fromDate, toDate.AddDays(-(DefaultDays - 1))) Then
            Fail(context, 400, "invalid_date", "Las fechas van en formato yyyy-MM-dd.")
            Return
        End If
        If fromDate > toDate Then
            Fail(context, 400, "invalid_range", "«from» no puede ser posterior a «to».")
            Return
        End If
        If (toDate - fromDate).TotalDays >= MaxDays Then
            Fail(context, 400, "range_too_long", "Pide como mucho " & MaxDays.ToString(CultureInfo.InvariantCulture) & " días de una vez.")
            Return
        End If

        Dim type = If(request.QueryString("type"), "all").Trim().ToLowerInvariant()
        If type <> "all" AndAlso type <> "workout" AndAlso type <> "surf" Then
            Fail(context, 400, "invalid_type", "«type» puede ser all, workout o surf.")
            Return
        End If

        Dim items As New List(Of Dictionary(Of String, Object))
        If type <> "surf" Then
            For Each session In TrainingService.GetSessionsBetween(userId, fromDate, toDate.AddDays(1))
                items.Add(New Dictionary(Of String, Object) From {
                    {"type", "workout"},
                    {"date", session.CompletedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)},
                    {"title", session.Title},
                    {"durationMinutes", CInt(Math.Round(session.DurationSeconds / 60.0))},
                    {"calories", session.Calories},
                    {"completedAt", session.CompletedAt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)}
                })
            Next
        End If
        If type <> "workout" Then
            For Each surf In SurfService.GetBetween(userId, fromDate, toDate.AddDays(1))
                items.Add(New Dictionary(Of String, Object) From {
                    {"type", "surf"},
                    {"date", surf.SessionDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)},
                    {"title", surf.Title},
                    {"durationMinutes", surf.DurationMinutes},
                    {"calories", surf.Calories},
                    {"intensity", surf.IntensityText}
                })
            Next
        End If
        items = items.OrderByDescending(Function(i) CStr(i("date"))).ThenByDescending(Function(i) If(i.ContainsKey("completedAt"), CStr(i("completedAt")), "")).ToList()

        Dim target = UserService.GetById(userId)
        Dim payload As New Dictionary(Of String, Object) From {
            {"email", UserService.NormalizeEmail(email)},
            {"name", If(target IsNot Nothing, If(target.DisplayName, ""), "")},
            {"from", fromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)},
            {"to", toDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)},
            {"caloriesNote", "Calorías aproximadas (MET × peso × horas). Sin peso en el perfil se usan 70 kg."},
            {"totals", New Dictionary(Of String, Object) From {
                {"sessions", items.Count},
                {"workouts", items.Where(Function(i) CStr(i("type")) = "workout").Count()},
                {"surfSessions", items.Where(Function(i) CStr(i("type")) = "surf").Count()},
                {"durationMinutes", items.Sum(Function(i) CInt(i("durationMinutes")))},
                {"calories", items.Sum(Function(i) CInt(i("calories")))}
            }},
            {"sessions", items}
        }
        response.StatusCode = 200
        response.Write(New JavaScriptSerializer().Serialize(payload))
    End Sub

    Private Shared Function TryReadDate(value As String, ByRef result As Date, fallback As Date) As Boolean
        If String.IsNullOrWhiteSpace(value) Then
            result = fallback
            Return True
        End If
        Return Date.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, result)
    End Function

    Private Shared Function FirstNonEmpty(ParamArray values As String()) As String
        Return values.FirstOrDefault(Function(v) Not String.IsNullOrWhiteSpace(v))
    End Function

    Private Shared Sub Fail(context As HttpContext, status As Integer, code As String, message As String)
        context.Response.StatusCode = status
        context.Response.TrySkipIisCustomErrors = True
        context.Response.Write(New JavaScriptSerializer().Serialize(New Dictionary(Of String, Object) From {{"error", code}, {"message", message}}))
    End Sub

End Class

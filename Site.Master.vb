Imports System.Web
Imports System.Web.UI

Public Class SiteMaster
    Inherits MasterPage

    Private Const ViewCookieName As String = "forja_view"

    ''' <summary>Páginas de acceso (sin sesión); con sesión iniciada se redirige al inicio. También permitidas en Web.config.</summary>
    Private Shared ReadOnly PublicPages As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"Login", "Register", "ForgotPassword"}

    ''' <summary>Páginas del modo invitado: abiertas con y sin sesión (también permitidas en Web.config). No usan la base de datos.</summary>
    Private Shared ReadOnly GuestPages As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"Guest", "Timer", "Remote", "Help"}

    Private _user As AppUser

    ''' <summary>Usuario autenticado, o Nothing en las páginas públicas.</summary>
    Public ReadOnly Property CurrentAppUser As AppUser
        Get
            Return _user
        End Get
    End Property

    Public ReadOnly Property IsSignedIn As Boolean
        Get
            Return _user IsNot Nothing
        End Get
    End Property

    Public ReadOnly Property UserDisplayName As String
        Get
            Return If(_user Is Nothing, "", _user.NameOrEmail)
        End Get
    End Property

    ''' <summary>True si se está usando el modo invitado (página de invitado sin sesión iniciada).</summary>
    Public ReadOnly Property IsGuestMode As Boolean
        Get
            Return _user Is Nothing AndAlso GuestPages.Contains(CurrentPageKey())
        End Get
    End Property

    Public ReadOnly Property IsAdmin As Boolean
        Get
            Return _user IsNot Nothing AndAlso _user.IsAdmin
        End Get
    End Property

    ''' <summary>True si el usuario puede entrar en MA'S FOOD TRACKER (de momento, solo administradores).</summary>
    Public ReadOnly Property CanUseFood As Boolean
        Get
            Return FoodAccess.CanUse(_user)
        End Get
    End Property

    Public ReadOnly Property UserInitials As String
        Get
            Return If(_user Is Nothing, "", _user.Initials)
        End Get
    End Property

    ' Init del master se ejecuta antes que el Load de la página de contenido,
    ' así que aquí se resuelve el usuario y se redirige antes de cargar datos.
    Protected Sub Page_Init(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Init
        Dim pageKey = CurrentPageKey()
        Dim isPublic = PublicPages.Contains(pageKey)

        If Request.IsAuthenticated Then
            _user = UserService.GetById(CurrentUser.Id)
            If _user Is Nothing OrElse _user.IsDisabled Then
                ' Cookie válida de un usuario que ya no existe o que un administrador ha desactivado.
                CurrentUser.SignOut()
                Response.Redirect("~/Login.aspx", True)
                Return
            End If

            If isPublic Then
                Response.Redirect("~/Default.aspx", True)
                Return
            End If

            If Not _user.ProfileCompleted AndAlso Not String.Equals(pageKey, "Profile", StringComparison.OrdinalIgnoreCase) Then
                Response.Redirect("~/Profile.aspx?welcome=1", True)
                Return
            End If

            ' Contraseña temporal del administrador: hasta cambiarla, solo el perfil.
            If _user.MustChangePassword AndAlso Not String.Equals(pageKey, "Profile", StringComparison.OrdinalIgnoreCase) Then
                Response.Redirect("~/Profile.aspx?changepw=1", True)
                Return
            End If
        ElseIf Not isPublic AndAlso Not GuestPages.Contains(pageKey) Then
            ' Defensa adicional por si la regla de Web.config no se aplicara.
            Response.Redirect("~/Login.aspx?ReturnUrl=" & HttpUtility.UrlEncode(Request.RawUrl), True)
            Return
        End If
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        ResolveViewMode()
        Dim showAppChrome = IsSignedIn AndAlso _user.ProfileCompleted
        phAppNav.Visible = showAppChrome
        phTabbar.Visible = showAppChrome
        phFooterLinks.Visible = showAppChrome
        phGuestNav.Visible = IsGuestMode
        If showAppChrome Then ShowPendingNews()
        ' Catálogo semanal de alimentos de MA'S FOOD TRACKER (0.129): si entra un administrador y toca, en segundo plano.
        If showAppChrome AndAlso IsAdmin Then FoodCatalogSync.TriggerIfDue(_user)
    End Sub

    ''' <summary>Páginas donde no se abre la ventana de novedades.</summary>
    Private Shared ReadOnly NoNewsPopupPages As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"News", "Profile"}

    Private _pendingNewsCount As Integer

    ''' <summary>Versiones con novedades que no caben en la ventana (se ven en News.aspx).</summary>
    Public ReadOnly Property MoreNewsCount As Integer
        Get
            Return Math.Max(0, _pendingNewsCount - ReleaseNotes.MaxInPopup)
        End Get
    End Property

    ''' <summary>
    ''' Al entrar (petición GET normal), si hay versiones nuevas desde la última que vio el usuario,
    ''' muestra sus novedades una vez y las marca como vistas (Users.LastSeenVersion).
    ''' </summary>
    Private Sub ShowPendingNews()
        If Page.IsPostBack OrElse Not String.Equals(Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase) Then Return
        If NoNewsPopupPages.Contains(CurrentPageKey()) Then Return

        ' Avisos del club que el usuario aún no ha visto (se marcan como vistos al mostrarlos).
        Dim announcements = AnnouncementService.GetUnread(_user.UserId)
        If announcements.Count > 0 Then
            rptAnnouncements.DataSource = announcements
            rptAnnouncements.DataBind()
            _hasAnnouncements = True
            phNews.Visible = True
            AnnouncementService.MarkRead(_user.UserId, announcements.Select(Function(a) a.AnnouncementId))
        End If

        ' Novedades de la app desde la última versión vista.
        Dim current = ReleaseNotes.ParseVersion(AppVersion.Display)
        If ReleaseNotes.ParseVersion(_user.LastSeenVersion) >= current Then Return

        Dim pending = ReleaseNotes.Since(_user.LastSeenVersion)
        _pendingNewsCount = pending.Count
        If pending.Count > 0 Then
            rptNews.DataSource = pending.Take(ReleaseNotes.MaxInPopup).ToList()
            rptNews.DataBind()
            phNews.Visible = True
        End If
        UserService.SetLastSeenVersion(_user.UserId, AppVersion.Display)
        _user.LastSeenVersion = AppVersion.Display
    End Sub

    Private _hasAnnouncements As Boolean

    ''' <summary>True si la ventana lleva avisos del club.</summary>
    Public ReadOnly Property HasAnnouncements As Boolean
        Get
            Return _hasAnnouncements
        End Get
    End Property

    ''' <summary>True si la ventana lleva novedades de la app.</summary>
    Public ReadOnly Property HasReleaseNews As Boolean
        Get
            Return _pendingNewsCount > 0
        End Get
    End Property

    Public ReadOnly Property NewsModalTitle As String
        Get
            If _hasAnnouncements AndAlso _pendingNewsCount = 0 Then Return If(rptAnnouncements.Items.Count = 1, "Aviso del club", "Avisos del club")
            If _hasAnnouncements Then Return "Avisos y novedades"
            Return "Lo nuevo en BST Training"
        End Get
    End Property

    Protected Sub lnkLogout_Click(sender As Object, e As EventArgs)
        CurrentUser.SignOut()
        Response.Redirect("~/Login.aspx?out=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Private _viewMode As String
    Private _viewIsAuto As Boolean

    ''' <summary>"mobile" o "desktop" para esta petición.</summary>
    Public ReadOnly Property ViewMode As String
        Get
            ResolveViewMode()
            Return _viewMode
        End Get
    End Property

    ''' <summary>True si el modo es el detectado automáticamente (el usuario no ha elegido otro).</summary>
    Public ReadOnly Property ViewIsAuto As Boolean
        Get
            ResolveViewMode()
            Return _viewIsAuto
        End Get
    End Property

    Public ReadOnly Property BodyAttributes As String
        Get
            ' data-sw: URL del service worker (app instalable); la versión hace que cada publicación lo renueve.
            Dim sw = " data-sw=""" & HttpUtility.HtmlAttributeEncode(ResolveUrl("~/sw.js") & "?v=" & HttpUtility.UrlEncode(AppVersion.Display)) & """"
            ' data-uid: para enviar las sesiones guardadas sin conexión solo con la cuenta que las hizo.
            Dim uid = If(IsSignedIn, " data-uid=""" & _user.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture) & """", "")
            Return If(ViewIsAuto, " data-view-auto=""1""", "") & sw & uid
        End Get
    End Property

    Public ReadOnly Property BodyCssClass As String
        Get
            Return "view-" & ViewMode & " page-" & CurrentPageKey().ToLowerInvariant()
        End Get
    End Property

    Public ReadOnly Property DesktopUrl As String
        Get
            Return BuildViewUrl("desktop")
        End Get
    End Property

    Public ReadOnly Property MobileUrl As String
        Get
            Return BuildViewUrl("mobile")
        End Get
    End Property

    Public Function NavClass(pageKey As String) As String
        Return If(String.Equals(CurrentPageKey(), pageKey, StringComparison.OrdinalIgnoreCase), " is-active", "")
    End Function

    ''' <summary>Marca activo el enlace de cualquier página cuyo nombre empiece por el prefijo (p. ej. "Admin").</summary>
    Public Function NavClassPrefix(prefix As String) As String
        Return If(CurrentPageKey().StartsWith(prefix, StringComparison.OrdinalIgnoreCase), " is-active", "")
    End Function

    ''' <summary>«Más» de la barra inferior se marca en las páginas que se abren desde su ventana.</summary>
    Public ReadOnly Property MoreTabClass As String
        Get
            Dim pages = {"Community", "UserProgress", "Stats", "Profile", "Help", "News"}
            Dim key = CurrentPageKey()
            Return If(pages.Contains(key, StringComparer.OrdinalIgnoreCase) OrElse key.StartsWith("Admin", StringComparison.OrdinalIgnoreCase), " is-active", "")
        End Get
    End Property

    ''' <summary>
    ''' Modo de visualización. Por defecto se detecta el dispositivo (DeviceDetector) en cada petición.
    ''' Si el usuario elige con el selector un modo distinto al de su dispositivo, se recuerda un año
    ''' (cookie forja_view); si elige el de su dispositivo, vuelve al modo automático.
    ''' </summary>
    Private Sub ResolveViewMode()
        If _viewMode IsNot Nothing Then Return

        Dim detected = DeviceDetector.Detect(Request)
        Dim requested = If(Request.QueryString("view"), "").Trim().ToLowerInvariant()
        If DeviceDetector.IsValidMode(requested) Then
            _viewMode = requested
            _viewIsAuto = requested = detected
            If _viewIsAuto Then
                Response.Cookies.Set(New HttpCookie(ViewCookieName, "") With {.Expires = Date.Now.AddDays(-1), .HttpOnly = True, .Path = "/"})
            Else
                Response.Cookies.Set(New HttpCookie(ViewCookieName, requested) With {.Expires = Date.Now.AddYears(1), .HttpOnly = True, .Path = "/"})
            End If
            Return
        End If

        Dim saved = Request.Cookies(ViewCookieName)
        If saved IsNot Nothing AndAlso DeviceDetector.IsValidMode(saved.Value) Then
            _viewMode = saved.Value
            _viewIsAuto = False
            Return
        End If

        _viewMode = detected
        _viewIsAuto = True
    End Sub

    Private Function BuildViewUrl(mode As String) As String
        Dim raw = Request.RawUrl
        Dim queryIndex = raw.IndexOf("?"c)
        Dim path = If(queryIndex >= 0, raw.Substring(0, queryIndex), raw)
        Dim query = HttpUtility.ParseQueryString(If(queryIndex >= 0, raw.Substring(queryIndex + 1), ""))
        query("view") = mode
        Return path & "?" & query.ToString()
    End Function

    Private Function CurrentPageKey() As String
        Dim file = VirtualPathUtility.GetFileName(Request.AppRelativeCurrentExecutionFilePath)
        If String.IsNullOrWhiteSpace(file) Then Return "Default"
        Dim key = IO.Path.GetFileNameWithoutExtension(file)
        If String.IsNullOrWhiteSpace(key) Then Return "Default"
        Return key
    End Function

End Class

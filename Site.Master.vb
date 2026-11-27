Imports System.Web
Imports System.Web.UI

Public Class SiteMaster
    Inherits MasterPage

    Private Const ViewCookieName As String = "forja_view"

    ''' <summary>Páginas accesibles sin sesión (también permitidas en Web.config).</summary>
    Private Shared ReadOnly PublicPages As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"Login", "Register"}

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

    Public ReadOnly Property IsAdmin As Boolean
        Get
            Return _user IsNot Nothing AndAlso _user.IsAdmin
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
        ElseIf Not isPublic Then
            ' Defensa adicional por si la regla de Web.config no se aplicara.
            Response.Redirect("~/Login.aspx?ReturnUrl=" & HttpUtility.UrlEncode(Request.RawUrl), True)
            Return
        End If
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        ApplyViewPreference()
        Dim showAppChrome = IsSignedIn AndAlso _user.ProfileCompleted
        phAppNav.Visible = showAppChrome
        phTabbar.Visible = showAppChrome
        phFooterLinks.Visible = showAppChrome
    End Sub

    Protected Sub lnkLogout_Click(sender As Object, e As EventArgs)
        CurrentUser.SignOut()
        Response.Redirect("~/Login.aspx?out=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    Public ReadOnly Property ViewMode As String
        Get
            Dim value = Convert.ToString(Session("ViewMode"))
            If String.Equals(value, "mobile", StringComparison.OrdinalIgnoreCase) Then Return "mobile"
            Return "desktop"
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

    Private Sub ApplyViewPreference()
        Dim requested = Request.QueryString("view")
        If String.Equals(requested, "mobile", StringComparison.OrdinalIgnoreCase) OrElse
           String.Equals(requested, "desktop", StringComparison.OrdinalIgnoreCase) Then
            Session("ViewMode") = requested.ToLowerInvariant()
            Dim cookie As New HttpCookie(ViewCookieName, requested.ToLowerInvariant()) With {
                .Expires = Date.Now.AddYears(1),
                .HttpOnly = True,
                .Path = "/"
            }
            Response.Cookies.Set(cookie)
            Return
        End If

        Dim current = Convert.ToString(Session("ViewMode"))
        If current = "mobile" OrElse current = "desktop" Then Return

        Dim saved = Request.Cookies(ViewCookieName)
        If saved IsNot Nothing AndAlso (saved.Value = "mobile" OrElse saved.Value = "desktop") Then
            Session("ViewMode") = saved.Value
            Return
        End If

        Session("ViewMode") = If(Request.Browser.IsMobileDevice, "mobile", "desktop")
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

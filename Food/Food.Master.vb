Imports System.Globalization

''' <summary>
''' Página maestra de MA'S FOOD TRACKER (carpeta Food/): estética propia, instalable aparte (food.webmanifest)
''' y con la misma cuenta que BST Training. Tiene su propio inicio de sesión (Food/Login.aspx), para que la app
''' instalada en la pantalla de inicio no salga a la de BST Training. Comprueba la sesión y el acceso
''' (FoodAccess) antes de cargar la página.
''' </summary>
Public Class FoodMaster
    Inherits MasterPage

    Private _user As AppUser

    Public ReadOnly Property CurrentAppUser As AppUser
        Get
            Return _user
        End Get
    End Property

    ''' <summary>True en Food/Login.aspx (pública): sin menús ni barra inferior.</summary>
    Public ReadOnly Property IsLoginPage As Boolean
        Get
            Return String.Equals(PageKey, "Login", StringComparison.OrdinalIgnoreCase)
        End Get
    End Property

    Public ReadOnly Property ShowAppChrome As Boolean
        Get
            Return Not IsLoginPage
        End Get
    End Property

    ''' <summary>URL del inicio de sesión de la app que vuelve después a la página pedida.</summary>
    Public Shared Function LoginUrl(returnUrl As String) As String
        Dim url = "~/Food/Login.aspx"
        If Not String.IsNullOrEmpty(returnUrl) Then url &= "?ReturnUrl=" & HttpUtility.UrlEncode(returnUrl)
        Return url
    End Function

    Protected Sub Page_Init(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Init
        If Request.IsAuthenticated Then _user = UserService.GetById(CurrentUser.Id)

        If IsLoginPage Then
            ' Con sesión y acceso, el login no hace falta.
            If FoodAccess.CanUse(_user) Then
                Response.Redirect(FoodLoginPage.SafeReturnUrl(Request.QueryString("ReturnUrl")), True)
            End If
            Return
        End If

        If Not Request.IsAuthenticated Then
            Response.Redirect(LoginUrl(Request.RawUrl), True)
            Return
        End If
        If _user Is Nothing OrElse _user.IsDisabled Then
            CurrentUser.SignOut()
            Response.Redirect(LoginUrl(Nothing), True)
            Return
        End If
        ' Mismas obligaciones que en BST Training: datos básicos y contraseña temporal.
        If Not _user.ProfileCompleted Then
            Response.Redirect("~/Profile.aspx?welcome=1", True)
            Return
        End If
        If _user.MustChangePassword Then
            Response.Redirect("~/Profile.aspx?changepw=1", True)
            Return
        End If
        If Not FoodAccess.CanUse(_user) Then Throw New HttpException(404, "Página no encontrada.")
    End Sub

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        phAccount.Visible = ShowAppChrome AndAlso _user IsNot Nothing
        ' Racha de días apuntados (0.108) en la cabecera.
        If ShowAppChrome AndAlso _user IsNot Nothing Then Streak = FoodService.GetStreak(_user.UserId)
        ' Colección (0.126): la mejor medalla va junto a la racha y food-app.js avisa de lo conseguido desde la última visita.
        If ShowAppChrome AndAlso _user IsNot Nothing Then Cats = FoodCats.Compute(_user.UserId)
        ' Catálogo semanal de alimentos (0.129): lo pone al día en segundo plano un administrador al entrar.
        If ShowAppChrome AndAlso _user IsNot Nothing AndAlso _user.IsAdmin Then
            FoodCatalogSync.TriggerIfDue(_user)
            CatalogStatus = FoodCatalogSync.StatusText()
        End If
    End Sub

    ''' <summary>Estado del catálogo de alimentos (solo administradores; vacío si no hay).</summary>
    Public Property CatalogStatus As String = ""

    ''' <summary>Cierra la sesión y vuelve al inicio de sesión de la app (no al de BST Training).</summary>
    Protected Sub btnLogout_Click(sender As Object, e As EventArgs)
        CurrentUser.SignOut()
        Response.Redirect("~/Food/Login.aspx?out=1", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    ''' <summary>Colección del usuario (0.126); Nothing en el inicio de sesión.</summary>
    Public Property Cats As List(Of FoodCat)

    Public ReadOnly Property BestMedal As FoodCat
        Get
            Return If(Cats Is Nothing, Nothing, FoodCats.BestMedal(Cats))
        End Get
    End Property

    ''' <summary>
    ''' Lo conseguido de la colección en JSON (clave, nivel, nombre, medalla e imagen) para el aviso de logros nuevos
    ''' (food-app.js). Solo datos del propio usuario; «&lt;» escapado para poder ir dentro de un script.
    ''' </summary>
    Public ReadOnly Property AchievementsJson As String
        Get
            If Cats Is Nothing Then Return "[]"
            Dim items = Cats.Where(Function(c) c.Level > 0).Select(Function(c) New With {
                .k = c.Key, .l = c.Level, .n = c.Name, .t = c.TierName, .b = c.Badge,
                .i = VirtualPathUtility.ToAbsolute(c.Image)}).ToList()
            Return New System.Web.Script.Serialization.JavaScriptSerializer().Serialize(items).Replace("<", "\u003c")
        End Get
    End Property

    ''' <summary>Racha del usuario (0.108); Nothing en el inicio de sesión.</summary>
    Public Property Streak As FoodStreak

    Public ReadOnly Property StreakTitle As String
        Get
            If Streak Is Nothing Then Return ""
            Dim text = "Llevas " & Streak.Current & If(Streak.Current = 1, " día", " días seguidos") & " apuntando. Tu mejor racha: " & Streak.Best & If(Streak.Best = 1, " día.", " días.")
            If Not Streak.TodayLogged Then text &= " Apunta algo hoy para no perderla."
            Return text
        End Get
    End Property

    Public ReadOnly Property UserName As String
        Get
            Return If(_user Is Nothing, "", _user.NameOrEmail)
        End Get
    End Property

    Public ReadOnly Property PageKey As String
        Get
            Dim file = VirtualPathUtility.GetFileName(Request.AppRelativeCurrentExecutionFilePath)
            Dim key = If(String.IsNullOrWhiteSpace(file), "", IO.Path.GetFileNameWithoutExtension(file))
            Return If(String.IsNullOrWhiteSpace(key), "Default", key)
        End Get
    End Property

    Public Function NavClass(key As String) As String
        Return If(String.Equals(PageKey, key, StringComparison.OrdinalIgnoreCase), " is-active", "")
    End Function

    ''' <summary>
    ''' data-sw: el mismo service worker que BST Training (nunca guarda estas páginas, tienen datos personales).
    ''' data-login: adónde ir si la sesión caduca mientras se usa la app (food-app.js).
    ''' </summary>
    Public ReadOnly Property BodyAttributes As String
        Get
            Dim sw = ResolveUrl("~/sw.js") & "?v=" & HttpUtility.UrlEncode(AppVersion.Display)
            Dim login = ResolveUrl("~/Food/Login.aspx")
            Return " data-sw=""" & HttpUtility.HtmlAttributeEncode(sw) & """ data-login=""" & HttpUtility.HtmlAttributeEncode(login) & """"
        End Get
    End Property

End Class

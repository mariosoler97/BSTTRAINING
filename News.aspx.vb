''' <summary>
''' Historial de novedades (ReleaseNotes), con la versión actual destacada. Visitarla cuenta
''' como haber visto las novedades (no se vuelve a abrir la ventana al entrar).
''' </summary>
Public Class NewsPage
    Inherits Page

    Private ReadOnly _current As System.Version = ReleaseNotes.ParseVersion(AppVersion.Display)

    Protected Function IsCurrent(item As Object) As Boolean
        Dim note = TryCast(item, ReleaseNote)
        Return note IsNot Nothing AndAlso note.Number = _current
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        Dim user = DirectCast(Master, SiteMaster).CurrentAppUser
        If user IsNot Nothing AndAlso ReleaseNotes.ParseVersion(user.LastSeenVersion) < _current Then
            UserService.SetLastSeenVersion(user.UserId, AppVersion.Display)
        End If

        rptNotes.DataSource = ReleaseNotes.All()
        rptNotes.DataBind()

        Dim announcements = AnnouncementService.GetCurrent()
        pnlAnnouncements.Visible = announcements.Count > 0
        rptAnnouncements.DataSource = announcements
        rptAnnouncements.DataBind()
        If user IsNot Nothing AndAlso announcements.Count > 0 Then
            AnnouncementService.MarkRead(user.UserId, announcements.Select(Function(a) a.AnnouncementId))
        End If
    End Sub

End Class

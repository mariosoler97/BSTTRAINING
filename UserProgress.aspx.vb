Imports System.Globalization
Imports System.Web

Public Class UserProgress
    Inherits Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        Dim id As Integer
        Dim member As CommunityMember = Nothing
        If Integer.TryParse(Request.QueryString("id"), NumberStyles.None, CultureInfo.InvariantCulture, id) Then
            ' GetMember solo devuelve usuarios que comparten su progreso (o el propio usuario).
            member = CommunityService.GetMember(CurrentUser.Id, id)
        End If

        If member Is Nothing Then
            pnlNotFound.Visible = True
            pnlProgress.Visible = False
            Response.StatusCode = 404
            Response.TrySkipIisCustomErrors = True
            Return
        End If

        Title = member.DisplayName
        litInitials.Text = HttpUtility.HtmlEncode(member.Initials)
        litEyebrow.Text = If(member.IsCurrentUser, "Tu progreso", "Progreso")
        litName.Text = HttpUtility.HtmlEncode(member.DisplayName)
        Dim subtitle = member.SubtitleText
        Dim since = "Miembro desde " & AppDates.MonthName(member.MemberSince.Month).ToLower(CultureInfo.GetCultureInfo("es-ES")) & " " & member.MemberSince.Year.ToString(CultureInfo.InvariantCulture)
        litSubtitle.Text = HttpUtility.HtmlEncode(If(String.IsNullOrEmpty(subtitle), since, subtitle & " · " & since))

        litTotalSessions.Text = member.TotalSessions.ToString(CultureInfo.InvariantCulture)
        litTotalMinutes.Text = member.TotalMinutes.ToString(CultureInfo.InvariantCulture)
        litLast30.Text = member.Last30Sessions.ToString(CultureInfo.InvariantCulture)
        litStreak.Text = member.StreakDays.ToString(CultureInfo.InvariantCulture)

        rptWeeks.DataSource = CommunityService.GetWeeklyActivity(member.UserId, 8)
        rptWeeks.DataBind()

        ' Solo las insignias conseguidas (no se enseña el detalle de su actividad).
        Dim earnedBadges = BadgeService.GetBadges(member.UserId).Where(Function(b) b.Earned).ToList()
        pnlBadges.Visible = earnedBadges.Count > 0
        litBadgesSummary.Text = HttpUtility.HtmlEncode(earnedBadges.Count.ToString(CultureInfo.InvariantCulture) & If(earnedBadges.Count = 1, " insignia conseguida.", " insignias conseguidas."))
        rptBadges.DataSource = earnedBadges
        rptBadges.DataBind()

        Dim sessions = TrainingService.GetRecentSessions(member.UserId, 10)
        rptSessions.Visible = sessions.Count > 0
        pnlNoSessions.Visible = sessions.Count = 0
        If sessions.Count > 0 Then
            rptSessions.DataSource = sessions
            rptSessions.DataBind()
        End If
    End Sub

End Class

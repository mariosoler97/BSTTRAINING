Public Class Community
    Inherits Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsPostBack Then Return

        Dim userId = CurrentUser.Id
        Dim challenges = ChallengeService.GetCurrent(userId)
        pnlChallenges.Visible = challenges.Count > 0
        rptChallenges.DataSource = challenges
        rptChallenges.DataBind()

        Dim members = CommunityService.GetMembers(userId)
        rptMembers.DataSource = members
        rptMembers.DataBind()

        Dim others = members.Where(Function(m) Not m.IsCurrentUser).Count()
        pnlEmpty.Visible = others = 0

        Dim layout = TryCast(Me.Master, SiteMaster)
        If layout IsNot Nothing AndAlso layout.CurrentAppUser IsNot Nothing Then
            pnlNotSharing.Visible = Not layout.CurrentAppUser.ShareProgress
        End If
    End Sub

End Class

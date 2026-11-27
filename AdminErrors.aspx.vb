Imports System.Globalization
Imports System.Web

''' <summary>Registro de errores de la aplicación (dbo.ErrorLog), solo para administradores.</summary>
Public Class AdminErrors
    Inherits AdminPage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then BindList()
    End Sub

    Protected Sub btnClear_Click(sender As Object, e As EventArgs)
        ErrorLogService.ClearAll()
        pnlMessage.Visible = True
        litMessage.Text = "Registro de errores vaciado."
        BindList()
    End Sub

    Private Sub BindList()
        Dim items = ErrorLogService.GetRecent(200, 30)
        rptErrors.DataSource = items
        rptErrors.DataBind()
        pnlEmpty.Visible = items.Count = 0
        Dim week = ErrorLogService.CountSince(7)
        litSummary.Text = HttpUtility.HtmlEncode(items.Count.ToString(CultureInfo.InvariantCulture) & If(items.Count = 1, " error", " errores") &
            If(items.Count >= 200, " (se muestran los 200 últimos)", "") & " · " & week.ToString(CultureInfo.InvariantCulture) & " en los últimos 7 días.")
    End Sub

End Class

''' <summary>
''' Colección de gatos de MA'S FOOD TRACKER (0.113): logros calculados al vuelo (Services/FoodCats.vb) con los
''' datos del usuario de la sesión. Los conseguidos, en color; los que faltan, en sombra con su progreso.
''' </summary>
Public Class FoodCatsPage
    Inherits Page

    Protected Property Cats As New List(Of FoodCat)

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Cats = FoodCats.Compute(CurrentUser.Id)
    End Sub

    Protected ReadOnly Property UnlockedCount As Integer
        Get
            Return Cats.Where(Function(c) c.Unlocked).Count()
        End Get
    End Property

End Class

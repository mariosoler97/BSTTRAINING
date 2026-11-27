Imports System.Globalization
Imports System.Linq

''' <summary>Fila del listado de usuarios del panel de administración.</summary>
Public Class AdminUserRow
    Public Property UserId As Integer
    Public Property Email As String
    Public Property DisplayName As String
    Public Property IsAdmin As Boolean
    Public Property IsDisabled As Boolean
    Public Property ProfileCompleted As Boolean
    Public Property LockoutUntil As DateTime?
    Public Property LastLoginAt As DateTime?
    Public Property CreatedAt As DateTime
    Public Property TotalSessions As Integer
    Public Property LastSessionAt As DateTime?
    Public Property IsCurrentUser As Boolean

    Private Shared ReadOnly Spanish As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public ReadOnly Property NameText As String
        Get
            Return If(String.IsNullOrWhiteSpace(DisplayName), "(sin nombre)", DisplayName)
        End Get
    End Property

    Public ReadOnly Property Initials As String
        Get
            Return UserProfileOptions.InitialsOf(If(String.IsNullOrWhiteSpace(DisplayName), Email, DisplayName))
        End Get
    End Property

    Public ReadOnly Property IsLockedOut As Boolean
        Get
            Return LockoutUntil.HasValue AndAlso LockoutUntil.Value > Date.Now
        End Get
    End Property

    Public ReadOnly Property CreatedText As String
        Get
            Return CreatedAt.ToString("d MMM yyyy", Spanish)
        End Get
    End Property

    Public ReadOnly Property LastLoginText As String
        Get
            If Not LastLoginAt.HasValue Then Return "Nunca"
            Return LastLoginAt.Value.ToString("d MMM yyyy · HH:mm", Spanish)
        End Get
    End Property

    Public ReadOnly Property LastSessionText As String
        Get
            If Not LastSessionAt.HasValue Then Return "Sin sesiones"
            Return "Última: " & LastSessionAt.Value.ToString("d MMM yyyy", Spanish)
        End Get
    End Property

    Public ReadOnly Property RowCss As String
        Get
            Return "admin-row" & If(IsDisabled, " is-disabled", "") & If(IsCurrentUser, " is-me", "")
        End Get
    End Property
End Class

''' <summary>Una barra de un gráfico: etiqueta, valor y porcentaje respecto al máximo.</summary>
Public Class ChartBar
    Public Property Label As String
    Public Property SubLabel As String
    Public Property Value As Integer
    Public Property ValueText As String
    Public Property Detail As String
    Public Property Percent As Integer
    Public Property IsHighlighted As Boolean

    Public ReadOnly Property Tooltip As String
        Get
            Dim text = Label & ": " & ValueText
            If Not String.IsNullOrEmpty(Detail) Then text &= " · " & Detail
            Return text
        End Get
    End Property

    ''' <summary>Rellena Percent de cada barra respecto a la mayor (mínimo 2 % si el valor es mayor que 0).</summary>
    Public Shared Sub Scale(bars As IEnumerable(Of ChartBar))
        Dim list = bars.ToList()
        Dim max = If(list.Count = 0, 0, list.Max(Function(b) b.Value))
        For Each bar In list
            If max <= 0 OrElse bar.Value <= 0 Then
                bar.Percent = 0
            Else
                bar.Percent = Math.Max(2, CInt(Math.Round(bar.Value * 100.0 / max)))
            End If
        Next
    End Sub
End Class

''' <summary>Cifras globales de la página de estadísticas.</summary>
Public Class StatsSummary
    Public Property Sessions As Integer
    Public Property Minutes As Integer
    Public Property ActiveUsers As Integer
    Public Property AverageMinutes As Integer
End Class

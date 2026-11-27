Imports System.Globalization

''' <summary>Usuario de la aplicación con sus datos básicos de perfil.</summary>
Public Class AppUser
    Public Property UserId As Integer
    Public Property Email As String
    Public Property DisplayName As String
    Public Property BirthDate As Date?
    Public Property Sex As String
    Public Property HeightCm As Integer?
    Public Property WeightKg As Decimal?
    Public Property FitnessLevel As String
    Public Property Goal As String
    Public Property ShareProgress As Boolean = True
    Public Property ProfileCompletedAt As DateTime?
    Public Property CreatedAt As DateTime
    Public Property IsAdmin As Boolean
    Public Property IsDisabled As Boolean
    ''' <summary>Última versión cuyas novedades ha visto (Nothing/vacío = ninguna).</summary>
    Public Property LastSeenVersion As String
    ''' <summary>True si entra con una contraseña temporal del administrador: debe cambiarla antes de seguir.</summary>
    Public Property MustChangePassword As Boolean

    Public ReadOnly Property ProfileCompleted As Boolean
        Get
            Return ProfileCompletedAt.HasValue
        End Get
    End Property

    Public ReadOnly Property Initials As String
        Get
            Return UserProfileOptions.InitialsOf(If(String.IsNullOrWhiteSpace(DisplayName), Email, DisplayName))
        End Get
    End Property

    Public ReadOnly Property NameOrEmail As String
        Get
            Return If(String.IsNullOrWhiteSpace(DisplayName), Email, DisplayName)
        End Get
    End Property
End Class

''' <summary>Opciones cerradas del perfil (se guardan como clave y se muestran en español).</summary>
Public NotInheritable Class UserProfileOptions

    Public Shared ReadOnly Levels As New Dictionary(Of String, String) From {
        {"beginner", "Principiante"},
        {"intermediate", "Intermedio"},
        {"advanced", "Avanzado"}
    }

    Public Shared ReadOnly Goals As New Dictionary(Of String, String) From {
        {"lose_fat", "Perder grasa"},
        {"gain_strength", "Ganar fuerza"},
        {"conditioning", "Mejorar la condición física"},
        {"boxing", "Mejorar en boxeo"},
        {"maintain", "Mantenerme en forma"}
    }

    Public Shared ReadOnly Sexes As New Dictionary(Of String, String) From {
        {"female", "Mujer"},
        {"male", "Hombre"},
        {"other", "Otro"}
    }

    Public Shared Function LevelText(key As String) As String
        Return Lookup(Levels, key)
    End Function

    Public Shared Function GoalText(key As String) As String
        Return Lookup(Goals, key)
    End Function

    Private Shared Function Lookup(source As Dictionary(Of String, String), key As String) As String
        Dim value As String = Nothing
        If key IsNot Nothing AndAlso source.TryGetValue(key, value) Then Return value
        Return ""
    End Function

    Public Shared Function InitialsOf(name As String) As String
        If String.IsNullOrWhiteSpace(name) Then Return "?"
        Dim parts = name.Trim().Split(New Char() {" "c, "@"c, "."c}, StringSplitOptions.RemoveEmptyEntries)
        If parts.Length = 0 Then Return "?"
        Dim result = parts(0).Substring(0, 1)
        If parts.Length > 1 AndAlso Not name.Contains("@") Then result &= parts(1).Substring(0, 1)
        Return result.ToUpper(CultureInfo.GetCultureInfo("es-ES"))
    End Function

End Class

''' <summary>Resumen del progreso de un usuario visible en la comunidad.</summary>
Public Class CommunityMember
    Public Property UserId As Integer
    Public Property DisplayName As String
    Public Property FitnessLevel As String
    Public Property Goal As String
    Public Property TotalSessions As Integer
    Public Property TotalMinutes As Integer
    Public Property Last30Sessions As Integer
    Public Property MonthMinutes As Integer
    Public Property StreakDays As Integer
    Public Property LastSessionAt As DateTime?
    Public Property IsCurrentUser As Boolean
    Public Property MemberSince As DateTime

    Public ReadOnly Property Initials As String
        Get
            Return UserProfileOptions.InitialsOf(DisplayName)
        End Get
    End Property

    Public ReadOnly Property LevelText As String
        Get
            Return UserProfileOptions.LevelText(FitnessLevel)
        End Get
    End Property

    Public ReadOnly Property GoalText As String
        Get
            Return UserProfileOptions.GoalText(Goal)
        End Get
    End Property

    Public ReadOnly Property SubtitleText As String
        Get
            Dim parts As New List(Of String)
            If Not String.IsNullOrEmpty(LevelText) Then parts.Add(LevelText)
            If Not String.IsNullOrEmpty(GoalText) Then parts.Add(GoalText)
            Return String.Join(" · ", parts)
        End Get
    End Property

    Public ReadOnly Property LastSessionText As String
        Get
            If Not LastSessionAt.HasValue Then Return "Sin sesiones todavía"
            Dim days = (Date.Today - LastSessionAt.Value.Date).Days
            If days <= 0 Then Return "Entrenó hoy"
            If days = 1 Then Return "Entrenó ayer"
            Return "Último entreno hace " & days.ToString(CultureInfo.InvariantCulture) & " días"
        End Get
    End Property

    Public ReadOnly Property ProfileUrl As String
        Get
            Return "UserProgress.aspx?id=" & UserId.ToString(CultureInfo.InvariantCulture)
        End Get
    End Property

    Public ReadOnly Property CssClass As String
        Get
            Return "member-card" & If(IsCurrentUser, " is-me", "")
        End Get
    End Property
End Class

''' <summary>Número de sesiones completadas en una semana (lunes a domingo).</summary>
Public Class WeeklyActivity
    Public Property WeekStart As Date
    Public Property Sessions As Integer
    Public Property Minutes As Integer
    Public Property HeightPercent As Integer

    Public ReadOnly Property Label As String
        Get
            Return WeekStart.Day.ToString(CultureInfo.InvariantCulture) & " " & AppDates.ShortMonth(WeekStart.Month)
        End Get
    End Property
End Class

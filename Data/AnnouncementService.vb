Imports System.Globalization

''' <summary>Aviso del club (dbo.Announcements) que publica un administrador.</summary>
Public Class Announcement
    Public Property AnnouncementId As Integer
    Public Property Title As String
    Public Property Body As String
    Public Property StartsAt As DateTime
    Public Property EndsAt As DateTime?
    Public Property IsActive As Boolean = True
    Public Property ReadCount As Integer

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public ReadOnly Property DateText As String
        Get
            Return StartsAt.ToString("d MMM yyyy", Es)
        End Get
    End Property

    Public ReadOnly Property IsCurrent As Boolean
        Get
            Dim now = DateTime.Now
            Return IsActive AndAlso StartsAt <= now AndAlso (Not EndsAt.HasValue OrElse EndsAt.Value > now)
        End Get
    End Property

    Public ReadOnly Property StatusText As String
        Get
            Dim now = DateTime.Now
            If Not IsActive Then Return "Desactivado"
            If StartsAt > now Then Return "Se publica el " & StartsAt.ToString("d MMM", Es)
            If EndsAt.HasValue AndAlso EndsAt.Value <= now Then Return "Caducado"
            Return If(EndsAt.HasValue, "Publicado hasta el " & EndsAt.Value.AddDays(-1).ToString("d MMM", Es), "Publicado")
        End Get
    End Property

    Public ReadOnly Property ReadText As String
        Get
            Return "Visto por " & ReadCount.ToString(CultureInfo.InvariantCulture) & If(ReadCount = 1, " persona", " personas")
        End Get
    End Property
End Class

''' <summary>
''' Avisos del club: se muestran una vez a cada usuario en la ventana de novedades al entrar
''' (dbo.AnnouncementReads guarda quién lo ha visto) y siempre en News.aspx mientras estén vigentes.
''' </summary>
Public NotInheritable Class AnnouncementService

    Private Const SelectSql As String =
        "SELECT a.AnnouncementId, a.Title, a.Body, a.StartsAt, a.EndsAt, a.IsActive, " &
        "(SELECT COUNT(*) FROM dbo.AnnouncementReads r WHERE r.AnnouncementId = a.AnnouncementId) AS ReadCount " &
        "FROM dbo.Announcements a "

    Private Const CurrentFilter As String =
        "a.IsActive = 1 AND a.StartsAt <= SYSDATETIME() AND (a.EndsAt IS NULL OR a.EndsAt > SYSDATETIME()) "

    ''' <summary>Avisos vigentes que el usuario todavía no ha visto (más recientes primero).</summary>
    Public Shared Function GetUnread(userId As Integer) As List(Of Announcement)
        Return Map(Db.Query(
            SelectSql & "WHERE " & CurrentFilter &
            "AND NOT EXISTS (SELECT 1 FROM dbo.AnnouncementReads r WHERE r.AnnouncementId = a.AnnouncementId AND r.UserId = @UserId) " &
            "ORDER BY a.StartsAt DESC, a.AnnouncementId DESC",
            Db.Param("@UserId", userId)))
    End Function

    ''' <summary>Avisos vigentes (News.aspx).</summary>
    Public Shared Function GetCurrent() As List(Of Announcement)
        Return Map(Db.Query(SelectSql & "WHERE " & CurrentFilter & "ORDER BY a.StartsAt DESC, a.AnnouncementId DESC"))
    End Function

    Public Shared Sub MarkRead(userId As Integer, announcementIds As IEnumerable(Of Integer))
        For Each id In announcementIds.Distinct()
            Db.Execute(
                "IF NOT EXISTS (SELECT 1 FROM dbo.AnnouncementReads WHERE AnnouncementId = @Id AND UserId = @UserId) " &
                "  INSERT INTO dbo.AnnouncementReads (AnnouncementId, UserId, ReadAt) VALUES (@Id, @UserId, SYSDATETIME());",
                Db.Param("@Id", id), Db.Param("@UserId", userId))
        Next
    End Sub

    Public Shared Function GetAll() As List(Of Announcement)
        Return Map(Db.Query(SelectSql & "ORDER BY a.StartsAt DESC, a.AnnouncementId DESC"))
    End Function

    Public Shared Function GetById(announcementId As Integer) As Announcement
        Return Map(Db.Query(SelectSql & "WHERE a.AnnouncementId = @Id", Db.Param("@Id", announcementId))).FirstOrDefault()
    End Function

    ''' <summary>Crea o edita un aviso. Las fechas son días: se publica el día de inicio y deja de verse tras el día de fin.</summary>
    Public Shared Function Save(item As Announcement, adminUserId As Integer) As Integer
        item.Title = If(item.Title, "").Trim()
        item.Body = If(item.Body, "").Trim()
        If item.Title.Length = 0 Then Throw New ArgumentException("Ponle un título al aviso.")
        If item.Title.Length > 120 Then Throw New ArgumentException("El título es demasiado largo (máximo 120 caracteres).")
        If item.Body.Length = 0 Then Throw New ArgumentException("Escribe el texto del aviso.")
        If item.Body.Length > 1000 Then Throw New ArgumentException("El texto es demasiado largo (máximo 1000 caracteres).")
        If item.EndsAt.HasValue AndAlso item.EndsAt.Value <= item.StartsAt Then Throw New ArgumentException("La fecha de fin debe ser posterior a la de inicio.")

        Dim parameters = {
            Db.Param("@Title", item.Title),
            Db.Param("@Body", item.Body),
            Db.Param("@StartsAt", item.StartsAt),
            Db.Param("@EndsAt", If(item.EndsAt.HasValue, CObj(item.EndsAt.Value), Nothing)),
            Db.Param("@CreatedBy", adminUserId),
            Db.Param("@Id", item.AnnouncementId)
        }
        If item.AnnouncementId <= 0 Then
            Return Db.Scalar(Of Integer)(
                "INSERT INTO dbo.Announcements (Title, Body, StartsAt, EndsAt, IsActive, CreatedBy, CreatedAt) " &
                "VALUES (@Title, @Body, @StartsAt, @EndsAt, 1, @CreatedBy, SYSDATETIME()); SELECT CAST(SCOPE_IDENTITY() AS INT);", parameters)
        End If
        If Db.Execute("UPDATE dbo.Announcements SET Title = @Title, Body = @Body, StartsAt = @StartsAt, EndsAt = @EndsAt WHERE AnnouncementId = @Id", parameters) = 0 Then
            Throw New InvalidOperationException("El aviso ya no existe.")
        End If
        Return item.AnnouncementId
    End Function

    Public Shared Sub SetActive(announcementId As Integer, active As Boolean)
        Db.Execute("UPDATE dbo.Announcements SET IsActive = @Active WHERE AnnouncementId = @Id", Db.Param("@Active", active), Db.Param("@Id", announcementId))
    End Sub

    Private Shared Function Map(table As DataTable) As List(Of Announcement)
        Dim result As New List(Of Announcement)
        For Each row As DataRow In table.Rows
            result.Add(New Announcement With {
                .AnnouncementId = Db.IntValue(row, "AnnouncementId"),
                .Title = Db.StringValue(row, "Title"),
                .Body = Db.StringValue(row, "Body"),
                .StartsAt = Db.DateValue(row, "StartsAt"),
                .EndsAt = Db.NullableDate(row, "EndsAt"),
                .IsActive = Db.BoolValue(row, "IsActive", True),
                .ReadCount = Db.IntValue(row, "ReadCount")
            })
        Next
        Return result
    End Function

End Class

Imports System.Globalization

''' <summary>Evento del club en el calendario de todos (dbo.ClubEvents), p. ej. «local reservado».</summary>
Public Class ClubEvent
    Public Property EventId As Integer
    Public Property Title As String
    Public Property Description As String
    Public Property StartDate As Date
    Public Property EndDate As Date
    ''' <summary>True si el local está reservado y no se puede entrenar allí esos días.</summary>
    Public Property VenueReserved As Boolean = True
    ''' <summary>Día en que se avisa a los usuarios (aviso del club al entrar), o Nothing si no se avisa.</summary>
    Public Property NotifyOn As Date?
    Public Property IsActive As Boolean = True
    Public Property AnnouncementId As Integer?

    Private Shared ReadOnly Es As CultureInfo = CultureInfo.GetCultureInfo("es-ES")

    Public Function Covers(day As Date) As Boolean
        Return day.Date >= StartDate.Date AndAlso day.Date <= EndDate.Date
    End Function

    Public ReadOnly Property KindLabel As String
        Get
            Return If(VenueReserved, "Local reservado", "Evento del club")
        End Get
    End Property

    Public ReadOnly Property DatesText As String
        Get
            If StartDate.Date = EndDate.Date Then Return StartDate.ToString("dddd d 'de' MMMM", Es)
            Return StartDate.ToString("d MMM", Es) & " – " & EndDate.ToString("d MMM yyyy", Es)
        End Get
    End Property

    Public ReadOnly Property ShortText As String
        Get
            Return KindLabel & ": " & Title
        End Get
    End Property

    Public ReadOnly Property CssClass As String
        Get
            Return If(VenueReserved, "is-reserved", "is-club")
        End Get
    End Property

    Public ReadOnly Property NotifyText As String
        Get
            If Not NotifyOn.HasValue Then Return "Sin aviso"
            Return "Aviso el " & NotifyOn.Value.ToString("d MMM", Es)
        End Get
    End Property
End Class

''' <summary>
''' Eventos del club. Se ven en el calendario, la semana y el día de todos los usuarios; al crear una
''' semana se avisa si coincide con alguno. El aviso a los usuarios reutiliza los avisos del club
''' (dbo.Announcements): el evento guarda el AnnouncementId que crea y mantiene sincronizado.
''' </summary>
Public NotInheritable Class ClubEventService

    Private Const SelectSql As String =
        "SELECT EventId, Title, Description, StartDate, EndDate, VenueReserved, NotifyOn, IsActive, AnnouncementId FROM dbo.ClubEvents "

    ''' <summary>Eventos activos que tocan algún día entre <paramref name="fromDate"/> y <paramref name="toDate"/> (incluidos).</summary>
    Public Shared Function GetBetween(fromDate As Date, toDate As Date) As List(Of ClubEvent)
        Return Map(Db.Query(
            SelectSql & "WHERE IsActive = 1 AND StartDate <= @To AND EndDate >= @From ORDER BY StartDate, EventId",
            Db.Param("@From", fromDate.Date), Db.Param("@To", toDate.Date)))
    End Function

    Public Shared Function GetForDay(day As Date) As List(Of ClubEvent)
        Return GetBetween(day, day)
    End Function

    Public Shared Function GetAll() As List(Of ClubEvent)
        Return Map(Db.Query(SelectSql & "ORDER BY StartDate DESC, EventId DESC"))
    End Function

    Public Shared Function GetById(eventId As Integer) As ClubEvent
        Return Map(Db.Query(SelectSql & "WHERE EventId = @Id", Db.Param("@Id", eventId))).FirstOrDefault()
    End Function

    Public Shared Function Save(item As ClubEvent, adminUserId As Integer) As Integer
        item.Title = If(item.Title, "").Trim()
        item.Description = If(item.Description, "").Trim()
        If item.Title.Length = 0 Then Throw New ArgumentException("Ponle un nombre al evento.")
        If item.Title.Length > 120 Then Throw New ArgumentException("El nombre es demasiado largo (máximo 120 caracteres).")
        If item.Description.Length > 500 Then Throw New ArgumentException("La descripción es demasiado larga (máximo 500 caracteres).")
        If item.EndDate < item.StartDate Then Throw New ArgumentException("La fecha de fin no puede ser anterior a la de inicio.")
        If (item.EndDate - item.StartDate).TotalDays > 90 Then Throw New ArgumentException("Un evento puede durar como mucho 90 días.")
        If item.NotifyOn.HasValue AndAlso item.NotifyOn.Value.Date > item.EndDate.Date Then
            Throw New ArgumentException("El aviso tiene que ser antes de que termine el evento.")
        End If

        Dim existing = If(item.EventId > 0, GetById(item.EventId), Nothing)
        If item.EventId > 0 AndAlso existing Is Nothing Then Throw New InvalidOperationException("El evento ya no existe.")
        If existing IsNot Nothing Then item.IsActive = existing.IsActive

        item.AnnouncementId = SyncAnnouncement(item, If(existing Is Nothing, Nothing, existing.AnnouncementId), adminUserId)

        Dim parameters = {
            Db.Param("@Title", item.Title),
            Db.Param("@Description", If(item.Description.Length = 0, Nothing, item.Description)),
            Db.Param("@StartDate", item.StartDate.Date),
            Db.Param("@EndDate", item.EndDate.Date),
            Db.Param("@VenueReserved", item.VenueReserved),
            Db.Param("@NotifyOn", If(item.NotifyOn.HasValue, CObj(item.NotifyOn.Value.Date), Nothing)),
            Db.Param("@AnnouncementId", If(item.AnnouncementId.HasValue, CObj(item.AnnouncementId.Value), Nothing)),
            Db.Param("@CreatedBy", adminUserId),
            Db.Param("@Id", item.EventId)
        }
        If item.EventId <= 0 Then
            item.EventId = Db.Scalar(Of Integer)(
                "INSERT INTO dbo.ClubEvents (Title, Description, StartDate, EndDate, VenueReserved, NotifyOn, IsActive, AnnouncementId, CreatedBy, CreatedAt) " &
                "VALUES (@Title, @Description, @StartDate, @EndDate, @VenueReserved, @NotifyOn, 1, @AnnouncementId, @CreatedBy, SYSDATETIME()); " &
                "SELECT CAST(SCOPE_IDENTITY() AS INT);", parameters)
        Else
            Db.Execute("UPDATE dbo.ClubEvents SET Title = @Title, Description = @Description, StartDate = @StartDate, EndDate = @EndDate, " &
                       "VenueReserved = @VenueReserved, NotifyOn = @NotifyOn, AnnouncementId = @AnnouncementId WHERE EventId = @Id", parameters)
        End If
        Return item.EventId
    End Function

    Public Shared Sub SetActive(eventId As Integer, active As Boolean)
        Dim item = GetById(eventId)
        If item Is Nothing Then Return
        Db.Execute("UPDATE dbo.ClubEvents SET IsActive = @Active WHERE EventId = @Id", Db.Param("@Active", active), Db.Param("@Id", eventId))
        If item.AnnouncementId.HasValue Then AnnouncementService.SetActive(item.AnnouncementId.Value, active AndAlso item.NotifyOn.HasValue)
    End Sub

    ''' <summary>Crea o actualiza el aviso del club del evento (o lo retira si ya no se quiere avisar).</summary>
    Private Shared Function SyncAnnouncement(item As ClubEvent, currentId As Integer?, adminUserId As Integer) As Integer?
        If Not item.NotifyOn.HasValue Then
            If currentId.HasValue Then AnnouncementService.SetActive(currentId.Value, False)
            Return currentId
        End If

        Dim body = item.DatesText & "." &
            If(item.VenueReserved, " El local está reservado: esos días no se podrá entrenar allí.", "") &
            If(item.Description.Length > 0, vbLf & vbLf & item.Description, "")
        If body.Length > 1000 Then body = body.Substring(0, 1000)
        Dim notify = item.NotifyOn.Value.Date
        Dim startsAt As DateTime = If(notify <= Date.Today, DateTime.Now.AddSeconds(-1), notify)
        If currentId.HasValue Then
            Dim current = AnnouncementService.GetById(currentId.Value)
            If current IsNot Nothing AndAlso current.StartsAt.Date = notify Then startsAt = current.StartsAt
            If current IsNot Nothing AndAlso notify < Date.Today AndAlso current.StartsAt.Date <= Date.Today Then startsAt = current.StartsAt
        End If
        Dim announcement As New Announcement With {
            .AnnouncementId = If(currentId, 0),
            .Title = (item.KindLabel & ": " & item.Title),
            .Body = body,
            .StartsAt = startsAt,
            .EndsAt = item.EndDate.Date.AddDays(1)
        }
        If announcement.Title.Length > 120 Then announcement.Title = announcement.Title.Substring(0, 120)
        If announcement.EndsAt.Value <= announcement.StartsAt Then announcement.EndsAt = announcement.StartsAt.AddDays(1)
        Dim id = AnnouncementService.Save(announcement, adminUserId)
        AnnouncementService.SetActive(id, item.IsActive)
        Return id
    End Function

    Private Shared Function Map(table As DataTable) As List(Of ClubEvent)
        Dim result As New List(Of ClubEvent)
        For Each row As DataRow In table.Rows
            Dim notify = Db.NullableDate(row, "NotifyOn")
            Dim ann = Db.NullableInt(row, "AnnouncementId")
            result.Add(New ClubEvent With {
                .EventId = Db.IntValue(row, "EventId"),
                .Title = Db.StringValue(row, "Title"),
                .Description = Db.StringValue(row, "Description"),
                .StartDate = Db.DateValue(row, "StartDate"),
                .EndDate = Db.DateValue(row, "EndDate"),
                .VenueReserved = Db.BoolValue(row, "VenueReserved", True),
                .NotifyOn = If(notify.HasValue, CType(notify.Value.Date, Date?), Nothing),
                .IsActive = Db.BoolValue(row, "IsActive", True),
                .AnnouncementId = ann
            })
        Next
        Return result
    End Function

End Class

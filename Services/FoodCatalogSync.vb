Imports System.Data
Imports System.Globalization
Imports System.Threading
Imports System.Web.Hosting

''' <summary>
''' Catálogo semanal de alimentos (0.129, script 025): cuando entra un administrador (en BST Training o en
''' MA'S FOOD TRACKER) y hace más o menos una semana de la última vez, se pone al día en segundo plano la copia
''' de Open Food Facts guardada en dbo.FoodProducts (Source = off), para que buscar y escanear encuentren esos
''' productos aunque Open Food Facts no responda o se haya llegado al límite por minuto:
''' · refresca las copias que llevan más de un mes sin actualizar (de 100 en 100 códigos por petición);
''' · añade los productos más escaneados en España, unas páginas cada vez (la siguiente vez sigue por donde iba);
''' · añade los productos de España dados de alta hace poco en Open Food Facts.
''' Cada ejecución queda en dbo.FoodCatalogSyncs (y así solo la lanza un servidor a la vez). Va despacio (una
''' petición cada 2 s) y nunca envía datos de usuarios: solo consultas por país, orden y códigos de barras.
''' </summary>
Public NotInheritable Class FoodCatalogSync

    Private Sub New()
    End Sub

    ''' <summary>Días entre dos actualizaciones correctas.</summary>
    Public Const IntervalDays As Integer = 7
    ''' <summary>Si una ejecución falla o se corta, no se vuelve a intentar hasta pasadas estas horas.</summary>
    Private Const RetryHours As Integer = 6
    ''' <summary>Páginas de los más escaneados en cada ejecución (100 productos cada una).</summary>
    Private Const PopularPages As Integer = 5
    ''' <summary>Páginas de los recién añadidos en cada ejecución.</summary>
    Private Const NewestPages As Integer = 2
    ''' <summary>Copias que se refrescan como mucho en cada ejecución, y a partir de qué antigüedad.</summary>
    Private Const MaxRefresh As Integer = 1000
    Private Const RefreshAfterDays As Integer = 30
    ''' <summary>Tope de copias guardadas: al llegar, solo se refrescan las que hay.</summary>
    Private Const MaxCatalogProducts As Integer = 20000
    Private Const PauseMs As Integer = 2000
    Private Const CheckCacheKey As String = "food-catalog:next-check"
    Private Const StatusCacheKey As String = "food-catalog:status"

    Private Shared _running As Integer

    ''' <summary>
    ''' Si el usuario es administrador y toca, lanza la actualización en segundo plano (la página no espera).
    ''' Como mucho una consulta a la base de datos por hora y servidor.
    ''' </summary>
    Public Shared Sub TriggerIfDue(user As AppUser)
        If user Is Nothing OrElse Not user.IsAdmin OrElse user.IsDisabled Then Return
        If HttpRuntime.Cache(CheckCacheKey) IsNot Nothing Then Return
        HttpRuntime.Cache.Insert(CheckCacheKey, True, Nothing, DateTime.UtcNow.AddHours(1), Caching.Cache.NoSlidingExpiration)
        If Interlocked.CompareExchange(_running, 1, 0) <> 0 Then Return
        Try
            Dim claim = TryClaim(user.UserId)
            If claim Is Nothing Then
                Interlocked.Exchange(_running, 0)
                Return
            End If
            HostingEnvironment.QueueBackgroundWorkItem(
                Sub(cancel As CancellationToken)
                    Try
                        Run(claim.Item1, claim.Item2, cancel)
                    Finally
                        Interlocked.Exchange(_running, 0)
                    End Try
                End Sub)
        Catch ex As Exception
            Interlocked.Exchange(_running, 0)
            ErrorLogService.Log(ex, Nothing, "FoodCatalogSync")
        End Try
    End Sub

    ''' <summary>
    ''' Reserva la ejecución en la base de datos si toca (sin otra en las últimas horas ni una correcta en la
    ''' última semana). Devuelve (SyncId, página de inicio) o Nothing.
    ''' </summary>
    Private Shared Function TryClaim(userId As Integer) As Tuple(Of Integer, Integer)
        Dim table = Db.Query(
            "SET XACT_ABORT ON; BEGIN TRAN; " &
            "IF NOT EXISTS (SELECT 1 FROM dbo.FoodCatalogSyncs WITH (UPDLOCK, HOLDLOCK) " &
            "               WHERE StartedAt > DATEADD(HOUR, -@RetryHours, SYSDATETIME()) " &
            "                  OR (Succeeded = 1 AND FinishedAt > DATEADD(DAY, -@IntervalDays, SYSDATETIME()))) " &
            "BEGIN " &
            "  DECLARE @Page INT = ISNULL((SELECT TOP (1) NextPage FROM dbo.FoodCatalogSyncs WHERE Succeeded = 1 ORDER BY SyncId DESC), 1); " &
            "  INSERT INTO dbo.FoodCatalogSyncs (StartedBy, StartPage, NextPage) VALUES (@UserId, @Page, @Page); " &
            "  SELECT CAST(SCOPE_IDENTITY() AS INT) AS SyncId, @Page AS Page; " &
            "END " &
            "COMMIT;",
            Db.Param("@UserId", userId), Db.Param("@RetryHours", RetryHours), Db.Param("@IntervalDays", IntervalDays))
        If table.Rows.Count = 0 Then Return Nothing
        Return Tuple.Create(CInt(table.Rows(0)("SyncId")), CInt(table.Rows(0)("Page")))
    End Function

    Private Shared Sub Run(syncId As Integer, startPage As Integer, cancel As CancellationToken)
        Dim added = 0, updated = 0, requests = 0, answered = 0
        Dim nextPage = startPage
        Try
            Dim stamps = FoodService.GetSharedOffStamps()
            Dim fresh = DateTime.Now.AddDays(-IntervalDays)

            ' Guarda un producto: nuevo (si queda sitio) o al día si su copia tiene más de una semana.
            Dim save = Sub(product As FoodProduct)
                           Dim stamp As DateTime
                           Dim known = stamps.TryGetValue(product.SourceKey, stamp)
                           If known AndAlso stamp > fresh Then Return
                           If Not known AndAlso stamps.Count >= MaxCatalogProducts Then Return
                           Try
                               FoodService.SaveShared(product)
                               stamps(product.SourceKey) = DateTime.Now
                               If known Then updated += 1 Else added += 1
                           Catch ex As SqlClient.SqlException
                               ' Un producto con datos que la tabla no admite no para el resto.
                           End Try
                       End Sub
            ' Una petición, con pausa antes para no cargar el servicio. False si se ha cancelado.
            Dim fetch = Function(request As Func(Of List(Of FoodProduct))) As Boolean
                            If requests > 0 AndAlso cancel.WaitHandle.WaitOne(PauseMs) Then Return False
                            requests += 1
                            Dim products = request()
                            If products IsNot Nothing Then
                                answered += 1
                                products.ForEach(save)
                            End If
                            Return Not cancel.IsCancellationRequested
                        End Function

            ' 1) Copias antiguas.
            Dim stale = FoodService.GetStaleOffCodes(DateTime.Now.AddDays(-RefreshAfterDays), MaxRefresh)
            For i = 0 To stale.Count - 1 Step OpenFoodFactsClient.CatalogPageSize
                Dim chunk = stale.Skip(i).Take(OpenFoodFactsClient.CatalogPageSize).ToList()
                If Not fetch(Function() OpenFoodFactsClient.FetchByCodes(chunk)) Then Exit Sub
            Next

            ' 2) Los más escaneados en España, siguiendo por la página donde se quedó la última vez.
            For i = 0 To PopularPages - 1
                Dim page = nextPage
                If Not fetch(Function() OpenFoodFactsClient.FetchPopularInSpain(page)) Then Exit Sub
                nextPage = If(page >= OpenFoodFactsClient.CatalogMaxPage, 1, page + 1)
            Next

            ' 3) Los recién añadidos en España.
            For page = 1 To NewestPages
                Dim current = page
                If Not fetch(Function() OpenFoodFactsClient.FetchNewestInSpain(current)) Then Exit Sub
            Next
        Catch ex As Exception
            ErrorLogService.Log(ex, Nothing, "FoodCatalogSync")
        Finally
            Finish(syncId, added, updated, requests, answered > 0, nextPage)
        End Try
    End Sub

    Private Shared Sub Finish(syncId As Integer, added As Integer, updated As Integer, requests As Integer, succeeded As Boolean, nextPage As Integer)
        Try
            Db.Execute(
                "UPDATE dbo.FoodCatalogSyncs SET FinishedAt = SYSDATETIME(), Added = @Added, Updated = @Updated, Requests = @Requests, " &
                "  Succeeded = @Succeeded, NextPage = @NextPage WHERE SyncId = @Id",
                Db.Param("@Added", added), Db.Param("@Updated", updated), Db.Param("@Requests", requests),
                Db.Param("@Succeeded", succeeded), Db.Param("@NextPage", nextPage), Db.Param("@Id", syncId))
            HttpRuntime.Cache.Remove(StatusCacheKey)
        Catch ex As Exception
            ErrorLogService.Log(ex, Nothing, "FoodCatalogSync")
        End Try
    End Sub

    ''' <summary>
    ''' Texto para los administradores en el pie de la app: cuántos productos hay guardados y cuándo se
    ''' actualizó el catálogo. Vacío si aún no se ha hecho nunca. En memoria 10 minutos.
    ''' </summary>
    Public Shared Function StatusText() As String
        Dim cached = TryCast(HttpRuntime.Cache(StatusCacheKey), String)
        If cached IsNot Nothing Then Return cached
        Dim text = ""
        Try
            Dim table = Db.Query(
                "SELECT TOP (1) s.FinishedAt, s.Added, s.Updated, " &
                "  (SELECT COUNT(*) FROM dbo.FoodProducts WHERE Source = N'off') AS Saved, " &
                "  (SELECT COUNT(*) FROM dbo.FoodCatalogSyncs WHERE FinishedAt IS NULL AND StartedAt > DATEADD(HOUR, -@RetryHours, SYSDATETIME())) AS Running " &
                "FROM dbo.FoodCatalogSyncs s WHERE s.Succeeded = 1 ORDER BY s.SyncId DESC",
                Db.Param("@RetryHours", RetryHours))
            If table.Rows.Count > 0 Then
                Dim row = table.Rows(0)
                Dim es = CultureInfo.GetCultureInfo("es-ES")
                text = String.Format(es, "Catálogo de alimentos: {0:N0} productos guardados · actualizado el {1:d MMM} (+{2:N0} nuevos, {3:N0} al día)",
                                     CInt(row("Saved")), CDate(row("FinishedAt")), CInt(row("Added")), CInt(row("Updated")))
                If CInt(row("Running")) > 0 Then text &= " · actualizándose ahora"
            End If
        Catch ex As SqlClient.SqlException
            text = ""
        End Try
        HttpRuntime.Cache.Insert(StatusCacheKey, text, Nothing, DateTime.UtcNow.AddMinutes(10), Caching.Cache.NoSlidingExpiration)
        Return text
    End Function

End Class

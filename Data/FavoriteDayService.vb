Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization

''' <summary>Entrenamiento entero guardado por un usuario para ponerlo en otros días (0.161, script 032).</summary>
Public Class FavoriteDay
    Public Property FavoriteDayId As Integer
    Public Property ContentKey As String
    ''' <summary>Es del usuario que lo pide: solo entonces lo puede cambiar o quitar.</summary>
    Public Property IsOwn As Boolean = True
    ''' <summary>Lo ha guardado un administrador: les sale a todos, con la etiqueta «Admin» (0.178).</summary>
    Public Property IsAdmin As Boolean
    Public Property Title As String
    Public Property Focus As String
    Public Property EquipmentMask As Integer
    Public Property StartRestSeconds As Integer
    Public Property Blocks As New List(Of TrainingBlock)
End Class

''' <summary>
''' Días favoritos (0.161): copia de un entrenamiento con todos sus bloques, independiente del día de origen. Como los
''' bloques (FavoriteBlockService), se reconocen por el contenido sin los nombres (ContentKey). No guardan si era en
''' pareja. Todo filtra por UserId; los métodos que cambian algo devuelven el error o "". Los de los administradores los
''' ve y los pone cualquiera (GetVisible, 0.178), pero solo los cambia su dueño.
''' </summary>
Public NotInheritable Class FavoriteDayService

    Public Const MaxPerUser As Integer = 40

    Private Const NotFound As String = "Ese día ya no está en tus favoritos."

    Private Sub New()
    End Sub

    ''' <summary>Huella del contenido del día: la de sus bloques, en orden.</summary>
    Public Shared Function KeyOf(blocks As IEnumerable(Of TrainingBlock)) As String
        Return FavoriteBlockService.Hash(String.Join(vbLf, blocks.Select(Function(b) FavoriteBlockService.KeyOf(b))))
    End Function

    Public Shared Function IsFavorite(userId As Integer, day As TrainingDay) As Boolean
        If day.Blocks.Count = 0 Then Return False
        Return Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.FavoriteDays WHERE UserId = @UserId AND ContentKey = @Key",
                                     Db.Param("@UserId", userId), Db.Param("@Key", KeyOf(day.Blocks))) > 0
    End Function

    ''' <summary>Días favoritos del usuario con sus bloques y ejercicios, los últimos guardados primero.</summary>
    Public Shared Function GetAll(userId As Integer) As List(Of FavoriteDay)
        Return Load(userId, False)
    End Function

    ''' <summary>Los del usuario y, detrás, los de los administradores (0.178), sin repetir los que tienen el mismo contenido.</summary>
    Public Shared Function GetVisible(userId As Integer) As List(Of FavoriteDay)
        Return Load(userId, True)
    End Function

    Private Shared Function Load(userId As Integer, includeShared As Boolean) As List(Of FavoriteDay)
        Dim sharedFlag = If(includeShared, 1, 0)
        Dim result As New List(Of FavoriteDay)
        Dim keys As New HashSet(Of String)(StringComparer.Ordinal)
        For Each row As DataRow In Db.Query(
            "SELECT f.FavoriteDayId, f.UserId, u.IsAdmin, f.ContentKey, f.Title, f.Focus, f.EquipmentMask, f.StartRestSeconds " &
            "FROM dbo.FavoriteDays f INNER JOIN dbo.Users u ON u.UserId = f.UserId WHERE " & FavoriteBlockService.VisibleFilter & " " &
            "ORDER BY CASE WHEN f.UserId = @UserId THEN 0 ELSE 1 END, f.CreatedAt DESC, f.FavoriteDayId DESC",
            Db.Param("@UserId", userId), Db.Param("@Shared", sharedFlag)).Rows
            If Not keys.Add(Db.StringValue(row, "ContentKey")) Then Continue For
            result.Add(New FavoriteDay With {
                .FavoriteDayId = Db.IntValue(row, "FavoriteDayId"),
                .ContentKey = Db.StringValue(row, "ContentKey"),
                .IsOwn = Db.IntValue(row, "UserId") = userId,
                .IsAdmin = Convert.ToBoolean(row("IsAdmin")),
                .Title = Db.StringValue(row, "Title"),
                .Focus = Db.StringValue(row, "Focus"),
                .EquipmentMask = Db.IntValue(row, "EquipmentMask"),
                .StartRestSeconds = WorkoutGenerator.ClampBlockRest(Db.IntValue(row, "StartRestSeconds"))
            })
        Next
        If result.Count = 0 Then Return result

        Dim days = result.ToDictionary(Function(f) f.FavoriteDayId)
        Dim blocks As New Dictionary(Of String, TrainingBlock)
        For Each row As DataRow In Db.Query(
            "SELECT b.FavoriteDayId, b.BlockOrder, b.Title, b.BlockType, b.Rounds, b.RestSeconds, b.RestAfterSeconds, b.EquipmentMask, b.PrepMessage, b.Notes " &
            "FROM dbo.FavoriteDayBlocks b INNER JOIN dbo.FavoriteDays f ON f.FavoriteDayId = b.FavoriteDayId " &
            "INNER JOIN dbo.Users u ON u.UserId = f.UserId WHERE " & FavoriteBlockService.VisibleFilter & " ORDER BY b.FavoriteDayId, b.BlockOrder",
            Db.Param("@UserId", userId), Db.Param("@Shared", sharedFlag)).Rows
            Dim favorite As FavoriteDay = Nothing
            If Not days.TryGetValue(Db.IntValue(row, "FavoriteDayId"), favorite) Then Continue For
            Dim block = FavoriteBlockService.ReadBlock(row)
            block.BlockOrder = Db.IntValue(row, "BlockOrder")
            favorite.Blocks.Add(block)
            blocks(BlockKey(row)) = block
        Next
        For Each row As DataRow In Db.Query(
            "SELECT e.FavoriteDayId, e.BlockOrder, e.ExerciseOrder, e.ExerciseId, e.Name, e.MetricType, e.Sets, e.Reps, e.Seconds, e.RestSeconds, e.TimeCapSeconds, e.Instructions, e.EquipmentText " &
            "FROM dbo.FavoriteDayExercises e INNER JOIN dbo.FavoriteDays f ON f.FavoriteDayId = e.FavoriteDayId " &
            "INNER JOIN dbo.Users u ON u.UserId = f.UserId WHERE " & FavoriteBlockService.VisibleFilter & " ORDER BY e.FavoriteDayId, e.BlockOrder, e.ExerciseOrder",
            Db.Param("@UserId", userId), Db.Param("@Shared", sharedFlag)).Rows
            Dim block As TrainingBlock = Nothing
            If blocks.TryGetValue(BlockKey(row), block) Then block.Exercises.Add(FavoriteBlockService.ReadExercise(row))
        Next
        Return result
    End Function

    Private Shared Function BlockKey(row As DataRow) As String
        Return Db.IntValue(row, "FavoriteDayId").ToString(CultureInfo.InvariantCulture) & "-" & Db.IntValue(row, "BlockOrder").ToString(CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Guarda (o quita) en favoritos un entrenamiento del usuario, hecho o no.</summary>
    Public Shared Function SetFavorite(userId As Integer, dayId As Integer, favorite As Boolean) As String
        Dim day = TrainingService.GetTrainingDay(userId, dayId)
        If day Is Nothing OrElse day.IsRestDay Then Return "No se ha encontrado ese entrenamiento."
        If day.Blocks.Count = 0 Then Return "Añade algún bloque antes de guardarlo en favoritos."
        Dim key = KeyOf(day.Blocks)
        If Not favorite Then
            Db.Execute("DELETE FROM dbo.FavoriteDays WHERE UserId = @UserId AND ContentKey = @Key", Db.Param("@UserId", userId), Db.Param("@Key", key))
            Return ""
        End If
        If IsFavorite(userId, day) Then Return ""
        If Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.FavoriteDays WHERE UserId = @UserId", Db.Param("@UserId", userId)) >= MaxPerUser Then
            Return "Puedes guardar hasta " & MaxPerUser.ToString(CultureInfo.InvariantCulture) & " días. Quita alguno antes."
        End If
        Try
            Insert(userId, key, day, TrainingService.GetDayEquipmentMask(userId, dayId))
        Catch ex As SqlException When ex.Number = 2601 OrElse ex.Number = 2627
            ' Dos pulsaciones a la vez: ya está guardado.
        End Try
        Return ""
    End Function

    Private Shared Sub Insert(userId As Integer, key As String, day As TrainingDay, mask As Integer)
        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Try
                    Dim id As Integer
                    Using command As New SqlCommand(
                        "INSERT INTO dbo.FavoriteDays (UserId, ContentKey, Title, Focus, EquipmentMask, StartRestSeconds) " &
                        "VALUES (@UserId, @Key, @Title, @Focus, @Mask, @StartRest); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                        command.Parameters.Add(Db.Param("@UserId", userId))
                        command.Parameters.Add(Db.Param("@Key", key))
                        command.Parameters.Add(Db.Param("@Title", If(day.Title, "")))
                        command.Parameters.Add(Db.Param("@Focus", If(day.Focus, "")))
                        command.Parameters.Add(Db.Param("@Mask", mask))
                        command.Parameters.Add(Db.Param("@StartRest", WorkoutGenerator.ClampBlockRest(day.StartRestSeconds)))
                        id = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using
                    Dim blockOrder = 0
                    For Each block In day.Blocks
                        blockOrder += 1
                        Using command As New SqlCommand(
                            "INSERT INTO dbo.FavoriteDayBlocks (FavoriteDayId, BlockOrder, Title, BlockType, Rounds, RestSeconds, RestAfterSeconds, EquipmentMask, PrepMessage, Notes) " &
                            "VALUES (@Id, @Order, @Title, @BlockType, @Rounds, @Rest, @RestAfter, @Mask, @PrepMessage, @Notes);", connection, transaction)
                            command.Parameters.Add(Db.Param("@Id", id))
                            command.Parameters.Add(Db.Param("@Order", blockOrder))
                            command.Parameters.Add(Db.Param("@Title", If(block.Title, "")))
                            command.Parameters.Add(Db.Param("@BlockType", If(block.BlockType, "")))
                            command.Parameters.Add(Db.Param("@Rounds", Math.Max(1, block.Rounds)))
                            command.Parameters.Add(Db.Param("@Rest", WorkoutGenerator.ClampRest(block.RestSeconds)))
                            command.Parameters.Add(Db.Param("@RestAfter", WorkoutGenerator.ClampBlockRest(block.RestAfterSeconds)))
                            command.Parameters.Add(Db.Param("@Mask", block.EquipmentMask))
                            command.Parameters.Add(TrainingService.PrepMessageParam(block))
                            command.Parameters.AddWithValue("@Notes", If(String.IsNullOrEmpty(block.Notes), CObj(DBNull.Value), block.Notes))
                            command.ExecuteNonQuery()
                        End Using
                        Dim order = 0
                        For Each e In block.Exercises
                            order += 1
                            Using command As New SqlCommand(
                                "INSERT INTO dbo.FavoriteDayExercises (FavoriteDayId, BlockOrder, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, TimeCapSeconds, Instructions, EquipmentText) " &
                                "VALUES (@Id, @Block, @Order, @ExerciseId, @Name, @Metric, @Sets, @Reps, @Seconds, @Rest, @TimeCap, @Instructions, @Equipment);", connection, transaction)
                                command.Parameters.Add(Db.Param("@Id", id))
                                command.Parameters.Add(Db.Param("@Block", blockOrder))
                                command.Parameters.Add(Db.Param("@Order", order))
                                command.Parameters.Add(Db.Param("@ExerciseId", e.ExerciseId))
                                command.Parameters.Add(Db.Param("@Name", If(e.Name, "")))
                                command.Parameters.Add(Db.Param("@Metric", If(e.IsTimed, "time", "reps")))
                                command.Parameters.Add(Db.Param("@Sets", Math.Max(1, e.Sets)))
                                command.Parameters.Add(Db.Param("@Reps", e.Reps))
                                command.Parameters.Add(Db.Param("@Seconds", e.Seconds))
                                command.Parameters.Add(Db.Param("@Rest", WorkoutGenerator.ClampRest(e.RestSeconds)))
                                command.Parameters.Add(Db.Param("@TimeCap", If(e.HasTimeCap, WorkoutGenerator.ClampTimeCap(e.TimeCapSeconds), CType(Nothing, Integer?))))
                                command.Parameters.Add(Db.Param("@Instructions", If(e.Instructions, "")))
                                command.Parameters.Add(Db.Param("@Equipment", If(e.EquipmentText, "")))
                                command.ExecuteNonQuery()
                            End Using
                        Next
                    Next
                    transaction.Commit()
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Cambia el nombre de un día favorito; los entrenamientos ya puestos no cambian.</summary>
    Public Shared Function Rename(userId As Integer, favoriteDayId As Integer, title As String) As String
        Dim clean = If(title, "").Trim()
        If clean.Length = 0 Then Return "Escribe un nombre para el entrenamiento."
        If clean.Length > 120 Then Return "El nombre puede tener como mucho 120 caracteres."
        Dim count = Db.Execute("UPDATE dbo.FavoriteDays SET Title = @Title WHERE FavoriteDayId = @Id AND UserId = @UserId",
                               Db.Param("@Title", clean), Db.Param("@Id", favoriteDayId), Db.Param("@UserId", userId))
        Return If(count = 0, NotFound, "")
    End Function

    ''' <summary>Si el día renombrado está en favoritos con el nombre de antes, el favorito toma el nuevo.</summary>
    Public Shared Sub UpdateMatching(userId As Integer, day As TrainingDay, newTitle As String)
        If day.Blocks.Count = 0 Then Return
        Db.Execute("UPDATE dbo.FavoriteDays SET Title = @New WHERE UserId = @UserId AND ContentKey = @Key AND Title = @Old",
                   Db.Param("@New", newTitle), Db.Param("@UserId", userId), Db.Param("@Key", KeyOf(day.Blocks)), Db.Param("@Old", day.Title))
    End Sub

    Public Shared Function Delete(userId As Integer, favoriteDayId As Integer) As String
        Dim count = Db.Execute("DELETE FROM dbo.FavoriteDays WHERE FavoriteDayId = @Id AND UserId = @UserId",
                               Db.Param("@Id", favoriteDayId), Db.Param("@UserId", userId))
        Return If(count = 0, NotFound, "")
    End Function

    ''' <summary>Pone una copia del favorito en una fecha libre del calendario (mismas reglas que TrainingService.AddCustomDay).</summary>
    Public Shared Function AddToDate(userId As Integer, favoriteDayId As Integer, dateValue As Date, ByRef dayId As Integer) As String
        dayId = 0
        Dim favorite = GetVisible(userId).FirstOrDefault(Function(f) f.FavoriteDayId = favoriteDayId)
        If favorite Is Nothing OrElse favorite.Blocks.Count = 0 Then Return NotFound
        Dim day As New TrainingDay With {
            .Title = favorite.Title,
            .Focus = favorite.Focus,
            .Participants = 1,
            .StartRestSeconds = favorite.StartRestSeconds,
            .IncludeBoxing = favorite.Blocks.Any(Function(b) String.Equals(b.BlockType, "Boxeo", StringComparison.OrdinalIgnoreCase)),
            .Blocks = favorite.Blocks
        }
        Return TrainingService.AddPreparedDay(userId, dateValue, day, favorite.EquipmentMask, dayId)
    End Function

End Class

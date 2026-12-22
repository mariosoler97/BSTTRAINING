Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Security.Cryptography
Imports System.Text

''' <summary>Bloque guardado por un usuario para añadirlo a otros entrenamientos (0.136, script 026).</summary>
Public Class FavoriteBlock
    Public Property FavoriteBlockId As Integer
    Public Property ContentKey As String
    Public Property Block As TrainingBlock
End Class

''' <summary>
''' Bloques favoritos (0.136): copia completa de un bloque (nombre, tipo, ejercicios con series, repeticiones o
''' segundos, descansos e instrucciones), independiente del entrenamiento de origen. ContentKey identifica el
''' contenido sin el nombre: la estrella de Day.aspx sale encendida si hay un favorito con el contenido de ese bloque.
''' Todo filtra por UserId; los métodos que cambian algo devuelven el error o "".
''' </summary>
Public NotInheritable Class FavoriteBlockService

    Public Const MaxPerUser As Integer = 60

    Private Sub New()
    End Sub

    ''' <summary>Huella del contenido del bloque: tipo y ejercicios en orden, con sus series, cantidades y descansos.</summary>
    Public Shared Function KeyOf(block As TrainingBlock) As String
        Dim text As New StringBuilder(If(block.BlockType, "").Trim().ToLowerInvariant())
        For Each e In block.Exercises
            text.Append(vbLf).Append(If(e.Name, "").Trim().ToLowerInvariant())
            For Each value In {If(e.IsTimed, 1, 0), Math.Max(1, e.Sets), e.Reps.GetValueOrDefault(), e.Seconds.GetValueOrDefault(), WorkoutGenerator.ClampRest(e.RestSeconds)}
                text.Append("|").Append(value.ToString(CultureInfo.InvariantCulture))
            Next
        Next
        Using sha = SHA256.Create()
            Return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())), 0, 16).Replace("-", "").ToLowerInvariant()
        End Using
    End Function

    ''' <summary>Huellas de los favoritos del usuario.</summary>
    Public Shared Function GetKeys(userId As Integer) As HashSet(Of String)
        Dim keys As New HashSet(Of String)(StringComparer.Ordinal)
        For Each row As DataRow In Db.Query("SELECT ContentKey FROM dbo.FavoriteBlocks WHERE UserId = @UserId", Db.Param("@UserId", userId)).Rows
            keys.Add(Db.StringValue(row, "ContentKey"))
        Next
        Return keys
    End Function

    Public Shared Function CountOf(userId As Integer) As Integer
        Return Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.FavoriteBlocks WHERE UserId = @UserId", Db.Param("@UserId", userId))
    End Function

    ''' <summary>Favoritos del usuario con sus ejercicios, los últimos guardados primero.</summary>
    Public Shared Function GetAll(userId As Integer) As List(Of FavoriteBlock)
        Dim result As New List(Of FavoriteBlock)
        Dim blocks = Db.Query(
            "SELECT FavoriteBlockId, ContentKey, Title, BlockType, Rounds, RestSeconds, RestAfterSeconds, EquipmentMask, Notes FROM dbo.FavoriteBlocks " &
            "WHERE UserId = @UserId ORDER BY CreatedAt DESC, FavoriteBlockId DESC", Db.Param("@UserId", userId))
        For Each row As DataRow In blocks.Rows
            result.Add(New FavoriteBlock With {
                .FavoriteBlockId = Db.IntValue(row, "FavoriteBlockId"),
                .ContentKey = Db.StringValue(row, "ContentKey"),
                .Block = New TrainingBlock With {
                    .Title = Db.StringValue(row, "Title"),
                    .BlockType = Db.StringValue(row, "BlockType"),
                    .Rounds = Db.IntValue(row, "Rounds", 1),
                    .RestSeconds = WorkoutGenerator.ClampRest(Db.IntValue(row, "RestSeconds")),
                    .RestAfterSeconds = WorkoutGenerator.ClampBlockRest(Db.IntValue(row, "RestAfterSeconds", WorkoutGenerator.DefaultBlockRestSeconds)),
                    .EquipmentMask = Db.NullableInt(row, "EquipmentMask"),
                    .Notes = If(Convert.IsDBNull(row("Notes")), Nothing, Db.StringValue(row, "Notes"))
                }
            })
        Next
        If result.Count = 0 Then Return result

        Dim byId = result.ToDictionary(Function(f) f.FavoriteBlockId)
        Dim exercises = Db.Query(
            "SELECT e.FavoriteBlockId, e.ExerciseOrder, e.ExerciseId, e.Name, e.MetricType, e.Sets, e.Reps, e.Seconds, e.RestSeconds, e.Instructions, e.EquipmentText " &
            "FROM dbo.FavoriteBlockExercises e INNER JOIN dbo.FavoriteBlocks f ON f.FavoriteBlockId = e.FavoriteBlockId " &
            "WHERE f.UserId = @UserId ORDER BY e.FavoriteBlockId, e.ExerciseOrder", Db.Param("@UserId", userId))
        For Each row As DataRow In exercises.Rows
            Dim favorite As FavoriteBlock = Nothing
            If Not byId.TryGetValue(Db.IntValue(row, "FavoriteBlockId"), favorite) Then Continue For
            favorite.Block.Exercises.Add(New TrainingExercise With {
                .ExerciseOrder = Db.IntValue(row, "ExerciseOrder"),
                .ExerciseId = Db.NullableInt(row, "ExerciseId"),
                .Name = Db.StringValue(row, "Name"),
                .MetricType = Db.StringValue(row, "MetricType", "reps"),
                .Sets = Db.IntValue(row, "Sets", 1),
                .Reps = Db.NullableInt(row, "Reps"),
                .Seconds = Db.NullableInt(row, "Seconds"),
                .RestSeconds = WorkoutGenerator.ClampRest(Db.IntValue(row, "RestSeconds")),
                .Instructions = Db.StringValue(row, "Instructions"),
                .EquipmentText = Db.StringValue(row, "EquipmentText")
            })
        Next
        Return result
    End Function

    ''' <summary>Guarda (o quita) en favoritos un bloque de un entrenamiento del usuario, hecho o no.</summary>
    Public Shared Function SetFavorite(userId As Integer, blockId As Integer, favorite As Boolean) As String
        Dim block = TrainingService.GetUserBlock(userId, blockId)
        If block Is Nothing OrElse block.Exercises.Count = 0 Then Return "No se ha encontrado ese bloque."
        Dim key = KeyOf(block)
        If Not favorite Then
            Db.Execute("DELETE FROM dbo.FavoriteBlocks WHERE UserId = @UserId AND ContentKey = @Key", Db.Param("@UserId", userId), Db.Param("@Key", key))
            Return ""
        End If
        If GetKeys(userId).Contains(key) Then Return ""
        If CountOf(userId) >= MaxPerUser Then Return "Puedes guardar hasta " & MaxPerUser.ToString(CultureInfo.InvariantCulture) & " bloques. Quita alguno antes."
        Try
            Insert(userId, key, block)
        Catch ex As SqlException When ex.Number = 2601 OrElse ex.Number = 2627
            ' Dos pulsaciones a la vez: ya está guardado.
        End Try
        Return ""
    End Function

    Private Shared Sub Insert(userId As Integer, key As String, block As TrainingBlock)
        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Try
                    Dim id As Integer
                    Using command As New SqlCommand(
                        "INSERT INTO dbo.FavoriteBlocks (UserId, ContentKey, Title, BlockType, Rounds, RestSeconds, RestAfterSeconds, EquipmentMask, Notes) " &
                        "VALUES (@UserId, @Key, @Title, @BlockType, @Rounds, @Rest, @RestAfter, @EquipmentMask, @Notes); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                        command.Parameters.Add(Db.Param("@UserId", userId))
                        command.Parameters.Add(Db.Param("@Key", key))
                        command.Parameters.Add(Db.Param("@Title", block.Title))
                        command.Parameters.Add(Db.Param("@BlockType", block.BlockType))
                        command.Parameters.Add(Db.Param("@Rounds", Math.Max(1, block.Rounds)))
                        command.Parameters.Add(Db.Param("@Rest", WorkoutGenerator.ClampRest(block.RestSeconds)))
                        command.Parameters.Add(Db.Param("@RestAfter", WorkoutGenerator.ClampBlockRest(block.RestAfterSeconds)))
                        command.Parameters.Add(Db.Param("@EquipmentMask", block.EquipmentMask))
                        command.Parameters.AddWithValue("@Notes", If(String.IsNullOrEmpty(block.Notes), CObj(DBNull.Value), block.Notes))
                        id = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using
                    Dim order = 0
                    For Each e In block.Exercises
                        order += 1
                        Using command As New SqlCommand(
                            "INSERT INTO dbo.FavoriteBlockExercises (FavoriteBlockId, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, Instructions, EquipmentText) " &
                            "VALUES (@Id, @Order, @ExerciseId, @Name, @Metric, @Sets, @Reps, @Seconds, @Rest, @Instructions, @Equipment);", connection, transaction)
                            command.Parameters.AddWithValue("@Id", id)
                            command.Parameters.AddWithValue("@Order", order)
                            command.Parameters.AddWithValue("@ExerciseId", If(e.ExerciseId.HasValue, CObj(e.ExerciseId.Value), DBNull.Value))
                            command.Parameters.AddWithValue("@Name", If(e.Name, ""))
                            command.Parameters.AddWithValue("@Metric", If(e.IsTimed, "time", "reps"))
                            command.Parameters.AddWithValue("@Sets", Math.Max(1, e.Sets))
                            command.Parameters.AddWithValue("@Reps", If(e.Reps.HasValue, CObj(e.Reps.Value), DBNull.Value))
                            command.Parameters.AddWithValue("@Seconds", If(e.Seconds.HasValue, CObj(e.Seconds.Value), DBNull.Value))
                            command.Parameters.AddWithValue("@Rest", WorkoutGenerator.ClampRest(e.RestSeconds))
                            command.Parameters.AddWithValue("@Instructions", If(e.Instructions, ""))
                            command.Parameters.AddWithValue("@Equipment", If(e.EquipmentText, ""))
                            command.ExecuteNonQuery()
                        End Using
                    Next
                    transaction.Commit()
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    ''' <summary>Quita un favorito desde la lista; los entrenamientos que ya lo llevan no cambian.</summary>
    Public Shared Function Delete(userId As Integer, favoriteBlockId As Integer) As String
        Dim count = Db.Execute("DELETE FROM dbo.FavoriteBlocks WHERE FavoriteBlockId = @Id AND UserId = @UserId",
                               Db.Param("@Id", favoriteBlockId), Db.Param("@UserId", userId))
        Return If(count = 0, "Ese bloque ya no está en tus favoritos.", "")
    End Function

    ''' <summary>Si el bloque editado está en favoritos con el nombre de antes, el favorito toma el nombre y el material nuevos.</summary>
    Public Shared Sub UpdateMatching(userId As Integer, block As TrainingBlock, newTitle As String, newMask As Integer?)
        Db.Execute("UPDATE dbo.FavoriteBlocks SET Title = @New, EquipmentMask = @Mask WHERE UserId = @UserId AND ContentKey = @Key AND Title = @Old",
                   Db.Param("@New", newTitle), Db.Param("@Mask", newMask), Db.Param("@UserId", userId), Db.Param("@Key", KeyOf(block)), Db.Param("@Old", block.Title))
    End Sub

    ''' <summary>Añade una copia del favorito al final de un entrenamiento del usuario todavía sin hacer.</summary>
    Public Shared Function AddToDay(userId As Integer, dayId As Integer, favoriteBlockId As Integer) As String
        Dim favorite = GetAll(userId).FirstOrDefault(Function(f) f.FavoriteBlockId = favoriteBlockId)
        If favorite Is Nothing OrElse favorite.Block.Exercises.Count = 0 Then Return "Ese bloque ya no está en tus favoritos."
        Dim blockId As Integer
        Return TrainingService.AppendBlock(userId, dayId, favorite.Block, blockId)
    End Function

End Class

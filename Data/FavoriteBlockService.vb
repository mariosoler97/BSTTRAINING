Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Security.Cryptography
Imports System.Text

''' <summary>Bloque guardado por un usuario para añadirlo a otros entrenamientos (0.136, script 026).</summary>
Public Class FavoriteBlock
    Public Property FavoriteBlockId As Integer
    Public Property ContentKey As String
    ''' <summary>Es del usuario que lo pide: solo entonces lo puede cambiar o quitar.</summary>
    Public Property IsOwn As Boolean = True
    ''' <summary>Lo ha guardado un administrador: les sale a todos, con la etiqueta «Admin» (0.178).</summary>
    Public Property IsAdmin As Boolean
    Public Property Block As TrainingBlock
End Class

''' <summary>Ejercicio de un favorito tal como llega de la ventana de editarlo (0.150).</summary>
Public Class FavoriteExerciseEdit
    ''' <summary>Puesto que tenía en el favorito (1 = primero) o 0 si es nuevo, del catálogo (ExerciseId).</summary>
    Public Property Source As Integer
    Public Property ExerciseId As Integer
    Public Property Sets As Integer
    ''' <summary>Repeticiones o segundos, según el ejercicio.</summary>
    Public Property Amount As Integer
    Public Property Rest As Integer
    ''' <summary>Tiempo límite de cada serie (0.173); 0 = con descanso.</summary>
    Public Property TimeCap As Integer
End Class

''' <summary>
''' Bloques favoritos (0.136): copia completa de un bloque (nombre, tipo, ejercicios con series, repeticiones o
''' segundos, descansos e instrucciones), independiente del entrenamiento de origen. ContentKey identifica el
''' contenido sin el nombre: la estrella de Day.aspx sale encendida si hay un favorito con el contenido de ese bloque.
''' Todo filtra por UserId; los métodos que cambian algo devuelven el error o "". Única excepción (0.178): los de los
''' administradores activos los ve y los añade cualquiera (GetVisible), pero solo los cambia su dueño.
''' </summary>
Public NotInheritable Class FavoriteBlockService

    Public Const MaxPerUser As Integer = 60

    ''' <summary>Condición (f = favorito, u = su dueño): los del usuario y, con @Shared = 1, los de los administradores activos.</summary>
    Friend Const VisibleFilter As String = "(f.UserId = @UserId OR (@Shared = 1 AND u.IsAdmin = 1 AND u.IsDisabled = 0))"

    Private Sub New()
    End Sub

    ''' <summary>Huella del contenido del bloque: tipo y ejercicios en orden, con sus series, cantidades y descansos (o tiempo límite).</summary>
    Public Shared Function KeyOf(block As TrainingBlock) As String
        Dim text As New StringBuilder(If(block.BlockType, "").Trim().ToLowerInvariant())
        For Each e In block.Exercises
            text.Append(vbLf).Append(If(e.Name, "").Trim().ToLowerInvariant())
            For Each value In {If(e.IsTimed, 1, 0), Math.Max(1, e.Sets), e.Reps.GetValueOrDefault(), e.Seconds.GetValueOrDefault(), WorkoutGenerator.ClampRest(e.RestSeconds)}
                text.Append("|").Append(value.ToString(CultureInfo.InvariantCulture))
            Next
            ' Solo si lo lleva: así no cambia la huella de lo que ya estaba guardado (0.173).
            If e.HasTimeCap Then text.Append("|c").Append(e.TimeCapSeconds.Value.ToString(CultureInfo.InvariantCulture))
        Next
        Return Hash(text.ToString())
    End Function

    Friend Shared Function Hash(text As String) As String
        Using sha = SHA256.Create()
            Return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text)), 0, 16).Replace("-", "").ToLowerInvariant()
        End Using
    End Function

    ''' <summary>Fila de FavoriteBlocks o FavoriteDayBlocks.</summary>
    Friend Shared Function ReadBlock(row As DataRow) As TrainingBlock
        Return New TrainingBlock With {
            .Title = Db.StringValue(row, "Title"),
            .BlockType = Db.StringValue(row, "BlockType"),
            .Rounds = Db.IntValue(row, "Rounds", 1),
            .RestSeconds = WorkoutGenerator.ClampRest(Db.IntValue(row, "RestSeconds")),
            .RestAfterSeconds = WorkoutGenerator.ClampBlockRest(Db.IntValue(row, "RestAfterSeconds", WorkoutGenerator.DefaultBlockRestSeconds)),
            .EquipmentMask = Db.NullableInt(row, "EquipmentMask"),
            .PrepMessage = Db.StringValue(row, "PrepMessage"),
            .Notes = If(Convert.IsDBNull(row("Notes")), Nothing, Db.StringValue(row, "Notes"))
        }
    End Function

    ''' <summary>Fila de FavoriteBlockExercises o FavoriteDayExercises.</summary>
    Friend Shared Function ReadExercise(row As DataRow) As TrainingExercise
        Return New TrainingExercise With {
            .ExerciseOrder = Db.IntValue(row, "ExerciseOrder"),
            .ExerciseId = Db.NullableInt(row, "ExerciseId"),
            .Name = Db.StringValue(row, "Name"),
            .MetricType = Db.StringValue(row, "MetricType", "reps"),
            .Sets = Db.IntValue(row, "Sets", 1),
            .Reps = Db.NullableInt(row, "Reps"),
            .Seconds = Db.NullableInt(row, "Seconds"),
            .RestSeconds = WorkoutGenerator.ClampRest(Db.IntValue(row, "RestSeconds")),
            .TimeCapSeconds = WorkoutGenerator.ClampTimeCap(Db.NullableInt(row, "TimeCapSeconds")),
            .Instructions = Db.StringValue(row, "Instructions"),
            .EquipmentText = Db.StringValue(row, "EquipmentText")
        }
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
        Return Load(userId, False)
    End Function

    ''' <summary>Los del usuario y, detrás, los de los administradores (0.178), sin repetir los que tienen el mismo contenido.</summary>
    Public Shared Function GetVisible(userId As Integer) As List(Of FavoriteBlock)
        Return Load(userId, True)
    End Function

    Private Shared Function Load(userId As Integer, includeShared As Boolean) As List(Of FavoriteBlock)
        Dim result As New List(Of FavoriteBlock)
        Dim keys As New HashSet(Of String)(StringComparer.Ordinal)
        Dim blocks = Db.Query(
            "SELECT f.FavoriteBlockId, f.UserId, u.IsAdmin, f.ContentKey, f.Title, f.BlockType, f.Rounds, f.RestSeconds, f.RestAfterSeconds, f.EquipmentMask, f.PrepMessage, f.Notes " &
            "FROM dbo.FavoriteBlocks f INNER JOIN dbo.Users u ON u.UserId = f.UserId WHERE " & VisibleFilter & " " &
            "ORDER BY CASE WHEN f.UserId = @UserId THEN 0 ELSE 1 END, f.CreatedAt DESC, f.FavoriteBlockId DESC",
            Db.Param("@UserId", userId), Db.Param("@Shared", If(includeShared, 1, 0)))
        For Each row As DataRow In blocks.Rows
            If Not keys.Add(Db.StringValue(row, "ContentKey")) Then Continue For
            result.Add(New FavoriteBlock With {
                .FavoriteBlockId = Db.IntValue(row, "FavoriteBlockId"),
                .ContentKey = Db.StringValue(row, "ContentKey"),
                .IsOwn = Db.IntValue(row, "UserId") = userId,
                .IsAdmin = Convert.ToBoolean(row("IsAdmin")),
                .Block = ReadBlock(row)
            })
        Next
        If result.Count = 0 Then Return result

        Dim byId = result.ToDictionary(Function(f) f.FavoriteBlockId)
        Dim exercises = Db.Query(
            "SELECT e.FavoriteBlockId, e.ExerciseOrder, e.ExerciseId, e.Name, e.MetricType, e.Sets, e.Reps, e.Seconds, e.RestSeconds, e.TimeCapSeconds, e.Instructions, e.EquipmentText " &
            "FROM dbo.FavoriteBlockExercises e INNER JOIN dbo.FavoriteBlocks f ON f.FavoriteBlockId = e.FavoriteBlockId " &
            "INNER JOIN dbo.Users u ON u.UserId = f.UserId WHERE " & VisibleFilter & " ORDER BY e.FavoriteBlockId, e.ExerciseOrder",
            Db.Param("@UserId", userId), Db.Param("@Shared", If(includeShared, 1, 0)))
        For Each row As DataRow In exercises.Rows
            Dim favorite As FavoriteBlock = Nothing
            If Not byId.TryGetValue(Db.IntValue(row, "FavoriteBlockId"), favorite) Then Continue For
            favorite.Block.Exercises.Add(ReadExercise(row))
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
                        "INSERT INTO dbo.FavoriteBlocks (UserId, ContentKey, Title, BlockType, Rounds, RestSeconds, RestAfterSeconds, EquipmentMask, PrepMessage, Notes) " &
                        "VALUES (@UserId, @Key, @Title, @BlockType, @Rounds, @Rest, @RestAfter, @EquipmentMask, @PrepMessage, @Notes); SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                        command.Parameters.Add(Db.Param("@UserId", userId))
                        command.Parameters.Add(Db.Param("@Key", key))
                        command.Parameters.Add(Db.Param("@Title", block.Title))
                        command.Parameters.Add(Db.Param("@BlockType", block.BlockType))
                        command.Parameters.Add(Db.Param("@Rounds", Math.Max(1, block.Rounds)))
                        command.Parameters.Add(Db.Param("@Rest", WorkoutGenerator.ClampRest(block.RestSeconds)))
                        command.Parameters.Add(Db.Param("@RestAfter", WorkoutGenerator.ClampBlockRest(block.RestAfterSeconds)))
                        command.Parameters.Add(Db.Param("@EquipmentMask", block.EquipmentMask))
                        command.Parameters.Add(TrainingService.PrepMessageParam(block))
                        command.Parameters.AddWithValue("@Notes", If(String.IsNullOrEmpty(block.Notes), CObj(DBNull.Value), block.Notes))
                        id = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using
                    InsertExercises(connection, transaction, id, block)
                    transaction.Commit()
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Sub

    Private Shared Sub InsertExercises(connection As SqlConnection, transaction As SqlTransaction, favoriteBlockId As Integer, block As TrainingBlock)
        Dim order = 0
        For Each e In block.Exercises
            order += 1
            Using command As New SqlCommand(
                "INSERT INTO dbo.FavoriteBlockExercises (FavoriteBlockId, ExerciseOrder, ExerciseId, Name, MetricType, Sets, Reps, Seconds, RestSeconds, TimeCapSeconds, Instructions, EquipmentText) " &
                "VALUES (@Id, @Order, @ExerciseId, @Name, @Metric, @Sets, @Reps, @Seconds, @Rest, @TimeCap, @Instructions, @Equipment);", connection, transaction)
                command.Parameters.AddWithValue("@Id", favoriteBlockId)
                command.Parameters.AddWithValue("@Order", order)
                command.Parameters.AddWithValue("@ExerciseId", If(e.ExerciseId.HasValue, CObj(e.ExerciseId.Value), DBNull.Value))
                command.Parameters.AddWithValue("@Name", If(e.Name, ""))
                command.Parameters.AddWithValue("@Metric", If(e.IsTimed, "time", "reps"))
                command.Parameters.AddWithValue("@Sets", Math.Max(1, e.Sets))
                command.Parameters.AddWithValue("@Reps", If(e.Reps.HasValue, CObj(e.Reps.Value), DBNull.Value))
                command.Parameters.AddWithValue("@Seconds", If(e.Seconds.HasValue, CObj(e.Seconds.Value), DBNull.Value))
                command.Parameters.AddWithValue("@Rest", WorkoutGenerator.ClampRest(e.RestSeconds))
                command.Parameters.Add(Db.Param("@TimeCap", If(e.HasTimeCap, WorkoutGenerator.ClampTimeCap(e.TimeCapSeconds), CType(Nothing, Integer?))))
                command.Parameters.AddWithValue("@Instructions", If(e.Instructions, ""))
                command.Parameters.AddWithValue("@Equipment", If(e.EquipmentText, ""))
                command.ExecuteNonQuery()
            End Using
        Next
    End Sub

    ''' <summary>Bits del material con esos nombres.</summary>
    Public Shared Function MaskOf(names As IEnumerable(Of String)) As Integer
        Dim wanted As New HashSet(Of String)(names, StringComparer.OrdinalIgnoreCase)
        Return EquipmentInfo.All().Where(Function(e) wanted.Contains(e.Name)).Aggregate(0, Function(acc, e) acc Or e.Mask)
    End Function

    ''' <summary>Ejercicios que se pueden añadir a un favorito: todos los activos con material activo.</summary>
    Public Shared Function GetCatalog() As List(Of ExerciseCatalogItem)
        Dim activeMask = EquipmentInfo.Active().Aggregate(0, Function(acc, e) acc Or e.Mask)
        Return TrainingService.GetExercisesForEquipment(activeMask).OrderBy(Function(e) e.Name).ToList()
    End Function

    ''' <summary>
    ''' Cambia un favorito del usuario (0.150): nombre, material y ejercicios (series, cantidad, descanso, orden, quitar y
    ''' añadir). key es el contenido que se estaba editando: si ya no es ese, no se guarda nada. equipmentMask negativo =
    ''' material sin tocar (el de sus ejercicios o, si se eligió a mano, ese más el de los nuevos). Los entrenamientos que
    ''' ya llevan el bloque no cambian. Devuelve el error o "" (y la huella nueva en newKey).
    ''' </summary>
    Public Shared Function Update(userId As Integer, favoriteBlockId As Integer, key As String, title As String, equipmentMask As Integer,
                                  exercises As IEnumerable(Of FavoriteExerciseEdit), ByRef newKey As String) As String
        newKey = ""
        Dim favorite = GetAll(userId).FirstOrDefault(Function(f) f.FavoriteBlockId = favoriteBlockId)
        If favorite Is Nothing Then Return "Ese bloque ya no está en tus favoritos."
        If Not String.Equals(favorite.ContentKey, key, StringComparison.Ordinal) Then Return StaleMessage
        Dim block = favorite.Block
        Dim problem = Apply(block, title, equipmentMask, exercises)
        If problem.Length > 0 Then Return problem

        newKey = KeyOf(block)
        Try
            Return Save(userId, favoriteBlockId, key, newKey, block)
        Catch ex As SqlException When ex.Number = 2601 OrElse ex.Number = 2627
            Return "Ya tienes otro favorito igual a este."
        End Try
    End Function

    ''' <summary>
    ''' Crea un favorito desde cero (0.153, AdminFavorites.aspx), sin entrenamiento: todos los ejercicios son del catálogo
    ''' (Source = 0) y el tipo es la categoría más repetida, como en TrainingService.AddBlock. Devuelve el error o "".
    ''' </summary>
    Public Shared Function Create(userId As Integer, title As String, equipmentMask As Integer, exercises As IEnumerable(Of FavoriteExerciseEdit)) As String
        If CountOf(userId) >= MaxPerUser Then Return "Puedes guardar hasta " & MaxPerUser.ToString(CultureInfo.InvariantCulture) & " bloques. Quita alguno antes."
        Dim block As New TrainingBlock With {.RestAfterSeconds = WorkoutGenerator.DefaultBlockRestSeconds}
        Dim problem = Apply(block, title, equipmentMask, exercises)
        If problem.Length > 0 Then Return problem
        Try
            Insert(userId, KeyOf(block), block)
            Return ""
        Catch ex As SqlException When ex.Number = 2601 OrElse ex.Number = 2627
            Return "Ya tienes otro favorito igual a este."
        End Try
    End Function

    ''' <summary>Comprueba el nombre, el material y los ejercicios y los pone en el bloque (sin guardar). Sin tipo = bloque nuevo.</summary>
    Private Shared Function Apply(block As TrainingBlock, title As String, equipmentMask As Integer, exercises As IEnumerable(Of FavoriteExerciseEdit)) As String
        Dim isNew = String.IsNullOrEmpty(block.BlockType)
        Dim clean = If(title, "").Trim()
        If clean.Length = 0 Then Return "Escribe un nombre para el bloque."
        If clean.Length > 120 Then Return "El nombre puede tener como mucho 120 caracteres."

        Dim edits = If(exercises, Enumerable.Empty(Of FavoriteExerciseEdit)()).Where(Function(e) e IsNot Nothing).ToList()
        If edits.Count = 0 Then Return "El bloque necesita al menos un ejercicio."
        Dim limit = Math.Max(TrainingService.MaxNewBlockExercises, block.Exercises.Count)
        If edits.Count > limit Then Return "Un bloque puede tener como mucho " & limit.ToString(CultureInfo.InvariantCulture) & " ejercicios."

        Dim catalog = If(edits.Any(Function(e) e.Source <= 0), GetCatalog().ToDictionary(Function(e) e.ExerciseId), New Dictionary(Of Integer, ExerciseCatalogItem))
        Dim original = block.Exercises.ToList()
        Dim usedSources As New HashSet(Of Integer)
        Dim result As New List(Of TrainingExercise)
        Dim addedMask = 0
        Dim categories As New List(Of String)
        For Each edit In edits
            Dim item As TrainingExercise
            If edit.Source > 0 Then
                If edit.Source > original.Count OrElse Not usedSources.Add(edit.Source) Then Return StaleMessage
                item = original(edit.Source - 1)
            Else
                Dim entry As ExerciseCatalogItem = Nothing
                If Not catalog.TryGetValue(edit.ExerciseId, entry) Then Return "Alguno de esos ejercicios ya no está disponible."
                addedMask = addedMask Or entry.EquipmentMask
                categories.Add(If(entry.Category, ""))
                item = New TrainingExercise With {
                    .ExerciseId = entry.ExerciseId,
                    .Name = entry.Name,
                    .MetricType = If(String.Equals(entry.MetricType, "time", StringComparison.OrdinalIgnoreCase), "time", "reps"),
                    .Instructions = If(entry.Instructions, ""),
                    .EquipmentText = If(entry.EquipmentText, "")
                }
            End If
            Dim problem = TrainingService.ValidateAmounts(item.IsTimed, edit.Sets, edit.Amount, edit.Rest, edit.TimeCap)
            If problem.Length > 0 Then Return "«" & item.Name & "»: " & problem
            item.Sets = edit.Sets
            item.Reps = If(item.IsTimed, CType(Nothing, Integer?), edit.Amount)
            item.Seconds = If(item.IsTimed, edit.Amount, CType(Nothing, Integer?))
            item.RestSeconds = edit.Rest
            item.TimeCapSeconds = If(edit.TimeCap > 0, edit.TimeCap, CType(Nothing, Integer?))
            result.Add(item)
        Next
        If result.Where(Function(e) e.ExerciseId.HasValue).GroupBy(Function(e) e.ExerciseId.Value).Any(Function(g) g.Count() > 1 AndAlso
            g.Count() > original.Where(Function(o) o.ExerciseId.HasValue AndAlso o.ExerciseId.Value = g.Key).Count()) Then Return "Ese ejercicio ya está en el bloque."

        If isNew Then
            Dim blockType = categories.GroupBy(Function(c) c).OrderByDescending(Function(g) g.Count()).First().Key
            If String.IsNullOrWhiteSpace(blockType) Then blockType = "Fuerza"
            block.BlockType = If(blockType.Length > 30, blockType.Substring(0, 30), blockType)
        End If
        block.Title = clean
        block.Exercises.Clear()
        block.Exercises.AddRange(result)
        If equipmentMask >= 0 Then
            If (equipmentMask And Not EquipmentInfo.All().Aggregate(0, Function(acc, e) acc Or e.Mask)) <> 0 Then Return "Ese material ya no existe. Vuelve a cargar la página."
            block.EquipmentMask = equipmentMask
            If New HashSet(Of String)(EquipmentInfo.Names(equipmentMask), StringComparer.OrdinalIgnoreCase).SetEquals(block.ExerciseEquipment) Then block.EquipmentMask = Nothing
        ElseIf block.EquipmentMask.HasValue Then
            block.EquipmentMask = block.EquipmentMask.Value Or addedMask
        End If
        ' Como al editar un día (RefreshDayTotals): las rondas solo siguen a las series en los bloques por rondas.
        If isNew OrElse Not {"Fuerza", "Calentamiento"}.Contains(block.BlockType, StringComparer.OrdinalIgnoreCase) Then block.Rounds = result.Max(Function(e) e.Sets)
        block.RestSeconds = result.Max(Function(e) e.RestSeconds)
        Return ""
    End Function

    Private Const StaleMessage As String = "Ese favorito ha cambiado en otro sitio. Ciérralo y vuelve a abrirlo."

    Private Shared Function Save(userId As Integer, favoriteBlockId As Integer, oldKey As String, newKey As String, block As TrainingBlock) As String
        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction()
                Try
                    Using command As New SqlCommand(
                        "UPDATE dbo.FavoriteBlocks SET ContentKey = @Key, Title = @Title, Rounds = @Rounds, RestSeconds = @Rest, EquipmentMask = @EquipmentMask " &
                        "WHERE FavoriteBlockId = @Id AND UserId = @UserId AND ContentKey = @OldKey;", connection, transaction)
                        command.Parameters.Add(Db.Param("@Key", newKey))
                        command.Parameters.Add(Db.Param("@Title", block.Title))
                        command.Parameters.Add(Db.Param("@Rounds", Math.Max(1, block.Rounds)))
                        command.Parameters.Add(Db.Param("@Rest", WorkoutGenerator.ClampRest(block.RestSeconds)))
                        command.Parameters.Add(Db.Param("@EquipmentMask", block.EquipmentMask))
                        command.Parameters.Add(Db.Param("@Id", favoriteBlockId))
                        command.Parameters.Add(Db.Param("@UserId", userId))
                        command.Parameters.Add(Db.Param("@OldKey", oldKey))
                        If command.ExecuteNonQuery() = 0 Then
                            transaction.Rollback()
                            Return StaleMessage
                        End If
                    End Using
                    Using command As New SqlCommand("DELETE FROM dbo.FavoriteBlockExercises WHERE FavoriteBlockId = @Id;", connection, transaction)
                        command.Parameters.Add(Db.Param("@Id", favoriteBlockId))
                        command.ExecuteNonQuery()
                    End Using
                    InsertExercises(connection, transaction, favoriteBlockId, block)
                    transaction.Commit()
                    Return ""
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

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

    ''' <summary>Añade una copia del favorito (suyo o de un administrador) al final de un entrenamiento del usuario todavía sin hacer.</summary>
    Public Shared Function AddToDay(userId As Integer, dayId As Integer, favoriteBlockId As Integer) As String
        Dim favorite = GetVisible(userId).FirstOrDefault(Function(f) f.FavoriteBlockId = favoriteBlockId)
        If favorite Is Nothing OrElse favorite.Block.Exercises.Count = 0 Then Return "Ese bloque ya no está en tus favoritos."
        Dim blockId As Integer
        Return TrainingService.AppendBlock(userId, dayId, favorite.Block, blockId)
    End Function

End Class

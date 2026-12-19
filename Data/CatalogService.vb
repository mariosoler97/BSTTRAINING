Imports System.Data
Imports System.Globalization

''' <summary>Gestión del catálogo de ejercicios desde el panel de administración.</summary>
Public NotInheritable Class CatalogService

    Public Const NameMaxLength As Integer = 120
    Public Const TextMaxLength As Integer = 1000

    Private Const SelectSql As String =
        "SELECT e.ExerciseId, e.Name, e.Description, e.Category, e.FocusArea, e.EquipmentMask, e.MetricType, e.DefaultSets, e.DefaultReps, " &
        "e.DefaultSeconds, e.DefaultRestSeconds, e.IsWarmup, e.IsBoxing, e.Difficulty, e.Instructions, e.IsActive, e.SeedKey, e.UpdatedAt, e.MediaUrl, " &
        "(SELECT COUNT(*) FROM dbo.TrainingExercises te WHERE te.ExerciseId = e.ExerciseId) AS TimesUsed " &
        "FROM dbo.Exercises e "

    ''' <summary>Lista filtrada. status: "" (todos), "active" o "inactive".</summary>
    Public Shared Function Search(text As String, typeKey As String, status As String) As List(Of ExerciseCatalogItem)
        Dim where As New List(Of String)
        Dim parameters As New List(Of SqlClient.SqlParameter)

        Dim clean = If(text, "").Trim()
        If clean.Length > 0 Then
            where.Add("e.Name LIKE @Search ESCAPE N'\'")
            parameters.Add(Db.Param("@Search", "%" & EscapeLike(clean) & "%"))
        End If

        Dim type = ExerciseTypes.Find(typeKey)
        If type IsNot Nothing Then
            where.Add("e.Category = @Category AND e.FocusArea = @FocusArea")
            parameters.Add(Db.Param("@Category", type.Category))
            parameters.Add(Db.Param("@FocusArea", type.FocusArea))
        End If

        If String.Equals(status, "active", StringComparison.OrdinalIgnoreCase) Then where.Add("e.IsActive = 1")
        If String.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase) Then where.Add("e.IsActive = 0")

        Dim sql = SelectSql
        If where.Count > 0 Then sql &= "WHERE " & String.Join(" AND ", where) & " "
        sql &= "ORDER BY e.Category, e.FocusArea, e.Name"

        Dim table = Db.Query(sql, parameters.ToArray())
        Dim result As New List(Of ExerciseCatalogItem)
        For Each row As DataRow In table.Rows
            result.Add(Map(row))
        Next
        Return result
    End Function

    Public Shared Function GetById(exerciseId As Integer) As ExerciseCatalogItem
        Dim table = Db.Query(SelectSql & "WHERE e.ExerciseId = @Id", Db.Param("@Id", exerciseId))
        If table.Rows.Count = 0 Then Return Nothing
        Return Map(table.Rows(0))
    End Function

    Public Shared Function CountActive() As Integer
        Return Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.Exercises WHERE IsActive = 1")
    End Function

    ''' <summary>
    ''' Crea (ExerciseId = 0) o actualiza un ejercicio. Al editar se marca UpdatedAt para que el
    ''' catálogo inicial no sobrescriba los cambios al reiniciar la aplicación. Devuelve el Id.
    ''' </summary>
    Public Shared Function Save(item As ExerciseCatalogItem) As Integer
        Validate(item)

        If Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.Exercises WHERE Name = @Name AND ExerciseId <> @Id",
                                 Db.Param("@Name", item.Name), Db.Param("@Id", item.ExerciseId)) > 0 Then
            Throw New InvalidOperationException("Ya existe un ejercicio con ese nombre.")
        End If

        Dim parameters = New SqlClient.SqlParameter() {
            Db.Param("@Name", item.Name),
            Db.Param("@Description", item.Instructions),
            Db.Param("@Category", item.Category),
            Db.Param("@FocusArea", item.FocusArea),
            Db.Param("@EquipmentMask", item.EquipmentMask),
            Db.Param("@MetricType", item.MetricType),
            Db.Param("@DefaultSets", item.DefaultSets),
            Db.Param("@DefaultReps", If(item.DefaultReps.HasValue, CObj(item.DefaultReps.Value), Nothing)),
            Db.Param("@DefaultSeconds", If(item.DefaultSeconds.HasValue, CObj(item.DefaultSeconds.Value), Nothing)),
            Db.Param("@DefaultRestSeconds", item.DefaultRestSeconds),
            Db.Param("@IsWarmup", item.IsWarmup),
            Db.Param("@IsBoxing", item.IsBoxing),
            Db.Param("@Difficulty", item.Difficulty),
            Db.Param("@Instructions", item.Instructions),
            Db.Param("@IsActive", item.IsActive),
            Db.Param("@MediaUrl", item.MediaUrl),
            Db.Param("@Id", item.ExerciseId)
        }

        If item.ExerciseId <= 0 Then
            Return Db.Scalar(Of Integer)(
                "INSERT INTO dbo.Exercises (Name, Description, Category, FocusArea, EquipmentMask, MetricType, DefaultSets, DefaultReps, DefaultSeconds, " &
                "  DefaultRestSeconds, IsWarmup, IsBoxing, Difficulty, Instructions, IsActive, SeedKey, UpdatedAt, MediaUrl) " &
                "VALUES (@Name, @Description, @Category, @FocusArea, @EquipmentMask, @MetricType, @DefaultSets, @DefaultReps, @DefaultSeconds, " &
                "  @DefaultRestSeconds, @IsWarmup, @IsBoxing, @Difficulty, @Instructions, @IsActive, NULL, SYSDATETIME(), @MediaUrl); " &
                "SELECT CAST(SCOPE_IDENTITY() AS INT);", parameters)
        End If

        Dim affected = Db.Execute(
            "UPDATE dbo.Exercises SET Name = @Name, Description = @Description, Category = @Category, FocusArea = @FocusArea, " &
            "  EquipmentMask = @EquipmentMask, MetricType = @MetricType, DefaultSets = @DefaultSets, DefaultReps = @DefaultReps, " &
            "  DefaultSeconds = @DefaultSeconds, DefaultRestSeconds = @DefaultRestSeconds, IsWarmup = @IsWarmup, IsBoxing = @IsBoxing, " &
            "  Difficulty = @Difficulty, Instructions = @Instructions, IsActive = @IsActive, MediaUrl = @MediaUrl, UpdatedAt = SYSDATETIME() " &
            "WHERE ExerciseId = @Id", parameters)
        If affected = 0 Then Throw New InvalidOperationException("El ejercicio ya no existe.")
        Return item.ExerciseId
    End Function

    ''' <summary>
    ''' Activa o desactiva un ejercicio. No se borran: los planes ya creados lo referencian.
    ''' Marca UpdatedAt para que el catálogo inicial no lo vuelva a tocar.
    ''' </summary>
    Public Shared Sub SetActive(exerciseId As Integer, active As Boolean)
        Db.Execute("UPDATE dbo.Exercises SET IsActive = @Active, UpdatedAt = SYSDATETIME() WHERE ExerciseId = @Id",
                   Db.Param("@Active", active), Db.Param("@Id", exerciseId))
    End Sub

    ''' <summary>
    ''' Elimina un ejercicio del catálogo (0.92). Guarda su copia en DeletedExercises y los planes que lo
    ''' tenían se quedan como estaban: guardan su propia copia y solo se suelta TrainingExercises.ExerciseId.
    ''' Se quita de los entrenos del club, salvo que sea el único ejercicio de alguno (entonces no se borra).
    ''' Devuelve en cuántos planes estaba; lanza InvalidOperationException si no se puede.
    ''' </summary>
    Public Shared Function Delete(exerciseId As Integer, adminUserId As Integer) As Integer
        Dim lonely = Db.Query(
            "SELECT w.Title FROM dbo.ClubWorkouts w " &
            "WHERE EXISTS (SELECT 1 FROM dbo.ClubWorkoutExercises x WHERE x.ClubWorkoutId = w.ClubWorkoutId AND x.ExerciseId = @Id) " &
            "  AND (SELECT COUNT(*) FROM dbo.ClubWorkoutExercises x WHERE x.ClubWorkoutId = w.ClubWorkoutId) = 1 " &
            "ORDER BY w.WorkoutDate DESC",
            Db.Param("@Id", exerciseId))
        If lonely.Rows.Count > 0 Then
            Throw New InvalidOperationException("Es el único ejercicio del entreno del club «" & Db.StringValue(lonely.Rows(0), "Title") &
                "». Añade otro a ese entreno o bórralo antes de eliminar este ejercicio.")
        End If

        Dim plans = Db.Scalar(Of Integer)(
            "SET XACT_ABORT ON; " &
            "BEGIN TRANSACTION; " &
            "INSERT INTO dbo.DeletedExercises (ExerciseId, Name, SeedKey, Description, Category, FocusArea, EquipmentMask, MetricType, " &
            "  DefaultSets, DefaultReps, DefaultSeconds, DefaultRestSeconds, IsWarmup, IsBoxing, Difficulty, Instructions, MediaUrl, " &
            "  TimesUsed, DeletedAt, DeletedByUserId) " &
            "SELECT e.ExerciseId, e.Name, e.SeedKey, e.Description, e.Category, e.FocusArea, e.EquipmentMask, e.MetricType, " &
            "  e.DefaultSets, e.DefaultReps, e.DefaultSeconds, e.DefaultRestSeconds, e.IsWarmup, e.IsBoxing, e.Difficulty, e.Instructions, e.MediaUrl, " &
            "  (SELECT COUNT(*) FROM dbo.TrainingExercises te WHERE te.ExerciseId = e.ExerciseId), SYSDATETIME(), @AdminId " &
            "FROM dbo.Exercises e WHERE e.ExerciseId = @Id; " &
            "IF @@ROWCOUNT = 0 BEGIN ROLLBACK TRANSACTION; SELECT -1; RETURN; END " &
            "DELETE FROM dbo.ClubWorkoutExercises WHERE ExerciseId = @Id; " &
            "UPDATE dbo.TrainingExercises SET ExerciseId = NULL WHERE ExerciseId = @Id; " &
            "DECLARE @Plans INT = @@ROWCOUNT; " &
            "DELETE FROM dbo.Exercises WHERE ExerciseId = @Id; " &
            "COMMIT TRANSACTION; " &
            "SELECT @Plans;",
            Db.Param("@Id", exerciseId), Db.Param("@AdminId", adminUserId))
        If plans < 0 Then Throw New InvalidOperationException("Ese ejercicio ya no existe.")
        Return plans
    End Function

    Private Shared Sub Validate(item As ExerciseCatalogItem)
        If item Is Nothing Then Throw New ArgumentNullException(NameOf(item))
        item.Name = If(item.Name, "").Trim()
        If item.Name.Length = 0 Then Throw New ArgumentException("Escribe el nombre del ejercicio.")
        If item.Name.Length > NameMaxLength Then Throw New ArgumentException("El nombre no puede tener más de " & NameMaxLength.ToString(CultureInfo.InvariantCulture) & " caracteres.")

        Dim type = ExerciseTypes.Find(ExerciseTypes.KeyFor(item.Category, item.FocusArea))
        If type Is Nothing OrElse Not String.Equals(type.FocusArea, item.FocusArea, StringComparison.OrdinalIgnoreCase) Then
            Throw New ArgumentException("Elige un tipo de ejercicio válido.")
        End If
        item.Category = type.Category
        item.FocusArea = type.FocusArea
        item.IsWarmup = type.IsWarmup
        item.IsBoxing = type.IsBoxing

        Dim knownMask = 0
        For Each equipment In EquipmentInfo.All()
            knownMask = knownMask Or equipment.Mask
        Next
        If (item.EquipmentMask And Not knownMask) <> 0 Then Throw New ArgumentException("El material seleccionado no existe.")

        If String.Equals(item.MetricType, "time", StringComparison.OrdinalIgnoreCase) Then
            item.MetricType = "time"
            If Not item.DefaultSeconds.HasValue OrElse item.DefaultSeconds.Value < 5 OrElse item.DefaultSeconds.Value > 1800 Then
                Throw New ArgumentException("El tiempo por serie debe estar entre 5 y 1800 segundos.")
            End If
            item.DefaultReps = Nothing
        Else
            item.MetricType = "reps"
            If Not item.DefaultReps.HasValue OrElse item.DefaultReps.Value < 1 OrElse item.DefaultReps.Value > 200 Then
                Throw New ArgumentException("Las repeticiones deben estar entre 1 y 200.")
            End If
            item.DefaultSeconds = Nothing
        End If

        If item.DefaultSets < 1 OrElse item.DefaultSets > 10 Then Throw New ArgumentException("Las series deben estar entre 1 y 10.")
        If item.DefaultRestSeconds < 0 OrElse item.DefaultRestSeconds > WorkoutGenerator.MaxRestSeconds Then Throw New ArgumentException("El descanso debe estar entre 0 y " & WorkoutGenerator.MaxRestSeconds.ToString(Globalization.CultureInfo.InvariantCulture) & " segundos.")
        If item.Difficulty < 1 OrElse item.Difficulty > 3 Then item.Difficulty = 2

        item.Instructions = If(item.Instructions, "").Trim()
        If item.Instructions.Length = 0 Then Throw New ArgumentException("Escribe una breve explicación de cómo se hace.")
        If item.Instructions.Length > TextMaxLength Then item.Instructions = item.Instructions.Substring(0, TextMaxLength)
        item.MediaUrl = ExerciseMedia.Normalize(item.MediaUrl)
    End Sub

    Private Shared Function EscapeLike(value As String) As String
        Return value.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_").Replace("[", "\[")
    End Function

    Private Shared Function Map(row As DataRow) As ExerciseCatalogItem
        Dim seedKey = Db.StringValue(row, "SeedKey")
        Return New ExerciseCatalogItem With {
            .ExerciseId = Db.IntValue(row, "ExerciseId"),
            .Name = Db.StringValue(row, "Name"),
            .Description = Db.StringValue(row, "Description"),
            .Category = Db.StringValue(row, "Category"),
            .FocusArea = Db.StringValue(row, "FocusArea"),
            .EquipmentMask = Db.IntValue(row, "EquipmentMask"),
            .MetricType = Db.StringValue(row, "MetricType"),
            .DefaultSets = Db.IntValue(row, "DefaultSets", 3),
            .DefaultReps = Db.NullableInt(row, "DefaultReps"),
            .DefaultSeconds = Db.NullableInt(row, "DefaultSeconds"),
            .DefaultRestSeconds = Db.IntValue(row, "DefaultRestSeconds"),
            .IsWarmup = Db.BoolValue(row, "IsWarmup"),
            .IsBoxing = Db.BoolValue(row, "IsBoxing"),
            .Difficulty = Db.IntValue(row, "Difficulty", 2),
            .Instructions = Db.StringValue(row, "Instructions"),
            .IsActive = Db.BoolValue(row, "IsActive", True),
            .SeedKey = If(String.IsNullOrEmpty(seedKey), Nothing, seedKey),
            .UpdatedAt = Db.NullableDate(row, "UpdatedAt"),
            .TimesUsed = Db.IntValue(row, "TimesUsed"),
            .MediaUrl = If(String.IsNullOrEmpty(Db.StringValue(row, "MediaUrl")), Nothing, Db.StringValue(row, "MediaUrl"))
        }
    End Function

End Class

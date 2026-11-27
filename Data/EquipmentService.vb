Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Web
Imports System.Web.Caching

''' <summary>Tipos de material (dbo.Equipment). Se cachean porque se consultan en casi todas las páginas.</summary>
Public NotInheritable Class EquipmentService

    Private Const CacheKey As String = "BST.Equipment.All"
    Private Const MaxBit As Integer = 30
    Private Const NameMaxLength As Integer = 60
    Private Const DescriptionMaxLength As Integer = 200

    Public Shared Function GetAll() As List(Of EquipmentOption)
        Dim cached = TryCast(HttpRuntime.Cache(CacheKey), List(Of EquipmentOption))
        If cached IsNot Nothing Then Return cached

        Dim table = Db.Query(
            "SELECT EquipmentId, Name, Description, Mask, SortOrder, IsActive FROM dbo.Equipment ORDER BY SortOrder, Name")
        Dim result As New List(Of EquipmentOption)
        For Each row As DataRow In table.Rows
            result.Add(Map(row))
        Next
        HttpRuntime.Cache.Insert(CacheKey, result, Nothing, Date.UtcNow.AddMinutes(10), Cache.NoSlidingExpiration)
        Return result
    End Function

    Public Shared Sub ClearCache()
        HttpRuntime.Cache.Remove(CacheKey)
    End Sub

    ''' <summary>Material con el número de ejercicios (activos) que lo necesitan. Solo para administración.</summary>
    Public Shared Function GetAllWithUsage() As List(Of EquipmentOption)
        Dim table = Db.Query(
            "SELECT q.EquipmentId, q.Name, q.Description, q.Mask, q.SortOrder, q.IsActive, " &
            "  (SELECT COUNT(*) FROM dbo.Exercises e WHERE e.IsActive = 1 AND (e.EquipmentMask & q.Mask) <> 0) AS ExerciseCount " &
            "FROM dbo.Equipment q ORDER BY q.SortOrder, q.Name")
        Dim result As New List(Of EquipmentOption)
        For Each row As DataRow In table.Rows
            Dim item = Map(row)
            item.ExerciseCount = Db.IntValue(row, "ExerciseCount")
            result.Add(item)
        Next
        Return result
    End Function

    Public Shared Function GetById(equipmentId As Integer) As EquipmentOption
        Dim table = Db.Query(
            "SELECT EquipmentId, Name, Description, Mask, SortOrder, IsActive FROM dbo.Equipment WHERE EquipmentId = @Id",
            Db.Param("@Id", equipmentId))
        If table.Rows.Count = 0 Then Return Nothing
        Return Map(table.Rows(0))
    End Function

    ''' <summary>Crea un tipo de material asignándole el primer bit libre. Devuelve su Id.</summary>
    Public Shared Function Create(name As String, description As String) As Integer
        Dim cleanName = ValidateName(name)
        Dim cleanDescription = NormalizeDescription(description)

        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction(IsolationLevel.Serializable)
                Try
                    Dim usedMasks As New HashSet(Of Integer)
                    Dim maxSort = 0
                    Using command As New SqlCommand("SELECT Mask, SortOrder, Name FROM dbo.Equipment WITH (UPDLOCK, HOLDLOCK)", connection, transaction)
                        Using reader = command.ExecuteReader()
                            While reader.Read()
                                usedMasks.Add(reader.GetInt32(0))
                                maxSort = Math.Max(maxSort, reader.GetInt32(1))
                                If String.Equals(reader.GetString(2), cleanName, StringComparison.OrdinalIgnoreCase) Then
                                    Throw New InvalidOperationException("Ya existe un material con ese nombre.")
                                End If
                            End While
                        End Using
                    End Using

                    Dim mask = 0
                    For bit = 0 To MaxBit
                        Dim candidate = 1 << bit
                        If Not usedMasks.Contains(candidate) Then
                            mask = candidate
                            Exit For
                        End If
                    Next
                    If mask = 0 Then Throw New InvalidOperationException("Se ha alcanzado el máximo de 31 tipos de material. Desactiva o reutiliza alguno.")

                    Dim newId As Integer
                    Using insert As New SqlCommand(
                        "INSERT INTO dbo.Equipment (Name, Description, Mask, SortOrder, IsActive) VALUES (@Name, @Description, @Mask, @SortOrder, 1); " &
                        "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                        insert.Parameters.AddWithValue("@Name", cleanName)
                        insert.Parameters.AddWithValue("@Description", If(cleanDescription, CObj(DBNull.Value)))
                        insert.Parameters.AddWithValue("@Mask", mask)
                        insert.Parameters.AddWithValue("@SortOrder", maxSort + 10)
                        newId = Convert.ToInt32(insert.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using

                    transaction.Commit()
                    ClearCache()
                    Return newId
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    Public Shared Sub Update(equipmentId As Integer, name As String, description As String, sortOrder As Integer)
        Dim cleanName = ValidateName(name)
        If Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.Equipment WHERE Name = @Name AND EquipmentId <> @Id",
                                 Db.Param("@Name", cleanName), Db.Param("@Id", equipmentId)) > 0 Then
            Throw New InvalidOperationException("Ya existe un material con ese nombre.")
        End If
        Db.Execute("UPDATE dbo.Equipment SET Name = @Name, Description = @Description, SortOrder = @SortOrder WHERE EquipmentId = @Id",
                   Db.Param("@Name", cleanName),
                   Db.Param("@Description", NormalizeDescription(description)),
                   Db.Param("@SortOrder", Math.Max(0, Math.Min(9999, sortOrder))),
                   Db.Param("@Id", equipmentId))
        ClearCache()
    End Sub

    ''' <summary>
    ''' Activa o desactiva un material. Desactivado deja de ofrecerse al crear planes, y los ejercicios
    ''' que lo necesitan dejan de estar disponibles; los planes ya creados no cambian.
    ''' </summary>
    Public Shared Sub SetActive(equipmentId As Integer, active As Boolean)
        Db.Execute("UPDATE dbo.Equipment SET IsActive = @Active WHERE EquipmentId = @Id",
                   Db.Param("@Active", active), Db.Param("@Id", equipmentId))
        ClearCache()
    End Sub

    Private Shared Function ValidateName(name As String) As String
        Dim clean = If(name, "").Trim()
        If clean.Length = 0 Then Throw New ArgumentException("Escribe el nombre del material.")
        If clean.Length > NameMaxLength Then Throw New ArgumentException("El nombre no puede tener más de " & NameMaxLength.ToString(CultureInfo.InvariantCulture) & " caracteres.")
        Return clean
    End Function

    Private Shared Function NormalizeDescription(description As String) As String
        Dim clean = If(description, "").Trim()
        If clean.Length = 0 Then Return Nothing
        If clean.Length > DescriptionMaxLength Then clean = clean.Substring(0, DescriptionMaxLength)
        Return clean
    End Function

    Private Shared Function Map(row As DataRow) As EquipmentOption
        Return New EquipmentOption With {
            .EquipmentId = Db.IntValue(row, "EquipmentId"),
            .Name = Db.StringValue(row, "Name"),
            .Description = Db.StringValue(row, "Description"),
            .Mask = Db.IntValue(row, "Mask"),
            .SortOrder = Db.IntValue(row, "SortOrder"),
            .IsActive = Db.BoolValue(row, "IsActive", True)
        }
    End Function

End Class

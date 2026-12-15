Imports System.Data
Imports System.Data.SqlClient
Imports System.Globalization
Imports System.Net.Mail

Public Enum LoginStatus
    Success
    InvalidCredentials
    LockedOut
    Disabled
End Enum

Public Class LoginResult
    Public Property Status As LoginStatus
    Public Property User As AppUser
    Public Property LockoutUntil As DateTime?
End Class

''' <summary>Alta, inicio de sesión y perfil de usuarios.</summary>
Public NotInheritable Class UserService

    Private Const MaxFailedLogins As Integer = 5
    Private Const LockoutMinutes As Integer = 10

    Private Const UserSelectSql As String =
        "SELECT UserId, Email, DisplayName, BirthDate, Sex, HeightCm, WeightKg, FitnessLevel, Goal, ShareProgress, ProfileCompletedAt, CreatedAt, IsAdmin, IsDisabled, LastSeenVersion, MustChangePassword " &
        "FROM dbo.Users "

    Public Shared Function NormalizeEmail(email As String) As String
        Return If(email, "").Trim().ToLowerInvariant()
    End Function

    Public Shared Function IsValidEmail(email As String) As Boolean
        Dim normalized = NormalizeEmail(email)
        If normalized.Length = 0 OrElse normalized.Length > 256 OrElse normalized.Contains(" ") Then Return False
        Try
            Dim address As New MailAddress(normalized)
            Return address.Address = normalized AndAlso address.Host.Contains(".")
        Catch ex As FormatException
            Return False
        End Try
    End Function

    Public Shared Function EmailExists(email As String) As Boolean
        Return Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.Users WHERE Email = @Email",
                                     Db.Param("@Email", NormalizeEmail(email))) > 0
    End Function

    ''' <summary>
    ''' Crea la cuenta y devuelve su UserId. El primer usuario registrado hereda los planes
    ''' creados antes de existir las cuentas (Trainings.UserId NULL).
    ''' </summary>
    Public Shared Function Register(email As String, password As String) As Integer
        Dim normalized = NormalizeEmail(email)
        If Not IsValidEmail(normalized) Then Throw New ArgumentException("El email no es válido.")
        If password Is Nothing OrElse password.Length < PasswordHasher.MinLength Then
            Throw New ArgumentException("La contraseña debe tener al menos " & PasswordHasher.MinLength.ToString(CultureInfo.InvariantCulture) & " caracteres.")
        End If

        Dim hash = PasswordHasher.Hash(password)

        Using connection = Db.OpenConnection()
            Using transaction = connection.BeginTransaction(IsolationLevel.Serializable)
                Try
                    Dim existingUsers As Integer
                    Using countCommand As New SqlCommand("SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)", connection, transaction)
                        existingUsers = Convert.ToInt32(countCommand.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using

                    Using existsCommand As New SqlCommand("SELECT COUNT(*) FROM dbo.Users WHERE Email = @Email", connection, transaction)
                        existsCommand.Parameters.AddWithValue("@Email", normalized)
                        If Convert.ToInt32(existsCommand.ExecuteScalar(), CultureInfo.InvariantCulture) > 0 Then
                            Throw New InvalidOperationException("Ya existe una cuenta con ese email.")
                        End If
                    End Using

                    Dim userId As Integer
                    Using insertCommand As New SqlCommand(
                        "INSERT INTO dbo.Users (Email, PasswordHash, CreatedAt, LastSeenVersion) VALUES (@Email, @PasswordHash, SYSDATETIME(), @LastSeenVersion); " &
                        "SELECT CAST(SCOPE_IDENTITY() AS INT);", connection, transaction)
                        insertCommand.Parameters.AddWithValue("@Email", normalized)
                        insertCommand.Parameters.AddWithValue("@PasswordHash", hash)
                        ' Una cuenta nueva no necesita las novedades anteriores a su registro.
                        insertCommand.Parameters.AddWithValue("@LastSeenVersion", AppVersion.Display)
                        userId = Convert.ToInt32(insertCommand.ExecuteScalar(), CultureInfo.InvariantCulture)
                    End Using

                    If existingUsers = 0 Then
                        Using claimCommand As New SqlCommand("UPDATE dbo.Trainings SET UserId = @UserId WHERE UserId IS NULL", connection, transaction)
                            claimCommand.Parameters.AddWithValue("@UserId", userId)
                            claimCommand.ExecuteNonQuery()
                        End Using
                    End If

                    transaction.Commit()
                    Return userId
                Catch
                    transaction.Rollback()
                    Throw
                End Try
            End Using
        End Using
    End Function

    Public Shared Function Authenticate(email As String, password As String) As LoginResult
        Dim normalized = NormalizeEmail(email)
        Dim table = Db.Query(
            "SELECT UserId, PasswordHash, FailedLoginCount, LockoutUntil, IsDisabled FROM dbo.Users WHERE Email = @Email",
            Db.Param("@Email", normalized))

        If table.Rows.Count = 0 Then
            PasswordHasher.Verify(If(password, ""), PasswordHasher.DummyHash)
            Return New LoginResult With {.Status = LoginStatus.InvalidCredentials}
        End If

        Dim row = table.Rows(0)
        Dim userId = Db.IntValue(row, "UserId")
        Dim lockoutUntil = Db.NullableDate(row, "LockoutUntil")
        If lockoutUntil.HasValue AndAlso lockoutUntil.Value > Date.Now Then
            Return New LoginResult With {.Status = LoginStatus.LockedOut, .LockoutUntil = lockoutUntil}
        End If

        If Not PasswordHasher.Verify(If(password, ""), Db.StringValue(row, "PasswordHash")) Then
            Dim failed = Db.IntValue(row, "FailedLoginCount") + 1
            If failed >= MaxFailedLogins Then
                Dim until = Date.Now.AddMinutes(LockoutMinutes)
                Db.Execute("UPDATE dbo.Users SET FailedLoginCount = 0, LockoutUntil = @Until WHERE UserId = @UserId",
                           Db.Param("@Until", until), Db.Param("@UserId", userId))
                Return New LoginResult With {.Status = LoginStatus.LockedOut, .LockoutUntil = until}
            End If
            Db.Execute("UPDATE dbo.Users SET FailedLoginCount = @Failed WHERE UserId = @UserId",
                       Db.Param("@Failed", failed), Db.Param("@UserId", userId))
            Return New LoginResult With {.Status = LoginStatus.InvalidCredentials}
        End If

        ' Contraseña correcta, pero la cuenta la ha desactivado un administrador.
        If Db.BoolValue(row, "IsDisabled") Then
            Return New LoginResult With {.Status = LoginStatus.Disabled}
        End If

        Db.Execute("UPDATE dbo.Users SET FailedLoginCount = 0, LockoutUntil = NULL, LastLoginAt = SYSDATETIME() WHERE UserId = @UserId",
                   Db.Param("@UserId", userId))
        Return New LoginResult With {.Status = LoginStatus.Success, .User = GetById(userId)}
    End Function

    Public Shared Function GetById(userId As Integer) As AppUser
        If userId <= 0 Then Return Nothing
        Dim table = Db.Query(UserSelectSql & "WHERE UserId = @UserId", Db.Param("@UserId", userId))
        If table.Rows.Count = 0 Then Return Nothing
        Return MapUser(table.Rows(0))
    End Function

    ''' <summary>Guarda los datos básicos del perfil y lo marca como completado.</summary>
    Public Shared Sub UpdateProfile(user As AppUser)
        If user Is Nothing Then Throw New ArgumentNullException(NameOf(user))
        Db.Execute(
            "UPDATE dbo.Users SET DisplayName = @DisplayName, BirthDate = @BirthDate, Sex = @Sex, HeightCm = @HeightCm, WeightKg = @WeightKg, " &
            "FitnessLevel = @FitnessLevel, Goal = @Goal, ShareProgress = @ShareProgress, " &
            "ProfileCompletedAt = ISNULL(ProfileCompletedAt, SYSDATETIME()) " &
            "WHERE UserId = @UserId",
            Db.Param("@DisplayName", If(user.DisplayName, "").Trim()),
            Db.Param("@BirthDate", If(user.BirthDate.HasValue, CObj(user.BirthDate.Value.Date), Nothing)),
            Db.Param("@Sex", EmptyToNull(user.Sex)),
            Db.Param("@HeightCm", If(user.HeightCm.HasValue, CObj(user.HeightCm.Value), Nothing)),
            Db.Param("@WeightKg", If(user.WeightKg.HasValue, CObj(user.WeightKg.Value), Nothing)),
            Db.Param("@FitnessLevel", EmptyToNull(user.FitnessLevel)),
            Db.Param("@Goal", EmptyToNull(user.Goal)),
            Db.Param("@ShareProgress", user.ShareProgress),
            Db.Param("@UserId", user.UserId))
    End Sub

    ''' <summary>Cambia la contraseña si la actual es correcta.</summary>
    Public Shared Function ChangePassword(userId As Integer, currentPassword As String, newPassword As String) As Boolean
        If newPassword Is Nothing OrElse newPassword.Length < PasswordHasher.MinLength Then
            Throw New ArgumentException("La nueva contraseña debe tener al menos " & PasswordHasher.MinLength.ToString(CultureInfo.InvariantCulture) & " caracteres.")
        End If
        Dim stored = Db.Scalar(Of String)("SELECT PasswordHash FROM dbo.Users WHERE UserId = @UserId", Db.Param("@UserId", userId))
        If Not PasswordHasher.Verify(If(currentPassword, ""), stored) Then Return False
        Db.Execute("UPDATE dbo.Users SET PasswordHash = @Hash, MustChangePassword = 0 WHERE UserId = @UserId",
                   Db.Param("@Hash", PasswordHasher.Hash(newPassword)), Db.Param("@UserId", userId))
        Return True
    End Function

    ' ------------------------------------------------------------------ Administración

    Public Shared Function CountUsers() As Integer
        Return Db.Scalar(Of Integer)("SELECT COUNT(*) FROM dbo.Users")
    End Function

    ''' <summary>Usuarios para el panel de administración (incluye el email: solo para administradores).</summary>
    Public Shared Function GetAdminUsers(currentUserId As Integer, search As String) As List(Of AdminUserRow)
        Dim sql =
            "SELECT u.UserId, u.Email, u.DisplayName, u.IsAdmin, u.IsDisabled, u.ProfileCompletedAt, u.LockoutUntil, u.LastLoginAt, u.CreatedAt, " &
            "  ISNULL(a.TotalSessions, 0) AS TotalSessions, a.LastSessionAt " &
            "FROM dbo.Users u " &
            "LEFT JOIN ( " &
            "  SELECT t.UserId, COUNT(*) AS TotalSessions, MAX(s.CompletedAt) AS LastSessionAt " &
            "  FROM dbo.WorkoutSessions s " &
            "  INNER JOIN dbo.TrainingDays d ON d.TrainingDayId = s.TrainingDayId " &
            "  INNER JOIN dbo.Trainings t ON t.TrainingId = d.TrainingId " &
            "  WHERE s.Status = N'Completed' AND t.UserId IS NOT NULL " &
            "  GROUP BY t.UserId " &
            ") a ON a.UserId = u.UserId "
        Dim parameters As New List(Of SqlParameter)
        Dim clean = If(search, "").Trim()
        If clean.Length > 0 Then
            sql &= "WHERE u.Email LIKE @Search ESCAPE N'\' OR u.DisplayName LIKE @Search ESCAPE N'\' "
            parameters.Add(Db.Param("@Search", "%" & clean.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_").Replace("[", "\[") & "%"))
        End If
        sql &= "ORDER BY u.IsDisabled, u.IsAdmin DESC, u.DisplayName, u.Email"

        Dim table = Db.Query(sql, parameters.ToArray())
        Dim result As New List(Of AdminUserRow)
        For Each row As DataRow In table.Rows
            Dim id = Db.IntValue(row, "UserId")
            result.Add(New AdminUserRow With {
                .UserId = id,
                .Email = Db.StringValue(row, "Email"),
                .DisplayName = Db.StringValue(row, "DisplayName"),
                .IsAdmin = Db.BoolValue(row, "IsAdmin"),
                .IsDisabled = Db.BoolValue(row, "IsDisabled"),
                .ProfileCompleted = Db.NullableDate(row, "ProfileCompletedAt").HasValue,
                .LockoutUntil = Db.NullableDate(row, "LockoutUntil"),
                .LastLoginAt = Db.NullableDate(row, "LastLoginAt"),
                .CreatedAt = Db.DateValue(row, "CreatedAt"),
                .TotalSessions = Db.IntValue(row, "TotalSessions"),
                .LastSessionAt = Db.NullableDate(row, "LastSessionAt"),
                .IsCurrentUser = id = currentUserId
            })
        Next
        Return result
    End Function

    ''' <summary>Da o quita el rol de administrador. Nadie puede cambiar su propio rol, así siempre queda al menos uno.</summary>
    Public Shared Sub SetAdmin(actorUserId As Integer, userId As Integer, isAdmin As Boolean)
        If actorUserId = userId Then Throw New InvalidOperationException("No puedes cambiar tu propio rol de administrador.")
        Db.Execute("UPDATE dbo.Users SET IsAdmin = @IsAdmin WHERE UserId = @UserId",
                   Db.Param("@IsAdmin", isAdmin), Db.Param("@UserId", userId))
        ' El token de la API es solo para administradores: al quitar el rol, se revoca.
        If Not isAdmin Then ApiTokenService.Revoke(userId)
    End Sub

    ''' <summary>Desactiva (no puede entrar y se cierra su sesión) o reactiva una cuenta. Sus datos se conservan.</summary>
    Public Shared Sub SetDisabled(actorUserId As Integer, userId As Integer, disabled As Boolean)
        If actorUserId = userId Then Throw New InvalidOperationException("No puedes desactivar tu propia cuenta.")
        Db.Execute("UPDATE dbo.Users SET IsDisabled = @Disabled WHERE UserId = @UserId",
                   Db.Param("@Disabled", disabled), Db.Param("@UserId", userId))
    End Sub

    ''' <summary>Quita el bloqueo por intentos fallidos.</summary>
    Public Shared Sub Unlock(userId As Integer)
        Db.Execute("UPDATE dbo.Users SET FailedLoginCount = 0, LockoutUntil = NULL WHERE UserId = @UserId",
                   Db.Param("@UserId", userId))
    End Sub

    ''' <summary>Pone una contraseña temporal aleatoria y la devuelve para dársela al usuario. Solo se guarda su hash.</summary>
    Public Shared Function ResetPassword(actorUserId As Integer, userId As Integer) As String
        If actorUserId = userId Then Throw New InvalidOperationException("Para cambiar tu contraseña usa tu perfil.")
        Dim temporary = PasswordHasher.GenerateTemporaryPassword()
        Dim affected = Db.Execute(
            "UPDATE dbo.Users SET PasswordHash = @Hash, FailedLoginCount = 0, LockoutUntil = NULL, MustChangePassword = 1 WHERE UserId = @UserId",
            Db.Param("@Hash", PasswordHasher.Hash(temporary)), Db.Param("@UserId", userId))
        If affected = 0 Then Throw New InvalidOperationException("El usuario ya no existe.")
        Return temporary
    End Function

    Private Shared Function EmptyToNull(value As String) As Object
        If String.IsNullOrWhiteSpace(value) Then Return Nothing
        Return value.Trim()
    End Function

    Private Shared Function MapUser(row As DataRow) As AppUser
        Dim weight As Decimal? = Nothing
        If row.Table.Columns.Contains("WeightKg") AndAlso Not Convert.IsDBNull(row("WeightKg")) Then
            weight = Convert.ToDecimal(row("WeightKg"), CultureInfo.InvariantCulture)
        End If
        Dim birth = Db.NullableDate(row, "BirthDate")

        Return New AppUser With {
            .UserId = Db.IntValue(row, "UserId"),
            .Email = Db.StringValue(row, "Email"),
            .DisplayName = Db.StringValue(row, "DisplayName"),
            .BirthDate = If(birth.HasValue, CType(birth.Value.Date, Date?), Nothing),
            .Sex = Db.StringValue(row, "Sex"),
            .HeightCm = Db.NullableInt(row, "HeightCm"),
            .WeightKg = weight,
            .FitnessLevel = Db.StringValue(row, "FitnessLevel"),
            .Goal = Db.StringValue(row, "Goal"),
            .ShareProgress = Db.BoolValue(row, "ShareProgress", True),
            .ProfileCompletedAt = Db.NullableDate(row, "ProfileCompletedAt"),
            .CreatedAt = Db.DateValue(row, "CreatedAt"),
            .IsAdmin = Db.BoolValue(row, "IsAdmin"),
            .IsDisabled = Db.BoolValue(row, "IsDisabled"),
            .LastSeenVersion = Db.StringValue(row, "LastSeenVersion"),
            .MustChangePassword = Db.BoolValue(row, "MustChangePassword")
        }
    End Function

    ''' <summary>Registra que el usuario ya ha visto las novedades hasta esta versión.</summary>
    Public Shared Sub SetLastSeenVersion(userId As Integer, version As String)
        Db.Execute("UPDATE dbo.Users SET LastSeenVersion = @Version WHERE UserId = @UserId",
                   Db.Param("@Version", If(version, "").Substring(0, Math.Min(40, If(version, "").Length))), Db.Param("@UserId", userId))
    End Sub

End Class

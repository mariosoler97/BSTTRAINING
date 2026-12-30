Imports System.Data.SqlClient

''' <summary>Crea la base de datos, el esquema y el catálogo inicial de ejercicios.</summary>
Public NotInheritable Class DatabaseInitializer

    Private Shared ReadOnly SyncRoot As New Object()

    Public Shared Sub EnsureCreated()
        SyncLock SyncRoot
            EnsureDatabaseExists()
            CreateSchema()
            SeedEquipment()
            SeedCatalog()
        End SyncLock
    End Sub

    Private Shared Sub EnsureDatabaseExists()
        Dim builder As New SqlConnectionStringBuilder(Db.ConnectionString)
        Dim databaseName = builder.InitialCatalog
        If String.IsNullOrWhiteSpace(databaseName) Then Return

        builder.InitialCatalog = "master"
        Using connection As New SqlConnection(builder.ConnectionString)
            connection.Open()
            Using command As New SqlCommand(
                "IF DB_ID(@DatabaseName) IS NULL " &
                "BEGIN " &
                "  DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE [' + REPLACE(@DatabaseName, N']', N']]') + N']'; " &
                "  EXEC sp_executesql @sql; " &
                "END", connection)
                command.Parameters.AddWithValue("@DatabaseName", databaseName)
                command.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Shared Sub CreateSchema()
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.Users', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.Users ( " &
            "    UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY, " &
            "    Email NVARCHAR(256) NOT NULL, " &
            "    PasswordHash NVARCHAR(200) NOT NULL, " &
            "    DisplayName NVARCHAR(80) NOT NULL CONSTRAINT DF_Users_DisplayName DEFAULT (N''), " &
            "    BirthDate DATE NULL, " &
            "    Sex NVARCHAR(20) NULL, " &
            "    HeightCm INT NULL, " &
            "    WeightKg DECIMAL(5,1) NULL, " &
            "    FitnessLevel NVARCHAR(20) NULL, " &
            "    Goal NVARCHAR(40) NULL, " &
            "    ShareProgress BIT NOT NULL CONSTRAINT DF_Users_ShareProgress DEFAULT (1), " &
            "    ProfileCompletedAt DATETIME2 NULL, " &
            "    FailedLoginCount INT NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT (0), " &
            "    LockoutUntil DATETIME2 NULL, " &
            "    LastLoginAt DATETIME2 NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME()) " &
            "  ); " &
            "  CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.Exercises', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.Exercises ( " &
            "    ExerciseId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Exercises PRIMARY KEY, " &
            "    Name NVARCHAR(120) NOT NULL, " &
            "    Description NVARCHAR(1000) NULL, " &
            "    Category NVARCHAR(40) NOT NULL, " &
            "    FocusArea NVARCHAR(40) NOT NULL, " &
            "    EquipmentMask INT NOT NULL CONSTRAINT DF_Exercises_EquipmentMask DEFAULT (0), " &
            "    MetricType NVARCHAR(10) NOT NULL, " &
            "    DefaultSets INT NOT NULL CONSTRAINT DF_Exercises_DefaultSets DEFAULT (3), " &
            "    DefaultReps INT NULL, " &
            "    DefaultSeconds INT NULL, " &
            "    DefaultRestSeconds INT NOT NULL CONSTRAINT DF_Exercises_DefaultRest DEFAULT (60), " &
            "    IsWarmup BIT NOT NULL CONSTRAINT DF_Exercises_IsWarmup DEFAULT (0), " &
            "    IsBoxing BIT NOT NULL CONSTRAINT DF_Exercises_IsBoxing DEFAULT (0), " &
            "    Difficulty TINYINT NOT NULL CONSTRAINT DF_Exercises_Difficulty DEFAULT (2), " &
            "    Instructions NVARCHAR(1000) NULL, " &
            "    IsActive BIT NOT NULL CONSTRAINT DF_Exercises_IsActive DEFAULT (1) " &
            "  ); " &
            "  CREATE UNIQUE INDEX UX_Exercises_Name ON dbo.Exercises(Name); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.Trainings', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.Trainings ( " &
            "    TrainingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Trainings PRIMARY KEY, " &
            "    WeekStart DATE NOT NULL, " &
            "    WeekEnd DATE NOT NULL, " &
            "    Title NVARCHAR(160) NOT NULL, " &
            "    IncludeBoxing BIT NOT NULL CONSTRAINT DF_Trainings_Boxing DEFAULT (0), " &
            "    TrainingDays INT NOT NULL CONSTRAINT DF_Trainings_TrainingDays DEFAULT (0), " &
            "    BoxingDays INT NOT NULL CONSTRAINT DF_Trainings_BoxingDays DEFAULT (0), " &
            "    TargetMinutes INT NOT NULL CONSTRAINT DF_Trainings_TargetMinutes DEFAULT (0), " &
            "    EquipmentMask INT NOT NULL CONSTRAINT DF_Trainings_Equipment DEFAULT (0), " &
            "    EquipmentText NVARCHAR(240) NOT NULL CONSTRAINT DF_Trainings_EquipmentText DEFAULT (N''), " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Trainings_CreatedAt DEFAULT (SYSDATETIME()) " &
            "  ); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.TrainingDays ( " &
            "    TrainingDayId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingDays PRIMARY KEY, " &
            "    TrainingId INT NOT NULL, " &
            "    DayIndex INT NOT NULL, " &
            "    TrainingDate DATE NOT NULL, " &
            "    Title NVARCHAR(120) NOT NULL, " &
            "    Focus NVARCHAR(120) NOT NULL, " &
            "    IsRestDay BIT NOT NULL CONSTRAINT DF_TrainingDays_Rest DEFAULT (0), " &
            "    EstimatedMinutes INT NOT NULL CONSTRAINT DF_TrainingDays_Minutes DEFAULT (0), " &
            "    Participants INT NOT NULL CONSTRAINT DF_TrainingDays_Participants DEFAULT (1), " &
            "    CONSTRAINT FK_TrainingDays_Trainings FOREIGN KEY (TrainingId) REFERENCES dbo.Trainings(TrainingId) ON DELETE CASCADE " &
            "  ); " &
            "  CREATE UNIQUE INDEX UX_TrainingDays_Training_Day ON dbo.TrainingDays(TrainingId, DayIndex); " &
            "  CREATE INDEX IX_TrainingDays_Date ON dbo.TrainingDays(TrainingDate); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.TrainingBlocks ( " &
            "    BlockId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingBlocks PRIMARY KEY, " &
            "    TrainingDayId INT NOT NULL, " &
            "    BlockOrder INT NOT NULL, " &
            "    Title NVARCHAR(120) NOT NULL, " &
            "    BlockType NVARCHAR(30) NOT NULL, " &
            "    Rounds INT NOT NULL CONSTRAINT DF_TrainingBlocks_Rounds DEFAULT (1), " &
            "    RestSeconds INT NOT NULL CONSTRAINT DF_TrainingBlocks_Rest DEFAULT (0), " &
            "    Notes NVARCHAR(400) NULL, " &
            "    CONSTRAINT FK_TrainingBlocks_Days FOREIGN KEY (TrainingDayId) REFERENCES dbo.TrainingDays(TrainingDayId) ON DELETE CASCADE " &
            "  ); " &
            "  CREATE INDEX IX_TrainingBlocks_Day ON dbo.TrainingBlocks(TrainingDayId); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.TrainingExercises', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.TrainingExercises ( " &
            "    TrainingExerciseId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingExercises PRIMARY KEY, " &
            "    BlockId INT NOT NULL, " &
            "    ExerciseOrder INT NOT NULL, " &
            "    ExerciseId INT NULL, " &
            "    Name NVARCHAR(120) NOT NULL, " &
            "    MetricType NVARCHAR(10) NOT NULL, " &
            "    Sets INT NOT NULL CONSTRAINT DF_TrainingExercises_Sets DEFAULT (1), " &
            "    Reps INT NULL, " &
            "    Seconds INT NULL, " &
            "    RestSeconds INT NOT NULL CONSTRAINT DF_TrainingExercises_Rest DEFAULT (0), " &
            "    Instructions NVARCHAR(1000) NULL, " &
            "    EquipmentText NVARCHAR(240) NULL, " &
            "    CONSTRAINT FK_TrainingExercises_Blocks FOREIGN KEY (BlockId) REFERENCES dbo.TrainingBlocks(BlockId) ON DELETE CASCADE, " &
            "    CONSTRAINT FK_TrainingExercises_Catalog FOREIGN KEY (ExerciseId) REFERENCES dbo.Exercises(ExerciseId) " &
            "  ); " &
            "  CREATE INDEX IX_TrainingExercises_Block ON dbo.TrainingExercises(BlockId); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.WorkoutSessions', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.WorkoutSessions ( " &
            "    SessionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WorkoutSessions PRIMARY KEY, " &
            "    TrainingDayId INT NOT NULL, " &
            "    StartedAt DATETIME2 NOT NULL, " &
            "    CompletedAt DATETIME2 NOT NULL, " &
            "    DurationSeconds INT NOT NULL, " &
            "    TotalSets INT NOT NULL, " &
            "    ExercisesCompleted INT NOT NULL, " &
            "    Participants INT NOT NULL CONSTRAINT DF_WorkoutSessions_Participants DEFAULT (1), " &
            "    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_WorkoutSessions_Status DEFAULT (N'Completed'), " &
            "    CONSTRAINT FK_WorkoutSessions_Days FOREIGN KEY (TrainingDayId) REFERENCES dbo.TrainingDays(TrainingDayId) ON DELETE CASCADE " &
            "  ); " &
            "  CREATE INDEX IX_WorkoutSessions_Day ON dbo.WorkoutSessions(TrainingDayId); " &
            "  CREATE INDEX IX_WorkoutSessions_Completed ON dbo.WorkoutSessions(CompletedAt); " &
            "END")

        ' Migraciones para bases de datos creadas antes de existir estas columnas.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingDays', N'Participants') IS NULL " &
            "  ALTER TABLE dbo.TrainingDays ADD Participants INT NOT NULL CONSTRAINT DF_TrainingDays_Participants DEFAULT (1);")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.WorkoutSessions', N'Participants') IS NULL " &
            "  ALTER TABLE dbo.WorkoutSessions ADD Participants INT NOT NULL CONSTRAINT DF_WorkoutSessions_Participants DEFAULT (1);")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Trainings', N'TrainingDays') IS NULL " &
            "  ALTER TABLE dbo.Trainings ADD TrainingDays INT NOT NULL CONSTRAINT DF_Trainings_TrainingDays DEFAULT (0);")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Trainings', N'BoxingDays') IS NULL " &
            "  ALTER TABLE dbo.Trainings ADD BoxingDays INT NOT NULL CONSTRAINT DF_Trainings_BoxingDays DEFAULT (0);")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Trainings', N'TargetMinutes') IS NULL " &
            "  ALTER TABLE dbo.Trainings ADD TargetMinutes INT NOT NULL CONSTRAINT DF_Trainings_TargetMinutes DEFAULT (0);")

        ' Multiusuario: cada plan pertenece a un usuario. Los planes antiguos (UserId NULL)
        ' los reclama el primer usuario que se registra (ver UserService.Register).
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Trainings', N'UserId') IS NULL " &
            "  ALTER TABLE dbo.Trainings ADD UserId INT NULL CONSTRAINT FK_Trainings_Users REFERENCES dbo.Users(UserId);")

        ExecuteBatch(
            "IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings')) " &
            "  DROP INDEX UX_Trainings_WeekStart ON dbo.Trainings;")

        ExecuteBatch(
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_User_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings')) " &
            "  CREATE UNIQUE INDEX UX_Trainings_User_WeekStart ON dbo.Trainings(UserId, WeekStart);")

        ' Administración: rol de administrador (se activa a mano en BD) y cuentas desactivadas.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'IsAdmin') IS NULL " &
            "  ALTER TABLE dbo.Users ADD IsAdmin BIT NOT NULL CONSTRAINT DF_Users_IsAdmin DEFAULT (0);")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'IsDisabled') IS NULL " &
            "  ALTER TABLE dbo.Users ADD IsDisabled BIT NOT NULL CONSTRAINT DF_Users_IsDisabled DEFAULT (0);")

        ' Novedades: última versión cuyas novedades ha visto el usuario (NULL = ninguna).
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'LastSeenVersion') IS NULL " &
            "  ALTER TABLE dbo.Users ADD LastSeenVersion NVARCHAR(40) NULL;")

        ' Entrenamientos del club propuestos para un día. Al aceptarlo, cada usuario lo copia como un día
        ' más de su plan (TrainingDays.ClubWorkoutId), así que va después de crear TrainingDays y Exercises.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.ClubWorkouts', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.ClubWorkouts ( " &
            "    ClubWorkoutId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClubWorkouts PRIMARY KEY, " &
            "    WorkoutDate DATE NOT NULL, " &
            "    Title NVARCHAR(120) NOT NULL, " &
            "    Description NVARCHAR(500) NULL, " &
            "    Sets INT NOT NULL CONSTRAINT DF_ClubWorkouts_Sets DEFAULT (3) CONSTRAINT CK_ClubWorkouts_Sets CHECK (Sets BETWEEN 1 AND 6), " &
            "    IsActive BIT NOT NULL CONSTRAINT DF_ClubWorkouts_IsActive DEFAULT (1), " &
            "    CreatedBy INT NULL CONSTRAINT FK_ClubWorkouts_Users REFERENCES dbo.Users(UserId), " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ClubWorkouts_CreatedAt DEFAULT (SYSDATETIME()) " &
            "  ); " &
            "  CREATE INDEX IX_ClubWorkouts_Date ON dbo.ClubWorkouts(WorkoutDate); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.ClubWorkoutExercises', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.ClubWorkoutExercises ( " &
            "    ClubWorkoutId INT NOT NULL CONSTRAINT FK_ClubWorkoutExercises_ClubWorkouts REFERENCES dbo.ClubWorkouts(ClubWorkoutId) ON DELETE CASCADE, " &
            "    ExerciseId INT NOT NULL CONSTRAINT FK_ClubWorkoutExercises_Exercises REFERENCES dbo.Exercises(ExerciseId), " &
            "    SortOrder INT NOT NULL CONSTRAINT DF_ClubWorkoutExercises_SortOrder DEFAULT (0), " &
            "    CONSTRAINT PK_ClubWorkoutExercises PRIMARY KEY (ClubWorkoutId, ExerciseId) " &
            "  ); " &
            "END")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingDays', N'ClubWorkoutId') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.TrainingDays ADD ClubWorkoutId INT NULL CONSTRAINT FK_TrainingDays_ClubWorkouts REFERENCES dbo.ClubWorkouts(ClubWorkoutId); " &
            "END")

        ExecuteBatch(
            "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TrainingDays_ClubWorkout' AND object_id = OBJECT_ID(N'dbo.TrainingDays')) " &
            "  CREATE INDEX IX_TrainingDays_ClubWorkout ON dbo.TrainingDays(ClubWorkoutId);")

        ' Entrenamientos suspendidos por el usuario (script 013): se siguen viendo, pero no cuentan como pendientes.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingDays', N'IsSuspended') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.TrainingDays ADD IsSuspended BIT NOT NULL CONSTRAINT DF_TrainingDays_Suspended DEFAULT (0); " &
            "END")

        ' Token personal de la API (script 015): solo su hash SHA-256; el token en claro se muestra una vez.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'ApiTokenHash') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.Users ADD ApiTokenHash VARBINARY(32) NULL; " &
            "END")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'ApiTokenCreatedAt') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.Users ADD ApiTokenCreatedAt DATETIME2 NULL; " &
            "END")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'ApiTokenLastUsedAt') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.Users ADD ApiTokenLastUsedAt DATETIME2 NULL; " &
            "END")

        ' Descanso entre series de un entrenamiento del club (script 016): NULL = el del catálogo; máximo 60 s.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.ClubWorkouts', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.ClubWorkouts', N'RestSeconds') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.ClubWorkouts ADD RestSeconds INT NULL " &
            "    CONSTRAINT CK_ClubWorkouts_Rest CHECK (RestSeconds IS NULL OR RestSeconds BETWEEN 0 AND 60); " &
            "END")

        ' Sesiones de surf apuntadas por cada usuario (script 014).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.SurfSessions ( " &
            "    SurfSessionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SurfSessions PRIMARY KEY, " &
            "    UserId INT NOT NULL CONSTRAINT FK_SurfSessions_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    SessionDate DATE NOT NULL, " &
            "    DurationMinutes INT NOT NULL CONSTRAINT CK_SurfSessions_Duration CHECK (DurationMinutes BETWEEN 5 AND 600), " &
            "    Intensity TINYINT NOT NULL CONSTRAINT DF_SurfSessions_Intensity DEFAULT (2) CONSTRAINT CK_SurfSessions_Intensity CHECK (Intensity BETWEEN 1 AND 3), " &
            "    Spot NVARCHAR(80) NULL, " &
            "    Notes NVARCHAR(300) NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_SurfSessions_Created DEFAULT (SYSDATETIME()) " &
            "  ); " &
            "  CREATE INDEX IX_SurfSessions_User_Date ON dbo.SurfSessions(UserId, SessionDate); " &
            "END")

        ' Spot elegido en el mapa: clave de la lista propia (SurfSpots) y coordenadas (script 017).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.SurfSessions ADD SpotKey NVARCHAR(40) NULL, SpotLatitude DECIMAL(8,5) NULL, SpotLongitude DECIMAL(8,5) NULL; " &
            "END")
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CK_SurfSessions_Coords', N'C') IS NULL " &
            "BEGIN " &
            "  ALTER TABLE dbo.SurfSessions ADD CONSTRAINT CK_SurfSessions_Coords CHECK " &
            "    ((SpotLatitude IS NULL AND SpotLongitude IS NULL) OR " &
            "     (SpotLatitude BETWEEN -90 AND 90 AND SpotLongitude BETWEEN -180 AND 180)); " &
            "END")

        ' Condiciones del día en el spot (Open-Meteo, resumen diurno) y mareas del día (script 018).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.SurfConditions ( " &
            "    SurfSessionId INT NOT NULL CONSTRAINT PK_SurfConditions PRIMARY KEY " &
            "      CONSTRAINT FK_SurfConditions_Sessions REFERENCES dbo.SurfSessions(SurfSessionId) ON DELETE CASCADE, " &
            "    WaveHeight DECIMAL(4,2) NULL, " &
            "    WaveHeightMax DECIMAL(4,2) NULL, " &
            "    WavePeriod DECIMAL(4,1) NULL, " &
            "    WaveDirection SMALLINT NULL, " &
            "    SwellHeight DECIMAL(4,2) NULL, " &
            "    SwellPeriod DECIMAL(4,1) NULL, " &
            "    SwellDirection SMALLINT NULL, " &
            "    WindSpeed DECIMAL(5,1) NULL, " &
            "    WindGusts DECIMAL(5,1) NULL, " &
            "    WindDirection SMALLINT NULL, " &
            "    WindDirectionText NVARCHAR(3) NULL, " &
            "    WaterTemperature DECIMAL(4,1) NULL, " &
            "    Source NVARCHAR(40) NOT NULL CONSTRAINT DF_SurfConditions_Source DEFAULT (N'Open-Meteo'), " &
            "    FetchedAt DATETIME2 NOT NULL CONSTRAINT DF_SurfConditions_Fetched DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_SurfConditions_Directions CHECK ( " &
            "      (WaveDirection IS NULL OR WaveDirection BETWEEN 0 AND 359) AND " &
            "      (SwellDirection IS NULL OR SwellDirection BETWEEN 0 AND 359) AND " &
            "      (WindDirection IS NULL OR WindDirection BETWEEN 0 AND 359)) " &
            "  ); " &
            "END")
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.SurfConditions', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.SurfTides', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.SurfTides ( " &
            "    SurfTideId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SurfTides PRIMARY KEY, " &
            "    SurfSessionId INT NOT NULL CONSTRAINT FK_SurfTides_Conditions REFERENCES dbo.SurfConditions(SurfSessionId) ON DELETE CASCADE, " &
            "    TideTime DATETIME2(0) NOT NULL, " &
            "    HeightMeters DECIMAL(4,2) NOT NULL, " &
            "    IsHigh BIT NOT NULL " &
            "  ); " &
            "  CREATE INDEX IX_SurfTides_Session ON dbo.SurfTides(SurfSessionId, TideTime); " &
            "END")

        ' Registro de errores de la aplicación (AdminErrors.aspx). UserId sin FK: el registro se conserva.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.ErrorLog', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.ErrorLog ( " &
            "    ErrorId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ErrorLog PRIMARY KEY, " &
            "    OccurredAt DATETIME2 NOT NULL CONSTRAINT DF_ErrorLog_OccurredAt DEFAULT (SYSDATETIME()), " &
            "    Url NVARCHAR(500) NULL, " &
            "    HttpMethod NVARCHAR(10) NULL, " &
            "    StatusCode INT NOT NULL CONSTRAINT DF_ErrorLog_StatusCode DEFAULT (500), " &
            "    ExceptionType NVARCHAR(200) NULL, " &
            "    Message NVARCHAR(1000) NULL, " &
            "    Details NVARCHAR(MAX) NULL, " &
            "    UserId INT NULL " &
            "  ); " &
            "  CREATE INDEX IX_ErrorLog_OccurredAt ON dbo.ErrorLog(OccurredAt); " &
            "END")

        ' Contraseña temporal (la da un administrador): hay que cambiarla al entrar.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Users', N'MustChangePassword') IS NULL " &
            "  ALTER TABLE dbo.Users ADD MustChangePassword BIT NOT NULL CONSTRAINT DF_Users_MustChangePassword DEFAULT (0);")

        ' Recuperar contraseña por email se retiró (no hay servidor SMTP): la tabla de códigos solo llegó
        ' a crearse en bases de datos de desarrollo (0.17.0 a 0.25.0, nunca publicadas). Se elimina si existe.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.PasswordResets', N'U') IS NOT NULL " &
            "  DROP TABLE dbo.PasswordResets;")

        ' Valoración de cada sesión: esfuerzo percibido (1-10) y nota libre.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.WorkoutSessions', N'Effort') IS NULL " &
            "  ALTER TABLE dbo.WorkoutSessions ADD Effort TINYINT NULL CONSTRAINT CK_WorkoutSessions_Effort CHECK (Effort IS NULL OR Effort BETWEEN 1 AND 10);")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.WorkoutSessions', N'Notes') IS NULL " &
            "  ALTER TABLE dbo.WorkoutSessions ADD Notes NVARCHAR(300) NULL;")

        ' Vídeo o imagen de demostración de cada ejercicio (lo pone un administrador).
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Exercises', N'MediaUrl') IS NULL " &
            "  ALTER TABLE dbo.Exercises ADD MediaUrl NVARCHAR(400) NULL;")

        ' Retos del club: objetivo común (sesiones, minutos o días activos) entre dos fechas.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.Challenges', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.Challenges ( " &
            "    ChallengeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Challenges PRIMARY KEY, " &
            "    Title NVARCHAR(100) NOT NULL, " &
            "    Description NVARCHAR(300) NULL, " &
            "    Metric NVARCHAR(20) NOT NULL CONSTRAINT CK_Challenges_Metric CHECK (Metric IN (N'sessions', N'minutes', N'activedays')), " &
            "    Target INT NOT NULL CONSTRAINT CK_Challenges_Target CHECK (Target > 0), " &
            "    StartDate DATE NOT NULL, " &
            "    EndDate DATE NOT NULL, " &
            "    IsActive BIT NOT NULL CONSTRAINT DF_Challenges_IsActive DEFAULT (1), " &
            "    CreatedBy INT NULL CONSTRAINT FK_Challenges_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Challenges_CreatedAt DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_Challenges_Dates CHECK (EndDate >= StartDate) " &
            "  ); " &
            "  CREATE INDEX IX_Challenges_Dates ON dbo.Challenges(StartDate, EndDate); " &
            "END")

        ' Avisos del club y quién los ha visto (cada usuario los recibe una vez al entrar).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.Announcements ( " &
            "    AnnouncementId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Announcements PRIMARY KEY, " &
            "    Title NVARCHAR(120) NOT NULL, " &
            "    Body NVARCHAR(1000) NOT NULL, " &
            "    StartsAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_StartsAt DEFAULT (SYSDATETIME()), " &
            "    EndsAt DATETIME2 NULL, " &
            "    IsActive BIT NOT NULL CONSTRAINT DF_Announcements_IsActive DEFAULT (1), " &
            "    CreatedBy INT NULL CONSTRAINT FK_Announcements_Users REFERENCES dbo.Users(UserId), " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_CreatedAt DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_Announcements_Dates CHECK (EndsAt IS NULL OR EndsAt > StartsAt) " &
            "  ); " &
            "  CREATE INDEX IX_Announcements_Active ON dbo.Announcements(IsActive, StartsAt); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.AnnouncementReads', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.AnnouncementReads ( " &
            "    AnnouncementId INT NOT NULL CONSTRAINT FK_AnnouncementReads_Announcements REFERENCES dbo.Announcements(AnnouncementId) ON DELETE CASCADE, " &
            "    UserId INT NOT NULL CONSTRAINT FK_AnnouncementReads_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    ReadAt DATETIME2 NOT NULL CONSTRAINT DF_AnnouncementReads_ReadAt DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT PK_AnnouncementReads PRIMARY KEY (AnnouncementId, UserId) " &
            "  ); " &
            "END")

        ' Eventos del club en el calendario de todos (p. ej. local reservado). El aviso a los usuarios
        ' es un aviso del club (Announcements) que el evento crea y mantiene (AnnouncementId).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.ClubEvents', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.ClubEvents ( " &
            "    EventId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClubEvents PRIMARY KEY, " &
            "    Title NVARCHAR(120) NOT NULL, " &
            "    Description NVARCHAR(500) NULL, " &
            "    StartDate DATE NOT NULL, " &
            "    EndDate DATE NOT NULL, " &
            "    VenueReserved BIT NOT NULL CONSTRAINT DF_ClubEvents_VenueReserved DEFAULT (1), " &
            "    NotifyOn DATE NULL, " &
            "    IsActive BIT NOT NULL CONSTRAINT DF_ClubEvents_IsActive DEFAULT (1), " &
            "    AnnouncementId INT NULL CONSTRAINT FK_ClubEvents_Announcements REFERENCES dbo.Announcements(AnnouncementId), " &
            "    CreatedBy INT NULL CONSTRAINT FK_ClubEvents_Users REFERENCES dbo.Users(UserId), " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ClubEvents_CreatedAt DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_ClubEvents_Dates CHECK (EndDate >= StartDate) " &
            "  ); " &
            "  CREATE INDEX IX_ClubEvents_Dates ON dbo.ClubEvents(StartDate, EndDate); " &
            "END")

        ' Tipos de material gestionables por el administrador. Mask es el bit que usan
        ' Exercises.EquipmentMask y Trainings.EquipmentMask.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.Equipment', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.Equipment ( " &
            "    EquipmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Equipment PRIMARY KEY, " &
            "    Name NVARCHAR(60) NOT NULL, " &
            "    Description NVARCHAR(200) NULL, " &
            "    Mask INT NOT NULL, " &
            "    SortOrder INT NOT NULL CONSTRAINT DF_Equipment_SortOrder DEFAULT (0), " &
            "    IsActive BIT NOT NULL CONSTRAINT DF_Equipment_IsActive DEFAULT (1), " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Equipment_CreatedAt DEFAULT (SYSDATETIME()) " &
            "  ); " &
            "  CREATE UNIQUE INDEX UX_Equipment_Mask ON dbo.Equipment(Mask); " &
            "  CREATE UNIQUE INDEX UX_Equipment_Name ON dbo.Equipment(Name); " &
            "END")

        ' Catálogo editable: SeedKey identifica los ejercicios del catálogo inicial (aunque se
        ' renombren) y UpdatedAt marca los editados por un administrador, que el seed ya no pisa.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Exercises', N'SeedKey') IS NULL " &
            "  ALTER TABLE dbo.Exercises ADD SeedKey NVARCHAR(120) NULL;")

        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.Exercises', N'UpdatedAt') IS NULL " &
            "  ALTER TABLE dbo.Exercises ADD UpdatedAt DATETIME2 NULL;")

        CreateFoodSchema()
        CreateDeletedExercisesSchema()

        ' Planes por defecto que ha cambiado un administrador (0.176, script 035). Sin fila = el de fábrica (código).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.PlanTemplates', N'U') IS NULL " &
            "  CREATE TABLE dbo.PlanTemplates ( " &
            "    TemplateKey NVARCHAR(60) NOT NULL CONSTRAINT PK_PlanTemplates PRIMARY KEY, " &
            "    Content NVARCHAR(MAX) NOT NULL, " &
            "    UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_PlanTemplates_Updated DEFAULT (SYSDATETIME()), " &
            "    UpdatedByUserId INT NULL CONSTRAINT FK_PlanTemplates_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL " &
            "  );")

        ' Descanso después de cada bloque, antes del siguiente (0.97, script 021): 0-10 min, 2 min por defecto.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL " &
            "  ALTER TABLE dbo.TrainingBlocks ADD RestAfterSeconds INT NOT NULL " &
            "    CONSTRAINT DF_TrainingBlocks_RestAfter DEFAULT (120) " &
            "    CONSTRAINT CK_TrainingBlocks_RestAfter CHECK (RestAfterSeconds BETWEEN 0 AND 600);")

        ' Cheat days de MA'S FOOD TRACKER (0.105, script 022): un día marcado cuenta como 3.500 kcal, sin macros.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL " &
            "  CREATE TABLE dbo.FoodCheatDays ( " &
            "    UserId INT NOT NULL CONSTRAINT FK_FoodCheatDays_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    CheatDate DATE NOT NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodCheatDays_Created DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT PK_FoodCheatDays PRIMARY KEY (UserId, CheatDate) " &
            "  );")

        ' Fibra, azúcares y sal de lo apuntado (0.114, script 023): copia por cantidad, como kcal y macros; NULL si el producto no los tenía.
        ExecuteBatch("IF COL_LENGTH(N'dbo.FoodEntries', N'Fiber') IS NULL ALTER TABLE dbo.FoodEntries ADD Fiber DECIMAL(6,1) NULL;")
        ExecuteBatch("IF COL_LENGTH(N'dbo.FoodEntries', N'Sugar') IS NULL ALTER TABLE dbo.FoodEntries ADD Sugar DECIMAL(6,1) NULL;")
        ExecuteBatch("IF COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL ALTER TABLE dbo.FoodEntries ADD Salt DECIMAL(6,2) NULL;")

        ' Peso de MA'S FOOD TRACKER (0.128, script 024): una pesada por usuario y día, de 30 a 300 kg (como el perfil).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL " &
            "  CREATE TABLE dbo.FoodWeights ( " &
            "    UserId INT NOT NULL CONSTRAINT FK_FoodWeights_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    WeighDate DATE NOT NULL, " &
            "    WeightKg DECIMAL(5,1) NOT NULL CONSTRAINT CK_FoodWeights_Weight CHECK (WeightKg BETWEEN 30 AND 300), " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodWeights_Created DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT PK_FoodWeights PRIMARY KEY (UserId, WeighDate) " &
            "  );")

        ' Catálogo semanal de alimentos (0.129, script 025): cada actualización desde Open Food Facts (FoodCatalogSync).
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FoodCatalogSyncs', N'U') IS NULL " &
            "  CREATE TABLE dbo.FoodCatalogSyncs ( " &
            "    SyncId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodCatalogSyncs PRIMARY KEY, " &
            "    StartedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Started DEFAULT (SYSDATETIME()), " &
            "    FinishedAt DATETIME2 NULL, " &
            "    StartedBy INT NULL CONSTRAINT FK_FoodCatalogSyncs_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL, " &
            "    StartPage INT NOT NULL, " &
            "    NextPage INT NOT NULL, " &
            "    Added INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Added DEFAULT (0), " &
            "    Updated INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Updated DEFAULT (0), " &
            "    Requests INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Requests DEFAULT (0), " &
            "    Succeeded BIT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Succeeded DEFAULT (0) " &
            "  );")

        ' Bloques favoritos (0.136, script 026): copia completa de un bloque para añadirlo a otros entrenamientos.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FavoriteBlocks', N'U') IS NULL " &
            "  CREATE TABLE dbo.FavoriteBlocks ( " &
            "    FavoriteBlockId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FavoriteBlocks PRIMARY KEY, " &
            "    UserId INT NOT NULL CONSTRAINT FK_FavoriteBlocks_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    ContentKey NVARCHAR(32) NOT NULL, " &
            "    Title NVARCHAR(120) NOT NULL, " &
            "    BlockType NVARCHAR(30) NOT NULL, " &
            "    Rounds INT NOT NULL CONSTRAINT DF_FavoriteBlocks_Rounds DEFAULT (1), " &
            "    RestSeconds INT NOT NULL CONSTRAINT DF_FavoriteBlocks_Rest DEFAULT (0), " &
            "    RestAfterSeconds INT NOT NULL CONSTRAINT DF_FavoriteBlocks_RestAfter DEFAULT (120), " &
            "    Notes NVARCHAR(400) NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FavoriteBlocks_Created DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT UQ_FavoriteBlocks_UserKey UNIQUE (UserId, ContentKey) " &
            "  );")
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FavoriteBlockExercises', N'U') IS NULL " &
            "  CREATE TABLE dbo.FavoriteBlockExercises ( " &
            "    FavoriteBlockId INT NOT NULL CONSTRAINT FK_FavoriteBlockExercises_Blocks REFERENCES dbo.FavoriteBlocks(FavoriteBlockId) ON DELETE CASCADE, " &
            "    ExerciseOrder INT NOT NULL, " &
            "    ExerciseId INT NULL CONSTRAINT FK_FavoriteBlockExercises_Catalog REFERENCES dbo.Exercises(ExerciseId) ON DELETE SET NULL, " &
            "    Name NVARCHAR(120) NOT NULL, " &
            "    MetricType NVARCHAR(10) NOT NULL, " &
            "    Sets INT NOT NULL, " &
            "    Reps INT NULL, " &
            "    Seconds INT NULL, " &
            "    RestSeconds INT NOT NULL, " &
            "    Instructions NVARCHAR(1000) NULL, " &
            "    EquipmentText NVARCHAR(240) NULL, " &
            "    CONSTRAINT PK_FavoriteBlockExercises PRIMARY KEY (FavoriteBlockId, ExerciseOrder) " &
            "  );")

        ' Material de un bloque elegido a mano (0.139, script 027): NULL = el de sus ejercicios; 0 = sin material.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingBlocks', N'EquipmentMask') IS NULL " &
            "  ALTER TABLE dbo.TrainingBlocks ADD EquipmentMask INT NULL;")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.FavoriteBlocks', N'EquipmentMask') IS NULL " &
            "  ALTER TABLE dbo.FavoriteBlocks ADD EquipmentMask INT NULL;")

        ' Entrenar en pareja (0.151, script 028): material para los dos y modo elegido a mano en cada ejercicio.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingDays', N'PairEquipmentMask') IS NULL " &
            "  ALTER TABLE dbo.TrainingDays ADD PairEquipmentMask INT NULL;")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingExercises', N'PairMode') IS NULL " &
            "  ALTER TABLE dbo.TrainingExercises ADD PairMode INT NULL;")

        ' Tiempo antes del primer bloque (0.154, script 029): 1 min por defecto, también en los días que ya existen.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingDays', N'StartRestSeconds') IS NULL " &
            "  ALTER TABLE dbo.TrainingDays ADD StartRestSeconds INT NOT NULL " &
            "    CONSTRAINT DF_TrainingDays_StartRest DEFAULT (60) " &
            "    CONSTRAINT CK_TrainingDays_StartRest CHECK (StartRestSeconds BETWEEN 0 AND 600);")

        ' Material propio de un día (0.160, script 031): NULL = el de su semana.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingDays', N'EquipmentMask') IS NULL " &
            "  ALTER TABLE dbo.TrainingDays ADD EquipmentMask INT NULL;")

        ' Energía de las olas de cada sesión de surf (0.169, script 033): Surf-Forecast o escrita a mano.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergy') IS NULL " &
            "  ALTER TABLE dbo.SurfSessions ADD WaveEnergy INT NULL " &
            "    CONSTRAINT CK_SurfSessions_WaveEnergy CHECK (WaveEnergy BETWEEN 0 AND 99999);")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergySource') IS NULL " &
            "  ALTER TABLE dbo.SurfSessions ADD WaveEnergySource NVARCHAR(10) NULL;")

        ' Días favoritos (0.161, script 032): copia de un entrenamiento entero de cada usuario.
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FavoriteDays', N'U') IS NULL " &
            "  CREATE TABLE dbo.FavoriteDays ( " &
            "  FavoriteDayId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FavoriteDays PRIMARY KEY, " &
            "  UserId INT NOT NULL CONSTRAINT FK_FavoriteDays_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "  ContentKey NVARCHAR(32) NOT NULL, " &
            "  Title NVARCHAR(120) NOT NULL, " &
            "  Focus NVARCHAR(120) NOT NULL, " &
            "  EquipmentMask INT NOT NULL, " &
            "  StartRestSeconds INT NOT NULL CONSTRAINT DF_FavoriteDays_StartRest DEFAULT (60), " &
            "  CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FavoriteDays_Created DEFAULT (SYSDATETIME()), " &
            "  CONSTRAINT UQ_FavoriteDays_UserKey UNIQUE (UserId, ContentKey) " &
            "  ); ")
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FavoriteDayBlocks', N'U') IS NULL " &
            "  CREATE TABLE dbo.FavoriteDayBlocks ( " &
            "  FavoriteDayId INT NOT NULL CONSTRAINT FK_FavoriteDayBlocks_Days REFERENCES dbo.FavoriteDays(FavoriteDayId) ON DELETE CASCADE, " &
            "  BlockOrder INT NOT NULL, " &
            "  Title NVARCHAR(120) NOT NULL, " &
            "  BlockType NVARCHAR(30) NOT NULL, " &
            "  Rounds INT NOT NULL, " &
            "  RestSeconds INT NOT NULL, " &
            "  RestAfterSeconds INT NOT NULL, " &
            "  EquipmentMask INT NULL, " &
            "  Notes NVARCHAR(400) NULL, " &
            "  CONSTRAINT PK_FavoriteDayBlocks PRIMARY KEY (FavoriteDayId, BlockOrder) " &
            "  ); ")
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FavoriteDayExercises', N'U') IS NULL " &
            "  CREATE TABLE dbo.FavoriteDayExercises ( " &
            "  FavoriteDayId INT NOT NULL, " &
            "  BlockOrder INT NOT NULL, " &
            "  ExerciseOrder INT NOT NULL, " &
            "  ExerciseId INT NULL CONSTRAINT FK_FavoriteDayExercises_Catalog REFERENCES dbo.Exercises(ExerciseId) ON DELETE SET NULL, " &
            "  Name NVARCHAR(120) NOT NULL, " &
            "  MetricType NVARCHAR(10) NOT NULL, " &
            "  Sets INT NOT NULL, " &
            "  Reps INT NULL, " &
            "  Seconds INT NULL, " &
            "  RestSeconds INT NOT NULL, " &
            "  Instructions NVARCHAR(1000) NULL, " &
            "  EquipmentText NVARCHAR(240) NULL, " &
            "  CONSTRAINT PK_FavoriteDayExercises PRIMARY KEY (FavoriteDayId, BlockOrder, ExerciseOrder), " &
            "  CONSTRAINT FK_FavoriteDayExercises_Blocks FOREIGN KEY (FavoriteDayId, BlockOrder) REFERENCES dbo.FavoriteDayBlocks(FavoriteDayId, BlockOrder) ON DELETE CASCADE " &
            "  ); ")

        ' Tiempo límite por serie en vez de descanso (0.173, script 034): NULL = con descanso.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingExercises', N'TimeCapSeconds') IS NULL " &
            "  ALTER TABLE dbo.TrainingExercises ADD TimeCapSeconds INT NULL " &
            "    CONSTRAINT CK_TrainingExercises_TimeCap CHECK (TimeCapSeconds BETWEEN 15 AND 300);")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.FavoriteBlockExercises', N'TimeCapSeconds') IS NULL " &
            "  ALTER TABLE dbo.FavoriteBlockExercises ADD TimeCapSeconds INT NULL " &
            "    CONSTRAINT CK_FavoriteBlockExercises_TimeCap CHECK (TimeCapSeconds BETWEEN 15 AND 300);")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.FavoriteDayExercises', N'TimeCapSeconds') IS NULL " &
            "  ALTER TABLE dbo.FavoriteDayExercises ADD TimeCapSeconds INT NULL " &
            "    CONSTRAINT CK_FavoriteDayExercises_TimeCap CHECK (TimeCapSeconds BETWEEN 15 AND 300);")

        ' Mensaje de la pausa de antes de cada bloque (0.179, script 036): NULL = sin mensaje.
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.TrainingBlocks', N'PrepMessage') IS NULL " &
            "  ALTER TABLE dbo.TrainingBlocks ADD PrepMessage NVARCHAR(60) NULL;")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.FavoriteBlocks', N'PrepMessage') IS NULL " &
            "  ALTER TABLE dbo.FavoriteBlocks ADD PrepMessage NVARCHAR(60) NULL;")
        ExecuteBatch(
            "IF COL_LENGTH(N'dbo.FavoriteDayBlocks', N'PrepMessage') IS NULL " &
            "  ALTER TABLE dbo.FavoriteDayBlocks ADD PrepMessage NVARCHAR(60) NULL;")
    End Sub

    ''' <summary>
    ''' Ejercicios eliminados del catálogo (0.92, script 020): copia de cómo era cada uno, quién y cuándo lo
    ''' borró y en cuántos planes estaba. Los planes guardan su propia copia (TrainingExercises.Name, series,
    ''' instrucciones…), así que al borrar solo se suelta su ExerciseId. SeedCatalog no vuelve a crear los
    ''' del catálogo inicial que estén aquí (por SeedKey).
    ''' </summary>
    Private Shared Sub CreateDeletedExercisesSchema()
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.DeletedExercises', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.DeletedExercises ( " &
            "    ExerciseId INT NOT NULL CONSTRAINT PK_DeletedExercises PRIMARY KEY, " &
            "    Name NVARCHAR(120) NOT NULL, " &
            "    SeedKey NVARCHAR(120) NULL, " &
            "    Description NVARCHAR(1000) NULL, " &
            "    Category NVARCHAR(40) NOT NULL, " &
            "    FocusArea NVARCHAR(40) NOT NULL, " &
            "    EquipmentMask INT NOT NULL, " &
            "    MetricType NVARCHAR(10) NOT NULL, " &
            "    DefaultSets INT NOT NULL, " &
            "    DefaultReps INT NULL, " &
            "    DefaultSeconds INT NULL, " &
            "    DefaultRestSeconds INT NOT NULL, " &
            "    IsWarmup BIT NOT NULL, " &
            "    IsBoxing BIT NOT NULL, " &
            "    Difficulty TINYINT NOT NULL, " &
            "    Instructions NVARCHAR(1000) NULL, " &
            "    MediaUrl NVARCHAR(400) NULL, " &
            "    TimesUsed INT NOT NULL CONSTRAINT DF_DeletedExercises_TimesUsed DEFAULT (0), " &
            "    DeletedAt DATETIME2 NOT NULL CONSTRAINT DF_DeletedExercises_DeletedAt DEFAULT (SYSDATETIME()), " &
            "    DeletedByUserId INT NULL CONSTRAINT FK_DeletedExercises_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL " &
            "  ); " &
            "  CREATE INDEX IX_DeletedExercises_SeedKey ON dbo.DeletedExercises(SeedKey); " &
            "END")
    End Sub

    ''' <summary>
    ''' MA'S FOOD TRACKER (script 019): productos guardados (copias de Open Food Facts y de la lista propia, y
    ''' alimentos creados por cada usuario), comidas apuntadas y objetivo diario. FoodEntries.FoodProductId no
    ''' tiene FK a propósito: cada comida guarda una copia de sus valores y así no hay dos rutas de borrado
    ''' en cascada desde Users. Los índices no llevan filtro (WHERE) para que borrar un usuario no exija
    ''' QUOTED_IDENTIFIER ON; por eso los alimentos propios llevan un SourceKey aleatorio.
    ''' </summary>
    Private Shared Sub CreateFoodSchema()
        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.FoodProducts ( " &
            "    FoodProductId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodProducts PRIMARY KEY, " &
            "    Source NVARCHAR(10) NOT NULL CONSTRAINT CK_FoodProducts_Source CHECK (Source IN (N'off', N'generic', N'custom')), " &
            "    SourceKey NVARCHAR(40) NOT NULL, " &
            "    UserId INT NULL CONSTRAINT FK_FoodProducts_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    Barcode NVARCHAR(14) NULL, " &
            "    Name NVARCHAR(150) NOT NULL, " &
            "    Brand NVARCHAR(100) NULL, " &
            "    Kcal DECIMAL(5,1) NOT NULL, " &
            "    Protein DECIMAL(4,1) NOT NULL, " &
            "    Carbs DECIMAL(4,1) NOT NULL, " &
            "    Fat DECIMAL(4,1) NOT NULL, " &
            "    Sugar DECIMAL(4,1) NULL, " &
            "    Fiber DECIMAL(4,1) NULL, " &
            "    Salt DECIMAL(5,2) NULL, " &
            "    ServingGrams DECIMAL(5,1) NULL, " &
            "    ServingText NVARCHAR(60) NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodProducts_Created DEFAULT (SYSDATETIME()), " &
            "    UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodProducts_Updated DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_FoodProducts_Values CHECK (Kcal BETWEEN 0 AND 900 AND Protein BETWEEN 0 AND 100 AND Carbs BETWEEN 0 AND 100 " &
            "      AND Fat BETWEEN 0 AND 100 AND (ServingGrams IS NULL OR ServingGrams > 0)), " &
            "    CONSTRAINT CK_FoodProducts_Owner CHECK ((Source = N'custom' AND UserId IS NOT NULL) " &
            "      OR (Source <> N'custom' AND UserId IS NULL)) " &
            "  ); " &
            "  CREATE UNIQUE INDEX UX_FoodProducts_Source ON dbo.FoodProducts(Source, SourceKey); " &
            "  CREATE INDEX IX_FoodProducts_Barcode ON dbo.FoodProducts(Barcode); " &
            "  CREATE INDEX IX_FoodProducts_User ON dbo.FoodProducts(UserId); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.FoodEntries ( " &
            "    FoodEntryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodEntries PRIMARY KEY, " &
            "    UserId INT NOT NULL CONSTRAINT FK_FoodEntries_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    EntryDate DATE NOT NULL, " &
            "    Meal TINYINT NOT NULL CONSTRAINT CK_FoodEntries_Meal CHECK (Meal BETWEEN 1 AND 4), " &
            "    FoodProductId INT NULL, " &
            "    Name NVARCHAR(150) NOT NULL, " &
            "    Brand NVARCHAR(100) NULL, " &
            "    Grams DECIMAL(6,1) NOT NULL CONSTRAINT CK_FoodEntries_Grams CHECK (Grams > 0 AND Grams <= 5000), " &
            "    Kcal DECIMAL(7,1) NOT NULL, " &
            "    Protein DECIMAL(6,1) NOT NULL, " &
            "    Carbs DECIMAL(6,1) NOT NULL, " &
            "    Fat DECIMAL(6,1) NOT NULL, " &
            "    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodEntries_Created DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_FoodEntries_Values CHECK (Kcal >= 0 AND Protein >= 0 AND Carbs >= 0 AND Fat >= 0) " &
            "  ); " &
            "  CREATE INDEX IX_FoodEntries_User_Date ON dbo.FoodEntries(UserId, EntryDate); " &
            "  CREATE INDEX IX_FoodEntries_User_Product ON dbo.FoodEntries(UserId, FoodProductId); " &
            "END")

        ExecuteBatch(
            "IF OBJECT_ID(N'dbo.FoodGoals', N'U') IS NULL " &
            "BEGIN " &
            "  CREATE TABLE dbo.FoodGoals ( " &
            "    UserId INT NOT NULL CONSTRAINT PK_FoodGoals PRIMARY KEY " &
            "      CONSTRAINT FK_FoodGoals_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE, " &
            "    DailyKcal INT NOT NULL CONSTRAINT CK_FoodGoals_Kcal CHECK (DailyKcal BETWEEN 1000 AND 6000), " &
            "    ProteinPct TINYINT NOT NULL, " &
            "    CarbsPct TINYINT NOT NULL, " &
            "    FatPct TINYINT NOT NULL, " &
            "    SubtractExercise BIT NOT NULL CONSTRAINT DF_FoodGoals_Subtract DEFAULT (1), " &
            "    UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodGoals_Updated DEFAULT (SYSDATETIME()), " &
            "    CONSTRAINT CK_FoodGoals_Macros CHECK (ProteinPct BETWEEN 5 AND 70 AND CarbsPct BETWEEN 5 AND 80 " &
            "      AND FatPct BETWEEN 5 AND 70 AND ProteinPct + CarbsPct + FatPct = 100) " &
            "  ); " &
            "END")
    End Sub

    Private Shared Sub SeedEquipment()
        For Each item In EquipmentInfo.Defaults()
            Db.Execute(
                "IF NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Mask = @Mask) " &
                "  AND NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Name = @Name) " &
                "  INSERT INTO dbo.Equipment (Name, Description, Mask, SortOrder, IsActive) VALUES (@Name, @Description, @Mask, @SortOrder, 1);",
                Db.Param("@Name", item.Name),
                Db.Param("@Description", item.Description),
                Db.Param("@Mask", item.Mask),
                Db.Param("@SortOrder", item.SortOrder))
        Next
        EquipmentService.ClearCache()
    End Sub

    ''' <summary>
    ''' Inserta o actualiza el catálogo inicial. Respeta los cambios del administrador: no toca los
    ''' ejercicios editados (UpdatedAt) ni su estado activo, y localiza los renombrados por SeedKey. Los que un
    ''' administrador ha eliminado (DeletedExercises, 0.92) no se vuelven a crear.
    ''' </summary>
    Private Shared Sub SeedCatalog()
        For Each item In SeedExercises.All()
            Db.Execute(
                "IF EXISTS (SELECT 1 FROM dbo.DeletedExercises WHERE SeedKey = @Name OR (SeedKey IS NULL AND Name = @Name)) RETURN; " &
                "DECLARE @Id INT = (SELECT TOP 1 ExerciseId FROM dbo.Exercises WHERE SeedKey = @Name ORDER BY ExerciseId); " &
                "IF @Id IS NULL SET @Id = (SELECT TOP 1 ExerciseId FROM dbo.Exercises WHERE Name = @Name AND SeedKey IS NULL); " &
                "IF @Id IS NULL " &
                "BEGIN " &
                "  IF NOT EXISTS (SELECT 1 FROM dbo.Exercises WHERE Name = @Name) " &
                "    INSERT INTO dbo.Exercises " &
                "      (Name, Description, Category, FocusArea, EquipmentMask, MetricType, DefaultSets, DefaultReps, DefaultSeconds, DefaultRestSeconds, IsWarmup, IsBoxing, Difficulty, Instructions, IsActive, SeedKey) " &
                "    VALUES " &
                "      (@Name, @Description, @Category, @FocusArea, @EquipmentMask, @MetricType, @DefaultSets, @DefaultReps, @DefaultSeconds, @DefaultRestSeconds, @IsWarmup, @IsBoxing, @Difficulty, @Instructions, 1, @Name); " &
                "END " &
                "ELSE " &
                "BEGIN " &
                "  UPDATE dbo.Exercises SET SeedKey = @Name WHERE ExerciseId = @Id AND SeedKey IS NULL; " &
                "  UPDATE dbo.Exercises SET " &
                "    Description = @Description, Category = @Category, FocusArea = @FocusArea, EquipmentMask = @EquipmentMask, " &
                "    MetricType = @MetricType, DefaultSets = @DefaultSets, DefaultReps = @DefaultReps, " &
                "    DefaultSeconds = @DefaultSeconds, DefaultRestSeconds = @DefaultRestSeconds, IsWarmup = @IsWarmup, " &
                "    IsBoxing = @IsBoxing, Difficulty = @Difficulty, Instructions = @Instructions " &
                "  WHERE ExerciseId = @Id AND UpdatedAt IS NULL; " &
                "END",
                Db.Param("@Name", item.Name),
                Db.Param("@Description", item.Description),
                Db.Param("@Category", item.Category),
                Db.Param("@FocusArea", item.FocusArea),
                Db.Param("@EquipmentMask", item.EquipmentMask),
                Db.Param("@MetricType", item.MetricType),
                Db.Param("@DefaultSets", item.DefaultSets),
                Db.Param("@DefaultReps", If(item.DefaultReps.HasValue, CObj(item.DefaultReps.Value), CObj(DBNull.Value))),
                Db.Param("@DefaultSeconds", If(item.DefaultSeconds.HasValue, CObj(item.DefaultSeconds.Value), CObj(DBNull.Value))),
                Db.Param("@DefaultRestSeconds", item.DefaultRestSeconds),
                Db.Param("@IsWarmup", item.IsWarmup),
                Db.Param("@IsBoxing", item.IsBoxing),
                Db.Param("@Difficulty", item.Difficulty),
                Db.Param("@Instructions", item.Instructions))
        Next
    End Sub

    Private Shared Sub ExecuteBatch(sql As String)
        Db.Execute(sql)
    End Sub

End Class

/* =============================================================================
   FORJA · Script COMPLETO
   -----------------------------------------------------------------------------
   Aplica todos los scripts de base de datos en orden. Todos son idempotentes:
   los pasos ya aplicados se saltan, así que es seguro ejecutarlo sobre una base
   de datos vacía o sobre una que ya tenga parte (o todo) aplicado.

   Incluye:
     · 001_esquema_base.sql
     · 002_usuarios_y_planes_por_usuario.sql
     · 003_administracion_material_y_catalogo.sql

   Para ver qué hay aplicado:  SELECT * FROM dbo.SchemaVersions ORDER BY Version;

   ARCHIVO GENERADO por generar-script-completo.ps1. No editar a mano.
   ============================================================================= */

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 001_esquema_base.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 001 · Esquema base
   -----------------------------------------------------------------------------
   Crea las tablas originales de la aplicación (catálogo de ejercicios, planes,
   días, bloques, ejercicios del plan y sesiones) y la tabla SchemaVersions,
   que registra qué scripts se han aplicado.

   · Idempotente: se puede ejecutar varias veces sin efectos secundarios.
   · No borra ni modifica datos existentes.
   · Ejecutar conectado a la base de datos de FORJA (nunca a master).
   · El catálogo de ejercicios lo rellena/actualiza la propia aplicación al arrancar.
   ============================================================================= */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Protección: no ejecutar nunca en una base de datos del sistema (master, model, msdb, tempdb).
DECLARE @CurrentDb SYSNAME = DB_NAME();
IF DB_ID() <= 4
BEGIN
    RAISERROR(N'Selecciona la base de datos de FORJA antes de ejecutar este script (ahora estás en %s).', 16, 1, @CurrentDb);
    SET NOEXEC ON;
END
GO

PRINT N'== 001 · Esquema base ==';
GO

-- Registro de scripts aplicados ------------------------------------------------
IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SchemaVersions (
        Version NVARCHAR(10) NOT NULL CONSTRAINT PK_SchemaVersions PRIMARY KEY,
        Description NVARCHAR(200) NOT NULL,
        AppliedAt DATETIME2 NOT NULL CONSTRAINT DF_SchemaVersions_AppliedAt DEFAULT (SYSDATETIME()),
        AppliedBy NVARCHAR(128) NOT NULL CONSTRAINT DF_SchemaVersions_AppliedBy DEFAULT (SUSER_SNAME())
    );
    PRINT N'Creada tabla dbo.SchemaVersions';
END
GO

-- Catálogo de ejercicios ---------------------------------------------------------
IF OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Exercises (
        ExerciseId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Exercises PRIMARY KEY,
        Name NVARCHAR(120) NOT NULL,
        Description NVARCHAR(1000) NULL,
        Category NVARCHAR(40) NOT NULL,
        FocusArea NVARCHAR(40) NOT NULL,
        EquipmentMask INT NOT NULL CONSTRAINT DF_Exercises_EquipmentMask DEFAULT (0),
        MetricType NVARCHAR(10) NOT NULL,
        DefaultSets INT NOT NULL CONSTRAINT DF_Exercises_DefaultSets DEFAULT (3),
        DefaultReps INT NULL,
        DefaultSeconds INT NULL,
        DefaultRestSeconds INT NOT NULL CONSTRAINT DF_Exercises_DefaultRest DEFAULT (60),
        IsWarmup BIT NOT NULL CONSTRAINT DF_Exercises_IsWarmup DEFAULT (0),
        IsBoxing BIT NOT NULL CONSTRAINT DF_Exercises_IsBoxing DEFAULT (0),
        Difficulty TINYINT NOT NULL CONSTRAINT DF_Exercises_Difficulty DEFAULT (2),
        Instructions NVARCHAR(1000) NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Exercises_IsActive DEFAULT (1)
    );
    CREATE UNIQUE INDEX UX_Exercises_Name ON dbo.Exercises(Name);
    PRINT N'Creada tabla dbo.Exercises';
END
GO

-- Planes semanales ---------------------------------------------------------------
IF OBJECT_ID(N'dbo.Trainings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Trainings (
        TrainingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Trainings PRIMARY KEY,
        WeekStart DATE NOT NULL,
        WeekEnd DATE NOT NULL,
        Title NVARCHAR(160) NOT NULL,
        IncludeBoxing BIT NOT NULL CONSTRAINT DF_Trainings_Boxing DEFAULT (0),
        TrainingDays INT NOT NULL CONSTRAINT DF_Trainings_TrainingDays DEFAULT (0),
        BoxingDays INT NOT NULL CONSTRAINT DF_Trainings_BoxingDays DEFAULT (0),
        TargetMinutes INT NOT NULL CONSTRAINT DF_Trainings_TargetMinutes DEFAULT (0),
        EquipmentMask INT NOT NULL CONSTRAINT DF_Trainings_Equipment DEFAULT (0),
        EquipmentText NVARCHAR(240) NOT NULL CONSTRAINT DF_Trainings_EquipmentText DEFAULT (N''),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Trainings_CreatedAt DEFAULT (SYSDATETIME())
    );
    -- Índice de la versión monousuario; el script 002 lo sustituye por uno por usuario.
    CREATE UNIQUE INDEX UX_Trainings_WeekStart ON dbo.Trainings(WeekStart);
    PRINT N'Creada tabla dbo.Trainings';
END
GO

-- Días del plan -----------------------------------------------------------------
IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainingDays (
        TrainingDayId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingDays PRIMARY KEY,
        TrainingId INT NOT NULL,
        DayIndex INT NOT NULL,
        TrainingDate DATE NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        Focus NVARCHAR(120) NOT NULL,
        IsRestDay BIT NOT NULL CONSTRAINT DF_TrainingDays_Rest DEFAULT (0),
        EstimatedMinutes INT NOT NULL CONSTRAINT DF_TrainingDays_Minutes DEFAULT (0),
        Participants INT NOT NULL CONSTRAINT DF_TrainingDays_Participants DEFAULT (1),
        CONSTRAINT FK_TrainingDays_Trainings FOREIGN KEY (TrainingId) REFERENCES dbo.Trainings(TrainingId) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX UX_TrainingDays_Training_Day ON dbo.TrainingDays(TrainingId, DayIndex);
    CREATE INDEX IX_TrainingDays_Date ON dbo.TrainingDays(TrainingDate);
    PRINT N'Creada tabla dbo.TrainingDays';
END
GO

-- Bloques de cada día ------------------------------------------------------------
IF OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainingBlocks (
        BlockId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingBlocks PRIMARY KEY,
        TrainingDayId INT NOT NULL,
        BlockOrder INT NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        BlockType NVARCHAR(30) NOT NULL,
        Rounds INT NOT NULL CONSTRAINT DF_TrainingBlocks_Rounds DEFAULT (1),
        RestSeconds INT NOT NULL CONSTRAINT DF_TrainingBlocks_Rest DEFAULT (0),
        Notes NVARCHAR(400) NULL,
        CONSTRAINT FK_TrainingBlocks_Days FOREIGN KEY (TrainingDayId) REFERENCES dbo.TrainingDays(TrainingDayId) ON DELETE CASCADE
    );
    CREATE INDEX IX_TrainingBlocks_Day ON dbo.TrainingBlocks(TrainingDayId);
    PRINT N'Creada tabla dbo.TrainingBlocks';
END
GO

-- Ejercicios de cada bloque -------------------------------------------------------
IF OBJECT_ID(N'dbo.TrainingExercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainingExercises (
        TrainingExerciseId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TrainingExercises PRIMARY KEY,
        BlockId INT NOT NULL,
        ExerciseOrder INT NOT NULL,
        ExerciseId INT NULL,
        Name NVARCHAR(120) NOT NULL,
        MetricType NVARCHAR(10) NOT NULL,
        Sets INT NOT NULL CONSTRAINT DF_TrainingExercises_Sets DEFAULT (1),
        Reps INT NULL,
        Seconds INT NULL,
        RestSeconds INT NOT NULL CONSTRAINT DF_TrainingExercises_Rest DEFAULT (0),
        Instructions NVARCHAR(1000) NULL,
        EquipmentText NVARCHAR(240) NULL,
        CONSTRAINT FK_TrainingExercises_Blocks FOREIGN KEY (BlockId) REFERENCES dbo.TrainingBlocks(BlockId) ON DELETE CASCADE,
        CONSTRAINT FK_TrainingExercises_Catalog FOREIGN KEY (ExerciseId) REFERENCES dbo.Exercises(ExerciseId)
    );
    CREATE INDEX IX_TrainingExercises_Block ON dbo.TrainingExercises(BlockId);
    PRINT N'Creada tabla dbo.TrainingExercises';
END
GO

-- Sesiones completadas -------------------------------------------------------------
IF OBJECT_ID(N'dbo.WorkoutSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WorkoutSessions (
        SessionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WorkoutSessions PRIMARY KEY,
        TrainingDayId INT NOT NULL,
        StartedAt DATETIME2 NOT NULL,
        CompletedAt DATETIME2 NOT NULL,
        DurationSeconds INT NOT NULL,
        TotalSets INT NOT NULL,
        ExercisesCompleted INT NOT NULL,
        Participants INT NOT NULL CONSTRAINT DF_WorkoutSessions_Participants DEFAULT (1),
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_WorkoutSessions_Status DEFAULT (N'Completed'),
        CONSTRAINT FK_WorkoutSessions_Days FOREIGN KEY (TrainingDayId) REFERENCES dbo.TrainingDays(TrainingDayId) ON DELETE CASCADE
    );
    CREATE INDEX IX_WorkoutSessions_Day ON dbo.WorkoutSessions(TrainingDayId);
    CREATE INDEX IX_WorkoutSessions_Completed ON dbo.WorkoutSessions(CompletedAt);
    PRINT N'Creada tabla dbo.WorkoutSessions';
END
GO

-- Columnas añadidas en versiones posteriores a la primera ---------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'Participants') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD Participants INT NOT NULL CONSTRAINT DF_TrainingDays_Participants DEFAULT (1);
    PRINT N'Añadida columna TrainingDays.Participants';
END
GO

IF COL_LENGTH(N'dbo.WorkoutSessions', N'Participants') IS NULL
BEGIN
    ALTER TABLE dbo.WorkoutSessions ADD Participants INT NOT NULL CONSTRAINT DF_WorkoutSessions_Participants DEFAULT (1);
    PRINT N'Añadida columna WorkoutSessions.Participants';
END
GO

IF COL_LENGTH(N'dbo.Trainings', N'TrainingDays') IS NULL
BEGIN
    ALTER TABLE dbo.Trainings ADD TrainingDays INT NOT NULL CONSTRAINT DF_Trainings_TrainingDays DEFAULT (0);
    PRINT N'Añadida columna Trainings.TrainingDays';
END
GO

IF COL_LENGTH(N'dbo.Trainings', N'BoxingDays') IS NULL
BEGIN
    ALTER TABLE dbo.Trainings ADD BoxingDays INT NOT NULL CONSTRAINT DF_Trainings_BoxingDays DEFAULT (0);
    PRINT N'Añadida columna Trainings.BoxingDays';
END
GO

IF COL_LENGTH(N'dbo.Trainings', N'TargetMinutes') IS NULL
BEGIN
    ALTER TABLE dbo.Trainings ADD TargetMinutes INT NOT NULL CONSTRAINT DF_Trainings_TargetMinutes DEFAULT (0);
    PRINT N'Añadida columna Trainings.TargetMinutes';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Trainings', N'U') IS NULL
   OR OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
   OR OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL
   OR OBJECT_ID(N'dbo.TrainingExercises', N'U') IS NULL
   OR OBJECT_ID(N'dbo.WorkoutSessions', N'U') IS NULL
   OR COL_LENGTH(N'dbo.Trainings', N'TargetMinutes') IS NULL
   OR COL_LENGTH(N'dbo.TrainingDays', N'Participants') IS NULL
   OR COL_LENGTH(N'dbo.WorkoutSessions', N'Participants') IS NULL
BEGIN
    RAISERROR(N'001 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'001')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'001', N'Esquema base');
    PRINT N'001 aplicado correctamente.';
END
ELSE
    PRINT N'001 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 002_usuarios_y_planes_por_usuario.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 002 · Usuarios y planes por usuario
   -----------------------------------------------------------------------------
   Requiere: 001.
   Cambios:
     · Nueva tabla dbo.Users (email, hash de contraseña, datos básicos del perfil,
       preferencia de compartir progreso y control de intentos de login).
     · Nueva columna dbo.Trainings.UserId (NULL) con FK a dbo.Users.
     · El índice único UX_Trainings_WeekStart (una semana por base de datos) se
       sustituye por UX_Trainings_User_WeekStart (una semana por usuario).

   Datos existentes:
     · Los planes que ya existen quedan con UserId = NULL. La aplicación se los
       asigna automáticamente al PRIMER usuario que se registre.
     · Si en producción ya hay usuarios, o prefieres asignarlos a alguien concreto,
       usa el bloque opcional del final (comentado).

   · Idempotente: se puede ejecutar varias veces sin efectos secundarios.
   · Ejecutar conectado a la base de datos de FORJA (nunca a master).
   ============================================================================= */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Protección: no ejecutar nunca en una base de datos del sistema (master, model, msdb, tempdb).
DECLARE @CurrentDb SYSNAME = DB_NAME();
IF DB_ID() <= 4
BEGIN
    RAISERROR(N'Selecciona la base de datos de FORJA antes de ejecutar este script (ahora estás en %s).', 16, 1, @CurrentDb);
    SET NOEXEC ON;
END
GO

PRINT N'== 002 · Usuarios y planes por usuario ==';
GO

IF OBJECT_ID(N'dbo.Trainings', N'U') IS NULL
BEGIN
    RAISERROR(N'002 · Falta la tabla dbo.Trainings: ejecuta antes el script 001.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios --------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Email NVARCHAR(256) NOT NULL,
        PasswordHash NVARCHAR(200) NOT NULL,
        DisplayName NVARCHAR(80) NOT NULL CONSTRAINT DF_Users_DisplayName DEFAULT (N''),
        BirthDate DATE NULL,
        Sex NVARCHAR(20) NULL,
        HeightCm INT NULL,
        WeightKg DECIMAL(5,1) NULL,
        FitnessLevel NVARCHAR(20) NULL,
        Goal NVARCHAR(40) NULL,
        ShareProgress BIT NOT NULL CONSTRAINT DF_Users_ShareProgress DEFAULT (1),
        ProfileCompletedAt DATETIME2 NULL,
        FailedLoginCount INT NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT (0),
        LockoutUntil DATETIME2 NULL,
        LastLoginAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME())
    );
    CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email);
    PRINT N'Creada tabla dbo.Users';
END
GO

-- Propietario de cada plan --------------------------------------------------------------
IF COL_LENGTH(N'dbo.Trainings', N'UserId') IS NULL
BEGIN
    ALTER TABLE dbo.Trainings ADD UserId INT NULL CONSTRAINT FK_Trainings_Users REFERENCES dbo.Users(UserId);
    PRINT N'Añadida columna Trainings.UserId';
END
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
BEGIN
    DROP INDEX UX_Trainings_WeekStart ON dbo.Trainings;
    PRINT N'Eliminado índice UX_Trainings_WeekStart';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_User_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
BEGIN
    CREATE UNIQUE INDEX UX_Trainings_User_WeekStart ON dbo.Trainings(UserId, WeekStart);
    PRINT N'Creado índice UX_Trainings_User_WeekStart';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR COL_LENGTH(N'dbo.Trainings', N'UserId') IS NULL
   OR OBJECT_ID(N'dbo.FK_Trainings_Users', N'F') IS NULL
   OR EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_User_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
BEGIN
    RAISERROR(N'002 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'002')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'002', N'Usuarios y planes por usuario');
    PRINT N'002 aplicado correctamente.';
END
ELSE
    PRINT N'002 ya estaba aplicado.';
GO

DECLARE @orphans INT = (SELECT COUNT(*) FROM dbo.Trainings WHERE UserId IS NULL);
IF @orphans > 0
    PRINT N'Aviso: hay ' + CAST(@orphans AS NVARCHAR(10)) + N' plan(es) sin usuario. Se asignarán al primer usuario que se registre (o usa el bloque opcional).';
GO

/* ---- OPCIONAL: asignar los planes sin usuario a una cuenta concreta ----------------
   Descomenta, pon el email de la cuenta (ya registrada) y ejecuta solo este bloque.

DECLARE @Email NVARCHAR(256) = N'tu-email@ejemplo.com';
DECLARE @UserId INT = (SELECT UserId FROM dbo.Users WHERE Email = LOWER(LTRIM(RTRIM(@Email))));
IF @UserId IS NULL
    RAISERROR(N'No existe ningún usuario con ese email.', 16, 1);
ELSE
BEGIN
    UPDATE dbo.Trainings SET UserId = @UserId WHERE UserId IS NULL;
    PRINT CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' plan(es) asignados.';
END
------------------------------------------------------------------------------------- */

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 003_administracion_material_y_catalogo.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 003 · Administración, material y catálogo editable
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 y 002.
   Cambios:
     · dbo.Users.IsAdmin (BIT, por defecto 0): rol de administrador. Se activa a
       mano en la base de datos (ver el bloque opcional del final). Después, un
       administrador puede nombrar a otros desde la propia aplicación.
     · dbo.Users.IsDisabled (BIT, por defecto 0): cuenta desactivada por un
       administrador (no puede iniciar sesión; sus datos se conservan).
     · Nueva tabla dbo.Equipment: tipos de material gestionables. Cada uno tiene
       un bit (Mask) que usan Exercises.EquipmentMask y Trainings.EquipmentMask.
       Se cargan los cinco tipos iniciales (mancuernas, banca, cajón, comba, barra)
       con los mismos bits que ya usaban los ejercicios y planes existentes.
     · dbo.Exercises.SeedKey (NVARCHAR(120) NULL): nombre original de los ejercicios
       del catálogo inicial, para reconocerlos aunque un admin los renombre.
     · dbo.Exercises.UpdatedAt (DATETIME2 NULL): fecha de la última edición de un
       admin. La aplicación ya no sobrescribe los ejercicios editados al arrancar.

   Datos existentes: no se modifican. SeedKey lo rellena la aplicación al arrancar.

   · Idempotente: se puede ejecutar varias veces sin efectos secundarios.
   · Ejecutar conectado a la base de datos de FORJA (nunca a master).
   ============================================================================= */

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Protección: no ejecutar nunca en una base de datos del sistema (master, model, msdb, tempdb).
DECLARE @CurrentDb SYSNAME = DB_NAME();
IF DB_ID() <= 4
BEGIN
    RAISERROR(N'Selecciona la base de datos de FORJA antes de ejecutar este script (ahora estás en %s).', 16, 1, @CurrentDb);
    SET NOEXEC ON;
END
GO

PRINT N'== 003 · Administración, material y catálogo editable ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
BEGIN
    RAISERROR(N'003 · Faltan las tablas dbo.Users o dbo.Exercises: ejecuta antes los scripts 001 y 002.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios: rol de administrador y cuentas desactivadas --------------------------------
IF COL_LENGTH(N'dbo.Users', N'IsAdmin') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD IsAdmin BIT NOT NULL CONSTRAINT DF_Users_IsAdmin DEFAULT (0);
    PRINT N'Añadida columna Users.IsAdmin';
END
GO

IF COL_LENGTH(N'dbo.Users', N'IsDisabled') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD IsDisabled BIT NOT NULL CONSTRAINT DF_Users_IsDisabled DEFAULT (0);
    PRINT N'Añadida columna Users.IsDisabled';
END
GO

-- Material ------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Equipment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Equipment (
        EquipmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Equipment PRIMARY KEY,
        Name NVARCHAR(60) NOT NULL,
        Description NVARCHAR(200) NULL,
        Mask INT NOT NULL,
        SortOrder INT NOT NULL CONSTRAINT DF_Equipment_SortOrder DEFAULT (0),
        IsActive BIT NOT NULL CONSTRAINT DF_Equipment_IsActive DEFAULT (1),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Equipment_CreatedAt DEFAULT (SYSDATETIME())
    );
    CREATE UNIQUE INDEX UX_Equipment_Mask ON dbo.Equipment(Mask);
    CREATE UNIQUE INDEX UX_Equipment_Name ON dbo.Equipment(Name);
    PRINT N'Creada tabla dbo.Equipment';
END
GO

-- Material inicial (mismos bits que ya usan ejercicios y planes). No toca filas existentes.
INSERT INTO dbo.Equipment (Name, Description, Mask, SortOrder, IsActive)
SELECT v.Name, v.Description, v.Mask, v.SortOrder, 1
FROM (VALUES
    (N'Mancuernas',        N'Goblet, zancadas, remo, press y trabajo metabólico.',   1, 10),
    (N'Banca',             N'Press, aperturas, fondos, step y apoyo para búlgaras.', 2, 20),
    (N'Cajón pliométrico', N'Saltos, step-ups, flexiones declinadas y potencia.',    4, 30),
    (N'Comba',             N'Calentamiento, dobles, ritmo y trabajo de boxeo.',      8, 40),
    (N'Barra',             N'Fuerza, remo, press, peso muerto y potencia.',          16, 50)
) AS v(Name, Description, Mask, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Equipment e WHERE e.Mask = v.Mask)
  AND NOT EXISTS (SELECT 1 FROM dbo.Equipment e WHERE e.Name = v.Name);
IF @@ROWCOUNT > 0 PRINT N'Cargado el material inicial';
GO

-- Catálogo de ejercicios editable --------------------------------------------------------
IF COL_LENGTH(N'dbo.Exercises', N'SeedKey') IS NULL
BEGIN
    ALTER TABLE dbo.Exercises ADD SeedKey NVARCHAR(120) NULL;
    PRINT N'Añadida columna Exercises.SeedKey';
END
GO

IF COL_LENGTH(N'dbo.Exercises', N'UpdatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Exercises ADD UpdatedAt DATETIME2 NULL;
    PRINT N'Añadida columna Exercises.UpdatedAt';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'IsAdmin') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'IsDisabled') IS NULL
   OR OBJECT_ID(N'dbo.Equipment', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Equipment_Mask' AND object_id = OBJECT_ID(N'dbo.Equipment'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Equipment_Name' AND object_id = OBJECT_ID(N'dbo.Equipment'))
   OR (SELECT COUNT(*) FROM dbo.Equipment WHERE Mask IN (1, 2, 4, 8, 16)) < 5
   OR COL_LENGTH(N'dbo.Exercises', N'SeedKey') IS NULL
   OR COL_LENGTH(N'dbo.Exercises', N'UpdatedAt') IS NULL
BEGIN
    RAISERROR(N'003 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'003')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'003', N'Administración, material y catálogo editable');
    PRINT N'003 aplicado correctamente.';
END
ELSE
    PRINT N'003 ya estaba aplicado.';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE IsAdmin = 1)
    PRINT N'Aviso: todavía no hay ningún administrador. Usa el bloque opcional de abajo para nombrar el primero.';
GO

/* ---- OPCIONAL: nombrar administrador a una cuenta (ya registrada) -----------------
   Descomenta, pon el email de la cuenta y ejecuta solo este bloque.
   Para quitar el permiso, cambia IsAdmin = 1 por IsAdmin = 0.

DECLARE @Email NVARCHAR(256) = N'tu-email@ejemplo.com';
UPDATE dbo.Users SET IsAdmin = 1 WHERE Email = LOWER(LTRIM(RTRIM(@Email)));
IF @@ROWCOUNT = 0
    RAISERROR(N'No existe ningún usuario con ese email.', 16, 1);
ELSE
    PRINT N'Hecho. El usuario verá el menú Admin la próxima vez que cargue una página.';
------------------------------------------------------------------------------------- */

SET NOEXEC OFF;
GO

PRINT N'== Script completo terminado. Versiones aplicadas: ==';
GO
IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NOT NULL SELECT Version, Description, AppliedAt, AppliedBy FROM dbo.SchemaVersions ORDER BY Version;
GO

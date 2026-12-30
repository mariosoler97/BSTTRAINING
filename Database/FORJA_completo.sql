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
     · 004_novedades_por_usuario.sql
     · 005_valoracion_de_sesiones.sql
     · 006_video_de_ejercicios.sql
     · 007_retos_del_club.sql
     · 008_avisos_del_club.sql
     · 009_contrasena_temporal.sql
     · 010_eventos_del_club.sql
     · 011_registro_de_errores.sql
     · 012_entrenamientos_del_club.sql
     · 013_suspender_entrenamientos.sql
     · 014_sesiones_surf.sql
     · 015_token_api.sql
     · 016_descanso_entrenos_club.sql
     · 017_spot_surf.sql
     · 018_condiciones_surf.sql
     · 019_food_trucker.sql
     · 020_ejercicios_eliminados.sql
     · 021_descanso_entre_bloques.sql
     · 022_food_cheat_days.sql
     · 023_food_fiber_sugar_salt.sql
     · 024_food_weights.sql
     · 025_food_catalog_syncs.sql
     · 026_bloques_favoritos.sql
     · 027_material_de_bloque.sql
     · 028_entrenar_en_pareja.sql
     · 029_tiempo_antes_del_primer_bloque.sql
     · 030_saco_de_boxeo.sql
     · 031_material_de_un_dia.sql
     · 032_dias_favoritos.sql
     · 033_energia_de_las_olas.sql
     · 034_tiempo_limite.sql
     · 035_planes_por_defecto.sql
     · 036_mensaje_de_la_pausa.sql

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

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 004_novedades_por_usuario.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 004 · Novedades por usuario
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001, 002 y 003.
   Cambios:
     · dbo.Users.LastSeenVersion (NVARCHAR(40) NULL): última versión de la app
       cuyas novedades ha visto el usuario. Al entrar, la aplicación le muestra las
       novedades de las versiones posteriores y actualiza este valor.

   Datos existentes: no se modifican. Los usuarios que ya existen quedan con NULL y
   verán las novedades más recientes la próxima vez que entren.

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

PRINT N'== 004 · Novedades por usuario ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'004 · Falta la tabla dbo.Users: ejecuta antes los scripts 001, 002 y 003.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios: última versión de novedades vista -------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'LastSeenVersion') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD LastSeenVersion NVARCHAR(40) NULL;
    PRINT N'Añadida columna Users.LastSeenVersion';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'LastSeenVersion') IS NULL
BEGIN
    RAISERROR(N'004 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'004')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'004', N'Novedades por usuario');
    PRINT N'004 aplicado correctamente.';
END
ELSE
    PRINT N'004 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 005_valoracion_de_sesiones.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 005 · Valoración de las sesiones
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 004.
   Cambios:
     · dbo.WorkoutSessions.Effort (TINYINT NULL): esfuerzo percibido de la sesión,
       del 1 (muy suave) al 10 (al máximo). Restricción CK_WorkoutSessions_Effort.
     · dbo.WorkoutSessions.Notes (NVARCHAR(300) NULL): nota libre del usuario.
     Se rellenan al terminar un entrenamiento y la app los usa para ajustar la
     semana siguiente.

   Datos existentes: no se modifican (las sesiones anteriores quedan sin valorar).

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

PRINT N'== 005 · Valoración de las sesiones ==';
GO

IF OBJECT_ID(N'dbo.WorkoutSessions', N'U') IS NULL
BEGIN
    RAISERROR(N'005 · Falta la tabla dbo.WorkoutSessions: ejecuta antes los scripts 001 a 004.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Sesiones: esfuerzo percibido y nota ---------------------------------------------------
IF COL_LENGTH(N'dbo.WorkoutSessions', N'Effort') IS NULL
BEGIN
    ALTER TABLE dbo.WorkoutSessions ADD Effort TINYINT NULL CONSTRAINT CK_WorkoutSessions_Effort CHECK (Effort IS NULL OR Effort BETWEEN 1 AND 10);
    PRINT N'Añadida columna WorkoutSessions.Effort';
END
GO

IF COL_LENGTH(N'dbo.WorkoutSessions', N'Notes') IS NULL
BEGIN
    ALTER TABLE dbo.WorkoutSessions ADD Notes NVARCHAR(300) NULL;
    PRINT N'Añadida columna WorkoutSessions.Notes';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.WorkoutSessions', N'Effort') IS NULL
   OR COL_LENGTH(N'dbo.WorkoutSessions', N'Notes') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_WorkoutSessions_Effort')
BEGIN
    RAISERROR(N'005 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'005')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'005', N'Valoración de las sesiones');
    PRINT N'005 aplicado correctamente.';
END
ELSE
    PRINT N'005 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 006_video_de_ejercicios.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 006 · Vídeo o imagen de los ejercicios
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 005.
   Cambios:
     · dbo.Exercises.MediaUrl (NVARCHAR(400) NULL): enlace https a un vídeo
       (YouTube, Instagram…) o a una imagen/GIF de demostración del ejercicio.
       Lo pone un administrador desde la aplicación.

   Datos existentes: no se modifican (ningún ejercicio tiene vídeo al principio).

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

PRINT N'== 006 · Vídeo o imagen de los ejercicios ==';
GO

IF OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
BEGIN
    RAISERROR(N'006 · Falta la tabla dbo.Exercises: ejecuta antes los scripts 001 a 005.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Ejercicios: vídeo o imagen de demostración ------------------------------------------
IF COL_LENGTH(N'dbo.Exercises', N'MediaUrl') IS NULL
BEGIN
    ALTER TABLE dbo.Exercises ADD MediaUrl NVARCHAR(400) NULL;
    PRINT N'Añadida columna Exercises.MediaUrl';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Exercises', N'MediaUrl') IS NULL
BEGIN
    RAISERROR(N'006 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'006')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'006', N'Vídeo o imagen de los ejercicios');
    PRINT N'006 aplicado correctamente.';
END
ELSE
    PRINT N'006 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 007_retos_del_club.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 007 · Retos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 006.
   Cambios:
     · Nueva tabla dbo.Challenges: retos del club que crea un administrador.
       Metric indica qué se cuenta (sessions = sesiones, minutes = minutos,
       activedays = días activos por persona) y Target el objetivo común entre
       StartDate y EndDate (incluidas). El progreso se calcula a partir de
       dbo.WorkoutSessions; no se guarda.

   Datos existentes: no se modifican (no hay retos al principio).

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

PRINT N'== 007 · Retos del club ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'007 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 006.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Retos del club ------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Challenges', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Challenges (
        ChallengeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Challenges PRIMARY KEY,
        Title NVARCHAR(100) NOT NULL,
        Description NVARCHAR(300) NULL,
        Metric NVARCHAR(20) NOT NULL CONSTRAINT CK_Challenges_Metric CHECK (Metric IN (N'sessions', N'minutes', N'activedays')),
        Target INT NOT NULL CONSTRAINT CK_Challenges_Target CHECK (Target > 0),
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Challenges_IsActive DEFAULT (1),
        CreatedBy INT NULL CONSTRAINT FK_Challenges_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Challenges_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_Challenges_Dates CHECK (EndDate >= StartDate)
    );
    CREATE INDEX IX_Challenges_Dates ON dbo.Challenges(StartDate, EndDate);
    PRINT N'Creada tabla Challenges';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Challenges', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Challenges_Dates' AND object_id = OBJECT_ID(N'dbo.Challenges'))
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Challenges_Users')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Challenges_Dates')
BEGIN
    RAISERROR(N'007 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'007')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'007', N'Retos del club');
    PRINT N'007 aplicado correctamente.';
END
ELSE
    PRINT N'007 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 008_avisos_del_club.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 008 · Avisos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 007.
   Cambios:
     · Nueva tabla dbo.Announcements: avisos que publica un administrador
       («quedada el sábado»). Se ven entre StartsAt y EndsAt (si tiene).
     · Nueva tabla dbo.AnnouncementReads: qué usuario ha visto cada aviso, para
       mostrárselo una sola vez en la ventana de novedades al entrar.
       Se borran solas si se borra el aviso o el usuario (ON DELETE CASCADE).

   Datos existentes: no se modifican (no hay avisos al principio).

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

PRINT N'== 008 · Avisos del club ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'008 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 007.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Avisos del club ----------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Announcements (
        AnnouncementId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Announcements PRIMARY KEY,
        Title NVARCHAR(120) NOT NULL,
        Body NVARCHAR(1000) NOT NULL,
        StartsAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_StartsAt DEFAULT (SYSDATETIME()),
        EndsAt DATETIME2 NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Announcements_IsActive DEFAULT (1),
        CreatedBy INT NULL CONSTRAINT FK_Announcements_Users REFERENCES dbo.Users(UserId),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_Announcements_Dates CHECK (EndsAt IS NULL OR EndsAt > StartsAt)
    );
    CREATE INDEX IX_Announcements_Active ON dbo.Announcements(IsActive, StartsAt);
    PRINT N'Creada tabla Announcements';
END
GO

-- Quién ha visto cada aviso -------------------------------------------------------------
IF OBJECT_ID(N'dbo.AnnouncementReads', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnnouncementReads (
        AnnouncementId INT NOT NULL CONSTRAINT FK_AnnouncementReads_Announcements REFERENCES dbo.Announcements(AnnouncementId) ON DELETE CASCADE,
        UserId INT NOT NULL CONSTRAINT FK_AnnouncementReads_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        ReadAt DATETIME2 NOT NULL CONSTRAINT DF_AnnouncementReads_ReadAt DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_AnnouncementReads PRIMARY KEY (AnnouncementId, UserId)
    );
    PRINT N'Creada tabla AnnouncementReads';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL
   OR OBJECT_ID(N'dbo.AnnouncementReads', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Announcements_Active' AND object_id = OBJECT_ID(N'dbo.Announcements'))
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnnouncementReads_Users')
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnnouncementReads_Announcements')
BEGIN
    RAISERROR(N'008 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'008')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'008', N'Avisos del club');
    PRINT N'008 aplicado correctamente.';
END
ELSE
    PRINT N'008 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 009_contrasena_temporal.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 009 · Cambio obligatorio de la contraseña temporal
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 008.
   Cambios:
     · dbo.Users.MustChangePassword (BIT, por defecto 0): se pone a 1 cuando un
       administrador genera una contraseña temporal. Al entrar, el usuario tiene
       que cambiarla por una suya antes de usar la aplicación.

   Datos existentes: no se modifican (nadie tiene que cambiar la contraseña).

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

PRINT N'== 009 · Cambio obligatorio de la contraseña temporal ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'009 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 008.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios: cambio obligatorio de la contraseña temporal --------------------------------
IF COL_LENGTH(N'dbo.Users', N'MustChangePassword') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD MustChangePassword BIT NOT NULL CONSTRAINT DF_Users_MustChangePassword DEFAULT (0);
    PRINT N'Añadida columna Users.MustChangePassword';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'MustChangePassword') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Users_MustChangePassword')
BEGIN
    RAISERROR(N'009 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'009')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'009', N'Cambio obligatorio de la contraseña temporal');
    PRINT N'009 aplicado correctamente.';
END
ELSE
    PRINT N'009 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 010_eventos_del_club.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 010 · Eventos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 009.
   Cambios:
     · Nueva tabla dbo.ClubEvents: eventos del club en el calendario de todos
       (p. ej. «local reservado»), entre StartDate y EndDate (incluidas).
       VenueReserved indica que no se puede entrenar en el local; al crear una
       semana se avisa al usuario. NotifyOn es el día en que se avisa a todos: la
       aplicación crea un aviso del club (dbo.Announcements) y guarda su
       AnnouncementId para mantenerlo sincronizado.

   Datos existentes: no se modifican (no hay eventos al principio).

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

PRINT N'== 010 · Eventos del club ==';
GO

IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL
BEGIN
    RAISERROR(N'010 · Falta la tabla dbo.Announcements: ejecuta antes los scripts 001 a 009.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Eventos del club -----------------------------------------------------------------------
IF OBJECT_ID(N'dbo.ClubEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClubEvents (
        EventId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClubEvents PRIMARY KEY,
        Title NVARCHAR(120) NOT NULL,
        Description NVARCHAR(500) NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        VenueReserved BIT NOT NULL CONSTRAINT DF_ClubEvents_VenueReserved DEFAULT (1),
        NotifyOn DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_ClubEvents_IsActive DEFAULT (1),
        AnnouncementId INT NULL CONSTRAINT FK_ClubEvents_Announcements REFERENCES dbo.Announcements(AnnouncementId),
        CreatedBy INT NULL CONSTRAINT FK_ClubEvents_Users REFERENCES dbo.Users(UserId),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ClubEvents_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_ClubEvents_Dates CHECK (EndDate >= StartDate)
    );
    CREATE INDEX IX_ClubEvents_Dates ON dbo.ClubEvents(StartDate, EndDate);
    PRINT N'Creada tabla ClubEvents';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.ClubEvents', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ClubEvents_Dates' AND object_id = OBJECT_ID(N'dbo.ClubEvents'))
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ClubEvents_Announcements')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ClubEvents_Dates')
BEGIN
    RAISERROR(N'010 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'010')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'010', N'Eventos del club');
    PRINT N'010 aplicado correctamente.';
END
ELSE
    PRINT N'010 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 011_registro_de_errores.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 011 · Registro de errores
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 010.
   Cambios:
     · Nueva tabla dbo.ErrorLog: errores no controlados de la aplicación (URL sin
       parámetros, método, código, tipo, mensaje y detalle técnico, y el usuario si
       había sesión). Se ven en Administración → Errores y la aplicación borra los
       de más de 90 días al arrancar. No guarda formularios, cookies ni IP.

   Datos existentes: no se modifican.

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

PRINT N'== 011 · Registro de errores ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'011 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 010.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Registro de errores ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.ErrorLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ErrorLog (
        ErrorId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ErrorLog PRIMARY KEY,
        OccurredAt DATETIME2 NOT NULL CONSTRAINT DF_ErrorLog_OccurredAt DEFAULT (SYSDATETIME()),
        Url NVARCHAR(500) NULL,
        HttpMethod NVARCHAR(10) NULL,
        StatusCode INT NOT NULL CONSTRAINT DF_ErrorLog_StatusCode DEFAULT (500),
        ExceptionType NVARCHAR(200) NULL,
        Message NVARCHAR(1000) NULL,
        Details NVARCHAR(MAX) NULL,
        UserId INT NULL
    );
    CREATE INDEX IX_ErrorLog_OccurredAt ON dbo.ErrorLog(OccurredAt);
    PRINT N'Creada tabla ErrorLog';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.ErrorLog', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ErrorLog_OccurredAt' AND object_id = OBJECT_ID(N'dbo.ErrorLog'))
BEGIN
    RAISERROR(N'011 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'011')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'011', N'Registro de errores');
    PRINT N'011 aplicado correctamente.';
END
ELSE
    PRINT N'011 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 012_entrenamientos_del_club.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 012 · Entrenamientos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 011.
   Cambios:
     · Nueva tabla dbo.ClubWorkouts: entrenamiento que propone el club para un día
       (WorkoutDate), con nombre, descripción y series por ejercicio.
     · Nueva tabla dbo.ClubWorkoutExercises: sus ejercicios del catálogo, en orden.
     · dbo.TrainingDays.ClubWorkoutId (INT NULL): cuando un usuario acepta el
       entrenamiento, se copia como un día más de su plan con este enlace.
       Índice IX_TrainingDays_ClubWorkout.

   Datos existentes: no se modifican (los días actuales quedan con ClubWorkoutId NULL).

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

PRINT N'== 012 · Entrenamientos del club ==';
GO

IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
BEGIN
    RAISERROR(N'012 · Falta la tabla dbo.TrainingDays: ejecuta antes los scripts 001 a 011.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Entrenamientos del club ------------------------------------------------------------------
IF OBJECT_ID(N'dbo.ClubWorkouts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClubWorkouts (
        ClubWorkoutId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClubWorkouts PRIMARY KEY,
        WorkoutDate DATE NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        Description NVARCHAR(500) NULL,
        Sets INT NOT NULL CONSTRAINT DF_ClubWorkouts_Sets DEFAULT (3) CONSTRAINT CK_ClubWorkouts_Sets CHECK (Sets BETWEEN 1 AND 6),
        IsActive BIT NOT NULL CONSTRAINT DF_ClubWorkouts_IsActive DEFAULT (1),
        CreatedBy INT NULL CONSTRAINT FK_ClubWorkouts_Users REFERENCES dbo.Users(UserId),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ClubWorkouts_CreatedAt DEFAULT (SYSDATETIME())
    );
    CREATE INDEX IX_ClubWorkouts_Date ON dbo.ClubWorkouts(WorkoutDate);
    PRINT N'Creada tabla ClubWorkouts';
END
GO

IF OBJECT_ID(N'dbo.ClubWorkoutExercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClubWorkoutExercises (
        ClubWorkoutId INT NOT NULL CONSTRAINT FK_ClubWorkoutExercises_ClubWorkouts REFERENCES dbo.ClubWorkouts(ClubWorkoutId) ON DELETE CASCADE,
        ExerciseId INT NOT NULL CONSTRAINT FK_ClubWorkoutExercises_Exercises REFERENCES dbo.Exercises(ExerciseId),
        SortOrder INT NOT NULL CONSTRAINT DF_ClubWorkoutExercises_SortOrder DEFAULT (0),
        CONSTRAINT PK_ClubWorkoutExercises PRIMARY KEY (ClubWorkoutId, ExerciseId)
    );
    PRINT N'Creada tabla ClubWorkoutExercises';
END
GO

-- Días del plan copiados de un entrenamiento del club ---------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'ClubWorkoutId') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD ClubWorkoutId INT NULL CONSTRAINT FK_TrainingDays_ClubWorkouts REFERENCES dbo.ClubWorkouts(ClubWorkoutId);
    PRINT N'Añadida columna TrainingDays.ClubWorkoutId';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TrainingDays_ClubWorkout' AND object_id = OBJECT_ID(N'dbo.TrainingDays'))
BEGIN
    CREATE INDEX IX_TrainingDays_ClubWorkout ON dbo.TrainingDays(ClubWorkoutId);
    PRINT N'Creado índice IX_TrainingDays_ClubWorkout';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.ClubWorkouts', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ClubWorkoutExercises', N'U') IS NULL
   OR COL_LENGTH(N'dbo.TrainingDays', N'ClubWorkoutId') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TrainingDays_ClubWorkouts')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TrainingDays_ClubWorkout' AND object_id = OBJECT_ID(N'dbo.TrainingDays'))
BEGIN
    RAISERROR(N'012 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'012')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'012', N'Entrenamientos del club');
    PRINT N'012 aplicado correctamente.';
END
ELSE
    PRINT N'012 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 013_suspender_entrenamientos.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 013 · Suspender entrenamientos
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 012.
   Cambios:
     · dbo.TrainingDays.IsSuspended (BIT NOT NULL, por defecto 0): el usuario
       suspende un entrenamiento de su plan; se sigue viendo, marcado como
       «Suspendido», y no cuenta como pendiente. Constraint DF_TrainingDays_Suspended.

   Datos existentes: no se modifican (todos los días quedan con IsSuspended = 0).
   Mover un entrenamiento de día solo cambia TrainingDays.TrainingDate (ya existe).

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

PRINT N'== 013 · Suspender entrenamientos ==';
GO

IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
BEGIN
    RAISERROR(N'013 · Falta la tabla dbo.TrainingDays: ejecuta antes los scripts 001 a 012.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Entrenamientos suspendidos ----------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'IsSuspended') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD IsSuspended BIT NOT NULL CONSTRAINT DF_TrainingDays_Suspended DEFAULT (0);
    PRINT N'Añadida columna TrainingDays.IsSuspended';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'IsSuspended') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_TrainingDays_Suspended' AND parent_object_id = OBJECT_ID(N'dbo.TrainingDays'))
BEGIN
    RAISERROR(N'013 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'013')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'013', N'Suspender entrenamientos');
    PRINT N'013 aplicado correctamente.';
END
ELSE
    PRINT N'013 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 014_sesiones_surf.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 014 · Sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 013.
   Cambios:
     · Nueva tabla dbo.SurfSessions: sesiones de surf que apunta cada usuario
       (fecha, duración en minutos, intensidad 1-3, spot y nota). Las calorías
       no se guardan: la aplicación las calcula con el peso actual del usuario.
       Constraints PK_SurfSessions, FK_SurfSessions_Users (ON DELETE CASCADE),
       CK_SurfSessions_Duration (5-600), CK_SurfSessions_Intensity (1-3),
       DF_SurfSessions_Intensity, DF_SurfSessions_Created; índice
       IX_SurfSessions_User_Date (UserId, SessionDate).

   Datos existentes: no se modifican.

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

PRINT N'== 014 · Sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'014 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 013.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Sesiones de surf ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurfSessions (
        SurfSessionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SurfSessions PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_SurfSessions_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        SessionDate DATE NOT NULL,
        DurationMinutes INT NOT NULL CONSTRAINT CK_SurfSessions_Duration CHECK (DurationMinutes BETWEEN 5 AND 600),
        Intensity TINYINT NOT NULL CONSTRAINT DF_SurfSessions_Intensity DEFAULT (2) CONSTRAINT CK_SurfSessions_Intensity CHECK (Intensity BETWEEN 1 AND 3),
        Spot NVARCHAR(80) NULL,
        Notes NVARCHAR(300) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_SurfSessions_Created DEFAULT (SYSDATETIME())
    );
    PRINT N'Creada tabla dbo.SurfSessions';
END
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurfSessions_User_Date' AND object_id = OBJECT_ID(N'dbo.SurfSessions'))
BEGIN
    CREATE INDEX IX_SurfSessions_User_Date ON dbo.SurfSessions(UserId, SessionDate);
    PRINT N'Creado índice IX_SurfSessions_User_Date';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SurfSessions_Users')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SurfSessions_Duration')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SurfSessions_Intensity')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurfSessions_User_Date' AND object_id = OBJECT_ID(N'dbo.SurfSessions'))
BEGIN
    RAISERROR(N'014 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'014')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'014', N'Sesiones de surf');
    PRINT N'014 aplicado correctamente.';
END
ELSE
    PRINT N'014 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 015_token_api.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 015 · Token de la API
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 014.
   Cambios:
     · dbo.Users.ApiTokenHash (VARBINARY(32) NULL): hash SHA-256 del token personal
       de la API (Api/Sessions.ashx). El token en claro solo se muestra una vez al
       generarlo en el perfil; nunca se guarda.
     · dbo.Users.ApiTokenCreatedAt y dbo.Users.ApiTokenLastUsedAt (DATETIME2 NULL).

   Datos existentes: no se modifican (nadie tiene token hasta que lo genera).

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

PRINT N'== 015 · Token de la API ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'015 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 014.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Token de la API -----------------------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'ApiTokenHash') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD ApiTokenHash VARBINARY(32) NULL;
    PRINT N'Añadida columna Users.ApiTokenHash';
END
GO

IF COL_LENGTH(N'dbo.Users', N'ApiTokenCreatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD ApiTokenCreatedAt DATETIME2 NULL;
    PRINT N'Añadida columna Users.ApiTokenCreatedAt';
END
GO

IF COL_LENGTH(N'dbo.Users', N'ApiTokenLastUsedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD ApiTokenLastUsedAt DATETIME2 NULL;
    PRINT N'Añadida columna Users.ApiTokenLastUsedAt';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'ApiTokenHash') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'ApiTokenCreatedAt') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'ApiTokenLastUsedAt') IS NULL
BEGIN
    RAISERROR(N'015 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'015')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'015', N'Token de la API');
    PRINT N'015 aplicado correctamente.';
END
ELSE
    PRINT N'015 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 016_descanso_entrenos_club.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 016 · Descanso de los entrenamientos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 015.
   Cambios:
     · dbo.ClubWorkouts.RestSeconds (INT NULL): descanso entre series de todos los
       ejercicios de un entrenamiento del club. NULL = el de cada ejercicio en el
       catálogo (como hasta ahora).
     · CK_ClubWorkouts_Rest: entre 0 y 60 segundos (máximo de la app).

   Datos existentes: no se modifican (los entrenamientos quedan con NULL).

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

PRINT N'== 016 · Descanso de los entrenamientos del club ==';
GO

IF OBJECT_ID(N'dbo.ClubWorkouts', N'U') IS NULL
BEGIN
    RAISERROR(N'016 · Falta la tabla dbo.ClubWorkouts: ejecuta antes los scripts 001 a 015.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Descanso del entrenamiento del club -----------------------------------------------------------
IF COL_LENGTH(N'dbo.ClubWorkouts', N'RestSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.ClubWorkouts ADD RestSeconds INT NULL
        CONSTRAINT CK_ClubWorkouts_Rest CHECK (RestSeconds IS NULL OR RestSeconds BETWEEN 0 AND 60);
    PRINT N'Añadida columna ClubWorkouts.RestSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.ClubWorkouts', N'RestSeconds') IS NULL
   OR OBJECT_ID(N'dbo.CK_ClubWorkouts_Rest', N'C') IS NULL
BEGIN
    RAISERROR(N'016 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'016')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'016', N'Descanso de los entrenamientos del club');
    PRINT N'016 aplicado correctamente.';
END
ELSE
    PRINT N'016 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 017_spot_surf.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 017 · Spot de las sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-16
   Requiere: 001 a 016.
   Cambios:
     · dbo.SurfSessions.SpotKey (NVARCHAR(40) NULL): clave del spot de la lista
       propia de la app (p. ej. 'bakio'). NULL = otro sitio o sesión antigua.
     · dbo.SurfSessions.SpotLatitude / SpotLongitude (DECIMAL(8,5) NULL):
       coordenadas del spot elegido en el mapa.
     · CK_SurfSessions_Coords: las dos coordenadas van juntas y en rango.

   Datos existentes: no se modifican (las sesiones antiguas quedan con NULL y
   conservan el nombre escrito en Spot).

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

PRINT N'== 017 · Spot de las sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL
BEGIN
    RAISERROR(N'017 · Falta la tabla dbo.SurfSessions: ejecuta antes los scripts 001 a 016.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Columnas del spot ---------------------------------------------------------------------------
IF COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD SpotKey NVARCHAR(40) NULL, SpotLatitude DECIMAL(8,5) NULL, SpotLongitude DECIMAL(8,5) NULL;
    PRINT N'Añadidas columnas SurfSessions.SpotKey, SpotLatitude y SpotLongitude';
END
GO

-- Coordenadas juntas y en rango ---------------------------------------------------------------
IF OBJECT_ID(N'dbo.CK_SurfSessions_Coords', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD CONSTRAINT CK_SurfSessions_Coords CHECK
        ((SpotLatitude IS NULL AND SpotLongitude IS NULL) OR
         (SpotLatitude BETWEEN -90 AND 90 AND SpotLongitude BETWEEN -180 AND 180));
    PRINT N'Añadida restricción CK_SurfSessions_Coords';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL
   OR COL_LENGTH(N'dbo.SurfSessions', N'SpotLatitude') IS NULL
   OR COL_LENGTH(N'dbo.SurfSessions', N'SpotLongitude') IS NULL
   OR OBJECT_ID(N'dbo.CK_SurfSessions_Coords', N'C') IS NULL
BEGIN
    RAISERROR(N'017 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'017')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'017', N'Spot de las sesiones de surf');
    PRINT N'017 aplicado correctamente.';
END
ELSE
    PRINT N'017 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 018_condiciones_surf.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 018 · Condiciones de las sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-16
   Requiere: 001 a 017.
   Cambios:
     · dbo.SurfConditions (1 fila por sesión de surf): resumen diurno (7-20 h,
       hora local del spot) de olas (altura media y máxima, periodo, dirección),
       mar de fondo, viento (media, rachas, dirección en grados y en texto) y
       temperatura del agua. Datos de Open-Meteo (CC BY 4.0).
     · dbo.SurfTides: pleamares y bajamares del día en el spot (aproximadas).
     · Se borran en cascada con la sesión de surf.

   Datos existentes: no se modifican (las sesiones antiguas no tienen condiciones;
   la app las completa sola si tienen coordenadas).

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

PRINT N'== 018 · Condiciones de las sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL OR COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL
BEGIN
    RAISERROR(N'018 · Falta dbo.SurfSessions con el spot: ejecuta antes los scripts 001 a 017.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Condiciones del día -------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurfConditions (
        SurfSessionId INT NOT NULL CONSTRAINT PK_SurfConditions PRIMARY KEY
            CONSTRAINT FK_SurfConditions_Sessions REFERENCES dbo.SurfSessions(SurfSessionId) ON DELETE CASCADE,
        WaveHeight DECIMAL(4,2) NULL,
        WaveHeightMax DECIMAL(4,2) NULL,
        WavePeriod DECIMAL(4,1) NULL,
        WaveDirection SMALLINT NULL,
        SwellHeight DECIMAL(4,2) NULL,
        SwellPeriod DECIMAL(4,1) NULL,
        SwellDirection SMALLINT NULL,
        WindSpeed DECIMAL(5,1) NULL,
        WindGusts DECIMAL(5,1) NULL,
        WindDirection SMALLINT NULL,
        WindDirectionText NVARCHAR(3) NULL,
        WaterTemperature DECIMAL(4,1) NULL,
        Source NVARCHAR(40) NOT NULL CONSTRAINT DF_SurfConditions_Source DEFAULT (N'Open-Meteo'),
        FetchedAt DATETIME2 NOT NULL CONSTRAINT DF_SurfConditions_Fetched DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_SurfConditions_Directions CHECK (
            (WaveDirection IS NULL OR WaveDirection BETWEEN 0 AND 359) AND
            (SwellDirection IS NULL OR SwellDirection BETWEEN 0 AND 359) AND
            (WindDirection IS NULL OR WindDirection BETWEEN 0 AND 359))
    );
    PRINT N'Creada tabla dbo.SurfConditions';
END
GO

-- Mareas del día ------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfTides', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurfTides (
        SurfTideId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SurfTides PRIMARY KEY,
        SurfSessionId INT NOT NULL CONSTRAINT FK_SurfTides_Conditions REFERENCES dbo.SurfConditions(SurfSessionId) ON DELETE CASCADE,
        TideTime DATETIME2(0) NOT NULL,
        HeightMeters DECIMAL(4,2) NOT NULL,
        IsHigh BIT NOT NULL
    );
    CREATE INDEX IX_SurfTides_Session ON dbo.SurfTides(SurfSessionId, TideTime);
    PRINT N'Creada tabla dbo.SurfTides';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL
   OR OBJECT_ID(N'dbo.SurfTides', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FK_SurfConditions_Sessions', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_SurfTides_Conditions', N'F') IS NULL
   OR OBJECT_ID(N'dbo.CK_SurfConditions_Directions', N'C') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurfTides_Session' AND object_id = OBJECT_ID(N'dbo.SurfTides'))
BEGIN
    RAISERROR(N'018 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'018')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'018', N'Condiciones de las sesiones de surf');
    PRINT N'018 aplicado correctamente.';
END
ELSE
    PRINT N'018 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 019_food_trucker.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 019 · MA'S FOOD TRUCKER (registro de comidas y macros)
   -----------------------------------------------------------------------------
   Fecha: 2026-12-17
   Requiere: 001 a 018.
   Cambios:
     · dbo.FoodProducts: productos con sus valores por 100 g. Copias de Open
       Food Facts (Source = off, SourceKey = código de barras) y de la lista
       propia de alimentos básicos (Source = generic), y alimentos creados por
       cada usuario (Source = custom, UserId = su dueño, SourceKey aleatorio;
       solo los ve él).
     · dbo.FoodEntries: lo que apunta cada usuario en cada comida del día
       (1 desayuno, 2 comida, 3 cena, 4 aperitivos), con una copia de los
       valores de la cantidad. FoodProductId no tiene FK a propósito.
     · dbo.FoodGoals: objetivo diario de calorías, reparto de macros (%) y si
       se restan las calorías del ejercicio de BST Training.
     · Todo se borra en cascada con el usuario. Los índices no llevan filtro
       (WHERE) a propósito: así borrar un usuario no exige QUOTED_IDENTIFIER ON.

   Datos existentes: no se modifican.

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

PRINT N'== 019 · MA''S FOOD TRUCKER ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL
BEGIN
    RAISERROR(N'019 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 018.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Productos ------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodProducts (
        FoodProductId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodProducts PRIMARY KEY,
        Source NVARCHAR(10) NOT NULL CONSTRAINT CK_FoodProducts_Source CHECK (Source IN (N'off', N'generic', N'custom')),
        SourceKey NVARCHAR(40) NOT NULL,
        UserId INT NULL CONSTRAINT FK_FoodProducts_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        Barcode NVARCHAR(14) NULL,
        Name NVARCHAR(150) NOT NULL,
        Brand NVARCHAR(100) NULL,
        Kcal DECIMAL(5,1) NOT NULL,
        Protein DECIMAL(4,1) NOT NULL,
        Carbs DECIMAL(4,1) NOT NULL,
        Fat DECIMAL(4,1) NOT NULL,
        Sugar DECIMAL(4,1) NULL,
        Fiber DECIMAL(4,1) NULL,
        Salt DECIMAL(5,2) NULL,
        ServingGrams DECIMAL(5,1) NULL,
        ServingText NVARCHAR(60) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodProducts_Created DEFAULT (SYSDATETIME()),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodProducts_Updated DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_FoodProducts_Values CHECK (Kcal BETWEEN 0 AND 900 AND Protein BETWEEN 0 AND 100 AND Carbs BETWEEN 0 AND 100
            AND Fat BETWEEN 0 AND 100 AND (ServingGrams IS NULL OR ServingGrams > 0)),
        CONSTRAINT CK_FoodProducts_Owner CHECK ((Source = N'custom' AND UserId IS NOT NULL)
            OR (Source <> N'custom' AND UserId IS NULL))
    );
    PRINT N'Creada tabla dbo.FoodProducts';
END
GO

IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_FoodProducts_Source' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
BEGIN
    CREATE UNIQUE INDEX UX_FoodProducts_Source ON dbo.FoodProducts(Source, SourceKey);
    PRINT N'Creado índice UX_FoodProducts_Source';
END
GO

IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_Barcode' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
BEGIN
    CREATE INDEX IX_FoodProducts_Barcode ON dbo.FoodProducts(Barcode);
    PRINT N'Creado índice IX_FoodProducts_Barcode';
END
GO

IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_User' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
BEGIN
    CREATE INDEX IX_FoodProducts_User ON dbo.FoodProducts(UserId);
    PRINT N'Creado índice IX_FoodProducts_User';
END
GO

-- Comidas apuntadas ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodEntries (
        FoodEntryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodEntries PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_FoodEntries_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        EntryDate DATE NOT NULL,
        Meal TINYINT NOT NULL CONSTRAINT CK_FoodEntries_Meal CHECK (Meal BETWEEN 1 AND 4),
        FoodProductId INT NULL,
        Name NVARCHAR(150) NOT NULL,
        Brand NVARCHAR(100) NULL,
        Grams DECIMAL(6,1) NOT NULL CONSTRAINT CK_FoodEntries_Grams CHECK (Grams > 0 AND Grams <= 5000),
        Kcal DECIMAL(7,1) NOT NULL,
        Protein DECIMAL(6,1) NOT NULL,
        Carbs DECIMAL(6,1) NOT NULL,
        Fat DECIMAL(6,1) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodEntries_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_FoodEntries_Values CHECK (Kcal >= 0 AND Protein >= 0 AND Carbs >= 0 AND Fat >= 0)
    );
    PRINT N'Creada tabla dbo.FoodEntries';
END
GO

IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Date' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
BEGIN
    CREATE INDEX IX_FoodEntries_User_Date ON dbo.FoodEntries(UserId, EntryDate);
    PRINT N'Creado índice IX_FoodEntries_User_Date';
END
GO

IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Product' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
BEGIN
    CREATE INDEX IX_FoodEntries_User_Product ON dbo.FoodEntries(UserId, FoodProductId);
    PRINT N'Creado índice IX_FoodEntries_User_Product';
END
GO

-- Objetivo diario ------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodGoals', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodGoals (
        UserId INT NOT NULL CONSTRAINT PK_FoodGoals PRIMARY KEY
            CONSTRAINT FK_FoodGoals_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        DailyKcal INT NOT NULL CONSTRAINT CK_FoodGoals_Kcal CHECK (DailyKcal BETWEEN 1000 AND 6000),
        ProteinPct TINYINT NOT NULL,
        CarbsPct TINYINT NOT NULL,
        FatPct TINYINT NOT NULL,
        SubtractExercise BIT NOT NULL CONSTRAINT DF_FoodGoals_Subtract DEFAULT (1),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodGoals_Updated DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_FoodGoals_Macros CHECK (ProteinPct BETWEEN 5 AND 70 AND CarbsPct BETWEEN 5 AND 80
            AND FatPct BETWEEN 5 AND 70 AND ProteinPct + CarbsPct + FatPct = 100)
    );
    PRINT N'Creada tabla dbo.FoodGoals';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodGoals', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodProducts_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodEntries_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodGoals_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodProducts_Values', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodProducts_Owner', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodEntries_Meal', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodEntries_Grams', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodGoals_Macros', N'C') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_FoodProducts_Source' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_Barcode' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_User' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Date' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Product' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
BEGIN
    RAISERROR(N'019 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'019')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'019', N'MA''S FOOD TRUCKER: productos, comidas y objetivo diario');
    PRINT N'019 aplicado correctamente.';
END
ELSE
    PRINT N'019 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 020_ejercicios_eliminados.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 020 · Ejercicios eliminados del catálogo
   -----------------------------------------------------------------------------
   Fecha: 2026-12-19
   Requiere: 001 a 019.
   Cambios:
     · dbo.DeletedExercises: copia de cada ejercicio que un administrador
       elimina del catálogo (mismos datos que dbo.Exercises), en cuántos planes
       estaba (TimesUsed), cuándo (DeletedAt) y quién (DeletedByUserId; queda en
       NULL si se borra ese usuario). ExerciseId es el que tenía en Exercises.
     · IX_DeletedExercises_SeedKey: la aplicación no vuelve a crear al arrancar
       los ejercicios del catálogo inicial que estén aquí.

   Datos existentes: no se modifican. Al eliminar un ejercicio, la aplicación
   deja los planes como estaban (cada plan guarda su propia copia) y solo
   pone TrainingExercises.ExerciseId a NULL.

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

PRINT N'== 020 · Ejercicios eliminados ==';
GO

IF OBJECT_ID(N'dbo.Exercises', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodGoals', N'U') IS NULL
BEGIN
    RAISERROR(N'020 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 019.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.DeletedExercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DeletedExercises (
        ExerciseId INT NOT NULL CONSTRAINT PK_DeletedExercises PRIMARY KEY,
        Name NVARCHAR(120) NOT NULL,
        SeedKey NVARCHAR(120) NULL,
        Description NVARCHAR(1000) NULL,
        Category NVARCHAR(40) NOT NULL,
        FocusArea NVARCHAR(40) NOT NULL,
        EquipmentMask INT NOT NULL,
        MetricType NVARCHAR(10) NOT NULL,
        DefaultSets INT NOT NULL,
        DefaultReps INT NULL,
        DefaultSeconds INT NULL,
        DefaultRestSeconds INT NOT NULL,
        IsWarmup BIT NOT NULL,
        IsBoxing BIT NOT NULL,
        Difficulty TINYINT NOT NULL,
        Instructions NVARCHAR(1000) NULL,
        MediaUrl NVARCHAR(400) NULL,
        TimesUsed INT NOT NULL CONSTRAINT DF_DeletedExercises_TimesUsed DEFAULT (0),
        DeletedAt DATETIME2 NOT NULL CONSTRAINT DF_DeletedExercises_DeletedAt DEFAULT (SYSDATETIME()),
        DeletedByUserId INT NULL CONSTRAINT FK_DeletedExercises_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL
    );
    PRINT N'Creada tabla dbo.DeletedExercises';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DeletedExercises_SeedKey' AND object_id = OBJECT_ID(N'dbo.DeletedExercises'))
BEGIN
    CREATE INDEX IX_DeletedExercises_SeedKey ON dbo.DeletedExercises(SeedKey);
    PRINT N'Creado índice IX_DeletedExercises_SeedKey';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.DeletedExercises', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FK_DeletedExercises_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.DF_DeletedExercises_DeletedAt', N'D') IS NULL
   OR COL_LENGTH(N'dbo.DeletedExercises', N'MediaUrl') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DeletedExercises_SeedKey' AND object_id = OBJECT_ID(N'dbo.DeletedExercises'))
BEGIN
    RAISERROR(N'020 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'020')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'020', N'Ejercicios eliminados del catálogo (DeletedExercises)');
    PRINT N'020 aplicado correctamente.';
END
ELSE
    PRINT N'020 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 021_descanso_entre_bloques.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 021 · Descanso entre bloques
   -----------------------------------------------------------------------------
   Fecha: 2026-12-19
   Requiere: 001 a 020.
   Cambios:
     · dbo.TrainingBlocks.RestAfterSeconds: descanso después de cada bloque,
       antes del siguiente (en segundos, de 0 a 600; por defecto 120 = 2 min).
       DF_TrainingBlocks_RestAfter y CK_TrainingBlocks_RestAfter.

   Datos existentes: los bloques que ya hay toman el valor por defecto (2 min).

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

PRINT N'== 021 · Descanso entre bloques ==';
GO

IF OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL OR OBJECT_ID(N'dbo.DeletedExercises', N'U') IS NULL
BEGIN
    RAISERROR(N'021 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 020.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingBlocks ADD RestAfterSeconds INT NOT NULL
        CONSTRAINT DF_TrainingBlocks_RestAfter DEFAULT (120)
        CONSTRAINT CK_TrainingBlocks_RestAfter CHECK (RestAfterSeconds BETWEEN 0 AND 600);
    PRINT N'Añadida columna dbo.TrainingBlocks.RestAfterSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL
   OR OBJECT_ID(N'dbo.DF_TrainingBlocks_RestAfter', N'D') IS NULL
   OR OBJECT_ID(N'dbo.CK_TrainingBlocks_RestAfter', N'C') IS NULL
BEGIN
    RAISERROR(N'021 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'021')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'021', N'Descanso entre bloques (TrainingBlocks.RestAfterSeconds)');
    PRINT N'021 aplicado correctamente.';
END
ELSE
    PRINT N'021 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 022_food_cheat_days.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 022 · Cheat days de MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-20
   Requiere: 001 a 021.
   Cambios:
     · dbo.FoodCheatDays: días que cada usuario marca como «cheat day» en el
       diario de comidas (ese día cuenta como 3.500 kcal y no muestra macros).
       PK_FoodCheatDays (UserId, CheatDate), FK_FoodCheatDays_Users (en
       cascada con dbo.Users) y DF_FoodCheatDays_Created.

   Datos existentes: ninguno (tabla nueva, vacía).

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

PRINT N'== 022 · Cheat days de MA''S FOOD TRACKER ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
   OR COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL
BEGIN
    RAISERROR(N'022 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 021.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodCheatDays (
        UserId INT NOT NULL CONSTRAINT FK_FoodCheatDays_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        CheatDate DATE NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodCheatDays_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_FoodCheatDays PRIMARY KEY (UserId, CheatDate)
    );
    PRINT N'Creada tabla dbo.FoodCheatDays';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FoodCheatDays', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodCheatDays_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCheatDays_Created', N'D') IS NULL
BEGIN
    RAISERROR(N'022 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'022')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'022', N'Cheat days de MA''S FOOD TRACKER (FoodCheatDays)');
    PRINT N'022 aplicado correctamente.';
END
ELSE
    PRINT N'022 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 023_food_fiber_sugar_salt.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 023 · Fibra, azúcares y sal en MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-20
   Requiere: 001 a 022.
   Cambios:
     · dbo.FoodEntries: columnas Fiber DECIMAL(6,1) NULL, Sugar DECIMAL(6,1)
       NULL y Salt DECIMAL(6,2) NULL. Igual que kcal y macros, cada comida
       apuntada guarda la copia de la cantidad (gramos de fibra, azúcares y
       sal de lo que se comió). NULL = el producto no tenía ese dato.

   Datos existentes: lo apuntado antes queda con NULL (sin dato).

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

PRINT N'== 023 · Fibra, azúcares y sal en MA''S FOOD TRACKER ==';
GO

IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL
BEGIN
    RAISERROR(N'023 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 022.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.FoodEntries', N'Fiber') IS NULL
BEGIN
    ALTER TABLE dbo.FoodEntries ADD Fiber DECIMAL(6,1) NULL;
    PRINT N'Añadida columna dbo.FoodEntries.Fiber';
END
GO

IF COL_LENGTH(N'dbo.FoodEntries', N'Sugar') IS NULL
BEGIN
    ALTER TABLE dbo.FoodEntries ADD Sugar DECIMAL(6,1) NULL;
    PRINT N'Añadida columna dbo.FoodEntries.Sugar';
END
GO

IF COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL
BEGIN
    ALTER TABLE dbo.FoodEntries ADD Salt DECIMAL(6,2) NULL;
    PRINT N'Añadida columna dbo.FoodEntries.Salt';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.FoodEntries', N'Fiber') IS NULL
   OR COL_LENGTH(N'dbo.FoodEntries', N'Sugar') IS NULL
   OR COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL
BEGIN
    RAISERROR(N'023 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'023')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'023', N'Fibra, azúcares y sal en MA''S FOOD TRACKER (FoodEntries)');
    PRINT N'023 aplicado correctamente.';
END
ELSE
    PRINT N'023 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 024_food_weights.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 024 · Peso de MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-21
   Requiere: 001 a 023.
   Cambios:
     · dbo.FoodWeights: pesadas de cada usuario (una por día) para la gráfica
       de peso del diario de comidas. PK_FoodWeights (UserId, WeighDate),
       FK_FoodWeights_Users (en cascada con dbo.Users), CK_FoodWeights_Weight
       (de 30 a 300 kg, como el peso del perfil) y DF_FoodWeights_Created.

   Datos existentes: ninguno (tabla nueva, vacía).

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

PRINT N'== 024 · Peso de MA''S FOOD TRACKER ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
   OR COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL
BEGIN
    RAISERROR(N'024 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 023.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodWeights (
        UserId INT NOT NULL CONSTRAINT FK_FoodWeights_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        WeighDate DATE NOT NULL,
        WeightKg DECIMAL(5,1) NOT NULL CONSTRAINT CK_FoodWeights_Weight CHECK (WeightKg BETWEEN 30 AND 300),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodWeights_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_FoodWeights PRIMARY KEY (UserId, WeighDate)
    );
    PRINT N'Creada tabla dbo.FoodWeights';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FoodWeights', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodWeights_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodWeights_Weight', N'C') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodWeights_Created', N'D') IS NULL
BEGIN
    RAISERROR(N'024 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'024')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'024', N'Peso de MA''S FOOD TRACKER (FoodWeights)');
    PRINT N'024 aplicado correctamente.';
END
ELSE
    PRINT N'024 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 025_food_catalog_syncs.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 025 · Catálogo semanal de alimentos de MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-22
   Requiere: 001 a 024.
   Cambios:
     · dbo.FoodCatalogSyncs: cada actualización semanal del catálogo de
       productos de Open Food Facts (cuándo empezó y acabó, qué administrador
       la lanzó, productos nuevos y puestos al día, página por la que sigue).
       PK_FoodCatalogSyncs, FK_FoodCatalogSyncs_Users (ON DELETE SET NULL),
       DF_FoodCatalogSyncs_Started, _Added, _Updated, _Requests y _Succeeded.

   Datos existentes: ninguno (tabla nueva, vacía). Los productos se guardan
   en dbo.FoodProducts (Source = off), que no cambia.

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

PRINT N'== 025 · Catálogo semanal de alimentos ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL
BEGIN
    RAISERROR(N'025 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 024.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FoodCatalogSyncs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodCatalogSyncs (
        SyncId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodCatalogSyncs PRIMARY KEY,
        StartedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Started DEFAULT (SYSDATETIME()),
        FinishedAt DATETIME2 NULL,
        StartedBy INT NULL CONSTRAINT FK_FoodCatalogSyncs_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        StartPage INT NOT NULL,
        NextPage INT NOT NULL,
        Added INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Added DEFAULT (0),
        Updated INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Updated DEFAULT (0),
        Requests INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Requests DEFAULT (0),
        Succeeded BIT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Succeeded DEFAULT (0)
    );
    PRINT N'Creada tabla dbo.FoodCatalogSyncs';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodCatalogSyncs', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FoodCatalogSyncs', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodCatalogSyncs_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Started', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Added', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Updated', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Requests', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Succeeded', N'D') IS NULL
BEGIN
    RAISERROR(N'025 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'025')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'025', N'Catálogo semanal de alimentos (FoodCatalogSyncs)');
    PRINT N'025 aplicado correctamente.';
END
ELSE
    PRINT N'025 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 026_bloques_favoritos.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 026 · Bloques favoritos
   -----------------------------------------------------------------------------
   Fecha: 2026-12-22
   Requiere: 001 a 025.
   Cambios:
     · dbo.FavoriteBlocks: bloques de entrenamiento que guarda cada usuario para
       añadirlos a otros entrenamientos. Copia completa, en cascada con dbo.Users;
       un favorito por contenido (UQ_FavoriteBlocks_UserKey).
     · dbo.FavoriteBlockExercises: ejercicios de cada favorito, en cascada con él.
       Si un administrador elimina un ejercicio del catálogo, ExerciseId pasa a
       NULL y se conserva la copia.

   Datos existentes: ninguno (tablas nuevas, vacías).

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

PRINT N'== 026 · Bloques favoritos ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodCatalogSyncs', N'U') IS NULL
BEGIN
    RAISERROR(N'026 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 025.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FavoriteBlocks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FavoriteBlocks (
        FavoriteBlockId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FavoriteBlocks PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_FavoriteBlocks_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        ContentKey NVARCHAR(32) NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        BlockType NVARCHAR(30) NOT NULL,
        Rounds INT NOT NULL CONSTRAINT DF_FavoriteBlocks_Rounds DEFAULT (1),
        RestSeconds INT NOT NULL CONSTRAINT DF_FavoriteBlocks_Rest DEFAULT (0),
        RestAfterSeconds INT NOT NULL CONSTRAINT DF_FavoriteBlocks_RestAfter DEFAULT (120),
        Notes NVARCHAR(400) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FavoriteBlocks_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT UQ_FavoriteBlocks_UserKey UNIQUE (UserId, ContentKey)
    );
    PRINT N'Creada tabla dbo.FavoriteBlocks';
END
GO

IF OBJECT_ID(N'dbo.FavoriteBlockExercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FavoriteBlockExercises (
        FavoriteBlockId INT NOT NULL CONSTRAINT FK_FavoriteBlockExercises_Blocks REFERENCES dbo.FavoriteBlocks(FavoriteBlockId) ON DELETE CASCADE,
        ExerciseOrder INT NOT NULL,
        ExerciseId INT NULL CONSTRAINT FK_FavoriteBlockExercises_Catalog REFERENCES dbo.Exercises(ExerciseId) ON DELETE SET NULL,
        Name NVARCHAR(120) NOT NULL,
        MetricType NVARCHAR(10) NOT NULL,
        Sets INT NOT NULL,
        Reps INT NULL,
        Seconds INT NULL,
        RestSeconds INT NOT NULL,
        Instructions NVARCHAR(1000) NULL,
        EquipmentText NVARCHAR(240) NULL,
        CONSTRAINT PK_FavoriteBlockExercises PRIMARY KEY (FavoriteBlockId, ExerciseOrder)
    );
    PRINT N'Creada tabla dbo.FavoriteBlockExercises';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FavoriteBlocks', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FavoriteBlockExercises', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FavoriteBlocks', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteBlocks_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.UQ_FavoriteBlocks_UserKey', N'UQ') IS NULL
   OR OBJECT_ID(N'dbo.DF_FavoriteBlocks_Rounds', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FavoriteBlocks_Rest', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FavoriteBlocks_RestAfter', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FavoriteBlocks_Created', N'D') IS NULL
   OR OBJECT_ID(N'dbo.PK_FavoriteBlockExercises', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteBlockExercises_Blocks', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteBlockExercises_Catalog', N'F') IS NULL
BEGIN
    RAISERROR(N'026 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'026')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'026', N'Bloques favoritos (FavoriteBlocks y FavoriteBlockExercises)');
    PRINT N'026 aplicado correctamente.';
END
ELSE
    PRINT N'026 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 027_material_de_bloque.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 027 · Material de un bloque
   -----------------------------------------------------------------------------
   Fecha: 2026-12-22
   Requiere: 001 a 026.
   Cambios:
     · dbo.TrainingBlocks.EquipmentMask y dbo.FavoriteBlocks.EquipmentMask (INT,
       NULL): material del bloque elegido a mano, bits de dbo.Equipment.Mask.
       0 = sin material; NULL = el de sus ejercicios (como hasta ahora).

   Datos existentes: los bloques que ya hay quedan en NULL y no cambian.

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

PRINT N'== 027 · Material de un bloque ==';
GO

IF OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteBlocks', N'U') IS NULL
BEGIN
    RAISERROR(N'027 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 026.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingBlocks', N'EquipmentMask') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingBlocks ADD EquipmentMask INT NULL;
    PRINT N'Añadida columna dbo.TrainingBlocks.EquipmentMask';
END
GO

IF COL_LENGTH(N'dbo.FavoriteBlocks', N'EquipmentMask') IS NULL
BEGIN
    ALTER TABLE dbo.FavoriteBlocks ADD EquipmentMask INT NULL;
    PRINT N'Añadida columna dbo.FavoriteBlocks.EquipmentMask';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingBlocks', N'EquipmentMask') IS NULL
   OR COL_LENGTH(N'dbo.FavoriteBlocks', N'EquipmentMask') IS NULL
BEGIN
    RAISERROR(N'027 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'027')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'027', N'Material de un bloque (TrainingBlocks y FavoriteBlocks.EquipmentMask)');
    PRINT N'027 aplicado correctamente.';
END
ELSE
    PRINT N'027 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 028_entrenar_en_pareja.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 028 · Entrenar en pareja
   -----------------------------------------------------------------------------
   Fecha: 2026-12-24
   Requiere: 001 a 027.
   Cambios:
     · dbo.TrainingDays.PairEquipmentMask (INT, NULL): material del que hay para
       los dos, bits de dbo.Equipment.Mask. NULL = nunca elegido.
     · dbo.TrainingExercises.PairMode (INT, NULL): 1 = Synchro, 2 = I go, you go;
       NULL = automático.

   Datos existentes: quedan en NULL y no cambian.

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

PRINT N'== 028 · Entrenar en pareja ==';
GO

IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL OR OBJECT_ID(N'dbo.TrainingExercises', N'U') IS NULL
BEGIN
    RAISERROR(N'028 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 027.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingDays', N'PairEquipmentMask') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD PairEquipmentMask INT NULL;
    PRINT N'Añadida columna dbo.TrainingDays.PairEquipmentMask';
END
GO

IF COL_LENGTH(N'dbo.TrainingExercises', N'PairMode') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingExercises ADD PairMode INT NULL;
    PRINT N'Añadida columna dbo.TrainingExercises.PairMode';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'PairEquipmentMask') IS NULL
   OR COL_LENGTH(N'dbo.TrainingExercises', N'PairMode') IS NULL
BEGIN
    RAISERROR(N'028 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'028')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'028', N'Entrenar en pareja (TrainingDays.PairEquipmentMask y TrainingExercises.PairMode)');
    PRINT N'028 aplicado correctamente.';
END
ELSE
    PRINT N'028 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 029_tiempo_antes_del_primer_bloque.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 029 · Tiempo antes del primer bloque
   -----------------------------------------------------------------------------
   Fecha: 2026-12-24
   Requiere: 001 a 028.
   Cambios:
     · dbo.TrainingDays.StartRestSeconds (INT, NOT NULL, 60 por defecto, 0-600):
       cuenta atrás entre pulsar «Comenzar» y el primer bloque.

   Datos existentes: todos los días quedan con 60 segundos.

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

PRINT N'== 029 · Tiempo antes del primer bloque ==';
GO

IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
BEGIN
    RAISERROR(N'029 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 028.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingDays', N'StartRestSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD StartRestSeconds INT NOT NULL
        CONSTRAINT DF_TrainingDays_StartRest DEFAULT (60)
        CONSTRAINT CK_TrainingDays_StartRest CHECK (StartRestSeconds BETWEEN 0 AND 600);
    PRINT N'Añadida columna dbo.TrainingDays.StartRestSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'StartRestSeconds') IS NULL
   OR OBJECT_ID(N'dbo.DF_TrainingDays_StartRest', N'D') IS NULL
   OR OBJECT_ID(N'dbo.CK_TrainingDays_StartRest', N'C') IS NULL
BEGIN
    RAISERROR(N'029 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'029')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'029', N'Tiempo antes del primer bloque (TrainingDays.StartRestSeconds)');
    PRINT N'029 aplicado correctamente.';
END
ELSE
    PRINT N'029 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 030_saco_de_boxeo.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 030 · Saco de boxeo
   -----------------------------------------------------------------------------
   Fecha: 2026-12-24
   Requiere: 001 a 029.
   Cambios:
     · dbo.Equipment: material «Saco de boxeo» (Mask = 32).
   Los cinco ejercicios de saco los carga la aplicación al arrancar (catálogo).

   Datos existentes: no cambia ninguna fila. Si el bit 32 o el nombre ya existen,
   no se añade nada.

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

PRINT N'== 030 · Saco de boxeo ==';
GO

IF OBJECT_ID(N'dbo.Equipment', N'U') IS NULL OR OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL
BEGIN
    RAISERROR(N'030 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 029.', 16, 1);
    SET NOEXEC ON;
END
GO

INSERT INTO dbo.Equipment (Name, Description, Mask, SortOrder, IsActive)
SELECT N'Saco de boxeo', N'Asaltos de 3 minutos en los entrenamientos de boxeo.', 32, 60, 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Mask = 32)
  AND NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Name = N'Saco de boxeo');
IF @@ROWCOUNT > 0 PRINT N'Añadido el material Saco de boxeo';
GO

-- Verificación y registro -------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Mask = 32)
BEGIN
    RAISERROR(N'030 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'030')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'030', N'Material Saco de boxeo (Equipment.Mask = 32)');
    PRINT N'030 aplicado correctamente.';
END
ELSE
    PRINT N'030 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 031_material_de_un_dia.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 031 · Material propio de un día
   -----------------------------------------------------------------------------
   Fecha: 2026-12-25
   Requiere: 001 a 030.
   Cambios:
     · dbo.TrainingDays.EquipmentMask (NULL): material elegido para ese día (bits de
       Equipment.Mask; 0 = sin material). NULL = el de su semana.

   Datos existentes: los días que ya hay quedan en NULL (sin cambios).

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

PRINT N'== 031 · Material propio de un día ==';
GO

IF COL_LENGTH(N'dbo.TrainingDays', N'StartRestSeconds') IS NULL
BEGIN
    RAISERROR(N'031 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 030.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingDays', N'EquipmentMask') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD EquipmentMask INT NULL;
    PRINT N'Añadida columna dbo.TrainingDays.EquipmentMask';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'EquipmentMask') IS NULL
BEGIN
    RAISERROR(N'031 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'031')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'031', N'Material propio de un día (TrainingDays.EquipmentMask)');
    PRINT N'031 aplicado correctamente.';
END
ELSE
    PRINT N'031 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 032_dias_favoritos.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 032 · Días favoritos
   -----------------------------------------------------------------------------
   Fecha: 2026-12-25
   Requiere: 001 a 031.
   Cambios:
     · dbo.FavoriteDays: entrenamientos enteros que guarda cada usuario para ponerlos
       en otros días. Copia completa, en cascada con dbo.Users; uno por contenido
       (UQ_FavoriteDays_UserKey).
     · dbo.FavoriteDayBlocks y dbo.FavoriteDayExercises: sus bloques y ejercicios, en
       cascada. Si se elimina un ejercicio del catálogo, ExerciseId pasa a NULL.

   Datos existentes: ninguno (tablas nuevas, vacías).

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

PRINT N'== 032 · Días favoritos ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
   OR COL_LENGTH(N'dbo.TrainingDays', N'EquipmentMask') IS NULL
BEGIN
    RAISERROR(N'032 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 031.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FavoriteDays', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FavoriteDays (
        FavoriteDayId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FavoriteDays PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_FavoriteDays_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        ContentKey NVARCHAR(32) NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        Focus NVARCHAR(120) NOT NULL,
        EquipmentMask INT NOT NULL,
        StartRestSeconds INT NOT NULL CONSTRAINT DF_FavoriteDays_StartRest DEFAULT (60),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FavoriteDays_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT UQ_FavoriteDays_UserKey UNIQUE (UserId, ContentKey)
    );
    PRINT N'Creada tabla dbo.FavoriteDays';
END
GO

IF OBJECT_ID(N'dbo.FavoriteDayBlocks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FavoriteDayBlocks (
        FavoriteDayId INT NOT NULL CONSTRAINT FK_FavoriteDayBlocks_Days REFERENCES dbo.FavoriteDays(FavoriteDayId) ON DELETE CASCADE,
        BlockOrder INT NOT NULL,
        Title NVARCHAR(120) NOT NULL,
        BlockType NVARCHAR(30) NOT NULL,
        Rounds INT NOT NULL,
        RestSeconds INT NOT NULL,
        RestAfterSeconds INT NOT NULL,
        EquipmentMask INT NULL,
        Notes NVARCHAR(400) NULL,
        CONSTRAINT PK_FavoriteDayBlocks PRIMARY KEY (FavoriteDayId, BlockOrder)
    );
    PRINT N'Creada tabla dbo.FavoriteDayBlocks';
END
GO

IF OBJECT_ID(N'dbo.FavoriteDayExercises', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FavoriteDayExercises (
        FavoriteDayId INT NOT NULL,
        BlockOrder INT NOT NULL,
        ExerciseOrder INT NOT NULL,
        ExerciseId INT NULL CONSTRAINT FK_FavoriteDayExercises_Catalog REFERENCES dbo.Exercises(ExerciseId) ON DELETE SET NULL,
        Name NVARCHAR(120) NOT NULL,
        MetricType NVARCHAR(10) NOT NULL,
        Sets INT NOT NULL,
        Reps INT NULL,
        Seconds INT NULL,
        RestSeconds INT NOT NULL,
        Instructions NVARCHAR(1000) NULL,
        EquipmentText NVARCHAR(240) NULL,
        CONSTRAINT PK_FavoriteDayExercises PRIMARY KEY (FavoriteDayId, BlockOrder, ExerciseOrder),
        CONSTRAINT FK_FavoriteDayExercises_Blocks FOREIGN KEY (FavoriteDayId, BlockOrder) REFERENCES dbo.FavoriteDayBlocks(FavoriteDayId, BlockOrder) ON DELETE CASCADE
    );
    PRINT N'Creada tabla dbo.FavoriteDayExercises';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FavoriteDays', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FavoriteDayBlocks', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FavoriteDayExercises', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FavoriteDays', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteDays_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.UQ_FavoriteDays_UserKey', N'UQ') IS NULL
   OR OBJECT_ID(N'dbo.DF_FavoriteDays_StartRest', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FavoriteDays_Created', N'D') IS NULL
   OR OBJECT_ID(N'dbo.PK_FavoriteDayBlocks', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteDayBlocks_Days', N'F') IS NULL
   OR OBJECT_ID(N'dbo.PK_FavoriteDayExercises', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteDayExercises_Blocks', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_FavoriteDayExercises_Catalog', N'F') IS NULL
BEGIN
    RAISERROR(N'032 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'032')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'032', N'Días favoritos (FavoriteDays, FavoriteDayBlocks y FavoriteDayExercises)');
    PRINT N'032 aplicado correctamente.';
END
ELSE
    PRINT N'032 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 033_energia_de_las_olas.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 033 · Energía de las olas en las sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-25
   Requiere: 001 a 032.
   Cambios:
     · dbo.SurfSessions.WaveEnergy (INT NULL, 0-99999): energía en kJ.
     · dbo.SurfSessions.WaveEnergySource (NVARCHAR(10) NULL): franja de Surf-Forecast
       (AM, PM, Night) o manual.

   Datos existentes: las sesiones que ya hay quedan en NULL (sin energía).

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

PRINT N'== 033 · Energía de las olas en las sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteDays', N'U') IS NULL
BEGIN
    RAISERROR(N'033 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 032.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergy') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD WaveEnergy INT NULL
        CONSTRAINT CK_SurfSessions_WaveEnergy CHECK (WaveEnergy BETWEEN 0 AND 99999);
    PRINT N'Añadida columna dbo.SurfSessions.WaveEnergy';
END
GO

IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergySource') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD WaveEnergySource NVARCHAR(10) NULL;
    PRINT N'Añadida columna dbo.SurfSessions.WaveEnergySource';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergy') IS NULL OR COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergySource') IS NULL
BEGIN
    RAISERROR(N'033 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'033')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'033', N'Energía de las olas en las sesiones de surf (SurfSessions.WaveEnergy y WaveEnergySource)');
    PRINT N'033 aplicado correctamente.';
END
ELSE
    PRINT N'033 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 034_tiempo_limite.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 034 · Tiempo límite por serie
   -----------------------------------------------------------------------------
   Fecha: 2026-12-26
   Requiere: 001 a 033.
   Cambios:
     · TimeCapSeconds (INT NULL, 15-300) en dbo.TrainingExercises,
       dbo.FavoriteBlockExercises y dbo.FavoriteDayExercises: segundos para llegar
       a las repeticiones de cada serie, en vez de descanso (NULL = con descanso).

   Datos existentes: todos los ejercicios quedan en NULL (con su descanso de siempre).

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

PRINT N'== 034 · Tiempo límite por serie ==';
GO

IF OBJECT_ID(N'dbo.TrainingExercises', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteBlockExercises', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteDayExercises', N'U') IS NULL
BEGIN
    RAISERROR(N'034 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 033.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingExercises', N'TimeCapSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingExercises ADD TimeCapSeconds INT NULL
        CONSTRAINT CK_TrainingExercises_TimeCap CHECK (TimeCapSeconds BETWEEN 15 AND 300);
    PRINT N'Añadida columna dbo.TrainingExercises.TimeCapSeconds';
END
GO

IF COL_LENGTH(N'dbo.FavoriteBlockExercises', N'TimeCapSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.FavoriteBlockExercises ADD TimeCapSeconds INT NULL
        CONSTRAINT CK_FavoriteBlockExercises_TimeCap CHECK (TimeCapSeconds BETWEEN 15 AND 300);
    PRINT N'Añadida columna dbo.FavoriteBlockExercises.TimeCapSeconds';
END
GO

IF COL_LENGTH(N'dbo.FavoriteDayExercises', N'TimeCapSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.FavoriteDayExercises ADD TimeCapSeconds INT NULL
        CONSTRAINT CK_FavoriteDayExercises_TimeCap CHECK (TimeCapSeconds BETWEEN 15 AND 300);
    PRINT N'Añadida columna dbo.FavoriteDayExercises.TimeCapSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingExercises', N'TimeCapSeconds') IS NULL OR COL_LENGTH(N'dbo.FavoriteBlockExercises', N'TimeCapSeconds') IS NULL OR COL_LENGTH(N'dbo.FavoriteDayExercises', N'TimeCapSeconds') IS NULL
BEGIN
    RAISERROR(N'034 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'034')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'034', N'Tiempo límite por serie (TimeCapSeconds en TrainingExercises, FavoriteBlockExercises y FavoriteDayExercises)');
    PRINT N'034 aplicado correctamente.';
END
ELSE
    PRINT N'034 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 035_planes_por_defecto.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 035 · Planes por defecto editables
   -----------------------------------------------------------------------------
   Fecha: 2026-12-28
   Requiere: 001 a 034.
   Cambios:
     · Tabla dbo.PlanTemplates: tipos de sesión y entrenamientos de prueba que ha
       cambiado un administrador (contenido en JSON). Sin fila se usa el de la aplicación.

   Datos existentes: no cambian.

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

PRINT N'== 035 · Planes por defecto editables ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR COL_LENGTH(N'dbo.TrainingExercises', N'TimeCapSeconds') IS NULL
BEGIN
    RAISERROR(N'035 · Faltan cambios de versiones anteriores: ejecuta antes los scripts 001 a 034.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.PlanTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlanTemplates (
        TemplateKey NVARCHAR(60) NOT NULL CONSTRAINT PK_PlanTemplates PRIMARY KEY,
        Content NVARCHAR(MAX) NOT NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_PlanTemplates_Updated DEFAULT (SYSDATETIME()),
        UpdatedByUserId INT NULL CONSTRAINT FK_PlanTemplates_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL
    );
    PRINT N'Creada tabla dbo.PlanTemplates';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.PlanTemplates', N'U') IS NULL
BEGIN
    RAISERROR(N'035 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'035')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'035', N'Planes por defecto editables (PlanTemplates)');
    PRINT N'035 aplicado correctamente.';
END
ELSE
    PRINT N'035 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

-- >>>>>>>>>>>>>>>>>>>>>>>>>>>> 036_mensaje_de_la_pausa.sql >>>>>>>>>>>>>>>>>>>>>>>>>>>>
/* =============================================================================
   FORJA · Script 036 · Mensaje de la pausa entre bloques
   -----------------------------------------------------------------------------
   Fecha: 2026-12-30
   Requiere: 001 a 035.
   Cambios:
     · PrepMessage (NVARCHAR(60) NULL) en dbo.TrainingBlocks, dbo.FavoriteBlocks y
       dbo.FavoriteDayBlocks: mensaje que se ve en la pausa de antes de ese bloque
       («Ponerse las vendas»…). NULL = sin mensaje.

   Datos existentes: todos los bloques quedan sin mensaje.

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

PRINT N'== 036 · Mensaje de la pausa entre bloques ==';
GO

IF OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteBlocks', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteDayBlocks', N'U') IS NULL
BEGIN
    RAISERROR(N'036 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 035.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingBlocks', N'PrepMessage') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingBlocks ADD PrepMessage NVARCHAR(60) NULL;
    PRINT N'Añadida columna dbo.TrainingBlocks.PrepMessage';
END
GO

IF COL_LENGTH(N'dbo.FavoriteBlocks', N'PrepMessage') IS NULL
BEGIN
    ALTER TABLE dbo.FavoriteBlocks ADD PrepMessage NVARCHAR(60) NULL;
    PRINT N'Añadida columna dbo.FavoriteBlocks.PrepMessage';
END
GO

IF COL_LENGTH(N'dbo.FavoriteDayBlocks', N'PrepMessage') IS NULL
BEGIN
    ALTER TABLE dbo.FavoriteDayBlocks ADD PrepMessage NVARCHAR(60) NULL;
    PRINT N'Añadida columna dbo.FavoriteDayBlocks.PrepMessage';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingBlocks', N'PrepMessage') IS NULL OR COL_LENGTH(N'dbo.FavoriteBlocks', N'PrepMessage') IS NULL OR COL_LENGTH(N'dbo.FavoriteDayBlocks', N'PrepMessage') IS NULL
BEGIN
    RAISERROR(N'036 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'036')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'036', N'Mensaje de la pausa de antes de cada bloque (PrepMessage en TrainingBlocks, FavoriteBlocks y FavoriteDayBlocks)');
    PRINT N'036 aplicado correctamente.';
END
ELSE
    PRINT N'036 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

PRINT N'== Script completo terminado. Versiones aplicadas: ==';
GO
IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NOT NULL SELECT Version, Description, AppliedAt, AppliedBy FROM dbo.SchemaVersions ORDER BY Version;
GO

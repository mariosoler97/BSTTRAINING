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

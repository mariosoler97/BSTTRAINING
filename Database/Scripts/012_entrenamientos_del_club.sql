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

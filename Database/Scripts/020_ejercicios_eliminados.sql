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

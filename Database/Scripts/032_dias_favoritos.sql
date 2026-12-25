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

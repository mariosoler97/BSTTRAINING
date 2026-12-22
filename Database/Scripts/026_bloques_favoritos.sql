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

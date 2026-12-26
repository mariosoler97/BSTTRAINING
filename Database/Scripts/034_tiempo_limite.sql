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

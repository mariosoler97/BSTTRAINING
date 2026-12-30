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

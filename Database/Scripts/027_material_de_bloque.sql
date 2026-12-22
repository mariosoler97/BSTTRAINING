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

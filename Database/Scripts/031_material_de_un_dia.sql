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

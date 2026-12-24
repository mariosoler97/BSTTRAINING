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

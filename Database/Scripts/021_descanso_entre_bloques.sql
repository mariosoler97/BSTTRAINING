/* =============================================================================
   FORJA · Script 021 · Descanso entre bloques
   -----------------------------------------------------------------------------
   Fecha: 2026-12-19
   Requiere: 001 a 020.
   Cambios:
     · dbo.TrainingBlocks.RestAfterSeconds: descanso después de cada bloque,
       antes del siguiente (en segundos, de 0 a 600; por defecto 120 = 2 min).
       DF_TrainingBlocks_RestAfter y CK_TrainingBlocks_RestAfter.

   Datos existentes: los bloques que ya hay toman el valor por defecto (2 min).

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

PRINT N'== 021 · Descanso entre bloques ==';
GO

IF OBJECT_ID(N'dbo.TrainingBlocks', N'U') IS NULL OR OBJECT_ID(N'dbo.DeletedExercises', N'U') IS NULL
BEGIN
    RAISERROR(N'021 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 020.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingBlocks ADD RestAfterSeconds INT NOT NULL
        CONSTRAINT DF_TrainingBlocks_RestAfter DEFAULT (120)
        CONSTRAINT CK_TrainingBlocks_RestAfter CHECK (RestAfterSeconds BETWEEN 0 AND 600);
    PRINT N'Añadida columna dbo.TrainingBlocks.RestAfterSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL
   OR OBJECT_ID(N'dbo.DF_TrainingBlocks_RestAfter', N'D') IS NULL
   OR OBJECT_ID(N'dbo.CK_TrainingBlocks_RestAfter', N'C') IS NULL
BEGIN
    RAISERROR(N'021 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'021')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'021', N'Descanso entre bloques (TrainingBlocks.RestAfterSeconds)');
    PRINT N'021 aplicado correctamente.';
END
ELSE
    PRINT N'021 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

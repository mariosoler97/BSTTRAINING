/* =============================================================================
   FORJA · Script 029 · Tiempo antes del primer bloque
   -----------------------------------------------------------------------------
   Fecha: 2026-12-24
   Requiere: 001 a 028.
   Cambios:
     · dbo.TrainingDays.StartRestSeconds (INT, NOT NULL, 60 por defecto, 0-600):
       cuenta atrás entre pulsar «Comenzar» y el primer bloque.

   Datos existentes: todos los días quedan con 60 segundos.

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

PRINT N'== 029 · Tiempo antes del primer bloque ==';
GO

IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
BEGIN
    RAISERROR(N'029 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 028.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.TrainingDays', N'StartRestSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD StartRestSeconds INT NOT NULL
        CONSTRAINT DF_TrainingDays_StartRest DEFAULT (60)
        CONSTRAINT CK_TrainingDays_StartRest CHECK (StartRestSeconds BETWEEN 0 AND 600);
    PRINT N'Añadida columna dbo.TrainingDays.StartRestSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'StartRestSeconds') IS NULL
   OR OBJECT_ID(N'dbo.DF_TrainingDays_StartRest', N'D') IS NULL
   OR OBJECT_ID(N'dbo.CK_TrainingDays_StartRest', N'C') IS NULL
BEGIN
    RAISERROR(N'029 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'029')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'029', N'Tiempo antes del primer bloque (TrainingDays.StartRestSeconds)');
    PRINT N'029 aplicado correctamente.';
END
ELSE
    PRINT N'029 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

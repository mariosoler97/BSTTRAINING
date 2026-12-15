/* =============================================================================
   FORJA · Script 013 · Suspender entrenamientos
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 012.
   Cambios:
     · dbo.TrainingDays.IsSuspended (BIT NOT NULL, por defecto 0): el usuario
       suspende un entrenamiento de su plan; se sigue viendo, marcado como
       «Suspendido», y no cuenta como pendiente. Constraint DF_TrainingDays_Suspended.

   Datos existentes: no se modifican (todos los días quedan con IsSuspended = 0).
   Mover un entrenamiento de día solo cambia TrainingDays.TrainingDate (ya existe).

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

PRINT N'== 013 · Suspender entrenamientos ==';
GO

IF OBJECT_ID(N'dbo.TrainingDays', N'U') IS NULL
BEGIN
    RAISERROR(N'013 · Falta la tabla dbo.TrainingDays: ejecuta antes los scripts 001 a 012.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Entrenamientos suspendidos ----------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'IsSuspended') IS NULL
BEGIN
    ALTER TABLE dbo.TrainingDays ADD IsSuspended BIT NOT NULL CONSTRAINT DF_TrainingDays_Suspended DEFAULT (0);
    PRINT N'Añadida columna TrainingDays.IsSuspended';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.TrainingDays', N'IsSuspended') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_TrainingDays_Suspended' AND parent_object_id = OBJECT_ID(N'dbo.TrainingDays'))
BEGIN
    RAISERROR(N'013 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'013')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'013', N'Suspender entrenamientos');
    PRINT N'013 aplicado correctamente.';
END
ELSE
    PRINT N'013 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

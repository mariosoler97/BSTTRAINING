/* =============================================================================
   FORJA · Script 005 · Valoración de las sesiones
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 004.
   Cambios:
     · dbo.WorkoutSessions.Effort (TINYINT NULL): esfuerzo percibido de la sesión,
       del 1 (muy suave) al 10 (al máximo). Restricción CK_WorkoutSessions_Effort.
     · dbo.WorkoutSessions.Notes (NVARCHAR(300) NULL): nota libre del usuario.
     Se rellenan al terminar un entrenamiento y la app los usa para ajustar la
     semana siguiente.

   Datos existentes: no se modifican (las sesiones anteriores quedan sin valorar).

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

PRINT N'== 005 · Valoración de las sesiones ==';
GO

IF OBJECT_ID(N'dbo.WorkoutSessions', N'U') IS NULL
BEGIN
    RAISERROR(N'005 · Falta la tabla dbo.WorkoutSessions: ejecuta antes los scripts 001 a 004.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Sesiones: esfuerzo percibido y nota ---------------------------------------------------
IF COL_LENGTH(N'dbo.WorkoutSessions', N'Effort') IS NULL
BEGIN
    ALTER TABLE dbo.WorkoutSessions ADD Effort TINYINT NULL CONSTRAINT CK_WorkoutSessions_Effort CHECK (Effort IS NULL OR Effort BETWEEN 1 AND 10);
    PRINT N'Añadida columna WorkoutSessions.Effort';
END
GO

IF COL_LENGTH(N'dbo.WorkoutSessions', N'Notes') IS NULL
BEGIN
    ALTER TABLE dbo.WorkoutSessions ADD Notes NVARCHAR(300) NULL;
    PRINT N'Añadida columna WorkoutSessions.Notes';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.WorkoutSessions', N'Effort') IS NULL
   OR COL_LENGTH(N'dbo.WorkoutSessions', N'Notes') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_WorkoutSessions_Effort')
BEGIN
    RAISERROR(N'005 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'005')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'005', N'Valoración de las sesiones');
    PRINT N'005 aplicado correctamente.';
END
ELSE
    PRINT N'005 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

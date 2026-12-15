/* =============================================================================
   FORJA · Script 016 · Descanso de los entrenamientos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 015.
   Cambios:
     · dbo.ClubWorkouts.RestSeconds (INT NULL): descanso entre series de todos los
       ejercicios de un entrenamiento del club. NULL = el de cada ejercicio en el
       catálogo (como hasta ahora).
     · CK_ClubWorkouts_Rest: entre 0 y 60 segundos (máximo de la app).

   Datos existentes: no se modifican (los entrenamientos quedan con NULL).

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

PRINT N'== 016 · Descanso de los entrenamientos del club ==';
GO

IF OBJECT_ID(N'dbo.ClubWorkouts', N'U') IS NULL
BEGIN
    RAISERROR(N'016 · Falta la tabla dbo.ClubWorkouts: ejecuta antes los scripts 001 a 015.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Descanso del entrenamiento del club -----------------------------------------------------------
IF COL_LENGTH(N'dbo.ClubWorkouts', N'RestSeconds') IS NULL
BEGIN
    ALTER TABLE dbo.ClubWorkouts ADD RestSeconds INT NULL
        CONSTRAINT CK_ClubWorkouts_Rest CHECK (RestSeconds IS NULL OR RestSeconds BETWEEN 0 AND 60);
    PRINT N'Añadida columna ClubWorkouts.RestSeconds';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.ClubWorkouts', N'RestSeconds') IS NULL
   OR OBJECT_ID(N'dbo.CK_ClubWorkouts_Rest', N'C') IS NULL
BEGIN
    RAISERROR(N'016 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'016')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'016', N'Descanso de los entrenamientos del club');
    PRINT N'016 aplicado correctamente.';
END
ELSE
    PRINT N'016 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

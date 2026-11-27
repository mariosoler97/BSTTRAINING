/* =============================================================================
   FORJA · Script 006 · Vídeo o imagen de los ejercicios
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 005.
   Cambios:
     · dbo.Exercises.MediaUrl (NVARCHAR(400) NULL): enlace https a un vídeo
       (YouTube, Instagram…) o a una imagen/GIF de demostración del ejercicio.
       Lo pone un administrador desde la aplicación.

   Datos existentes: no se modifican (ningún ejercicio tiene vídeo al principio).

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

PRINT N'== 006 · Vídeo o imagen de los ejercicios ==';
GO

IF OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
BEGIN
    RAISERROR(N'006 · Falta la tabla dbo.Exercises: ejecuta antes los scripts 001 a 005.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Ejercicios: vídeo o imagen de demostración ------------------------------------------
IF COL_LENGTH(N'dbo.Exercises', N'MediaUrl') IS NULL
BEGIN
    ALTER TABLE dbo.Exercises ADD MediaUrl NVARCHAR(400) NULL;
    PRINT N'Añadida columna Exercises.MediaUrl';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Exercises', N'MediaUrl') IS NULL
BEGIN
    RAISERROR(N'006 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'006')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'006', N'Vídeo o imagen de los ejercicios');
    PRINT N'006 aplicado correctamente.';
END
ELSE
    PRINT N'006 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

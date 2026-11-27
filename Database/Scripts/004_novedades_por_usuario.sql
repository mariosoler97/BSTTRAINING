/* =============================================================================
   FORJA · Script 004 · Novedades por usuario
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001, 002 y 003.
   Cambios:
     · dbo.Users.LastSeenVersion (NVARCHAR(40) NULL): última versión de la app
       cuyas novedades ha visto el usuario. Al entrar, la aplicación le muestra las
       novedades de las versiones posteriores y actualiza este valor.

   Datos existentes: no se modifican. Los usuarios que ya existen quedan con NULL y
   verán las novedades más recientes la próxima vez que entren.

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

PRINT N'== 004 · Novedades por usuario ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'004 · Falta la tabla dbo.Users: ejecuta antes los scripts 001, 002 y 003.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios: última versión de novedades vista -------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'LastSeenVersion') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD LastSeenVersion NVARCHAR(40) NULL;
    PRINT N'Añadida columna Users.LastSeenVersion';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'LastSeenVersion') IS NULL
BEGIN
    RAISERROR(N'004 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'004')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'004', N'Novedades por usuario');
    PRINT N'004 aplicado correctamente.';
END
ELSE
    PRINT N'004 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

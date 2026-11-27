/* =============================================================================
   FORJA · Script 009 · Cambio obligatorio de la contraseña temporal
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 008.
   Cambios:
     · dbo.Users.MustChangePassword (BIT, por defecto 0): se pone a 1 cuando un
       administrador genera una contraseña temporal. Al entrar, el usuario tiene
       que cambiarla por una suya antes de usar la aplicación.

   Datos existentes: no se modifican (nadie tiene que cambiar la contraseña).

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

PRINT N'== 009 · Cambio obligatorio de la contraseña temporal ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'009 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 008.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios: cambio obligatorio de la contraseña temporal --------------------------------
IF COL_LENGTH(N'dbo.Users', N'MustChangePassword') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD MustChangePassword BIT NOT NULL CONSTRAINT DF_Users_MustChangePassword DEFAULT (0);
    PRINT N'Añadida columna Users.MustChangePassword';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'MustChangePassword') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Users_MustChangePassword')
BEGIN
    RAISERROR(N'009 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'009')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'009', N'Cambio obligatorio de la contraseña temporal');
    PRINT N'009 aplicado correctamente.';
END
ELSE
    PRINT N'009 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

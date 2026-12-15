/* =============================================================================
   FORJA · Script 015 · Token de la API
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 014.
   Cambios:
     · dbo.Users.ApiTokenHash (VARBINARY(32) NULL): hash SHA-256 del token personal
       de la API (Api/Sessions.ashx). El token en claro solo se muestra una vez al
       generarlo en el perfil; nunca se guarda.
     · dbo.Users.ApiTokenCreatedAt y dbo.Users.ApiTokenLastUsedAt (DATETIME2 NULL).

   Datos existentes: no se modifican (nadie tiene token hasta que lo genera).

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

PRINT N'== 015 · Token de la API ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'015 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 014.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Token de la API -----------------------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'ApiTokenHash') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD ApiTokenHash VARBINARY(32) NULL;
    PRINT N'Añadida columna Users.ApiTokenHash';
END
GO

IF COL_LENGTH(N'dbo.Users', N'ApiTokenCreatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD ApiTokenCreatedAt DATETIME2 NULL;
    PRINT N'Añadida columna Users.ApiTokenCreatedAt';
END
GO

IF COL_LENGTH(N'dbo.Users', N'ApiTokenLastUsedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD ApiTokenLastUsedAt DATETIME2 NULL;
    PRINT N'Añadida columna Users.ApiTokenLastUsedAt';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'ApiTokenHash') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'ApiTokenCreatedAt') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'ApiTokenLastUsedAt') IS NULL
BEGIN
    RAISERROR(N'015 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'015')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'015', N'Token de la API');
    PRINT N'015 aplicado correctamente.';
END
ELSE
    PRINT N'015 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

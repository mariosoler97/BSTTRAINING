/* =============================================================================
   FORJA · Script 011 · Registro de errores
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 010.
   Cambios:
     · Nueva tabla dbo.ErrorLog: errores no controlados de la aplicación (URL sin
       parámetros, método, código, tipo, mensaje y detalle técnico, y el usuario si
       había sesión). Se ven en Administración → Errores y la aplicación borra los
       de más de 90 días al arrancar. No guarda formularios, cookies ni IP.

   Datos existentes: no se modifican.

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

PRINT N'== 011 · Registro de errores ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'011 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 010.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Registro de errores ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.ErrorLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ErrorLog (
        ErrorId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ErrorLog PRIMARY KEY,
        OccurredAt DATETIME2 NOT NULL CONSTRAINT DF_ErrorLog_OccurredAt DEFAULT (SYSDATETIME()),
        Url NVARCHAR(500) NULL,
        HttpMethod NVARCHAR(10) NULL,
        StatusCode INT NOT NULL CONSTRAINT DF_ErrorLog_StatusCode DEFAULT (500),
        ExceptionType NVARCHAR(200) NULL,
        Message NVARCHAR(1000) NULL,
        Details NVARCHAR(MAX) NULL,
        UserId INT NULL
    );
    CREATE INDEX IX_ErrorLog_OccurredAt ON dbo.ErrorLog(OccurredAt);
    PRINT N'Creada tabla ErrorLog';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.ErrorLog', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ErrorLog_OccurredAt' AND object_id = OBJECT_ID(N'dbo.ErrorLog'))
BEGIN
    RAISERROR(N'011 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'011')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'011', N'Registro de errores');
    PRINT N'011 aplicado correctamente.';
END
ELSE
    PRINT N'011 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

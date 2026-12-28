/* =============================================================================
   FORJA · Script 035 · Planes por defecto editables
   -----------------------------------------------------------------------------
   Fecha: 2026-12-28
   Requiere: 001 a 034.
   Cambios:
     · Tabla dbo.PlanTemplates: tipos de sesión y entrenamientos de prueba que ha
       cambiado un administrador (contenido en JSON). Sin fila se usa el de la aplicación.

   Datos existentes: no cambian.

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

PRINT N'== 035 · Planes por defecto editables ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR COL_LENGTH(N'dbo.TrainingExercises', N'TimeCapSeconds') IS NULL
BEGIN
    RAISERROR(N'035 · Faltan cambios de versiones anteriores: ejecuta antes los scripts 001 a 034.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.PlanTemplates', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlanTemplates (
        TemplateKey NVARCHAR(60) NOT NULL CONSTRAINT PK_PlanTemplates PRIMARY KEY,
        Content NVARCHAR(MAX) NOT NULL,
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_PlanTemplates_Updated DEFAULT (SYSDATETIME()),
        UpdatedByUserId INT NULL CONSTRAINT FK_PlanTemplates_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL
    );
    PRINT N'Creada tabla dbo.PlanTemplates';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.PlanTemplates', N'U') IS NULL
BEGIN
    RAISERROR(N'035 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'035')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'035', N'Planes por defecto editables (PlanTemplates)');
    PRINT N'035 aplicado correctamente.';
END
ELSE
    PRINT N'035 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

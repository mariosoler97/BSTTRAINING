/* =============================================================================
   FORJA · Script 025 · Catálogo semanal de alimentos de MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-22
   Requiere: 001 a 024.
   Cambios:
     · dbo.FoodCatalogSyncs: cada actualización semanal del catálogo de
       productos de Open Food Facts (cuándo empezó y acabó, qué administrador
       la lanzó, productos nuevos y puestos al día, página por la que sigue).
       PK_FoodCatalogSyncs, FK_FoodCatalogSyncs_Users (ON DELETE SET NULL),
       DF_FoodCatalogSyncs_Started, _Added, _Updated, _Requests y _Succeeded.

   Datos existentes: ninguno (tabla nueva, vacía). Los productos se guardan
   en dbo.FoodProducts (Source = off), que no cambia.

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

PRINT N'== 025 · Catálogo semanal de alimentos ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL
BEGIN
    RAISERROR(N'025 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 024.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FoodCatalogSyncs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodCatalogSyncs (
        SyncId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodCatalogSyncs PRIMARY KEY,
        StartedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Started DEFAULT (SYSDATETIME()),
        FinishedAt DATETIME2 NULL,
        StartedBy INT NULL CONSTRAINT FK_FoodCatalogSyncs_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        StartPage INT NOT NULL,
        NextPage INT NOT NULL,
        Added INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Added DEFAULT (0),
        Updated INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Updated DEFAULT (0),
        Requests INT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Requests DEFAULT (0),
        Succeeded BIT NOT NULL CONSTRAINT DF_FoodCatalogSyncs_Succeeded DEFAULT (0)
    );
    PRINT N'Creada tabla dbo.FoodCatalogSyncs';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodCatalogSyncs', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FoodCatalogSyncs', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodCatalogSyncs_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Started', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Added', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Updated', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Requests', N'D') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCatalogSyncs_Succeeded', N'D') IS NULL
BEGIN
    RAISERROR(N'025 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'025')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'025', N'Catálogo semanal de alimentos (FoodCatalogSyncs)');
    PRINT N'025 aplicado correctamente.';
END
ELSE
    PRINT N'025 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

/* =============================================================================
   FORJA · Script 024 · Peso de MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-21
   Requiere: 001 a 023.
   Cambios:
     · dbo.FoodWeights: pesadas de cada usuario (una por día) para la gráfica
       de peso del diario de comidas. PK_FoodWeights (UserId, WeighDate),
       FK_FoodWeights_Users (en cascada con dbo.Users), CK_FoodWeights_Weight
       (de 30 a 300 kg, como el peso del perfil) y DF_FoodWeights_Created.

   Datos existentes: ninguno (tabla nueva, vacía).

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

PRINT N'== 024 · Peso de MA''S FOOD TRACKER ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
   OR COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL
BEGIN
    RAISERROR(N'024 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 023.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodWeights (
        UserId INT NOT NULL CONSTRAINT FK_FoodWeights_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        WeighDate DATE NOT NULL,
        WeightKg DECIMAL(5,1) NOT NULL CONSTRAINT CK_FoodWeights_Weight CHECK (WeightKg BETWEEN 30 AND 300),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodWeights_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_FoodWeights PRIMARY KEY (UserId, WeighDate)
    );
    PRINT N'Creada tabla dbo.FoodWeights';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodWeights', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FoodWeights', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodWeights_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodWeights_Weight', N'C') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodWeights_Created', N'D') IS NULL
BEGIN
    RAISERROR(N'024 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'024')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'024', N'Peso de MA''S FOOD TRACKER (FoodWeights)');
    PRINT N'024 aplicado correctamente.';
END
ELSE
    PRINT N'024 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

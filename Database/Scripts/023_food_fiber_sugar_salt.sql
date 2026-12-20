/* =============================================================================
   FORJA · Script 023 · Fibra, azúcares y sal en MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-20
   Requiere: 001 a 022.
   Cambios:
     · dbo.FoodEntries: columnas Fiber DECIMAL(6,1) NULL, Sugar DECIMAL(6,1)
       NULL y Salt DECIMAL(6,2) NULL. Igual que kcal y macros, cada comida
       apuntada guarda la copia de la cantidad (gramos de fibra, azúcares y
       sal de lo que se comió). NULL = el producto no tenía ese dato.

   Datos existentes: lo apuntado antes queda con NULL (sin dato).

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

PRINT N'== 023 · Fibra, azúcares y sal en MA''S FOOD TRACKER ==';
GO

IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL
BEGIN
    RAISERROR(N'023 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 022.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.FoodEntries', N'Fiber') IS NULL
BEGIN
    ALTER TABLE dbo.FoodEntries ADD Fiber DECIMAL(6,1) NULL;
    PRINT N'Añadida columna dbo.FoodEntries.Fiber';
END
GO

IF COL_LENGTH(N'dbo.FoodEntries', N'Sugar') IS NULL
BEGIN
    ALTER TABLE dbo.FoodEntries ADD Sugar DECIMAL(6,1) NULL;
    PRINT N'Añadida columna dbo.FoodEntries.Sugar';
END
GO

IF COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL
BEGIN
    ALTER TABLE dbo.FoodEntries ADD Salt DECIMAL(6,2) NULL;
    PRINT N'Añadida columna dbo.FoodEntries.Salt';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.FoodEntries', N'Fiber') IS NULL
   OR COL_LENGTH(N'dbo.FoodEntries', N'Sugar') IS NULL
   OR COL_LENGTH(N'dbo.FoodEntries', N'Salt') IS NULL
BEGIN
    RAISERROR(N'023 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'023')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'023', N'Fibra, azúcares y sal en MA''S FOOD TRACKER (FoodEntries)');
    PRINT N'023 aplicado correctamente.';
END
ELSE
    PRINT N'023 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

/* =============================================================================
   FORJA · Script 022 · Cheat days de MA'S FOOD TRACKER
   -----------------------------------------------------------------------------
   Fecha: 2026-12-20
   Requiere: 001 a 021.
   Cambios:
     · dbo.FoodCheatDays: días que cada usuario marca como «cheat day» en el
       diario de comidas (ese día cuenta como 3.500 kcal y no muestra macros).
       PK_FoodCheatDays (UserId, CheatDate), FK_FoodCheatDays_Users (en
       cascada con dbo.Users) y DF_FoodCheatDays_Created.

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

PRINT N'== 022 · Cheat days de MA''S FOOD TRACKER ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
   OR COL_LENGTH(N'dbo.TrainingBlocks', N'RestAfterSeconds') IS NULL
BEGIN
    RAISERROR(N'022 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 021.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodCheatDays (
        UserId INT NOT NULL CONSTRAINT FK_FoodCheatDays_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        CheatDate DATE NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodCheatDays_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_FoodCheatDays PRIMARY KEY (UserId, CheatDate)
    );
    PRINT N'Creada tabla dbo.FoodCheatDays';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodCheatDays', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PK_FoodCheatDays', N'PK') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodCheatDays_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.DF_FoodCheatDays_Created', N'D') IS NULL
BEGIN
    RAISERROR(N'022 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'022')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'022', N'Cheat days de MA''S FOOD TRACKER (FoodCheatDays)');
    PRINT N'022 aplicado correctamente.';
END
ELSE
    PRINT N'022 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

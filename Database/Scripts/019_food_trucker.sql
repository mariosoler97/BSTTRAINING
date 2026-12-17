/* =============================================================================
   FORJA · Script 019 · MA'S FOOD TRUCKER (registro de comidas y macros)
   -----------------------------------------------------------------------------
   Fecha: 2026-12-17
   Requiere: 001 a 018.
   Cambios:
     · dbo.FoodProducts: productos con sus valores por 100 g. Copias de Open
       Food Facts (Source = off, SourceKey = código de barras) y de la lista
       propia de alimentos básicos (Source = generic), y alimentos creados por
       cada usuario (Source = custom, UserId = su dueño, SourceKey aleatorio;
       solo los ve él).
     · dbo.FoodEntries: lo que apunta cada usuario en cada comida del día
       (1 desayuno, 2 comida, 3 cena, 4 aperitivos), con una copia de los
       valores de la cantidad. FoodProductId no tiene FK a propósito.
     · dbo.FoodGoals: objetivo diario de calorías, reparto de macros (%) y si
       se restan las calorías del ejercicio de BST Training.
     · Todo se borra en cascada con el usuario. Los índices no llevan filtro
       (WHERE) a propósito: así borrar un usuario no exige QUOTED_IDENTIFIER ON.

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

PRINT N'== 019 · MA''S FOOD TRUCKER ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL
BEGIN
    RAISERROR(N'019 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 018.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Productos ------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodProducts (
        FoodProductId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodProducts PRIMARY KEY,
        Source NVARCHAR(10) NOT NULL CONSTRAINT CK_FoodProducts_Source CHECK (Source IN (N'off', N'generic', N'custom')),
        SourceKey NVARCHAR(40) NOT NULL,
        UserId INT NULL CONSTRAINT FK_FoodProducts_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        Barcode NVARCHAR(14) NULL,
        Name NVARCHAR(150) NOT NULL,
        Brand NVARCHAR(100) NULL,
        Kcal DECIMAL(5,1) NOT NULL,
        Protein DECIMAL(4,1) NOT NULL,
        Carbs DECIMAL(4,1) NOT NULL,
        Fat DECIMAL(4,1) NOT NULL,
        Sugar DECIMAL(4,1) NULL,
        Fiber DECIMAL(4,1) NULL,
        Salt DECIMAL(5,2) NULL,
        ServingGrams DECIMAL(5,1) NULL,
        ServingText NVARCHAR(60) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodProducts_Created DEFAULT (SYSDATETIME()),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodProducts_Updated DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_FoodProducts_Values CHECK (Kcal BETWEEN 0 AND 900 AND Protein BETWEEN 0 AND 100 AND Carbs BETWEEN 0 AND 100
            AND Fat BETWEEN 0 AND 100 AND (ServingGrams IS NULL OR ServingGrams > 0)),
        CONSTRAINT CK_FoodProducts_Owner CHECK ((Source = N'custom' AND UserId IS NOT NULL)
            OR (Source <> N'custom' AND UserId IS NULL))
    );
    PRINT N'Creada tabla dbo.FoodProducts';
END
GO

IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_FoodProducts_Source' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
BEGIN
    CREATE UNIQUE INDEX UX_FoodProducts_Source ON dbo.FoodProducts(Source, SourceKey);
    PRINT N'Creado índice UX_FoodProducts_Source';
END
GO

IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_Barcode' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
BEGIN
    CREATE INDEX IX_FoodProducts_Barcode ON dbo.FoodProducts(Barcode);
    PRINT N'Creado índice IX_FoodProducts_Barcode';
END
GO

IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_User' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
BEGIN
    CREATE INDEX IX_FoodProducts_User ON dbo.FoodProducts(UserId);
    PRINT N'Creado índice IX_FoodProducts_User';
END
GO

-- Comidas apuntadas ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodEntries (
        FoodEntryId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FoodEntries PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_FoodEntries_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        EntryDate DATE NOT NULL,
        Meal TINYINT NOT NULL CONSTRAINT CK_FoodEntries_Meal CHECK (Meal BETWEEN 1 AND 4),
        FoodProductId INT NULL,
        Name NVARCHAR(150) NOT NULL,
        Brand NVARCHAR(100) NULL,
        Grams DECIMAL(6,1) NOT NULL CONSTRAINT CK_FoodEntries_Grams CHECK (Grams > 0 AND Grams <= 5000),
        Kcal DECIMAL(7,1) NOT NULL,
        Protein DECIMAL(6,1) NOT NULL,
        Carbs DECIMAL(6,1) NOT NULL,
        Fat DECIMAL(6,1) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodEntries_Created DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_FoodEntries_Values CHECK (Kcal >= 0 AND Protein >= 0 AND Carbs >= 0 AND Fat >= 0)
    );
    PRINT N'Creada tabla dbo.FoodEntries';
END
GO

IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Date' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
BEGIN
    CREATE INDEX IX_FoodEntries_User_Date ON dbo.FoodEntries(UserId, EntryDate);
    PRINT N'Creado índice IX_FoodEntries_User_Date';
END
GO

IF OBJECT_ID(N'dbo.FoodEntries', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Product' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
BEGIN
    CREATE INDEX IX_FoodEntries_User_Product ON dbo.FoodEntries(UserId, FoodProductId);
    PRINT N'Creado índice IX_FoodEntries_User_Product';
END
GO

-- Objetivo diario ------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodGoals', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FoodGoals (
        UserId INT NOT NULL CONSTRAINT PK_FoodGoals PRIMARY KEY
            CONSTRAINT FK_FoodGoals_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        DailyKcal INT NOT NULL CONSTRAINT CK_FoodGoals_Kcal CHECK (DailyKcal BETWEEN 1000 AND 6000),
        ProteinPct TINYINT NOT NULL,
        CarbsPct TINYINT NOT NULL,
        FatPct TINYINT NOT NULL,
        SubtractExercise BIT NOT NULL CONSTRAINT DF_FoodGoals_Subtract DEFAULT (1),
        UpdatedAt DATETIME2 NOT NULL CONSTRAINT DF_FoodGoals_Updated DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_FoodGoals_Macros CHECK (ProteinPct BETWEEN 5 AND 70 AND CarbsPct BETWEEN 5 AND 80
            AND FatPct BETWEEN 5 AND 70 AND ProteinPct + CarbsPct + FatPct = 100)
    );
    PRINT N'Creada tabla dbo.FoodGoals';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.FoodProducts', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodEntries', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FoodGoals', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodProducts_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodEntries_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_FoodGoals_Users', N'F') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodProducts_Values', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodProducts_Owner', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodEntries_Meal', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodEntries_Grams', N'C') IS NULL
   OR OBJECT_ID(N'dbo.CK_FoodGoals_Macros', N'C') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_FoodProducts_Source' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_Barcode' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodProducts_User' AND object_id = OBJECT_ID(N'dbo.FoodProducts'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Date' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FoodEntries_User_Product' AND object_id = OBJECT_ID(N'dbo.FoodEntries'))
BEGIN
    RAISERROR(N'019 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'019')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'019', N'MA''S FOOD TRUCKER: productos, comidas y objetivo diario');
    PRINT N'019 aplicado correctamente.';
END
ELSE
    PRINT N'019 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

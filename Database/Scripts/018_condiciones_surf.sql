/* =============================================================================
   FORJA · Script 018 · Condiciones de las sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-16
   Requiere: 001 a 017.
   Cambios:
     · dbo.SurfConditions (1 fila por sesión de surf): resumen diurno (7-20 h,
       hora local del spot) de olas (altura media y máxima, periodo, dirección),
       mar de fondo, viento (media, rachas, dirección en grados y en texto) y
       temperatura del agua. Datos de Open-Meteo (CC BY 4.0).
     · dbo.SurfTides: pleamares y bajamares del día en el spot (aproximadas).
     · Se borran en cascada con la sesión de surf.

   Datos existentes: no se modifican (las sesiones antiguas no tienen condiciones;
   la app las completa sola si tienen coordenadas).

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

PRINT N'== 018 · Condiciones de las sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL OR COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL
BEGIN
    RAISERROR(N'018 · Falta dbo.SurfSessions con el spot: ejecuta antes los scripts 001 a 017.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Condiciones del día -------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurfConditions (
        SurfSessionId INT NOT NULL CONSTRAINT PK_SurfConditions PRIMARY KEY
            CONSTRAINT FK_SurfConditions_Sessions REFERENCES dbo.SurfSessions(SurfSessionId) ON DELETE CASCADE,
        WaveHeight DECIMAL(4,2) NULL,
        WaveHeightMax DECIMAL(4,2) NULL,
        WavePeriod DECIMAL(4,1) NULL,
        WaveDirection SMALLINT NULL,
        SwellHeight DECIMAL(4,2) NULL,
        SwellPeriod DECIMAL(4,1) NULL,
        SwellDirection SMALLINT NULL,
        WindSpeed DECIMAL(5,1) NULL,
        WindGusts DECIMAL(5,1) NULL,
        WindDirection SMALLINT NULL,
        WindDirectionText NVARCHAR(3) NULL,
        WaterTemperature DECIMAL(4,1) NULL,
        Source NVARCHAR(40) NOT NULL CONSTRAINT DF_SurfConditions_Source DEFAULT (N'Open-Meteo'),
        FetchedAt DATETIME2 NOT NULL CONSTRAINT DF_SurfConditions_Fetched DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_SurfConditions_Directions CHECK (
            (WaveDirection IS NULL OR WaveDirection BETWEEN 0 AND 359) AND
            (SwellDirection IS NULL OR SwellDirection BETWEEN 0 AND 359) AND
            (WindDirection IS NULL OR WindDirection BETWEEN 0 AND 359))
    );
    PRINT N'Creada tabla dbo.SurfConditions';
END
GO

-- Mareas del día ------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfTides', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurfTides (
        SurfTideId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SurfTides PRIMARY KEY,
        SurfSessionId INT NOT NULL CONSTRAINT FK_SurfTides_Conditions REFERENCES dbo.SurfConditions(SurfSessionId) ON DELETE CASCADE,
        TideTime DATETIME2(0) NOT NULL,
        HeightMeters DECIMAL(4,2) NOT NULL,
        IsHigh BIT NOT NULL
    );
    CREATE INDEX IX_SurfTides_Session ON dbo.SurfTides(SurfSessionId, TideTime);
    PRINT N'Creada tabla dbo.SurfTides';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfConditions', N'U') IS NULL
   OR OBJECT_ID(N'dbo.SurfTides', N'U') IS NULL
   OR OBJECT_ID(N'dbo.FK_SurfConditions_Sessions', N'F') IS NULL
   OR OBJECT_ID(N'dbo.FK_SurfTides_Conditions', N'F') IS NULL
   OR OBJECT_ID(N'dbo.CK_SurfConditions_Directions', N'C') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurfTides_Session' AND object_id = OBJECT_ID(N'dbo.SurfTides'))
BEGIN
    RAISERROR(N'018 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'018')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'018', N'Condiciones de las sesiones de surf');
    PRINT N'018 aplicado correctamente.';
END
ELSE
    PRINT N'018 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

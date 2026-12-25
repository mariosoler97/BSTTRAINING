/* =============================================================================
   FORJA · Script 033 · Energía de las olas en las sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-25
   Requiere: 001 a 032.
   Cambios:
     · dbo.SurfSessions.WaveEnergy (INT NULL, 0-99999): energía en kJ.
     · dbo.SurfSessions.WaveEnergySource (NVARCHAR(10) NULL): franja de Surf-Forecast
       (AM, PM, Night) o manual.

   Datos existentes: las sesiones que ya hay quedan en NULL (sin energía).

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

PRINT N'== 033 · Energía de las olas en las sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL OR OBJECT_ID(N'dbo.FavoriteDays', N'U') IS NULL
BEGIN
    RAISERROR(N'033 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 032.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergy') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD WaveEnergy INT NULL
        CONSTRAINT CK_SurfSessions_WaveEnergy CHECK (WaveEnergy BETWEEN 0 AND 99999);
    PRINT N'Añadida columna dbo.SurfSessions.WaveEnergy';
END
GO

IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergySource') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD WaveEnergySource NVARCHAR(10) NULL;
    PRINT N'Añadida columna dbo.SurfSessions.WaveEnergySource';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergy') IS NULL OR COL_LENGTH(N'dbo.SurfSessions', N'WaveEnergySource') IS NULL
BEGIN
    RAISERROR(N'033 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'033')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'033', N'Energía de las olas en las sesiones de surf (SurfSessions.WaveEnergy y WaveEnergySource)');
    PRINT N'033 aplicado correctamente.';
END
ELSE
    PRINT N'033 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

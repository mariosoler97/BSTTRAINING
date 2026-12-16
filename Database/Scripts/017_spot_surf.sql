/* =============================================================================
   FORJA · Script 017 · Spot de las sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-16
   Requiere: 001 a 016.
   Cambios:
     · dbo.SurfSessions.SpotKey (NVARCHAR(40) NULL): clave del spot de la lista
       propia de la app (p. ej. 'bakio'). NULL = otro sitio o sesión antigua.
     · dbo.SurfSessions.SpotLatitude / SpotLongitude (DECIMAL(8,5) NULL):
       coordenadas del spot elegido en el mapa.
     · CK_SurfSessions_Coords: las dos coordenadas van juntas y en rango.

   Datos existentes: no se modifican (las sesiones antiguas quedan con NULL y
   conservan el nombre escrito en Spot).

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

PRINT N'== 017 · Spot de las sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL
BEGIN
    RAISERROR(N'017 · Falta la tabla dbo.SurfSessions: ejecuta antes los scripts 001 a 016.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Columnas del spot ---------------------------------------------------------------------------
IF COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD SpotKey NVARCHAR(40) NULL, SpotLatitude DECIMAL(8,5) NULL, SpotLongitude DECIMAL(8,5) NULL;
    PRINT N'Añadidas columnas SurfSessions.SpotKey, SpotLatitude y SpotLongitude';
END
GO

-- Coordenadas juntas y en rango ---------------------------------------------------------------
IF OBJECT_ID(N'dbo.CK_SurfSessions_Coords', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.SurfSessions ADD CONSTRAINT CK_SurfSessions_Coords CHECK
        ((SpotLatitude IS NULL AND SpotLongitude IS NULL) OR
         (SpotLatitude BETWEEN -90 AND 90 AND SpotLongitude BETWEEN -180 AND 180));
    PRINT N'Añadida restricción CK_SurfSessions_Coords';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.SurfSessions', N'SpotKey') IS NULL
   OR COL_LENGTH(N'dbo.SurfSessions', N'SpotLatitude') IS NULL
   OR COL_LENGTH(N'dbo.SurfSessions', N'SpotLongitude') IS NULL
   OR OBJECT_ID(N'dbo.CK_SurfSessions_Coords', N'C') IS NULL
BEGIN
    RAISERROR(N'017 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'017')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'017', N'Spot de las sesiones de surf');
    PRINT N'017 aplicado correctamente.';
END
ELSE
    PRINT N'017 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

/* =============================================================================
   FORJA · Script 014 · Sesiones de surf
   -----------------------------------------------------------------------------
   Fecha: 2026-12-15
   Requiere: 001 a 013.
   Cambios:
     · Nueva tabla dbo.SurfSessions: sesiones de surf que apunta cada usuario
       (fecha, duración en minutos, intensidad 1-3, spot y nota). Las calorías
       no se guardan: la aplicación las calcula con el peso actual del usuario.
       Constraints PK_SurfSessions, FK_SurfSessions_Users (ON DELETE CASCADE),
       CK_SurfSessions_Duration (5-600), CK_SurfSessions_Intensity (1-3),
       DF_SurfSessions_Intensity, DF_SurfSessions_Created; índice
       IX_SurfSessions_User_Date (UserId, SessionDate).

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

PRINT N'== 014 · Sesiones de surf ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'014 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 013.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Sesiones de surf ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SurfSessions (
        SurfSessionId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SurfSessions PRIMARY KEY,
        UserId INT NOT NULL CONSTRAINT FK_SurfSessions_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        SessionDate DATE NOT NULL,
        DurationMinutes INT NOT NULL CONSTRAINT CK_SurfSessions_Duration CHECK (DurationMinutes BETWEEN 5 AND 600),
        Intensity TINYINT NOT NULL CONSTRAINT DF_SurfSessions_Intensity DEFAULT (2) CONSTRAINT CK_SurfSessions_Intensity CHECK (Intensity BETWEEN 1 AND 3),
        Spot NVARCHAR(80) NULL,
        Notes NVARCHAR(300) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_SurfSessions_Created DEFAULT (SYSDATETIME())
    );
    PRINT N'Creada tabla dbo.SurfSessions';
END
GO

IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurfSessions_User_Date' AND object_id = OBJECT_ID(N'dbo.SurfSessions'))
BEGIN
    CREATE INDEX IX_SurfSessions_User_Date ON dbo.SurfSessions(UserId, SessionDate);
    PRINT N'Creado índice IX_SurfSessions_User_Date';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.SurfSessions', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SurfSessions_Users')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SurfSessions_Duration')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SurfSessions_Intensity')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurfSessions_User_Date' AND object_id = OBJECT_ID(N'dbo.SurfSessions'))
BEGIN
    RAISERROR(N'014 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'014')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'014', N'Sesiones de surf');
    PRINT N'014 aplicado correctamente.';
END
ELSE
    PRINT N'014 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

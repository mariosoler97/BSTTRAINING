/* =============================================================================
   FORJA · Script 002 · Usuarios y planes por usuario
   -----------------------------------------------------------------------------
   Requiere: 001.
   Cambios:
     · Nueva tabla dbo.Users (email, hash de contraseña, datos básicos del perfil,
       preferencia de compartir progreso y control de intentos de login).
     · Nueva columna dbo.Trainings.UserId (NULL) con FK a dbo.Users.
     · El índice único UX_Trainings_WeekStart (una semana por base de datos) se
       sustituye por UX_Trainings_User_WeekStart (una semana por usuario).

   Datos existentes:
     · Los planes que ya existen quedan con UserId = NULL. La aplicación se los
       asigna automáticamente al PRIMER usuario que se registre.
     · Si en producción ya hay usuarios, o prefieres asignarlos a alguien concreto,
       usa el bloque opcional del final (comentado).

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

PRINT N'== 002 · Usuarios y planes por usuario ==';
GO

IF OBJECT_ID(N'dbo.Trainings', N'U') IS NULL
BEGIN
    RAISERROR(N'002 · Falta la tabla dbo.Trainings: ejecuta antes el script 001.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios --------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Email NVARCHAR(256) NOT NULL,
        PasswordHash NVARCHAR(200) NOT NULL,
        DisplayName NVARCHAR(80) NOT NULL CONSTRAINT DF_Users_DisplayName DEFAULT (N''),
        BirthDate DATE NULL,
        Sex NVARCHAR(20) NULL,
        HeightCm INT NULL,
        WeightKg DECIMAL(5,1) NULL,
        FitnessLevel NVARCHAR(20) NULL,
        Goal NVARCHAR(40) NULL,
        ShareProgress BIT NOT NULL CONSTRAINT DF_Users_ShareProgress DEFAULT (1),
        ProfileCompletedAt DATETIME2 NULL,
        FailedLoginCount INT NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT (0),
        LockoutUntil DATETIME2 NULL,
        LastLoginAt DATETIME2 NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME())
    );
    CREATE UNIQUE INDEX UX_Users_Email ON dbo.Users(Email);
    PRINT N'Creada tabla dbo.Users';
END
GO

-- Propietario de cada plan --------------------------------------------------------------
IF COL_LENGTH(N'dbo.Trainings', N'UserId') IS NULL
BEGIN
    ALTER TABLE dbo.Trainings ADD UserId INT NULL CONSTRAINT FK_Trainings_Users REFERENCES dbo.Users(UserId);
    PRINT N'Añadida columna Trainings.UserId';
END
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
BEGIN
    DROP INDEX UX_Trainings_WeekStart ON dbo.Trainings;
    PRINT N'Eliminado índice UX_Trainings_WeekStart';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_User_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
BEGIN
    CREATE UNIQUE INDEX UX_Trainings_User_WeekStart ON dbo.Trainings(UserId, WeekStart);
    PRINT N'Creado índice UX_Trainings_User_WeekStart';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
   OR COL_LENGTH(N'dbo.Trainings', N'UserId') IS NULL
   OR OBJECT_ID(N'dbo.FK_Trainings_Users', N'F') IS NULL
   OR EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Trainings_User_WeekStart' AND object_id = OBJECT_ID(N'dbo.Trainings'))
BEGIN
    RAISERROR(N'002 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'002')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'002', N'Usuarios y planes por usuario');
    PRINT N'002 aplicado correctamente.';
END
ELSE
    PRINT N'002 ya estaba aplicado.';
GO

DECLARE @orphans INT = (SELECT COUNT(*) FROM dbo.Trainings WHERE UserId IS NULL);
IF @orphans > 0
    PRINT N'Aviso: hay ' + CAST(@orphans AS NVARCHAR(10)) + N' plan(es) sin usuario. Se asignarán al primer usuario que se registre (o usa el bloque opcional).';
GO

/* ---- OPCIONAL: asignar los planes sin usuario a una cuenta concreta ----------------
   Descomenta, pon el email de la cuenta (ya registrada) y ejecuta solo este bloque.

DECLARE @Email NVARCHAR(256) = N'tu-email@ejemplo.com';
DECLARE @UserId INT = (SELECT UserId FROM dbo.Users WHERE Email = LOWER(LTRIM(RTRIM(@Email))));
IF @UserId IS NULL
    RAISERROR(N'No existe ningún usuario con ese email.', 16, 1);
ELSE
BEGIN
    UPDATE dbo.Trainings SET UserId = @UserId WHERE UserId IS NULL;
    PRINT CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' plan(es) asignados.';
END
------------------------------------------------------------------------------------- */

SET NOEXEC OFF;
GO

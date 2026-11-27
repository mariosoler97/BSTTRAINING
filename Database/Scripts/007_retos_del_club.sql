/* =============================================================================
   FORJA · Script 007 · Retos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 006.
   Cambios:
     · Nueva tabla dbo.Challenges: retos del club que crea un administrador.
       Metric indica qué se cuenta (sessions = sesiones, minutes = minutos,
       activedays = días activos por persona) y Target el objetivo común entre
       StartDate y EndDate (incluidas). El progreso se calcula a partir de
       dbo.WorkoutSessions; no se guarda.

   Datos existentes: no se modifican (no hay retos al principio).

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

PRINT N'== 007 · Retos del club ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'007 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 006.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Retos del club ------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Challenges', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Challenges (
        ChallengeId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Challenges PRIMARY KEY,
        Title NVARCHAR(100) NOT NULL,
        Description NVARCHAR(300) NULL,
        Metric NVARCHAR(20) NOT NULL CONSTRAINT CK_Challenges_Metric CHECK (Metric IN (N'sessions', N'minutes', N'activedays')),
        Target INT NOT NULL CONSTRAINT CK_Challenges_Target CHECK (Target > 0),
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Challenges_IsActive DEFAULT (1),
        CreatedBy INT NULL CONSTRAINT FK_Challenges_Users REFERENCES dbo.Users(UserId) ON DELETE SET NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Challenges_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_Challenges_Dates CHECK (EndDate >= StartDate)
    );
    CREATE INDEX IX_Challenges_Dates ON dbo.Challenges(StartDate, EndDate);
    PRINT N'Creada tabla Challenges';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Challenges', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Challenges_Dates' AND object_id = OBJECT_ID(N'dbo.Challenges'))
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Challenges_Users')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Challenges_Dates')
BEGIN
    RAISERROR(N'007 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'007')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'007', N'Retos del club');
    PRINT N'007 aplicado correctamente.';
END
ELSE
    PRINT N'007 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

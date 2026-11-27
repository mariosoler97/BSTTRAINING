/* =============================================================================
   FORJA · Script 010 · Eventos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 009.
   Cambios:
     · Nueva tabla dbo.ClubEvents: eventos del club en el calendario de todos
       (p. ej. «local reservado»), entre StartDate y EndDate (incluidas).
       VenueReserved indica que no se puede entrenar en el local; al crear una
       semana se avisa al usuario. NotifyOn es el día en que se avisa a todos: la
       aplicación crea un aviso del club (dbo.Announcements) y guarda su
       AnnouncementId para mantenerlo sincronizado.

   Datos existentes: no se modifican (no hay eventos al principio).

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

PRINT N'== 010 · Eventos del club ==';
GO

IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL
BEGIN
    RAISERROR(N'010 · Falta la tabla dbo.Announcements: ejecuta antes los scripts 001 a 009.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Eventos del club -----------------------------------------------------------------------
IF OBJECT_ID(N'dbo.ClubEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClubEvents (
        EventId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClubEvents PRIMARY KEY,
        Title NVARCHAR(120) NOT NULL,
        Description NVARCHAR(500) NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        VenueReserved BIT NOT NULL CONSTRAINT DF_ClubEvents_VenueReserved DEFAULT (1),
        NotifyOn DATE NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_ClubEvents_IsActive DEFAULT (1),
        AnnouncementId INT NULL CONSTRAINT FK_ClubEvents_Announcements REFERENCES dbo.Announcements(AnnouncementId),
        CreatedBy INT NULL CONSTRAINT FK_ClubEvents_Users REFERENCES dbo.Users(UserId),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_ClubEvents_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_ClubEvents_Dates CHECK (EndDate >= StartDate)
    );
    CREATE INDEX IX_ClubEvents_Dates ON dbo.ClubEvents(StartDate, EndDate);
    PRINT N'Creada tabla ClubEvents';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.ClubEvents', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ClubEvents_Dates' AND object_id = OBJECT_ID(N'dbo.ClubEvents'))
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ClubEvents_Announcements')
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ClubEvents_Dates')
BEGIN
    RAISERROR(N'010 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'010')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'010', N'Eventos del club');
    PRINT N'010 aplicado correctamente.';
END
ELSE
    PRINT N'010 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

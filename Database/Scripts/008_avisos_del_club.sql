/* =============================================================================
   FORJA · Script 008 · Avisos del club
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 a 007.
   Cambios:
     · Nueva tabla dbo.Announcements: avisos que publica un administrador
       («quedada el sábado»). Se ven entre StartsAt y EndsAt (si tiene).
     · Nueva tabla dbo.AnnouncementReads: qué usuario ha visto cada aviso, para
       mostrárselo una sola vez en la ventana de novedades al entrar.
       Se borran solas si se borra el aviso o el usuario (ON DELETE CASCADE).

   Datos existentes: no se modifican (no hay avisos al principio).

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

PRINT N'== 008 · Avisos del club ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    RAISERROR(N'008 · Falta la tabla dbo.Users: ejecuta antes los scripts 001 a 007.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Avisos del club ----------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Announcements (
        AnnouncementId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Announcements PRIMARY KEY,
        Title NVARCHAR(120) NOT NULL,
        Body NVARCHAR(1000) NOT NULL,
        StartsAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_StartsAt DEFAULT (SYSDATETIME()),
        EndsAt DATETIME2 NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Announcements_IsActive DEFAULT (1),
        CreatedBy INT NULL CONSTRAINT FK_Announcements_Users REFERENCES dbo.Users(UserId),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_CreatedAt DEFAULT (SYSDATETIME()),
        CONSTRAINT CK_Announcements_Dates CHECK (EndsAt IS NULL OR EndsAt > StartsAt)
    );
    CREATE INDEX IX_Announcements_Active ON dbo.Announcements(IsActive, StartsAt);
    PRINT N'Creada tabla Announcements';
END
GO

-- Quién ha visto cada aviso -------------------------------------------------------------
IF OBJECT_ID(N'dbo.AnnouncementReads', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnnouncementReads (
        AnnouncementId INT NOT NULL CONSTRAINT FK_AnnouncementReads_Announcements REFERENCES dbo.Announcements(AnnouncementId) ON DELETE CASCADE,
        UserId INT NOT NULL CONSTRAINT FK_AnnouncementReads_Users REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
        ReadAt DATETIME2 NOT NULL CONSTRAINT DF_AnnouncementReads_ReadAt DEFAULT (SYSDATETIME()),
        CONSTRAINT PK_AnnouncementReads PRIMARY KEY (AnnouncementId, UserId)
    );
    PRINT N'Creada tabla AnnouncementReads';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF OBJECT_ID(N'dbo.Announcements', N'U') IS NULL
   OR OBJECT_ID(N'dbo.AnnouncementReads', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Announcements_Active' AND object_id = OBJECT_ID(N'dbo.Announcements'))
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnnouncementReads_Users')
   OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnnouncementReads_Announcements')
BEGIN
    RAISERROR(N'008 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'008')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'008', N'Avisos del club');
    PRINT N'008 aplicado correctamente.';
END
ELSE
    PRINT N'008 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

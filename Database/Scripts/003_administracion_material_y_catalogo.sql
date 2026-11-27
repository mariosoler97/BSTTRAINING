/* =============================================================================
   FORJA · Script 003 · Administración, material y catálogo editable
   -----------------------------------------------------------------------------
   Fecha: 2026-11-27
   Requiere: 001 y 002.
   Cambios:
     · dbo.Users.IsAdmin (BIT, por defecto 0): rol de administrador. Se activa a
       mano en la base de datos (ver el bloque opcional del final). Después, un
       administrador puede nombrar a otros desde la propia aplicación.
     · dbo.Users.IsDisabled (BIT, por defecto 0): cuenta desactivada por un
       administrador (no puede iniciar sesión; sus datos se conservan).
     · Nueva tabla dbo.Equipment: tipos de material gestionables. Cada uno tiene
       un bit (Mask) que usan Exercises.EquipmentMask y Trainings.EquipmentMask.
       Se cargan los cinco tipos iniciales (mancuernas, banca, cajón, comba, barra)
       con los mismos bits que ya usaban los ejercicios y planes existentes.
     · dbo.Exercises.SeedKey (NVARCHAR(120) NULL): nombre original de los ejercicios
       del catálogo inicial, para reconocerlos aunque un admin los renombre.
     · dbo.Exercises.UpdatedAt (DATETIME2 NULL): fecha de la última edición de un
       admin. La aplicación ya no sobrescribe los ejercicios editados al arrancar.

   Datos existentes: no se modifican. SeedKey lo rellena la aplicación al arrancar.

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

PRINT N'== 003 · Administración, material y catálogo editable ==';
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.Exercises', N'U') IS NULL
BEGIN
    RAISERROR(N'003 · Faltan las tablas dbo.Users o dbo.Exercises: ejecuta antes los scripts 001 y 002.', 16, 1);
    SET NOEXEC ON;
END
GO

-- Usuarios: rol de administrador y cuentas desactivadas --------------------------------
IF COL_LENGTH(N'dbo.Users', N'IsAdmin') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD IsAdmin BIT NOT NULL CONSTRAINT DF_Users_IsAdmin DEFAULT (0);
    PRINT N'Añadida columna Users.IsAdmin';
END
GO

IF COL_LENGTH(N'dbo.Users', N'IsDisabled') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD IsDisabled BIT NOT NULL CONSTRAINT DF_Users_IsDisabled DEFAULT (0);
    PRINT N'Añadida columna Users.IsDisabled';
END
GO

-- Material ------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Equipment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Equipment (
        EquipmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Equipment PRIMARY KEY,
        Name NVARCHAR(60) NOT NULL,
        Description NVARCHAR(200) NULL,
        Mask INT NOT NULL,
        SortOrder INT NOT NULL CONSTRAINT DF_Equipment_SortOrder DEFAULT (0),
        IsActive BIT NOT NULL CONSTRAINT DF_Equipment_IsActive DEFAULT (1),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Equipment_CreatedAt DEFAULT (SYSDATETIME())
    );
    CREATE UNIQUE INDEX UX_Equipment_Mask ON dbo.Equipment(Mask);
    CREATE UNIQUE INDEX UX_Equipment_Name ON dbo.Equipment(Name);
    PRINT N'Creada tabla dbo.Equipment';
END
GO

-- Material inicial (mismos bits que ya usan ejercicios y planes). No toca filas existentes.
INSERT INTO dbo.Equipment (Name, Description, Mask, SortOrder, IsActive)
SELECT v.Name, v.Description, v.Mask, v.SortOrder, 1
FROM (VALUES
    (N'Mancuernas',        N'Goblet, zancadas, remo, press y trabajo metabólico.',   1, 10),
    (N'Banca',             N'Press, aperturas, fondos, step y apoyo para búlgaras.', 2, 20),
    (N'Cajón pliométrico', N'Saltos, step-ups, flexiones declinadas y potencia.',    4, 30),
    (N'Comba',             N'Calentamiento, dobles, ritmo y trabajo de boxeo.',      8, 40),
    (N'Barra',             N'Fuerza, remo, press, peso muerto y potencia.',          16, 50)
) AS v(Name, Description, Mask, SortOrder)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Equipment e WHERE e.Mask = v.Mask)
  AND NOT EXISTS (SELECT 1 FROM dbo.Equipment e WHERE e.Name = v.Name);
IF @@ROWCOUNT > 0 PRINT N'Cargado el material inicial';
GO

-- Catálogo de ejercicios editable --------------------------------------------------------
IF COL_LENGTH(N'dbo.Exercises', N'SeedKey') IS NULL
BEGIN
    ALTER TABLE dbo.Exercises ADD SeedKey NVARCHAR(120) NULL;
    PRINT N'Añadida columna Exercises.SeedKey';
END
GO

IF COL_LENGTH(N'dbo.Exercises', N'UpdatedAt') IS NULL
BEGIN
    ALTER TABLE dbo.Exercises ADD UpdatedAt DATETIME2 NULL;
    PRINT N'Añadida columna Exercises.UpdatedAt';
END
GO

-- Verificación y registro -------------------------------------------------------------
IF COL_LENGTH(N'dbo.Users', N'IsAdmin') IS NULL
   OR COL_LENGTH(N'dbo.Users', N'IsDisabled') IS NULL
   OR OBJECT_ID(N'dbo.Equipment', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Equipment_Mask' AND object_id = OBJECT_ID(N'dbo.Equipment'))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Equipment_Name' AND object_id = OBJECT_ID(N'dbo.Equipment'))
   OR (SELECT COUNT(*) FROM dbo.Equipment WHERE Mask IN (1, 2, 4, 8, 16)) < 5
   OR COL_LENGTH(N'dbo.Exercises', N'SeedKey') IS NULL
   OR COL_LENGTH(N'dbo.Exercises', N'UpdatedAt') IS NULL
BEGIN
    RAISERROR(N'003 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'003')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'003', N'Administración, material y catálogo editable');
    PRINT N'003 aplicado correctamente.';
END
ELSE
    PRINT N'003 ya estaba aplicado.';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE IsAdmin = 1)
    PRINT N'Aviso: todavía no hay ningún administrador. Usa el bloque opcional de abajo para nombrar el primero.';
GO

/* ---- OPCIONAL: nombrar administrador a una cuenta (ya registrada) -----------------
   Descomenta, pon el email de la cuenta y ejecuta solo este bloque.
   Para quitar el permiso, cambia IsAdmin = 1 por IsAdmin = 0.

DECLARE @Email NVARCHAR(256) = N'tu-email@ejemplo.com';
UPDATE dbo.Users SET IsAdmin = 1 WHERE Email = LOWER(LTRIM(RTRIM(@Email)));
IF @@ROWCOUNT = 0
    RAISERROR(N'No existe ningún usuario con ese email.', 16, 1);
ELSE
    PRINT N'Hecho. El usuario verá el menú Admin la próxima vez que cargue una página.';
------------------------------------------------------------------------------------- */

SET NOEXEC OFF;
GO

/* =============================================================================
   FORJA · Script 030 · Saco de boxeo
   -----------------------------------------------------------------------------
   Fecha: 2026-12-24
   Requiere: 001 a 029.
   Cambios:
     · dbo.Equipment: material «Saco de boxeo» (Mask = 32).
   Los cinco ejercicios de saco los carga la aplicación al arrancar (catálogo).

   Datos existentes: no cambia ninguna fila. Si el bit 32 o el nombre ya existen,
   no se añade nada.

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

PRINT N'== 030 · Saco de boxeo ==';
GO

IF OBJECT_ID(N'dbo.Equipment', N'U') IS NULL OR OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL
BEGIN
    RAISERROR(N'030 · Faltan tablas de versiones anteriores: ejecuta antes los scripts 001 a 029.', 16, 1);
    SET NOEXEC ON;
END
GO

INSERT INTO dbo.Equipment (Name, Description, Mask, SortOrder, IsActive)
SELECT N'Saco de boxeo', N'Asaltos de 3 minutos en los entrenamientos de boxeo.', 32, 60, 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Mask = 32)
  AND NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Name = N'Saco de boxeo');
IF @@ROWCOUNT > 0 PRINT N'Añadido el material Saco de boxeo';
GO

-- Verificación y registro -------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM dbo.Equipment WHERE Mask = 32)
BEGIN
    RAISERROR(N'030 · La verificación ha fallado: revisa los errores anteriores y vuelve a ejecutar el script.', 16, 1);
END
ELSE IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = N'030')
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description) VALUES (N'030', N'Material Saco de boxeo (Equipment.Mask = 32)');
    PRINT N'030 aplicado correctamente.';
END
ELSE
    PRINT N'030 ya estaba aplicado.';
GO

SET NOEXEC OFF;
GO

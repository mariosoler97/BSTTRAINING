# Scripts de base de datos (producción)

La aplicación crea y actualiza el esquema sola al arrancar (`Data/DatabaseInitializer.vb`). Estos scripts sirven para aplicar los mismos cambios **a mano en producción**, por ejemplo si el usuario de la aplicación no tiene permisos para modificar tablas o si prefieres revisar los cambios antes.

## Contenido

| Archivo | Para qué |
|---|---|
| `Scripts/NNN_descripcion.sql` | Un script por cada cambio de base de datos, numerado en orden. |
| `FORJA_completo.sql` | Todos los scripts anteriores juntos, en orden. Úsalo si no sabes qué te falta. |
| `generar-script-completo.ps1` | Regenera `FORJA_completo.sql` a partir de `Scripts/`. |

## Cómo aplicar

1. Haz una copia de seguridad de la base de datos de producción.
2. Abre el script en SSMS, **selecciona la base de datos de FORJA** (los scripts se niegan a ejecutarse en `master`) y ejecútalo.
3. Revisa la pestaña *Mensajes*: cada script termina con `NNN aplicado correctamente.` o `NNN ya estaba aplicado.`

Para ver qué hay aplicado en una base de datos:

```sql
SELECT * FROM dbo.SchemaVersions ORDER BY Version;
```

Todos los scripts son **idempotentes**: comprueban cada paso antes de hacerlo, así que ejecutarlos dos veces no hace nada. Si uno falla a medias, corrige la causa y vuelve a ejecutarlo.

Desde línea de comandos:

```powershell
sqlcmd -S SERVIDOR -d NOMBRE_BD -E -I -b -i "Database\FORJA_completo.sql"
```

(`-I` activa `QUOTED_IDENTIFIER`, `-b` para en el primer error; usa `-U usuario -P ...` en lugar de `-E` si no usas autenticación de Windows.)

## Historial

| Versión | Script | Cambio |
|---|---|---|
| 001 | `001_esquema_base.sql` | Tablas originales: ejercicios, planes, días, bloques, ejercicios del plan, sesiones. Tabla `SchemaVersions`. |
| 002 | `002_usuarios_y_planes_por_usuario.sql` | Tabla `Users`, `Trainings.UserId` y semana única por usuario. Los planes antiguos los hereda el primer usuario registrado (o asígnalos con el bloque opcional del script). |
| 003 | `003_administracion_material_y_catalogo.sql` | `Users.IsAdmin` y `Users.IsDisabled`; tabla `Equipment` con los 5 tipos de material iniciales; `Exercises.SeedKey` y `Exercises.UpdatedAt` para que el catálogo sea editable. El primer administrador se nombra con el bloque opcional del script. |

## Datos que no van en los scripts

- **Catálogo de ejercicios** (`dbo.Exercises`): lo inserta/actualiza la aplicación en cada arranque desde `Data/SeedExercises.vb`. Desde la 003 no toca los ejercicios que un administrador ha editado (`UpdatedAt`) ni su estado activo, y reconoce los renombrados por `SeedKey`.
- **Material** (`dbo.Equipment`): los 5 tipos iniciales los cargan tanto el script 003 como la aplicación; los que añade un administrador viven solo en la base de datos.

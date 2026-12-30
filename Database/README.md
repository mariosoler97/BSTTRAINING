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
| 004 | `004_novedades_por_usuario.sql` | `Users.LastSeenVersion`: última versión cuyas novedades ha visto cada usuario (ventana de novedades al entrar). |
| 005 | `005_valoracion_de_sesiones.sql` | `WorkoutSessions.Effort` (esfuerzo percibido 1-10, con `CK_WorkoutSessions_Effort`) y `WorkoutSessions.Notes` (nota de la sesión). |
| 006 | `006_video_de_ejercicios.sql` | `Exercises.MediaUrl`: vídeo o imagen de demostración de cada ejercicio (lo pone un administrador). |
| 007 | `007_retos_del_club.sql` | Tabla `Challenges`: retos del club (sesiones, minutos o días activos entre dos fechas) que crea un administrador. |
| 008 | `008_avisos_del_club.sql` | Tablas `Announcements` (avisos del club que publica un administrador) y `AnnouncementReads` (quién ha visto cada aviso). |
| 009 | `009_contrasena_temporal.sql` | `Users.MustChangePassword`: quien entra con la contraseña temporal que da un administrador tiene que cambiarla antes de seguir. |
| 010 | `010_eventos_del_club.sql` | Tabla `ClubEvents`: eventos del club en el calendario de todos (p. ej. local reservado), con su aviso opcional (enlazado a `Announcements`). |
| 011 | `011_registro_de_errores.sql` | Tabla `ErrorLog`: errores de la aplicación para revisarlos en Administración → Errores (90 días). |
| 012 | `012_entrenamientos_del_club.sql` | Tablas `ClubWorkouts` y `ClubWorkoutExercises` (entrenamiento del día que propone el club) y `TrainingDays.ClubWorkoutId` (copia en el plan de cada usuario). |
| 013 | `013_suspender_entrenamientos.sql` | Columna `TrainingDays.IsSuspended` (entrenamiento suspendido por el usuario; mover de día solo cambia `TrainingDate`). |
| 014 | `014_sesiones_surf.sql` | Tabla `SurfSessions` (sesiones de surf de cada usuario: fecha, duración, intensidad 1-3, spot y nota). |
| 015 | `015_token_api.sql` | Columnas `Users.ApiTokenHash`, `ApiTokenCreatedAt` y `ApiTokenLastUsedAt` (token personal de la API; solo se guarda su hash). |
| 016 | `016_descanso_entrenos_club.sql` | Columna `ClubWorkouts.RestSeconds` (descanso entre series de un entrenamiento del club; NULL = el del catálogo; `CK_ClubWorkouts_Rest`, 0-60 s). |
| 017 | `017_spot_surf.sql` | Columnas `SurfSessions.SpotKey`, `SpotLatitude` y `SpotLongitude` (spot elegido en el mapa; `CK_SurfSessions_Coords`). |
| 018 | `018_condiciones_surf.sql` | Tablas `SurfConditions` (olas, mar de fondo, viento y agua del día en el spot, Open-Meteo) y `SurfTides` (pleamares y bajamares), en cascada con `SurfSessions`. |
| 019 | `019_food_trucker.sql` | Tablas de MA'S FOOD TRUCKER: `FoodProducts` (productos por 100 g: copias de Open Food Facts y de la lista propia, y alimentos de cada usuario), `FoodEntries` (lo que apunta cada usuario en cada comida) y `FoodGoals` (objetivo diario y macros), en cascada con `Users`. Índices sin filtro. |
| 020 | `020_ejercicios_eliminados.sql` | Tabla `DeletedExercises`: copia de cada ejercicio que un administrador elimina del catálogo (con en cuántos planes estaba, cuándo y quién). Los planes se quedan como estaban; solo se pone `TrainingExercises.ExerciseId` a NULL. |
| 021 | `021_descanso_entre_bloques.sql` | Columna `TrainingBlocks.RestAfterSeconds`: descanso después de cada bloque, antes del siguiente (0-600 s, por defecto 120 = 2 min; `CK_TrainingBlocks_RestAfter`). Los bloques que ya hay toman 2 min. |
| 022 | `022_food_cheat_days.sql` | Tabla `FoodCheatDays` (MA'S FOOD TRACKER): días que cada usuario marca como «cheat day» (cuentan como 3.500 kcal, sin macros); PK `(UserId, CheatDate)`, en cascada con `Users`. |
| 023 | `023_food_fiber_sugar_salt.sql` | Columnas `Fiber`, `Sugar` y `Salt` (NULL) en `FoodEntries` (MA'S FOOD TRACKER): fibra, azúcares y sal de lo apuntado, copia por cantidad como kcal y macros. |
| 024 | `024_food_weights.sql` | Tabla `FoodWeights` (MA'S FOOD TRACKER): pesadas de cada usuario, una por día (`PK (UserId, WeighDate)`, de 30 a 300 kg con `CK_FoodWeights_Weight`), en cascada con `Users`. |
| 025 | `025_food_catalog_syncs.sql` | Tabla `FoodCatalogSyncs` (MA'S FOOD TRACKER): cada actualización semanal del catálogo de productos de Open Food Facts que lanza la app al entrar un administrador (productos nuevos y puestos al día, página por la que sigue; `StartedBy` con `ON DELETE SET NULL`). |
| 026 | `026_bloques_favoritos.sql` | Tablas `FavoriteBlocks` y `FavoriteBlockExercises`: bloques que cada usuario guarda para añadirlos a otros entrenamientos (copia completa; uno por contenido, `UQ_FavoriteBlocks_UserKey`), en cascada con `Users`. `ExerciseId` pasa a NULL si se elimina el ejercicio del catálogo. |
| 027 | `027_material_de_bloque.sql` | Columna `EquipmentMask` (NULL) en `TrainingBlocks` y `FavoriteBlocks`: material de un bloque elegido a mano (bits de `Equipment.Mask`; 0 = sin material; NULL = el de sus ejercicios). |
| 028 | `028_entrenar_en_pareja.sql` | Columnas `TrainingDays.PairEquipmentMask` (material del que hay para los dos) y `TrainingExercises.PairMode` (1 = Synchro, 2 = I go, you go; NULL = automático). |
| 029 | `029_tiempo_antes_del_primer_bloque.sql` | Columna `TrainingDays.StartRestSeconds` (0-600 s, 60 por defecto): cuenta atrás antes del primer bloque. Los días que ya existen quedan con 60. |
| 030 | `030_saco_de_boxeo.sql` | Material «Saco de boxeo» en `Equipment` (`Mask` = 32). Sus cinco ejercicios los carga la aplicación con el catálogo. |
| 031 | `031_material_de_un_dia.sql` | Columna `TrainingDays.EquipmentMask` (NULL): material elegido para un día concreto (NULL = el de su semana). |
| 032 | `032_dias_favoritos.sql` | Tablas `FavoriteDays`, `FavoriteDayBlocks` y `FavoriteDayExercises`: entrenamientos enteros que cada usuario guarda para ponerlos en otros días (copia completa; uno por contenido, `UQ_FavoriteDays_UserKey`), en cascada con `Users`. |
| 033 | `033_energia_de_las_olas.sql` | `SurfSessions.WaveEnergy` (kJ, 0-99999) y `WaveEnergySource` (`AM`, `PM`, `Night` de Surf-Forecast o `manual`); NULL = sin energía. |
| 034 | `034_tiempo_limite.sql` | Columna `TimeCapSeconds` (NULL, 15-300 s) en `TrainingExercises`, `FavoriteBlockExercises` y `FavoriteDayExercises`: tiempo límite de cada serie por repeticiones en vez de descanso (NULL = con descanso). |
| 035 | `035_planes_por_defecto.sql` | Tabla `PlanTemplates`: tipos de sesión y entrenamientos de prueba cambiados por un administrador (contenido en JSON; sin fila, el de la aplicación). |
| 036 | `036_mensaje_de_la_pausa.sql` | Columna `PrepMessage` (NVARCHAR(60), NULL) en `TrainingBlocks`, `FavoriteBlocks` y `FavoriteDayBlocks`: mensaje de la pausa de antes de ese bloque (NULL = sin mensaje). |

## Datos que no van en los scripts

- **Catálogo de ejercicios** (`dbo.Exercises`): lo inserta/actualiza la aplicación en cada arranque desde `Data/SeedExercises.vb`. Desde la 003 no toca los ejercicios que un administrador ha editado (`UpdatedAt`) ni su estado activo, y reconoce los renombrados por `SeedKey`. Desde la 020 no vuelve a crear los que un administrador ha eliminado (`DeletedExercises`).
- **Material** (`dbo.Equipment`): los 6 tipos iniciales los cargan tanto los scripts 003 y 030 como la aplicación; los que añade un administrador viven solo en la base de datos.

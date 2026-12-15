# CLAUDE.md

**BST Training** (club de surf Bakio Surf Taldea): aplicación web de **entrenamientos funcionales**: genera la planificación de la semana siguiente según el material disponible, guía cada sesión con un temporizador y guarda el historial en un calendario.

Idioma: interfaz y textos en **español**; código (clases, métodos, variables, tablas) en **inglés**.

## Stack

* **.NET Framework 4.8.1**, **ASP.NET Web Forms** en **VB.NET** (proyecto `TESTOPENCLAUDE.vbproj`; `.aspx` + code-behind `.aspx.vb` + `.aspx.designer.vb`, Master Page `Site.Master`). **No es C# ni MVC**: no crear archivos `.cs`, controladores ni vistas Razor.
* **SQL Server** local. Acceso a datos con **ADO.NET** (`System.Data.SqlClient`) a través de la clase `Db` (`Data/Db.vb`). **No se usa Entity Framework.**
* Frontend: **Bootstrap 5** + JavaScript vanilla. Estilos propios en `Content/app.css`: **tema claro** (fondos blancos) con los colores del logo, siempre mediante las variables de `:root` (`--accent` azul de botones/enlaces, `--ocean` = azul del logo `#3b87b4`, `--sand` = arena del logo `#c5af86` y `--sand-ink` para texto, `--text` azul marino, `--orange` preparación, `--green` completado). Logo: `logo-bst-training-dark*.png` (letras azul marino) sobre fondo claro; `logo-bst-training.png` (letras blancas) solo sobre fondos oscuros. El logo ya incluye "BST Training" y "bakio surf taldea": no repetir el nombre en texto junto a él. Los iconos (`icon-bst-*.png`, `favicon.ico`) llevan el logo completo de BST Training (letras blancas) sobre fondo `#06121e`, cuadrados y **sin transparencia** (iOS redondea las esquinas y pinta lo transparente); al cambiarlos subir el `?v=` del `manifest.webmanifest`. Enlazar CSS/JS propios con `TESTOPENCLAUDE.AppAssets.Url("~/...")` para que el navegador no use versiones en caché.
* Modo escritorio/móvil (`body.view-desktop` / `body.view-mobile`): se detecta solo con `Services/DeviceDetector.vb` (cookie del navegador `forja_view_auto`, cabecera `Sec-CH-UA-Mobile`, agente de usuario; tabletas = escritorio) y lo confirma el script inline al inicio de `<body>` en `Site.Master`. No usar `Request.Browser.IsMobileDevice`. Una elección manual distinta del dispositivo se guarda en la cookie `forja_view`.
* **Modo proyector**: `html.is-projector` agranda temporizadores, anillos, textos y botones de los reproductores (`Day`, `Guest`, `Timer`). Lo pone el script del `<head>` de `Site.Master` si existe la cookie `bst_projector=1` (1 año, por dispositivo; el usuario decidió no usar IP ni BD); se cambia con cualquier `[data-projector-toggle]` (alterna; el del reproductor) o `[data-projector-set="0|1"]` (selector «Normal / Proyector» del pie) (`app.js`). Los enlaces a `Remote.aspx` llevan la clase `remote-entry`: solo se ven en el móvil y nunca en modo proyector. En escritorio, el reproductor de sesión muestra al lado la animación del ejercicio o, si no tiene, su descripción (`#wpSide`; en el descanso, la del siguiente).
* **Mando del proyector**: en modo proyector `Scripts/remote-link.js` (cargado en `Site.Master`) abre una sesión con código de 4 cifras (`Remote.aspx/OpenLink`; código y clave en `sessionStorage`), publica cada segundo el estado del reproductor visible y ejecuta las órdenes pulsando el botón si está visible (sin `confirm`: se confirma en el móvil). El móvil usa `Remote.aspx` (pública, en `GuestPages`) + `Scripts/remote-control.js`. Estado y órdenes solo en memoria (`Services/RemoteControl.vb`: lista cerrada de órdenes, caducidad 30 min, límite de intentos por IP); **nunca en BD**. Un botón nuevo del reproductor que deba poder pulsarse desde el móvil se añade a `RemoteControl.AllowedCommands`. El código se ve siempre en modo proyector (en `Login.aspx`, en grande: `[data-remote-code]`). **Sesión en el proyector**: el móvil con sesión llama a `LoginProjector` (el `UserId` sale de su cookie, nunca del cliente); el proyector lo recoge en `SyncLink` → `ClaimLogin` (exige su clave secreta, un solo uso, 60 s) con cookie **no persistente**; la orden `logout` llama a `SignOutProjector`. Sin sesión en el móvil se va a `Login.aspx?ReturnUrl=/Remote.aspx?login=1`, que la abre sola al volver.
* **Tema claro / oscuro**: el script del `<head>` de `Site.Master` pone `html[data-theme]` (preferencia `bst_theme` en localStorage; selector en el pie). Todos los colores de `app.css` van en variables de `:root` (incluidos los canales `--ink-rgb`, `--paper-rgb`, `--shadow-rgb` para los `rgba(...)`) y `:root[data-theme="dark"]` las redefine. El tema **GTA VI** (paleta del logo: rosa→naranja sobre violeta) es un oscuro con `data-skin="gta"` que solo cambia variables y algunos degradados (`--gta-sunset`); preferencias válidas: `auto`, `light`, `dark`, `gta`. **No escribir colores fijos** (`#fff`, `rgba(18, 48, 74, …)`…) en CSS nuevo: usar las variables. Logos: clases `logo-on-light` / `logo-on-dark`.
* **App instalable (PWA)**: `manifest.webmanifest`, `sw.js` (registrado desde `app.js` con `?v=<versión>`) y `Offline.html`. El service worker **nunca** guarda páginas con datos personales: solo estáticos y copias **anónimas** de `Timer.aspx` y `Guest.aspx`. Si una página nueva debe funcionar sin conexión, tiene que ser pública y no usar la BD.
* Bootstrap se carga al final de `Site.Master`: el JS de una página que use `bootstrap.*` debe iniciarse en `DOMContentLoaded`, y los modales que estén dentro de `.app-shell` se mueven a `<body>`.
* No añadir paquetes NuGet sin necesidad. Si hace falta uno, decirlo antes.

## Estructura

* `Models/Models.vb`: modelos (`Training`, `TrainingDay`, `TrainingBlock`, `TrainingExercise`, `ExerciseCatalogItem`, `EquipmentOption`, `SessionSummary`, `CalendarCell`, `DashboardStats`).
* `Models/UserModels.vb`: `AppUser`, `UserProfileOptions` (niveles, objetivos, sexo), `CommunityMember`, `WeeklyActivity`.
* `Data/Db.vb`: conexión y helpers de consulta (`OpenConnection`, `Query`, `Param`…).
* `Data/TrainingService.vb`: lógica de generación de planes y consultas. **Todos los métodos reciben `userId`.**
* `Data/UserService.vb`: registro, login (con bloqueo tras 5 intentos fallidos), perfil y cambio de contraseña.
* `Data/CommunityService.vb`: progreso visible de otros usuarios.
* `Data/EquipmentService.vb` (material, cacheado), `Data/CatalogService.vb` (catálogo de ejercicios), `Data/StatsService.vb` (estadísticas); `Models/AdminModels.vb`; `Services/ChartHtml.vb` (gráficos HTML+CSS, sin librerías).
* `Security/AdminPage.vb`: clase base de las páginas `Admin*.aspx` (404 si el usuario no es administrador).
* `Security/PasswordHasher.vb` (PBKDF2-SHA256) y `Security/CurrentUser.vb` (usuario autenticado, login/logout).
* `Data/DatabaseInitializer.vb` + `Data/SeedExercises.vb`: creación de la BD, esquema y catálogo inicial de ejercicios.
* `AppDates.vb`: utilidades de fechas (semanas lunes-domingo).
* `Controls/WorkoutPlayer.ascx`: marcado del reproductor de sesión (compartido por `Day.aspx` y `Guest.aspx`), con la valoración final (esfuerzo y nota).
* `Services/ReleaseNotes.vb` (novedades), `Services/WeekAdaptation.vb` (ajuste de la semana según la anterior), `Services/BadgeService.vb` (insignias, calculadas al vuelo), `Services/ExerciseMedia.vb` (validación de vídeo/imagen), `Data/ChallengeService.vb` (retos), `Data/AnnouncementService.vb` (avisos).
* `Scripts/voice-coach.js` (avisos por voz, `window.bstVoice`), `Scripts/day-swap.js` (cambiar ejercicio), `Scripts/day-actions.js` (mover/suspender días), `Scripts/day-edit.js` (editar ejercicios del día).
* `Scripts/app.js`, `Scripts/workout-player.js` (temporizador de sesión), `Scripts/interval-timer.js` (temporizador independiente): JavaScript propio. El resto de `Scripts/` y `packages/` son librerías de terceros.

## Base de datos y configuración

* Dos bases de datos, misma conexión **`ForjaDb`** (leerla siempre vía `Db.ConnectionString`; nunca hardcodearla en código):
  * **Debug (Visual Studio)**: `Web.config` → local **`TESTOPENCODE`** en `localhost`, usuario **`sa`**.
  * **Producción** (al publicar en Release con el perfil `site106870-WebDeploy`): `Web.Release.config` sustituye `ForjaDb` por la BD **`db79281`** del proveedor (`db79281.databaseasp.net`, solo accesible desde sus servidores; desde fuera, p. ej. SSMS, `db79281.public.databaseasp.net`).
* Las contraseñas están en `Web.config` y `Web.Release.config` (el usuario decidió subirlas así a GitHub). No copiarlas en otros archivos ni logs.
* **Producción es real y compartida** con tablas de otra aplicación (`Tableros`, `Tarjetas`, `Usuarios`, `Listas`…): no tocarlas. Nunca usar producción para pruebas ni ejecutar en ella nada que no sea de solo lectura sin que el usuario lo pida.
* Los cambios de esquema llegan a las dos BD: la app los aplica al arrancar (`DatabaseInitializer`) tanto en local como en producción, y además se entregan los scripts de `Database/`.
* Tablas nuevas desde la 0.18: `Challenges`, `Announcements` + `AnnouncementReads`; columnas `WorkoutSessions.Effort` (1-10) y `Notes`, `Exercises.MediaUrl`, `TrainingDays.IsSuspended` (0.43, script 013).
* Tablas: `SchemaVersions` (solo la crean los scripts de `Database/`), `Users` (con `IsAdmin`, `IsDisabled` y `LastSeenVersion`), `Equipment` (tipos de material; `Mask` es un bit, máx. 31 tipos), `Exercises` (con `SeedKey` y `UpdatedAt`), `Trainings` (con `UserId`; único por `UserId` + `WeekStart`), `TrainingDays`, `TrainingBlocks`, `TrainingExercises`, `WorkoutSessions`. Días y sesiones pertenecen al usuario a través de `Trainings.UserId`.
* El esquema lo crea `DatabaseInitializer.EnsureCreated()` en `Application_Start` (`Global.asax.vb`) con scripts **idempotentes** (`IF OBJECT_ID(...) IS NULL`). Los cambios de esquema se hacen ahí, de forma idempotente y compatible con bases de datos ya existentes. No modificar tablas a mano.

## Versionado (OBLIGATORIO)

La app muestra su versión (insignia "Beta" en la cabecera y `vX.Y.Z-beta` en el pie). **Cada cambio que se entregue sube la versión**:

* Única fuente: `My Project/AssemblyInfo.vb`. Cambiar a la vez `AssemblyInformationalVersion("0.Y.Z-beta")`, `AssemblyVersion("0.Y.Z.0")` y `AssemblyFileVersion("0.Y.Z.0")`. La app la lee con `AppVersion` (`AppVersion.vb`); no escribir el número en ningún otro sitio.
* SemVer mientras sea beta: funcionalidad nueva o cambio visible → sube MENOR (0.9.0 → 0.10.0); corrección o ajuste pequeño → sube PARCHE (0.9.0 → 0.9.1).
* **Cada petición del usuario que cambie la app es una versión nueva**, aunque haya varias en la misma sesión o el mismo día. Nunca agrupar cambios distintos en una versión ni dejar un cambio sin subir el número. Subir la versión al hacer el cambio, no al final.
* Añadir la entrada en `CHANGELOG.md` (fecha, qué cambia en español para el usuario, y si hay scripts de BD que aplicar).
* **Novedades para los usuarios**: si la versión tiene cambios visibles, añadir también su nota en `Services/ReleaseNotes.vb` (arriba del todo; título corto y frases sencillas, sin detalles técnicos). Es lo que ven los usuarios en la ventana de novedades al entrar y en `News.aspx`. Las versiones sin cambios visibles (configuración, scripts) se omiten.
* Al salir de beta se quita el sufijo (`1.0.0`) y la insignia desaparece sola.

## Scripts de base de datos para producción (OBLIGATORIO)

**Cada cambio de esquema** (tabla, columna, índice, FK, constraint o dato estructural) se entrega en **tres sitios a la vez**:

1. `Data/DatabaseInitializer.vb`: el cambio idempotente que aplica la app al arrancar.
2. **Un script nuevo** en `Database/Scripts/NNN_descripcion.sql` (siguiente número, nunca editar uno ya entregado salvo para corregir un fallo). Seguir la plantilla de los existentes: cabecera con fecha, requisitos y cambios; protección contra bases de datos del sistema (`DB_ID() <= 4`); cada paso idempotente y en su propio batch (`GO`); bloque final que **verifica** el resultado y registra la versión en `dbo.SchemaVersions`; `SET NOEXEC OFF` al final. Mismos nombres de constraints e índices que el initializer.
3. **Regenerar el script completo**: `powershell -ExecutionPolicy Bypass -File Database\generar-script-completo.ps1` (nunca editar `Database/FORJA_completo.sql` a mano). Añadir el script nuevo al `.vbproj` como `<None Include>` y una fila al historial de `Database/README.md`.

Antes de entregar, probar en bases de datos de prueba con autenticación de Windows (`sqlcmd -E -I -b`), **nunca** en `TESTOPENCODE`, en `master` ni en producción (`db79281`): (a) BD vacía + script completo, (b) BD con la versión anterior + solo el script nuevo, (c) script completo ejecutado dos veces; y comparar que el esquema resultante es idéntico al que crea la app. Avisar al usuario de qué scripts tiene que aplicar en producción.
* Usar siempre consultas **parametrizadas** (`Db.Param`); nunca concatenar valores en SQL.

## Usuarios y privacidad

* **Forms Authentication** (configurada en `Web.config`): todo requiere sesión salvo `Login.aspx`, `Register.aspx`, el modo invitado (`Guest.aspx`, `Timer.aspx`) y los recursos estáticos.
* **Modo invitado** (`Site.Master`: `GuestPages`, `IsGuestMode`): sin sesión solo se puede usar el temporizador y los entrenamientos predefinidos de `Services/GuestWorkouts.vb`, construidos en memoria desde `SeedExercises` y los ejercicios propios del modo invitado (en pareja, en grupo, surf y movilidad, solo en memoria) (sin BD). Flujo: duración (`min`) + personas (`p`: 1 solo, 2 pareja, 3 grupo) → grupo (`g`) → entrenamiento (`w`), que `GuestWorkouts` adapta a la duración y sustituye por ejercicios sincronizados si sois varios; `sw.js` guarda cada combinación sin conexión. En modo invitado **nunca** se lee ni se guarda nada en la base de datos; `workout-player.js` con `guest: true` no llama a `CompleteWorkout`. Una página nueva para invitados se añade a `GuestPages` y a `<location>` en `Web.config`, y no debe usar `CurrentUser` ni la BD. `User.Identity.Name` es el `UserId`; usar `CurrentUser.Id` (páginas) o `CurrentUser.RequireId()` (PageMethods).
* Contraseñas solo como hash PBKDF2 (`PasswordHasher`); nunca guardarlas ni registrarlas en claro.
* Cada usuario **solo ve y modifica sus propios** planes, días y sesiones: toda consulta de `TrainingService` filtra por `userId`. Mantener este filtro en cualquier consulta nueva.
* Tras registrarse, `Site.Master` obliga a completar los datos básicos (`Profile.aspx?welcome=1`) antes de usar la app.
* **Comunidad**: solo aparecen usuarios con `ShareProgress = 1` y perfil completado. Se muestra nombre, nivel, objetivo, sesiones, minutos y racha; **nunca** email, peso, altura ni fecha de nacimiento, ni el contenido de sus planes.
* Al crearse el esquema multiusuario, los planes antiguos (`UserId` NULL) los hereda el primer usuario que se registra.

## Funcionalidades (flujo de usuario)

0. **Cuenta**: `Register.aspx` (email + contraseña) → `Profile.aspx` (datos básicos) → app. `Login.aspx` para entrar; "Salir" en la cabecera. **No hay servidor de correo**: si alguien olvida la contraseña, un admin le da una temporal (`AdminUsers.aspx`, «Nueva contraseña», marca `Users.MustChangePassword`) y al entrar `Site.Master` le obliga a cambiarla (`Profile.aspx?changepw=1`) antes de usar nada más; `ForgotPassword.aspx` (pública) solo lo explica. No añadir envíos de email sin SMTP. Desde `Login.aspx` también se entra **como invitado**: `Guest.aspx` (elegir duración, personas y grupo, luego uno de sus entrenamientos predefinidos, y hacerlo con el reproductor) o `Timer.aspx`. Nada se guarda.

1. **Inicio** (`Default.aspx`): botón principal "Crear entrenamientos de la próxima semana".
2. **Asistente de creación** (`CreatePlan.aspx`):

   * Paso 1: material disponible (mancuernas, banca, cajón pliométrico, compa, barra), **días concretos de entrenamiento** (`cblWeekdays`, 0 = lunes … 6 = domingo, de 1 a 7; se proponen los de la última semana) y días de boxeo. `WorkoutGenerator.Generate(…, weekdays)` asigna a cada día elegido, en orden, las plantillas de sesión del reparto estándar para ese número de días.
   * Paso 2: lista de **todos los ejercicios disponibles**; el usuario puede **quitar** los que no quiera.
   * Paso 3: generar y guardar el plan de la semana siguiente (lunes a domingo).
3. **Semana** (`Week.aspx`): acceso a cada día con su calentamiento y bloques.
4. **Detalle de día** (`Day.aspx`): secciones del entrenamiento y botón "Comenzar".
   * **Mover y suspender** (`Scripts/day-actions.js` en `Week`, `Day` y `Calendar`; PageMethods `Day.aspx/MoveDay` y `SetSuspended` → `TrainingService.MoveDay` / `SetDaySuspended`, devuelven `{ ok, message }`): solo días sin hacer (`TrainingDay.CanReschedule`) y a ±60 días de hoy. Mover solo cambia `TrainingDate`; si la fecha nueva es un descanso del mismo plan, se intercambian. En el calendario se arrastra (`[data-cal-day]` → `[data-cal-date]`) o se usa el modo «Mover» (tocar entrenamiento y día). `TrainingDays.IsSuspended`: se ve tachado como «Suspendido», no se puede empezar y no cuenta en `TrainingDayCount`, `CompletedDayCount`, el inicio ni `WeekAdaptation` (sí en la insignia de semana completa).
   * **Editar ejercicios** (`Scripts/day-edit.js`, `Day.CanEditExercises` = día de entreno sin hacer; PageMethods `UpdateExercise`, `MoveExercise`, `RemoveExercise`, `GetAdditions`, `AddExercise` → `TrainingService`, todos con `{ ok, message }` y filtrando por `t.UserId`): series/reps/segundos/descanso con límites (`MaxEdit*`), orden dentro del bloque, quitar (nunca el último del bloque) y añadir del catálogo (misma categoría y material de la semana). Tras cada cambio `RefreshDayTotals` recalcula descanso del bloque, `Rounds` (solo bloques por rondas) y `EstimatedMinutes` (`WorkoutGenerator.EstimateMinutes`).
5. **Sesión con temporizador** (JavaScript en cliente, `Scripts/workout-player.js`):

   * Bloques por series: mostrar **series restantes** y marcar cada una como hecha.
   * Si hay **descanso** entre series o tramos, mostrarlo con cuenta atrás.
   * Pausar / saltar / terminar. Al terminar, guardar la sesión en `WorkoutSessions` con estado `Completed`.
6. **Calendario histórico** (`Calendar.aspx`): vista mensual con lo realizado; al pulsar un día se ve el detalle.
7. **Temporizador** (`Timer.aspx`, `Scripts/interval-timer.js`): temporizador por intervalos independiente de los planes. Se configura preparación, tiempo de trabajo, rondas y descanso entre rondas (sin descanso tras la última); presets rápidos y última configuración recordada en `localStorage`. Pantalla completa con pausa, saltar fase y parar; el progreso es un anillo SVG alrededor de los números (grueso: fase actual; fino exterior: sesión completa). No guarda nada en la base de datos.
8. **Comunidad** (`Community.aspx`): ranking por actividad de los últimos 30 días; `UserProgress.aspx?id=` muestra estadísticas, últimas 8 semanas y sesiones recientes de un usuario que comparte su progreso.
9. **Estadísticas** (`Stats.aspx`, todos los usuarios): filtros Club / Solo yo y periodo (30 días, 90 días, 12 meses, todo). Usuarios más activos, ejercicios más realizados (sin calentamiento), sesiones por semana (12 últimas), por día de la semana y series por tipo. Privacidad: el ranking de usuarios solo muestra a quien comparte su progreso (y a uno mismo) salvo a un admin; nunca emails.
10. **Administración** (`AdminUsers.aspx`, `AdminExercises.aspx`, `AdminEquipment.aspx`; solo `Users.IsAdmin = 1`):
   * Usuarios: hacer/quitar admin, desactivar/reactivar (la sesión abierta se cierra), desbloquear, contraseña temporal (se muestra una vez; solo se guarda el hash). Nadie puede cambiar su propio rol ni desactivarse.
   * Ejercicios: crear, editar, activar/desactivar (no se borran: los planes los referencian). El tipo es una lista cerrada (`ExerciseTypes`) porque `WorkoutGenerator` reparte por categoría. Editar marca `UpdatedAt` y el seed ya no lo sobrescribe.
   * Material: crear (se asigna el primer bit libre), editar, activar/desactivar. `CreatePlan.aspx` muestra solo el material activo. Usar `EquipmentInfo`/`EquipmentService` (nunca listas fijas) y llamar a `EquipmentService.ClearCache()` tras cambiarlo.
   * El primer admin se nombra en BD: `UPDATE dbo.Users SET IsAdmin = 1 WHERE Email = '...'` (bloque opcional del script 003).
11. **Novedades**: al entrar (GET normal, fuera de `Profile` y `News`), `Site.Master` muestra una ventana con las notas de `ReleaseNotes` posteriores a `Users.LastSeenVersion` (máx. 4) y la marca como vista; una cuenta nueva se crea con la versión actual. `News.aspx` (enlace en el pie) muestra todo el historial.
12. **Entrenar mejor**: al terminar una sesión se valora el esfuerzo (1-10) y una nota (`Day.aspx` `SaveFeedback`; se ven en el historial del calendario). `CreatePlan` ajusta la intensidad con `WeekAdaptation` según la semana anterior (desactivable). `Week.aspx` «Repetir la semana siguiente» (`TrainingService.CopyWeek`). En `Day.aspx` «Cambiar» sustituye un ejercicio por una alternativa del mismo tipo y material (`GetSwapAlternatives`/`SwapExercise`). Avisos por voz en los dos reproductores.
13. **Club**: insignias (`BadgeService`, en el perfil y en `UserProgress` solo las conseguidas; aviso al completar la sesión que la gana), retos (`AdminChallenges.aspx`, se ven en `Community.aspx`; en el ranking del reto solo aparece quien comparte su progreso) y avisos (`AdminAnnouncements.aspx`; se muestran una vez en la ventana de novedades y en `News.aspx` mientras estén vigentes). Vídeo o imagen por ejercicio (`Exercises.MediaUrl`, solo http/https).
14. **Sin conexión**: si al terminar una sesión no hay conexión, `workout-player.js` la guarda en `localStorage` (`bstPending` en `app.js`, marcada con `data-uid` del `<body>`) y se envía sola al volver la conexión; `SaveWorkoutSession` evita duplicados (misma hora de inicio, con margen de milisegundos y parámetro `DateTime2`).
15. **Eventos del club** (`AdminEvents.aspx`, `ClubEventService`, tabla `ClubEvents`): p. ej. «local reservado». Se muestran en calendario, semana, día y al crear la semana. Su aviso a los usuarios es un aviso del club (`Announcements`) que el evento crea y sincroniza (`AnnouncementId`).
16. **Errores**: `Global.asax` `Application_Error` registra los errores no controlados en `ErrorLog` (`ErrorLogService`; 90 días; los 404 no) y `customErrors` (RemoteOnly) muestra `Error.aspx` (sin master ni BD). No guardar datos de formularios: los errores de validación de ASP.NET se registran sin el valor enviado. Admin: `AdminErrors.aspx`.
17. **Entrenamientos del club** (`AdminClubWorkouts.aspx`, `ClubWorkoutService`, tablas `ClubWorkouts` + `ClubWorkoutExercises`): el día indicado salen en el inicio; «Hacerlo hoy» los copia como un día más del plan (`TrainingService.AddClubWorkoutToPlan`, `TrainingDays.ClubWorkoutId`, `DayIndex` ≥ 7; la fecha real va en `TrainingDate`). Por eso una semana puede tener más de 7 días y dos en la misma fecha: ordenar por `TrainingDate` y no asumir `DayIndex` = día de la semana.
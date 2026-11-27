# Historial de versiones

Todas las versiones de **BST Training**. Formato: [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/); numeración [SemVer](https://semver.org/lang/es/).

Mientras la aplicación esté en beta, las versiones son `0.MENOR.PARCHE-beta`:

- **MENOR** (0.**2**.0): funcionalidad nueva o cambio visible.
- **PARCHE** (0.1.**1**): corrección de errores o ajustes pequeños.
- **Cada cambio pedido tiene su propia versión**, aunque se hagan varios el mismo día.
- Si la versión incluye cambios de base de datos, se indica qué script aplicar en producción.

> Nota: las versiones 0.1.0 a 0.7.0 se numeraron después, al reconstruir el historial; las fechas salen de los archivos. Los commits `a302303` y `68d6af6` se registraron como "0.1.0-beta" y "0.2.0-beta" antes de renumerar: corresponden a **0.8.0-beta** y **0.9.0-beta**.

## [0.12.0-beta] - 2026-11-27

### Añadido
- Modo invitado desde la pantalla de inicio de sesión, sin necesidad de cuenta:
  - **Temporizador** por intervalos.
  - **Entrenamiento de prueba**, a elegir entre cinco sesiones predefinidas (Express sin material, Core y estabilidad, Piernas y potencia, Full body con mancuernas, Boxeo y cardio), con el mismo reproductor guiado.
- En modo invitado no se guarda nada: ni sesiones ni historial.

### Base de datos
- Sin cambios de esquema.

## [0.11.1-beta] - 2026-11-27

### Cambiado
- Conexión según dónde se ejecute: en Visual Studio (Debug) usa la base de datos local; al publicar en el proveedor (Release) usa la base de datos de producción (`Web.Release.config`).

### Base de datos
- Sin cambios de esquema. Producción ya tiene aplicados `001`, `002` y `003`; el catálogo de ejercicios se carga solo la primera vez que arranque la web publicada.

## [0.11.0-beta] - 2026-11-27

### Cambiado
- La app detecta automáticamente si entras desde un móvil o desde un ordenador y se abre en el modo correspondiente (las tabletas, en escritorio). La detección se confirma en el propio navegador antes de pintar la página.
- El selector escritorio/móvil sigue funcionando: si eliges un modo distinto al de tu dispositivo se recuerda; si eliges el de tu dispositivo, vuelve a ser automático.

### Base de datos
- Sin cambios.

## [0.10.0-beta] - 2026-11-27

### Cambiado
- Temporizador: el progreso se muestra con un anillo alrededor de los números en lugar de barras horizontales. El anillo grueso es la fase actual (naranja preparación, azul trabajo, arena descanso, verde al terminar) y el fino exterior, la sesión completa. Avanza de forma continua; en fases de una hora o más el número se reduce para caber.

### Base de datos
- Sin cambios.

## [0.9.0-beta] - 2026-11-27

### Cambiado
- Nuevo logo de BST Training (incluye "bakio surf taldea" y "Training") en la cabecera, el pie y las pantallas de inicio de sesión y registro. El nombre ya no se repite en texto junto al logo.

### Base de datos
- Sin cambios.

## [0.8.0-beta] - 2026-11-27

### Añadido
- Número de versión visible: insignia "Beta" en la cabecera y `vX.Y.Z-beta` en el pie.
- Este historial de versiones.

### Base de datos
- Sin cambios.

## [0.7.0-beta] - 2026-11-27

### Añadido
- **Administración** (solo usuarios con `IsAdmin = 1`):
  - Usuarios: hacer o quitar administrador, desactivar y reactivar cuentas, desbloquear, contraseña temporal.
  - Ejercicios: crear, editar, activar y desactivar. Los cambios del admin se conservan al reiniciar la aplicación.
  - Material: nuevos tipos de material; "Crear semana" muestra el material de la base de datos.
- **Estadísticas** para todos: usuarios más activos, ejercicios más realizados, sesiones por semana y por día, trabajo por tipo. Filtros Club / Solo yo y periodo.

### Cambiado
- Cabecera más compacta en pantallas medianas para que quepan las nuevas secciones.

### Base de datos
- Aplicar `003_administracion_material_y_catalogo.sql` (o `FORJA_completo.sql`) y nombrar el primer administrador con el bloque opcional del script.

## [0.6.1-beta] - 2026-11-26

### Corregido
- Configuración del temporizador en móvil: los controles ya no se montan unos sobre otros (pantallas grandes, horizontal y texto ampliado).
- Barra inferior del móvil: las etiquetas ya no se solapan en pantallas estrechas.
- El navegador ya no usa una hoja de estilos antigua al actualizar solo el CSS.

### Base de datos
- Sin cambios.

## [0.6.0-beta] - 2026-11-26

### Cambiado
- Tema claro: fondos blancos y toda la aplicación con los colores del logo (azul y arena), también los botones.

### Base de datos
- Sin cambios.

## [0.5.0-beta] - 2026-11-26

### Cambiado
- La aplicación pasa a llamarse **BST Training** (Bakio Surf Taldea): logo del club, iconos y tono azulado.

### Base de datos
- Sin cambios.

## [0.4.0-beta] - 2026-11-26

### Añadido
- Scripts de base de datos para producción: uno por actualización (`001`, `002`) y un script completo para aplicar todo de una vez. Tabla `SchemaVersions` para saber qué hay aplicado.

### Base de datos
- Aplicar `001_esquema_base.sql` y `002_usuarios_y_planes_por_usuario.sql` (o `FORJA_completo.sql`).

## [0.3.0-beta] - 2026-11-26

### Añadido
- **Temporizador** independiente por intervalos: preparación, tiempo de trabajo, rondas y descanso; presets rápidos y última configuración recordada.

### Base de datos
- Sin cambios.

## [0.2.0-beta] - 2026-11-26

### Añadido
- Cuentas con email y contraseña, datos básicos del perfil al registrarse y bloqueo tras 5 intentos fallidos.
- Cada usuario ve solo sus entrenamientos.
- **Comunidad**: progreso de los usuarios que lo comparten.

### Base de datos
- Tabla `Users` y planes por usuario (incluido en el script `002`).

## [0.1.0-beta] - 2026-11-15

### Añadido
- Versión inicial: creación de la semana según el material disponible, detalle de cada día con temporizador de sesión y calendario histórico.

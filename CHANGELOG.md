# Historial de versiones

Todas las versiones de **BST Training**. Formato: [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/); numeración [SemVer](https://semver.org/lang/es/).

Mientras la aplicación esté en beta, las versiones son `0.MENOR.PARCHE-beta`:

- **MENOR** (0.**2**.0): funcionalidad nueva o cambio visible.
- **PARCHE** (0.1.**1**): corrección de errores o ajustes pequeños.
- Si la versión incluye cambios de base de datos, se indica qué script aplicar en producción.

## [0.2.0-beta] - 2026-11-27

### Cambiado
- Nuevo logo de BST Training (incluye "bakio surf taldea" y "Training") en la cabecera, el pie y las pantallas de inicio de sesión y registro. El nombre ya no se repite en texto junto al logo.

### Base de datos
- Sin cambios.

## [0.1.0-beta] - 2026-11-27

Primera versión publicada en el repositorio.

### Incluye
- Cuentas con email y contraseña, perfil básico y privacidad del progreso.
- Creación de la semana según el material disponible, días de entrenamiento con temporizador de sesión y calendario histórico.
- Temporizador por intervalos independiente.
- Comunidad: progreso de quienes lo comparten.
- Estadísticas: usuarios más activos, ejercicios más realizados, sesiones por semana y por día, trabajo por tipo.
- Administración: usuarios (admins, desactivar, desbloquear, contraseña temporal), catálogo de ejercicios y tipos de material.
- Imagen de BST Training (Bakio Surf Taldea), tema claro.
- Número de versión visible en la cabecera (Beta) y en el pie.

### Base de datos
- Scripts `001`, `002` y `003` (o `Database/FORJA_completo.sql`).

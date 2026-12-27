# Animaciones 3D de los ejercicios

Origen: https://github.com/cihataykas/talktofit-3d-exercises (MIT), commit `af19398b6309c9985e064c4cedbbab2cdc6414cc`.

* `mapa.json`: ejercicio del catálogo (nombre original, `SeedKey`) → movimiento del repositorio. Solo los que de verdad se hacen igual.
* `player/`: copia de su reproductor web, con los cambios marcados con `BST`.
* `preparar.js`: recorta los movimientos (quita los de «errores comunes»), copia lo que necesitan y genera `Content/ejercicios-3d` y `Scripts/exercise-3d-player.js`.

Para añadir un ejercicio:

1. Ponerlo en `mapa.json`.
2. Descargar el repositorio de origen en una carpeta fuera del proyecto.
3. En otra carpeta fuera del proyecto: `npm i --ignore-scripts three@0.188.0 esbuild@0.28.2`.
4. `node Tools/ejercicios-3d/preparar.js <repositorio> <carpeta con node_modules>`
5. Mirar que el movimiento es el correcto antes de publicarlo.

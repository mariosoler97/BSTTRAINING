# Historial de versiones

Todas las versiones de **BST Training**. Formato: [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/); numeración [SemVer](https://semver.org/lang/es/).

Mientras la aplicación esté en beta, las versiones son `0.MENOR.PARCHE-beta`:

- **MENOR** (0.**2**.0): funcionalidad nueva o cambio visible.
- **PARCHE** (0.1.**1**): corrección de errores o ajustes pequeños.
- **Cada cambio pedido tiene su propia versión**, aunque se hagan varios el mismo día.
- Si la versión incluye cambios de base de datos, se indica qué script aplicar en producción.

> Nota: las versiones 0.1.0 a 0.7.0 se numeraron después, al reconstruir el historial; las fechas salen de los archivos. Los commits `a302303` y `68d6af6` se registraron como "0.1.0-beta" y "0.2.0-beta" antes de renumerar: corresponden a **0.8.0-beta** y **0.9.0-beta**.

## [0.179.1-beta] - 2026-12-30

### Cambiado

- En el móvil, el botón del mensaje de la pausa es solo un icono al lado del tiempo, en la misma línea. Si la pausa tiene mensaje, el icono sale relleno en azul; al tocarlo se ve y se cambia.

### Corregido

- En la ventana del mensaje, «Guardar» sin escribir nada ya no quita el mensaje predeterminado que hubiera.

## [0.179.0-beta] - 2026-12-30

### Añadido

- Mensaje en la pausa entre bloques y en «Antes de empezar»: junto al tiempo hay un botón «Mensaje» que abre una ventana con mensajes predeterminados (ponerse las vendas, ponerse los guantes, quitarse los guantes, casco y bucal, beber agua) o un texto libre. Durante la pausa se ve en grande, con el material y los ejercicios que vienen, y lo dice la voz. Por defecto no hay ninguno. Se guarda también en los bloques y días favoritos y al copiar.

Base de datos: script `036_mensaje_de_la_pausa.sql` (la aplicación lo aplica sola al arrancar).

## [0.178.0-beta] - 2026-12-28

### Añadido

- Los bloques y los días favoritos de los administradores les salen a todos los usuarios, con la etiqueta «Admin», en «Añadir bloque» y en «Añadir entrenamiento» → «Favoritos». Cualquiera los puede poner en sus entrenamientos; solo su administrador los puede cambiar o quitar.

Sin cambios en la base de datos.

## [0.177.1-beta] - 2026-12-28

### Añadido

- Audios de voz de los ocho ejercicios nuevos de boxeo.

Sin cambios en la base de datos.

## [0.177.0-beta] - 2026-12-28

### Añadido

- Admin → Planes → «De prueba»: se pueden editar los entrenamientos de prueba (los que se hacen sin iniciar sesión): nombre, descripción, nivel, bloques y ejercicios con sus series, cantidad y descanso. Se siguen adaptando a la duración y a las personas.

Usa la tabla de la 0.176.0.

## [0.176.0-beta] - 2026-12-28

### Añadido

- Admin → Planes → «Semana»: se pueden editar los tipos de entrenamiento con los que se crea la semana y «Añadir entrenamiento» (Fuerza de piernas, Boxeo…): nombre, descripción y bloques. En cada bloque los ejercicios los elige la app, como hasta ahora, o los elige el administrador. Valen para todos, solo en los entrenamientos nuevos, y «Volver al original» deshace los cambios.

Base de datos: script `035_planes_por_defecto.sql` (la aplicación lo aplica sola al arrancar).

## [0.175.0-beta] - 2026-12-28

### Añadido

- Ocho ejercicios de boxeo sin material, de 3 minutos de trabajo y 1 de descanso: Calentamiento boxeo, Sombra libre, Sombra con mucho movimiento de piernas, Combinaciones básicas, Combinaciones del día, Toques al cuerpo, Escuela de combate y Sparring (3 series; los demás, 1).
- Los entrenamientos de boxeo de 30 minutos o más empiezan con «Calentamiento boxeo». «Escuela de combate» y «Sparring» solo se ponen a mano, porque hace falta un compañero.

Sin cambios en la base de datos.

## [0.174.0-beta] - 2026-12-27

### Añadido

- Animaciones 3D en 79 ejercicios, donde antes salía el GIF: al lado del temporizador en el ordenador y en el proyector, y con «Ver animación» en el móvil y en el día. Se pueden girar y marcan en rojo los músculos que trabajan. El cuerpo es el del sexo del perfil.
- Los ejercicios sin modelo 3D siguen con su GIF, que también se usa si el dispositivo no puede mostrar el 3D o va demasiado lento.

Animaciones de [talktofit-3d-exercises](https://github.com/cihataykas/talktofit-3d-exercises) (licencia MIT). Sin cambios en la base de datos.

## [0.173.0-beta] - 2026-12-26

### Añadido

- Día: en «Editar», los ejercicios por repeticiones pueden llevar un tiempo límite por serie (de 15 segundos a 5 minutos, 1 minuto por defecto) en vez de descanso. Se puede poner o quitar a la vez en todo el bloque.
- Entrenamiento: en esas series se ve la cuenta atrás con las repeticiones como objetivo. Si se llega antes, «Ya las tengo» deja como descanso lo que quede; si se acaba el tiempo, sigue solo. En pareja por turnos, cada uno tiene su tiempo.
- Favoritos: los bloques y los días guardados conservan el tiempo límite, y en un bloque favorito se puede cambiar.

**Base de datos:** script `034_tiempo_limite.sql` (columna `TimeCapSeconds` en `TrainingExercises`, `FavoriteBlockExercises` y `FavoriteDayExercises`). La app lo aplica al arrancar.

## [0.172.1-beta] - 2026-12-26

### Añadido

- Voz: audios de «Burpee over DB», «DB Thruster» y «Plancha dinámica».

Sin cambios de base de datos.

## [0.172.0-beta] - 2026-12-26

### Añadido

- Día: la ventana «Cambiar ejercicio» tiene una barra de búsqueda que filtra las alternativas al momento por nombre, zona o material.

Sin cambios de base de datos.

## [0.171.0-beta] - 2026-12-26

### Cambiado

- Día: al añadir un ejercicio a un bloque se puede elegir cualquiera del catálogo, no solo los del mismo tipo y con el material de la semana. Primero salen los recomendados para ese bloque y debajo todos los demás; la búsqueda también encuentra por tipo.

Sin cambios de base de datos.

## [0.170.2-beta] - 2026-12-25

### Cambiado

- Surf: las sesiones sin energía (no se pudo copiar de Surf-Forecast o son de antes) muestran «N/A» junto al rayo, en la ventana del día y en la lista.

Sin cambios de base de datos.

## [0.170.1-beta] - 2026-12-25

### Cambiado

- Surf: el periodo y la energía se ven con iconos (reloj y rayo) en vez de con su nombre.

Sin cambios de base de datos.

## [0.170.0-beta] - 2026-12-25

### Cambiado

- **Surf: el tamaño manda**. En la ventana del día, el tamaño de las olas va en grande y, debajo, en pequeño, el periodo y la energía. En la lista del mes van juntos en la misma etiqueta, con el mismo orden.
- La energía ya no se puede escribir a mano: solo se copia de Surf-Forecast. Si no se puede, el aviso al guardar dice por qué.
- Si Surf-Forecast ya ha quitado esa parte del día, se guarda la siguiente que siga publicada; el aviso y la ventana del día dicen de cuándo es.

Sin cambios de base de datos.

## [0.169.0-beta] - 2026-12-25

### Añadido

- **Energía de las olas en el surf (kJ)**: al guardar una sesión de hoy se copia la de Surf-Forecast para ese spot y esa parte del día (mañana, tarde o noche, que se elige al apuntarla). Se ve en la ventana del día y en la lista del mes.
- **Si no se puede copiar, un aviso dice por qué** y deja escribirla a mano: la sesión es de otro día (Surf-Forecast solo publica de hoy en adelante), esa parte del día ya no está publicada, el sitio no está localizado allí o la web no responde.
- La energía se puede añadir, cambiar o quitar después desde la ventana del día, también en las sesiones antiguas.

**Base de datos**: script `033_energia_de_las_olas.sql` (la app también lo aplica al arrancar).

## [0.168.0-beta] - 2026-12-25

### Cambiado (MA'S FOOD TRACKER)

- **Se lee mejor**: el tomate de los botones y de los textos es algo más oscuro en el tema claro (contraste de 4,5 o más), igual que los nombres de las medallas; los campos tienen un borde que se ve y los días de otro mes ya no se ven casi transparentes.
- **Se toca mejor**: flechas, Ajustes, cerrar, pestañas, comidas, «+» del buscador y botones pequeños miden al menos 44 px.
- **Teclado y lector de pantalla**: enlace «Saltar al contenido», título principal en todas las páginas, sección abierta anunciada en el menú, flechas para cambiar de pestaña en «Añadir», foco bien visible y puntos de la gráfica de peso con su texto.
- Peso: el selector de 3, 6 y 12 meses ocupa todo su ancho.

### Corregido

- Los avisos que salían con una ventana abierta quedaban tapados detrás de ella; ahora se ven dentro.
- «¿Qué ceno?» sin ideas: frase bien escrita («cuando lleves unos días apuntando la cena…»).

Sin cambios de base de datos.

## [0.167.0-beta] - 2026-12-25

### Cambiado

- **Pantallas más cortas en el móvil**: las cifras de Inicio y Estadísticas van de dos en dos en vez de una debajo de otra.
- Inicio: «Cómo funciona» solo sale hasta la primera sesión hecha; después, los últimos entrenamientos ocupan todo el ancho.
- Modo invitado en el móvil: el número de cada paso va en la misma línea que su nombre.

Sin cambios de base de datos.

## [0.166.0-beta] - 2026-12-25

### Cambiado

- **Se lee mejor**: textos grises, etiquetas y avisos con más contraste (WCAG AA, 4,5:1) y letra mínima de unos 11 px (también la barra inferior del móvil; antes, 8,6 px). Los días de descanso y las insignias sin conseguir ya no se ven medio transparentes.
- **Se toca mejor en el móvil**: botones pequeños, pestañas, flechas del mes, «Volver» y YouTube miden al menos 44 px. En el calendario, vale tocar cualquier punto de la casilla: abre el entrenamiento o, si el día está libre, «Añadir».
- Accesibilidad: enlace «Saltar al contenido» con el teclado, títulos de página para lectores de pantalla en los dos calendarios y en Novedades, y nombre en las flechas del mes.

Sin cambios de base de datos.

## [0.165.1-beta] - 2026-12-25

### Cambiado
- Historial de sesiones más compacto en el móvil: dos líneas por sesión, con la hora y el esfuerzo a la derecha y la nota en una sola línea.

## [0.165.0-beta] - 2026-12-25

### Añadido
- Primeros pasos en el inicio para quien empieza: crear la semana, hacer el primer entrenamiento y valorarlo. Se marcan solos y desaparecen al completarlos (o a la quinta sesión).

## [0.164.0-beta] - 2026-12-25

### Cambiado
- Guardar un entrenamiento entero en favoritos tiene ahora su propio botón con texto, «Guardar día» / «Día guardado», arriba a la derecha. Antes era una estrella igual que la de los bloques.

## [0.163.0-beta] - 2026-12-25

### Añadido
- «Deshacer» al quitar un ejercicio o eliminar un bloque: vuelve a su sitio con sus series y descansos. Ya no se pregunta antes de quitarlos.

### Corregido
- Los avisos de la aplicación («guardado», «copiado», errores…) no se veían: los estilos de Bootstrap los ocultaban. En el móvil salen encima de la barra inferior y, con el temporizador abierto, arriba.

## [0.162.0-beta] - 2026-12-25

### Añadido
- «Añadir entrenamiento» también en el inicio y en Semana: se elige el día (con los próximos días libres a mano) y si se genera, se crea desde cero o se toma de favoritos. Antes solo estaba en el «+» del calendario.

## [0.161.0-beta] - 2026-12-25

### Añadido
- Días favoritos: la estrella junto al nombre de un entrenamiento lo guarda entero (bloques, ejercicios, series, descansos y material). En el calendario, el «+» de un día libre tiene un apartado «Favoritos» para ponerlo en esa fecha; con el lápiz se ve por dentro y se le cambia el nombre.
- Administración → Favoritos tiene dos apartados: «Bloques» y «Días».

### Base de datos
- Script `032_dias_favoritos.sql` (tablas `FavoriteDays`, `FavoriteDayBlocks` y `FavoriteDayExercises`). La aplicación también lo aplica sola al arrancar.

## [0.160.0-beta] - 2026-12-25

### Añadido
- Crear un entrenamiento desde cero: en el «+» de un día libre del calendario, «Desde cero» solo pide el material. Se abre vacío y se le añaden los bloques que se quieran.
- El nombre de cualquier entrenamiento sin hacer se cambia pulsándolo.

### Cambiado
- Un entrenamiento añadido o copiado guarda su propio material, aunque el de esa semana sea otro.

### Base de datos
- Script `031_material_de_un_dia.sql` (columna `TrainingDays.EquipmentMask`). La aplicación también lo aplica sola al arrancar.

## [0.159.0-beta] - 2026-12-25

### Cambiado
- Administración → Ejercicios en el móvil: los filtros ocupan una sola fila (buscador, botón de filtros y «+» para crear). Tipo, material y estado se eligen con botones en una ventana, y los filtros puestos salen como etiquetas que se quitan al tocarlas. En el ordenador siguen los desplegables.

## [0.158.0-beta] - 2026-12-25

### Cambiado
- Administración en el móvil: en vez de la barra que se desliza, un botón con la sección actual que abre una ventana con todas las secciones, con icono y agrupadas en Entrenamiento, Club y Sistema. En el ordenador sigue la barra de pestañas.

## [0.157.0-beta] - 2026-12-24

### Cambiado
- En pareja, los ejercicios de saco se hacen con **manoplas** («1-2 con manoplas», bloque «Boxeo · manoplas») y siempre por tiempo, nunca por repeticiones. Uno lleva las manoplas y el otro pega 3 minutos; en la ronda siguiente cambian, así que cada ejercicio lleva el doble de rondas y los minutos estimados suben. Al volver a «Individual», vuelve el saco.
- El saco ya no se pregunta en «¿De qué hay para los dos?».
- Audios de voz del saco y de las manoplas.

## [0.156.0-beta] - 2026-12-24

### Añadido
- **Saco de boxeo**: material nuevo y cinco ejercicios de 3 minutos (Técnica suave en saco, 1-2 en saco, Libre en el saco, Combate cercano en el saco y Jab + movimiento de pierna en el saco).
- Los entrenamientos de boxeo con el saco marcado llevan un bloque «Boxeo · saco» de 2 a 5 asaltos (uno por ejercicio), combinado con técnica, combinaciones, comba y core. Para que quepa, los otros bloques de boxeo llevan menos ejercicios, y en las sesiones más cortas se quitan la comba (hasta 30 min) y las combinaciones (hasta 25 min). Sin saco, los planes se generan como antes.
- Los 3 minutos del saco no cambian con el ajuste de intensidad de la semana anterior.

### Base de datos
- Script `030_saco_de_boxeo.sql` (material «Saco de boxeo»). La app lo aplica sola al arrancar.

## [0.155.0-beta] - 2026-12-24

### Cambiado
- Administración: las páginas empiezan directamente por la barra de pestañas, sin título ni descripción (el título queda solo para lectores de pantalla), y la pestaña actual queda siempre a la vista en el móvil. «+ Nuevo ejercicio» pasa a la fila de filtros y «Borrar todo», a la cabecera de la lista de errores.
- Administración → Favoritos: crear un favorito es un «+» a la derecha del buscador.

## [0.154.0-beta] - 2026-12-24

### Añadido
- **Antes de empezar**: cada entrenamiento tiene una cuenta atrás antes del primer bloque (1 minuto por defecto, de «Sin espera» a 10 minutos), configurable encima del primer bloque. Durante ese tiempo se ven y se dicen el material y los ejercicios del primer bloque; «Empezar ya» la salta. Cuenta en los minutos estimados y se copia con el entrenamiento.

### Base de datos
- Script `029_tiempo_antes_del_primer_bloque.sql` (columna `TrainingDays.StartRestSeconds`). La app lo aplica sola al arrancar.

## [0.153.0-beta] - 2026-12-24

### Añadido
- Administración → Favoritos: botón **«+ Nuevo favorito»** para crear un bloque desde cero (nombre, material y ejercicios), sin pasar por un entrenamiento. Sin cambios en la base de datos.

## [0.152.0-beta] - 2026-12-24

### Añadido
- Administración → **Favoritos**: cada administrador ve sus propios bloques favoritos, los busca por nombre, material o ejercicio, los edita (nombre, material y ejercicios) y los quita, sin abrir un entrenamiento. Sin cambios en la base de datos.

## [0.151.1-beta] - 2026-12-24

### Cambiado
- En pareja, en el móvil: cada ejercicio del día lleva «S» (azul, Synchro) o «1-1» (marrón, I go, you go) en vez del nombre entero, y las filas son más bajas. La ventana «¿Quién entrena?» explica las dos.
- Guía de uso: apartado «Entrenar en pareja» y capturas del proyector actualizadas.

## [0.151.0-beta] - 2026-12-24

### Añadido
- **Entrenar en pareja**: arriba del entrenamiento, el botón «Individual ⋯» permite pasar a «En pareja» y marcar de qué material hay para los dos (se recuerda para la próxima vez).
  - **Synchro**: los dos a la vez, cada uno con su material (o sin material).
  - **I go, you go**: primero uno y luego el otro, solo por repeticiones; la serie se marca cuando la han hecho los dos. Automático si hay que compartir el material y en los ejercicios de repeticiones de los circuitos metabólicos.
  - Los ejercicios que admiten los dos modos se cambian tocando su etiqueta.
  - Un ejercicio por tiempo sin material para los dos pasa a repeticiones por turnos (una por segundo, máximo 100).
  - El descanso por turnos es más corto (se descansa mientras trabaja la pareja) y los minutos del día se recalculan.
  - El modo se ve en el temporizador, en el proyector y en el mando del móvil.

### Cambiado
- Proyector: el material del bloque se ve arriba a la izquierda, uno por línea con su icono (también con icono en el descanso entre bloques).

### Quitado
- El desplegable «Entrenan» (de 2 a 9 personas), que solo guardaba el número.

### Base de datos
- Script `028_entrenar_en_pareja.sql` (la app también lo aplica al arrancar).

## [0.150.1-beta] - 2026-12-24

### Cambiado
- La voz del entrenamiento ya no dice la serie ni la ronda: al empezar dice solo el nombre del ejercicio.

## [0.150.0-beta] - 2026-12-23

### Añadido
- Bloques favoritos: con el lápiz de «Añadir bloque» → «Favoritos» se cambian el nombre, el material y los ejercicios (series, repeticiones o segundos, descanso, orden, quitar y añadir). Los entrenamientos que ya llevan ese bloque no cambian. Sin cambios de base de datos.

## [0.149.0-beta] - 2026-12-23

### Añadido
- Un entrenamiento ya hecho se puede valorar (esfuerzo y nota), o cambiar su valoración, desde su resumen en el calendario y desde el propio día.

## [0.148.0-beta] - 2026-12-23

### Añadido
- Mando del proyector: al terminar el entrenamiento, el esfuerzo y la nota se pueden poner desde el móvil, también con el resumen abierto en el proyector.

## [0.147.0-beta] - 2026-12-23

### Cambiado
- La voz del entrenamiento ya no dice las repeticiones, los segundos ni la duración de los descansos; dice el ejercicio, la serie y lo que viene después. La cuenta atrás «3, 2, 1» se mantiene.

## [0.146.1-beta] - 2026-12-23

### Cambiado
- En el día, el número de cada ejercicio va arriba a la izquierda; los puntitos para arrastrarlo siguen en el centro.

## [0.146.0-beta] - 2026-12-23

### Cambiado
- Móvil: la barra de abajo queda en Inicio, Semana, Calendario, Timer y «Más». En «Más» están Comunidad, Estadísticas, Mi perfil, Mando del proyector, Cómo se usa, Novedades, Administración (solo administradores) y Salir.
- Móvil: el «+» de la barra pasa a ser el botón «Nueva semana» de «Semana».

## [0.145.1-beta] - 2026-12-22

### Corregido
- En pantallas muy estrechas (320 px), ninguna página se sale por la derecha: el selector de tema del pie y la barra del calendario pasan a otra línea.
- En el resumen de un entrenamiento, el botón «Copiar a otro día» se llama «Copiar» y cabe en una línea.

## [0.145.0-beta] - 2026-12-22

### Añadido
- Móvil: en el día, al bajar por los ejercicios, «Comenzar» (o «Reanudar») queda fijo encima de la barra inferior.

## [0.144.0-beta] - 2026-12-22

### Cambiado
- Móvil: crear la semana empieza directamente por el material (sin la explicación ni «Volver al inicio») y «Ver ejercicios disponibles» está siempre visible abajo.

## [0.143.0-beta] - 2026-12-22

### Cambiado
- Móvil: cada ejercicio del día lleva solo el vídeo y un «⋯» con «Ver la animación», «Cambiar», «Editar» y «Quitar». En escritorio siguen a la vista.

## [0.142.0-beta] - 2026-12-22

### Cambiado
- En el entrenamiento del día, el material sale con iconos en vez de con su nombre, separados por «+» si hay más de uno (en la cabecera, en cada bloque y en cada ejercicio). El peso corporal es una persona. El material creado por un administrador, que no tiene dibujo propio, lleva también su nombre.

## [0.141.2-beta] - 2026-12-22

### Cambiado
- Al crear la semana, el material sale solo con su icono y su nombre: la lista ocupa la mitad. La descripción se sigue viendo en la administración del material.

## [0.141.1-beta] - 2026-12-22

### Cambiado
- En el resumen de un entrenamiento, las repeticiones salen sin «reps» («3 × 15»); los ejercicios por tiempo siguen con sus segundos o minutos.

## [0.141.0-beta] - 2026-12-22

### Añadido
- **Material en el resumen del entrenamiento**: a la izquierda de cada ejercicio salen los iconos del material que usa (mancuernas, banca, cajón, comba, barra…). Sin icono = peso corporal. Si el material de un bloque se eligió a mano, sale también junto a su título.

### Cambiado
- Iconos de mancuernas y barra más fáciles de distinguir (también al crear la semana y en la administración del material).

## [0.140.1-beta] - 2026-12-22

### Corregido
- En los entrenamientos ya hechos no sale «Cambiar» en los ejercicios, y el servidor tampoco permite cambiarlos: forman parte del historial.

## [0.140.0-beta] - 2026-12-22

### Añadido
- **Eliminar un bloque entero**: papelera a la derecha de la estrella de cada bloque, en los entrenamientos sin hacer. Pide confirmación y recalcula los minutos. El único bloque de un entrenamiento no se puede eliminar (para eso está «Eliminar» el entrenamiento). Los bloques favoritos no cambian.

## [0.139.1-beta] - 2026-12-22

### Añadido
- Audio de voz del ejercicio «Burpee box jump over».

## [0.139.0-beta] - 2026-12-22

### Añadido
- **Material de un bloque**: al pulsar el nombre de un bloque (en un entrenamiento sin hacer) también se puede elegir su material. Es el que se ve en el bloque y el que se muestra y se dice durante el entrenamiento; al añadir o cambiar ejercicios de ese bloque salen también los de ese material. Los ejercicios que ya tiene no cambian. Se conserva al copiar el entrenamiento y en los bloques favoritos.

### Base de datos
- Script `027_material_de_bloque.sql`: columna `EquipmentMask` (NULL = el de sus ejercicios) en `TrainingBlocks` y `FavoriteBlocks`. La aplicación también la crea al arrancar.

## [0.138.1-beta] - 2026-12-22

### Añadido
- Audio de voz del ejercicio «Step-over con mancuernas».

## [0.138.0-beta] - 2026-12-22

### Cambiado
- **La voz suena a la vez que la música y en el proyector.** Los avisos ya no usan la voz del navegador (en iPhone paraba la música y en el proyector podía quedar bloqueada), sino audios propios que suenan por el mismo canal que los pitidos. Si falta el audio de algo (un ejercicio creado por el club, un bloque con otro nombre), lo dice la voz de antes.
- Si el navegador tiene la voz bloqueada, un aviso pide pulsar un botón en esa pantalla.
- Con el iPhone en silencio no se oyen ni la voz ni los pitidos.

## [0.137.0-beta] - 2026-12-22

### Añadido
- **Reanudar un entrenamiento cerrado a medias.** Si la última sesión de un día tiene menos series que el entrenamiento, su página muestra «Reanudar» durante 7 días. Propone por dónde seguir (se puede cambiar el bloque y la serie) y suma lo nuevo a la misma sesión: series, ejercicios y tiempo. También sin conexión. Sin cambios de base de datos.

## [0.136.0-beta] - 2026-12-22

### Añadido
- **Bloques favoritos.** Cada bloque de un entrenamiento (hecho o no) tiene una estrella que lo guarda entero: ejercicios, series, repeticiones o segundos y descansos. «Añadir bloque» muestra los favoritos para añadirlos a otro entrenamiento, y también deja quitarlos o crear un bloque nuevo como antes. Hasta 60 por usuario; cada uno ve solo los suyos.

### Base de datos
- Script **026** (`Database/Scripts/026_bloques_favoritos.sql`): tablas `FavoriteBlocks` y `FavoriteBlockExercises`. La app también lo aplica al arrancar.

## [0.135.0-beta] - 2026-12-22

### Añadido
- **Cambiar el nombre de un bloque:** al pulsar su nombre en un entrenamiento sin hacer.

## [0.134.1-beta] - 2026-12-22

### Cambiado
- **Día:** para ordenar los ejercicios se arrastra de los puntitos, centrados a la izquierda de cada uno, en lugar de una barra que ocupaba todo el alto.

## [0.134.0-beta] - 2026-12-22

### Cambiado
- **Food Tracker: dibujos propios para las comidas.** Desayuno (taza), comida (ramen), cena (luna con sushi) y aperitivos (galleta), con cara de gato, en lugar de los emojis del sistema.

## [0.133.0-beta] - 2026-12-22

### Cambiado
- **Food Tracker en el ordenador, a dos columnas:** en el diario, el día y su resumen se quedan fijos a la izquierda y las comidas van a la derecha; en el calendario, la semana a la izquierda y el mes a la derecha. En el móvil sigue todo en una columna.

## [0.132.0-beta] - 2026-12-22

### Añadido
- **Food Tracker: Ajustes** (icono de la cabecera): tema automático, claro u oscuro, animaciones sí o no, instalar la app, cerrar sesión e información de los datos. El tema se guarda en cada dispositivo.

### Cambiado
- El pie de todas las pantallas se queda en una línea con la atribución a Open Food Facts. En el móvil, a BST Training se vuelve con «BST», en la barra de abajo.

## [0.131.2-beta] - 2026-12-22

### Cambiado
- **Food Tracker, calendario:** el mes sale justo debajo del resumen de la semana; los consejos, el peso y la colección de gatos van después.

## [0.131.1-beta] - 2026-12-22

### Corregido
- **Food Tracker, tema claro:** los números de proteínas, hidratos, grasas y ejercicio y los textos en gris son más oscuros y se leen mejor. Las barras y los anillos conservan su color.

## [0.131.0-beta] - 2026-12-22

### Cambiado
- **Food Tracker, diario más compacto:** cada comida tiene un «+» junto a su nombre, «Repetir lo del día anterior» solo sale en las que están vacías y cada alimento ocupa dos líneas en lugar de tres.

## [0.130.0-beta] - 2026-12-22

### Cambiado
- **Inicio: lo primero es entrenar.** En lugar de la frase de presentación sale el entrenamiento de hoy, con su duración, sus bloques, su material y el botón para ir a él. Si ya está hecho, lo dice y enseña el siguiente; si hoy no toca, el próximo; y avisa si se quedó alguno pendiente. «Crear la próxima semana» pasa a segundo plano. La presentación solo la ve quien todavía no tiene ningún plan.
- **Semana:** cabecera más compacta, sin repetir las fechas. En el móvil las tarjetas son más bajas, se ven varios días de un vistazo y Copiar, Mover, Suspender y Eliminar van en el menú «⋯» de cada una; «Copiar semana» y «Crear otra semana», en el de la cabecera.
- **Día, en el móvil:** solo «Comenzar» y un menú «⋯» con lo demás, para ver antes los ejercicios. En el ordenador los botones siguen a la vista.

### Corregido
- El inicio enseñaba la próxima semana en cuanto estaba creada, aunque la actual no hubiera terminado. Ahora enseña la actual hasta completarla.

## [0.129.2-beta] - 2026-12-22

### Corregido
- En el reproductor del móvil, «Saltar calentamiento» ya no se sale de su botón y el material ya no está pegado al nombre del ejercicio.
- «Completado» se ve siempre en verde: inicio, semana, calendario e historial (antes, según la pantalla, en azul o en verde).

## [0.129.1-beta] - 2026-12-22

### Seguridad
- La conexión a la base de datos de producción, con su contraseña, sale del repositorio de GitHub (es público): ahora está en `connectionStrings.Release.config`, que no se sube y que `Web.Release.config` enlaza al publicar. Sin ese archivo la publicación se detiene con un aviso.

## [0.129.0-beta] - 2026-12-22

### Añadido
- MA'S FOOD TRACKER: **catálogo de alimentos que se pone al día solo**. Más o menos una vez a la semana, cuando entra un administrador (en BST Training o en la app de comidas), la app trae en segundo plano de Open Food Facts los productos más escaneados en España (unos 500 cada vez, siguiendo la lista donde se quedó), los recién añadidos y pone al día los que llevan más de un mes guardados. Así el buscador y el escáner los encuentran aunque Open Food Facts no responda. En el buscador salen después de tus alimentos y de los básicos. Los administradores ven en el pie cuántos hay y cuándo se actualizó.

### Base de datos
- Script **`025_food_catalog_syncs.sql`**: tabla `FoodCatalogSyncs` (cada actualización del catálogo). La app la crea sola al arrancar; para producción, aplicar el 025 (o el script completo regenerado).

## [0.128.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: **peso y su gráfica** (`Food/Weight.aspx`, desde la tarjeta «Peso» del calendario y desde «Tu objetivo»). Apunta tu peso (uno por día, de 30 a 300 kg); la gráfica enseña los últimos 3, 6 o 12 meses con el valor de cada pesada al tocarla, y la tabla «Peso y kcal, mes a mes» compara el cambio de peso con lo que comiste frente a lo que te tocaba. La pesada más reciente actualiza también el peso del perfil, que usan la propuesta de objetivo y las calorías de los entrenos.

### Base de datos
- Script **`024_food_weights.sql`**: tabla `FoodWeights` (`PK (UserId, WeighDate)`, en cascada con `Users`, `CK_FoodWeights_Weight` de 30 a 300 kg). La app la crea sola al arrancar; para producción, aplicar el 024 (o el script completo regenerado).

## [0.127.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: **resumen de la semana con consejos**. El domingo (la semana que acaba) y el lunes (la pasada) el diario muestra «Tu semana», plegada para no tapar las comidas: días en tu objetivo, kcal de media y hasta 3 consejos sobre lo que más ha fallado (proteínas cortas, kcal de más y en qué comida, poca fibra, días muy por debajo, azúcares o sal altos, pocos días apuntados) con ideas sacadas de lo que ya sueles comer. En el calendario, «Esta semana» lleva los mismos consejos (o los de la semana pasada si esta aún no tiene).

## [0.126.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: **las medallas se ven fuera de la colección**. Al conseguir un gato o una medalla nueva (por ejemplo, al apuntar el día que completa una racha) sale un aviso con el gato saltando y su nombre; al tocarlo se abre la colección. Tu mejor medalla aparece junto a la racha en la cabecera.

## [0.125.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: al **crear o editar un alimento propio** se pueden poner también **fibra, azúcares y sal** por 100 g (opcionales). Antes se descartaban, así que esos alimentos no contaban en el resumen de fibra, azúcares y sal del día. Los azúcares no pueden pasar de los hidratos.

## [0.124.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: **editar y eliminar tus alimentos**. En «Crear» salen ahora «Tus alimentos»: al tocar uno se carga en el formulario para cambiar nombre, marca, código, kcal, macros o ración («Guardar cambios») o eliminarlo; el «+» lo sigue apuntando directamente. También desde la cantidad de un alimento tuyo, con «Editar este alimento». Lo que ya apuntaste no cambia (cada entrada guarda su copia) y al eliminar un alimento se queda en el diario.

## [0.123.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: **medallas** en la colección de gatos. Nuevo apartado «Medallas» con 8 gatos que suben de bronce a plata, oro y diamante: días apuntados, mejor racha, días en tu objetivo de kcal, días con tus proteínas, sesiones de surf, horas surfeando, entrenos de BST Training y kcal quemadas. Cada tarjeta toma el color de su medalla, enseña las cuatro y lo que falta para la siguiente; el diamante brilla. Cada medalla nueva cuenta como logro para «¡Nuevo!» y la celebración.

## [0.122.2-beta] - 2026-12-21

### Cambiado
- MA'S FOOD TRACKER: en el ejercicio del diario, las sesiones de surf dicen «Surf» debajo del nombre en vez de «BST Training» (los entrenamientos lo siguen diciendo).

## [0.122.1-beta] - 2026-12-21

### Corregido
- **La sesión ya no se cierra sola durante el día.** El servidor firmaba las sesiones con una clave que cambiaba cada vez que reiniciaba la app (al publicar o cuando el proveedor la recicla), y entonces pedía entrar otra vez. Ahora la clave es fija (`machineKey.config`, enlazado desde `Web.Release.config`; el archivo **no** se sube a GitHub porque el repositorio es público y hace falta para publicar). Al publicar esta versión se cierra la sesión una última vez.
- «Recordarme» viene **marcado por defecto** en el inicio de sesión de BST Training (como en MA'S FOOD TRACKER), y al registrarse la sesión también queda recordada: dura 14 días sin usar la app y se alarga cada vez que la usas.

## [0.122.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: **más gatos animados**. Al marcar un cheat day, el gato se come el sushi con su gorro de fiesta; en la colección, si has conseguido gatos nuevos desde la última vez, uno salta de alegría con confeti; mientras buscas un alimento, un gato mira con su lupa; en «Escanear», otro escanea el código de barras en la esquina de la cámara; en el diario, el gato del anillo duerme respirando cuando aún no has apuntado nada, y en el ejercicio el gato surfea la ola o levanta la barra. Todos se paran con el interruptor «Animaciones» del pie.

## [0.121.0-beta] - 2026-12-21

### Añadido
- MA'S FOOD TRACKER: interruptor **«Animaciones»** en el pie de la app para activar o desactivar todas las animaciones (el gato comiendo, el del anillo, la fiesta del cheat day…). Se guarda en cada dispositivo; si no lo tocas, sigue el ajuste «reducir movimiento» del móvil.

## [0.120.0-beta] - 2026-12-21

### Cambiado
- MA'S FOOD TRACKER: en el inicio de sesión, el gato **come fideos de verdad**: una animación de 8 dibujos (mira el cuenco, coge los fideos con los palillos, sorbe, mastica y sonríe) en lugar del logo balanceándose con vapor.

## [0.119.1-beta] - 2026-12-21

### Corregido
- MA'S FOOD TRACKER: el botón «+» de la barra de abajo ya sale recto (antes estaba ligeramente girado) y el símbolo queda bien centrado.

## [0.119.0-beta] - 2026-12-21

### Añadido
- **Añadir un bloque nuevo a un entrenamiento.** En un día sin hacer, debajo de los bloques, el botón **«Añadir bloque»** abre una ventana para poner el nombre del bloque, marcar el **material** (sale marcado el de tu semana) y elegir uno o varios ejercicios (hasta 12) de los que se pueden hacer con ese material; los que no necesitan material salen siempre y hay un buscador. El bloque se añade al final, con 2 minutos de descanso antes y con las series, repeticiones y descansos habituales de cada ejercicio (luego se pueden editar como los demás).
- Sin cambios en la base de datos.

## [0.118.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **16 gatos nuevos en la colección** (ya son 28), ahora separada en Comida, Surf y Entreno. Comida: Gato verde (7 días con 25 g de fibra), Gato desayunador (desayuno apuntado 30 días), Gato leyenda (100 días seguidos) y Gato del año (365 días apuntados). Surf: Primera ola, Gato del mar (25 sesiones), Gato viajero (5 spots distintos), Gato valiente (olas de 2 m o más), Gato friolero (agua por debajo de 14 °C) y Gato incansable (sesión de 3 horas). Entreno: Primer sudor, Gato de gimnasio (50 entrenos), Gato a tope (4 entrenos en una semana), Gato doblete (surf y entreno el mismo día), Gato constante (8 semanas seguidas con surf o entreno) y Gato quemacalorías (10.000 kcal de ejercicio). Los de surf y entreno cuentan aunque no apuntes la comida. Cada uno con su dibujo.

## [0.117.0-beta] - 2026-12-20

### Cambiado
- MA'S FOOD TRACKER: **el «+» del buscador apunta directamente**. En los resultados de búsqueda, en «Recientes» y en «Lo que sueles tomar», el «+» añade el alimento a ese día y esa comida sin abrir la ventana de cantidad: con la cantidad de la última vez que lo apuntaste (o, si es la primera, 1 ración o 100 g). Esa cantidad se ve debajo del alimento. Tocando el resto del alimento se sigue abriendo la ventana para elegir la cantidad.

## [0.116.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **deslizar para eliminar**. En el diario, arrastra un alimento hacia la izquierda: aparece «Eliminar» para tocarlo, y si lo sueltas pasada la mitad se elimina directamente. Tocar el alimento sigue abriendo la ventana para cambiar la cantidad o quitarlo.

## [0.115.0-beta] - 2026-12-20

### Cambiado
- MA'S FOOD TRACKER: **dibujos nuevos del gato**. El gato del anillo del diario tiene su propia cara según cómo va el día (contento, preocupado si te pasas, dormido si aún no has apuntado nada), cada gato de la colección tiene su dibujo (primer bocado con fideos, racha de 7, trofeo, proteínas, equilibrista, chef, explorador, armadura y tarta de 100) y el resumen de la semana usa el gato contento o el dormido cuando no hay otro.

## [0.114.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **fibra, azúcares y sal**. Cada alimento apuntado guarda también su fibra, azúcares y sal (si el producto los tiene: Open Food Facts y los alimentos básicos, que ahora traen azúcares y sal). El resumen del día los muestra frente a las referencias habituales (fibra, al menos 25 g; azúcares, unos 50 g; sal, 5 g) y avisa si solo hay datos de una parte de lo apuntado. También se ven al elegir la cantidad.

### Base de datos
- Script **`023_food_fiber_sugar_salt.sql`**: columnas `Fiber`, `Sugar` y `Salt` (NULL) en `FoodEntries`. La app las crea sola al arrancar; para aplicarlo a mano en producción, ejecutar solo el 023 (o el script completo, que lo incluye). Lo apuntado antes queda sin dato.

## [0.113.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **colección de gatos** (`Food/Cats.aspx`, con una tarjeta en el calendario que avisa de los nuevos). 12 gatos que se consiguen apuntando: primer bocado, 7 y 30 días seguidos, una semanaza, el primer cheat day, días de surf o de entreno con la comida apuntada, objetivo de proteínas, días en el objetivo, alimentos propios, alimentos distintos y 100 días. Los que faltan salen en sombra con su progreso. Se calculan con tus propios datos, sin cambios en la base de datos.

## [0.112.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **«¿Qué ceno?»** (o desayuno, como, picoteo) en el diario: ideas con comidas que ya hiciste otros días o con lo que sueles tomar, con las cantidades ajustadas a lo que te queda (y a lo que le toca a esa comida). «Apuntar» las añade de una vez. Todo se calcula en el servidor con tus datos; no se consulta ningún servicio externo.

## [0.111.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **copiar un día entero**. «Copiar un día entero aquí» propone el último día con algo apuntado (o el que elijas), enseña lo que tiene y lo copia con sus cuatro comidas. No se copia a un cheat day.

## [0.110.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: el **gato del anillo** del diario reacciona al día: contento si vas dentro del objetivo, preocupado (con una gota de sudor) si te pasas y dormido si aún no has apuntado nada. Sin animación si el sistema pide reducir el movimiento.

## [0.109.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **lo que sueles tomar en cada comida**. Con el buscador vacío salen tus alimentos más repetidos en esa comida (últimos 120 días) con un botón «+ 150 g» que lo apunta con la cantidad de la última vez, sin pasar por la pantalla de cantidad. Al buscar, lo que ya tomas en esa comida sale antes.

## [0.108.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **racha de días apuntados** en la cabecera, con el gato levantando la barra: cuántos días seguidos llevas apuntando algo (un cheat day también cuenta). Si hoy aún no has apuntado nada, la racha sigue (contando hasta ayer) pero se ve atenuada. Al tocarla, el calendario; al pasar por encima, tu mejor racha.
- Sin cambios en la base de datos.

## [0.107.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **resumen de la semana** arriba del calendario: media de kcal, días en tu objetivo, cheat days, kcal de ejercicio y media de macros (sin los cheat days), con un gato según cómo vaya: levantando la barra (semanaza), sobre el sushi (semana golosa), surfeando (mucho ejercicio) o el del logo. Debajo, cómo fue la semana pasada.
- Sin cambios en la base de datos.

## [0.106.0-beta] - 2026-12-20

### Cambiado
- MA'S FOOD TRACKER: el apartado **Ejercicio** del diario lleva un rayo ⚡ en lugar de la tabla de surf.
- Cada ejercicio muestra a la izquierda un gato: **surfeando** si es una sesión de surf y **levantando la barra** si es un entrenamiento de BST Training.
- Sin cambios en la base de datos.

## [0.105.1-beta] - 2026-12-20

### Cambiado
- MA'S FOOD TRACKER: en un **cheat day ya no se pueden añadir comidas** (ni con «Añadir alimento», ni con el «+», ni con «Repetir lo del día anterior»; el servidor también lo rechaza). Las comidas vacías no se muestran y lo ya apuntado se conserva, sin contar.
- En un cheat day **el ejercicio de BST Training siempre se resta** de las 3.500 kcal, aunque en Objetivos esté desactivado (también en el calendario).
- Sin cambios en la base de datos.

## [0.105.0-beta] - 2026-12-20

### Añadido
- MA'S FOOD TRACKER: **cheat day**. En el resumen del día, «Marcar como cheat day» abre una ventana para confirmarlo; al confirmar, el gato cae sobre su montaña de sushi con confeti y el día pasa a contar como **3.500 kcal**, apuntes lo que apuntes, sin resumen de macros (tampoco las de cada alimento). Se quita con «Quitar cheat day».
- En el calendario de comidas, los cheat days llevan el gato, cuentan como 3.500 kcal en la media del mes (no en la de macros) y aparece cuántos ha habido.
- **Base de datos:** tabla nueva `FoodCheatDays`. En producción, aplicar `Database/Scripts/022_food_cheat_days.sql` (la app también la crea sola al arrancar).

## [0.104.2-beta] - 2026-12-19

### Cambiado
- En el inicio de sesión del modo proyector, la guía ya no es un botón ⓘ suelto: es una tarjeta más, **«Cómo usar la app»**, arriba del todo, encima de «Entrenamiento de prueba» y «Temporizador».
- Sin cambios en la base de datos.

## [0.104.1-beta] - 2026-12-19

### Cambiado
- En el móvil, el inicio de sesión ya no tiene la barra superior, y el botón de la guía (ⓘ) pasa a la esquina superior izquierda.
- Sin cambios en la base de datos.

## [0.104.0-beta] - 2026-12-19

### Añadido
- **Guía «Cómo usar BST Training»** (`Help.aspx`, pública: también sin cuenta). Se abre con el icono de información a la derecha de «Entrenamiento de prueba» en el inicio de sesión (también en el modo proyector) y con «Cómo se usa» en el pie. Es un documento con tres apartados, **Móvil**, **Proyector** y **Escritorio**, cada uno con su índice de subapartados (crear la semana, entrenar, mover y copiar, calendario, mando del proyector, descanso entre bloques, editar ejercicios, temporizador…) y capturas de pantalla.
- Sin cambios en la base de datos.

## [0.103.1-beta] - 2026-12-19

### Cambiado
- El inicio de sesión ya no muestra el aviso «Inicia sesión para continuar».
- Sin cambios en la base de datos.

## [0.103.0-beta] - 2026-12-19

### Cambiado
- **Al terminar un entrenamiento en el proyector o en el móvil, «Cerrar y ver resumen» abre un resumen compacto** (el mismo que el del calendario: duración, series, calorías, esfuerzo, nota y los ejercicios de cada bloque) en vez de la página completa del día con vídeos. En el proyector ocupa casi toda la pantalla, con los bloques en columnas y letra grande, para ver el entrenamiento entero sin desplazar. Al cerrarlo se vuelve al día; «Ver completo» enseña la página entera. En el ordenador normal sigue como antes.
- Sin cambios en la base de datos.

## [0.102.0-beta] - 2026-12-19

### Añadido
- **Copiar un entrenamiento a otro día.** Botón «Copiar a otro día» en cada día, «Copiar» en cada tarjeta de la semana y «Copiar a otro día» en el resumen de un entrenamiento hecho del calendario. Se elige la fecha (con atajos: hoy, mañana, un día después, una semana después) y se crea otro entrenamiento igual, con sus ejercicios, series y descansos, sin hacer. Sirve también para repetir uno ya hecho. Si ese día era de descanso, pasa a ser de entrenamiento; si ya tiene uno, no se copia.
- **Copiar una semana completa a la semana que elijas.** «Repetir la semana siguiente» pasa a ser «Copiar semana», que abre una ventana para elegir la semana destino (de 4 semanas antes a 8 después; por defecto, la siguiente). Si esa semana ya tiene plan sin entrenamientos hechos, pide confirmación y lo sustituye; las que tienen entrenamientos hechos no se ofrecen.
- Sin cambios en la base de datos.

## [0.101.0-beta] - 2026-12-19

### Añadido
- **Empieza tu entrenamiento en el proyector desde el móvil.** En «Mando del proyector», con la sesión iniciada en el móvil, sale un botón grande «Comenzar entrenamiento del sábado» (el día de hoy) y, debajo, «Elegir otro entrenamiento» con los que te quedan de esta semana y los de los próximos 7 días. Al pulsarlo, el proyector abre ese día y empieza solo: ya no hay que buscarlo con el mando del proyector. Si el proyector no tenía tu cuenta abierta, la abre antes.
- Sin cambios en la base de datos.

## [0.100.1-beta] - 2026-12-19

### Corregido
- **La voz vuelve a decir el nombre de cada ejercicio en el proyector** (y en cualquier ordenador con Chrome). Al empezar, la app «desbloqueaba» la voz con una frase en silencio que en Chrome a veces no terminaba nunca; la voz creía que seguía hablando, acababa cortando y Chrome descartaba justo el aviso del ejercicio. Ahora ese desbloqueo solo se hace en iPhone y iPad, la app lleva su propia cuenta de cuándo termina cada frase (sin fiarse de Chrome), nunca corta para hablar y prefiere una voz instalada en el equipo.
- Sin cambios en la base de datos.

## [0.100.0-beta] - 2026-12-19

### Añadido
- **Eliminar un entrenamiento.** Además de suspenderlo, un entrenamiento sin hacer se puede eliminar (por si se creó por error) con «Eliminar», junto a «Suspender», en el día y en la semana. Pide confirmación y se borra con todos sus ejercicios. Si era uno de los días del plan semanal, ese día queda como descanso; si era un entrenamiento añadido aparte (desde el calendario o del club), desaparece, y si la semana se queda vacía, también su plan. Los entrenamientos ya hechos no se pueden eliminar (son tu historial).
- Sin cambios en la base de datos.

## [0.99.0-beta] - 2026-12-19

### Cambiado
- **Resumen de un entrenamiento hecho en el calendario.** Al pulsar un día ya entrenado (o una sesión del historial) se abre una ventana con lo esencial, que se ve entera sin desplazar también en el móvil: fecha y hora, duración, series, calorías, esfuerzo, la nota y los ejercicios de cada bloque con sus series y repeticiones (el calentamiento en una línea). «Ver completo» abre el día como antes. Los entrenamientos sin hacer siguen abriendo el día directamente.
- Sin cambios en la base de datos.

## [0.98.1-beta] - 2026-12-19

### Corregido
- **Barra de menú del móvil fija al hacer scroll.** En iPhone y iPad, al bajar por la página Safari esconde su barra de herramientas y la barra de menú de la app se iba un poco hacia abajo. Ahora se queda siempre en el mismo sitio. En Android y en la app instalada no cambia nada.
- Sin cambios en la base de datos.

## [0.98.0-beta] - 2026-12-19

### Cambiado
- **Descanso entre bloques: material y ejercicios del siguiente.** En el reproductor, durante el descanso antes de un bloque nuevo se ve la lista del material que hay que preparar y la de los ejercicios de ese bloque (con sus series y repeticiones o tiempo). En modo proyector, el material va a la izquierda del temporizador y los ejercicios a la derecha; en el móvil, debajo del temporizador. La voz dice el material y todos los ejercicios del bloque.
- Sin cambios en la base de datos.

## [0.97.0-beta] - 2026-12-19

### Añadido
- **Descanso entre bloques.** En el entrenamiento del día, entre cada bloque y el siguiente aparece «Descanso entre bloques» con un desplegable (sin descanso, de 30 s a 10 min; **2 min por defecto**). Se guarda al cambiarlo y la página se queda donde estabas. En un entrenamiento ya hecho solo se ve el valor.
- El reproductor usa ese descanso al pasar de un bloque al siguiente (antes era el de la última serie, como mucho 1 min) y la voz lo dice en minutos («Descanso, 2 minutos»).
- Los descansos entre bloques cuentan dentro de la duración: al crear la semana y en el modo invitado, los entrenamientos llevan algo menos de ejercicios para que la sesión dure lo elegido; los minutos de cada día los incluyen.

### Base de datos
- Script **021_descanso_entre_bloques.sql**: columna `TrainingBlocks.RestAfterSeconds` (0-600 s, por defecto 120). Los bloques que ya hay toman 2 min. La app lo aplica sola al arrancar.

## [0.96.0-beta] - 2026-12-19

### Cambiado
- **Ordenar los ejercicios arrastrando.** En un entrenamiento sin hacer, la parte izquierda de cada ejercicio (su número, con unos puntos de agarre) se arrastra con el dedo o el ratón para cambiarlo de puesto dentro de su bloque; cerca del borde de la pantalla, la página se desplaza sola. Al soltar se guarda y la página se queda donde estabas. Con el teclado, las flechas ↑ y ↓ sobre el número lo suben o bajan.
- La ventana «Editar» ya no tiene «Subir» ni «Bajar».
- Sin cambios en la base de datos.

## [0.95.0-beta] - 2026-12-19

### Añadido
- **Quitar un ejercicio desde el listado del día.** Cada ejercicio de un entrenamiento sin hacer tiene un botón con una papelera («Quitar») junto a «Editar»; pide confirmación. No se puede quitar el único ejercicio de un bloque (avisa de que lo cambies por otro).
- **Se mantiene el scroll.** Tras quitar, editar, añadir o cambiar un ejercicio, la página se recarga y vuelve al mismo punto en lugar de ir arriba (también en el iPhone).
- Sin cambios en la base de datos.

## [0.94.0-beta] - 2026-12-19

### Añadido
- **Buscar al añadir un ejercicio a un día.** En el detalle de un entrenamiento, la ventana «Añadir ejercicio» tiene una barra de búsqueda: filtra la lista mientras escribes, por nombre, zona o material, sin tener en cuenta tildes ni mayúsculas. Con un solo resultado, Enter lo añade. En el ordenador el cursor ya está en la búsqueda; en el móvil no se abre el teclado solo.
- Sin cambios en la base de datos.

## [0.93.0-beta] - 2026-12-19

### Añadido
- **Admin · Ejercicios: filtro por material y búsqueda al momento.** Nuevo desplegable de material («Todo el material», «Sin material» o un tipo concreto: salen los ejercicios que lo necesitan). La barra de búsqueda filtra por nombre mientras escribes, sin tener en cuenta tildes ni mayúsculas. El tipo, el material y el estado también filtran al momento, sin recargar la página (ya no hace falta el botón «Filtrar»), y se mantienen al editar un ejercicio.
- Solo lo ven los administradores: sin nota en las novedades.
- Sin cambios en la base de datos.

## [0.92.0-beta] - 2026-12-19

### Añadido
- **Admin · Ejercicios: eliminar un ejercicio del todo.** Nuevo botón «Eliminar» en cada ejercicio (pide confirmación). El ejercicio sale del catálogo y ya no aparece en el admin ni en los planes nuevos, pero **los entrenamientos donde ya estaba no cambian**: cada plan guarda su propia copia (nombre, series, repeticiones, descripción y material).
  - Se guarda una copia en la tabla nueva `DeletedExercises`, con en cuántos planes estaba, cuándo y quién lo eliminó.
  - Los ejercicios del catálogo inicial que se eliminan no vuelven a aparecer al reiniciar la aplicación.
  - También se quita de los entrenos del club; si es el único ejercicio de alguno, no se deja eliminar (avisa de cuál).
  - Si solo quieres que no salga en los planes nuevos, sigue estando «Desactivar».
- Solo lo ven los administradores: sin nota en las novedades.
- **Base de datos: aplicar en producción `Database/Scripts/020_ejercicios_eliminados.sql`** (o el script completo). La aplicación también crea la tabla sola al arrancar.

## [0.91.0-beta] - 2026-12-19

### Cambiado
- **Admin · Ejercicios: activar y desactivar sin perder el sitio.** Al pulsar «Desactivar» o «Activar» ya no se recarga la página ni vuelve arriba: la fila se queda donde está, en gris y con la etiqueta «Inactivo» (aunque tengas el filtro «Activos»), y el botón cambia. El contador se actualiza al momento.
- Solo lo ven los administradores: sin nota en las novedades.
- Sin cambios en la base de datos.

## [0.90.1-beta] - 2026-12-18

### Cambiado
- **Modo proyector: inicio de sesión sin la barra superior.** En `Login.aspx`, con el modo proyector, se oculta la cabecera (logo e insignia «Beta»); el resto de páginas la mantienen. El logo sigue en la propia pantalla.
- Sin cambios en la base de datos.

## [0.90.0-beta] - 2026-12-18

### Añadido
- **Modo proyector: entrenamiento de prueba y temporizador arriba.** En la pantalla de inicio de sesión (`Login.aspx`), con el modo proyector, los dos accesos sin cuenta salen arriba a la izquierda, a la altura del código del móvil y en grande (con icono y una línea que explica cada uno), para verlos de un vistazo sin bajar. Abajo, en la tarjeta, ya no se repiten. Fuera del modo proyector no cambia nada.
- Sin cambios en la base de datos.

## [0.89.2-beta] - 2026-12-18

### Cambiado
- **Surf: sin barra bajo el tamaño de las olas.** En la ventana de cada sesión (`Surf.aspx`) se quita la barra que había debajo de la altura de ola; el número sigue con su color según el tamaño.
- Sin cambios en la base de datos.

## [0.89.1-beta] - 2026-12-18

### Corregido
- **Modo proyector: pantalla final del entrenamiento.** Con la valoración no cabía: el título quedaba cortado por arriba sin poder volver a él, los botones del 1 al 10 se montaban y se salían de la tarjeta, «Sesión terminada» tocaba el anillo y «Guardar valoración» quedaba por debajo. Ahora el anillo es más pequeño, el texto va a escala del anillo, la tarjeta es más ancha y los textos más grandes; todo cabe en 720p y 1080p (si alguna pantalla es más baja, se desplaza desde arriba). Se quita la etiqueta «Completado», que repetía lo de la barra de progreso.
- La hora del modo proyector se alinea con el borde izquierdo de la X (centrada se salía de la pantalla).
- Sin cambios en la base de datos.

## [0.89.0-beta] - 2026-12-18

### Añadido
- **MA'S FOOD TRACKER recuerda la cantidad de cada alimento.** Al volver a añadir algo que ya has apuntado, la cantidad propuesta es la de la última vez (en raciones si eran raciones enteras o medias; si no, en gramos) y debajo se indica «La última vez apuntaste … g». Si cambias la cantidad de una comida ya apuntada, la próxima vez se propone la nueva. Funciona desde el buscador, «Recientes» y el código de barras; solo cuenta tus propias comidas.
- Sin cambios en la base de datos: la cantidad sale de lo que ya tienes apuntado.

## [0.88.1-beta] - 2026-12-17

### Corregido
- **El nombre de la app de comidas es MA'S FOOD TRACKER** (estaba mal escrito como «TRUCKER»). Cambia en la cabecera, la pantalla de entrar, el título de las pestañas, los enlaces desde BST Training y el nombre de la app instalable («Food Tracker»). Quien ya la tenga en la pantalla de inicio del iPhone seguirá viendo el nombre antiguo hasta que la quite y la vuelva a añadir.
- El script de base de datos `019_food_trucker.sql` mantiene su nombre (ya está entregado). Sin cambios en la base de datos.

## [0.88.0-beta] - 2026-12-17

### Cambiado
- **MA'S FOOD TRUCKER: el gato del inicio de sesión está comiendo.** El logo de la pantalla de entrar se balancea un poco, como si sorbiera el ramen, y del cuenco sale vapor por detrás del icono. Es solo CSS (sin GIF ni archivos nuevos) y no se mueve si el móvil tiene activado «reducir movimiento».
- Sin cambios en la base de datos.

## [0.87.0-beta] - 2026-12-17

### Cambiado
- **MA'S FOOD TRUCKER: resumen del día más compacto.** El anillo de calorías restantes va a la izquierda y las barras de proteínas, hidratos y grasas a la derecha, en una sola tarjeta; debajo, la cuenta (objetivo, comida y ejercicio) en una fila. Ocupa mucho menos y se ven antes las comidas.
- Sin cambios en la base de datos.

## [0.86.1-beta] - 2026-12-17

### Corregido
- **MA'S FOOD TRUCKER: el botón «Añadir alimento» de cada comida no hacía nada.** Solo funcionaba el «+» de la barra inferior. Ahora cada botón abre el buscador con su comida (desayuno, comida, cena o aperitivos) ya elegida.
- Sin cambios en la base de datos.

## [0.86.0-beta] - 2026-12-17

### Añadido
- **MA'S FOOD TRUCKER: iconos de alimentos.** Si un alimento no tiene logotipo de supermercado o marca, en lugar de la inicial se ve un icono minimalista de lo que es: yogur, leche, queso, huevo, pan, cereales, arroz, pasta, sopa, legumbres, pescado, marisco, pollo, embutido, carne, patata, verdura, tomate, zanahoria, fruta, plátano, cítricos, frutos rojos, frutos secos, aceite, salsas y mermeladas, chocolate, galletas, bollería, helado, pizza, hamburguesa, bocadillo, aperitivos, café, zumo y agua, refrescos, cerveza, vino y batidos de proteína; si no encaja con ninguno, un plato. Se elige por el nombre del alimento (`Scripts/food-icons.js`).
- Sin cambios en la base de datos.

## [0.85.0-beta] - 2026-12-17

### Cambiado
- **Las series de un bloque se hacen entrelazadas.** Si un bloque tiene varios ejercicios, el entrenamiento hace una serie de cada uno por turnos: por ejemplo, flexiones, saltos y banca, y otra vez flexiones, saltos y banca, hasta terminar. El descanso de cada ejercicio va después de su serie. Si un ejercicio tiene menos series, deja de salir cuando las termina.
- «Saltar ejercicio» quita todas las series que le quedan a ese ejercicio, aunque estén repartidas.
- Sin cambios en la base de datos.

## [0.84.0-beta] - 2026-12-17

### Añadido
- **MA'S FOOD TRUCKER: logotipos en la lista de alimentos.** Si un producto es de un supermercado (o de su marca propia: Hacendado → Mercadona, Milbona → Lidl, Auchan → Alcampo…) se ve el logotipo del supermercado; si es de una marca conocida (Danone, Pascual, Central Lechera Asturiana, Campofrío, ElPozo, Gallo, Cola Cao, Mahou, Kellogg's…), el de esa marca. Sale en la búsqueda, en «Recientes» y al elegir la cantidad. Si no hay logotipo, se sigue viendo la inicial.
  - Es el icono que cada marca publica en su propia web. Lo descarga el servidor, comprueba que es una imagen y lo guarda en memoria 7 días (`Food/BrandLogo.ashx`, `Services/BrandLogos.vb`). El navegador nunca pide nada a otras webs y no se envía ningún dato del usuario.
  - Lista cerrada de 14 supermercados y unas 30 marcas (solo las que tienen un icono reconocible); para añadir una, `BrandLogos.Domains` y `Aliases`.
- Sin cambios en la base de datos.

## [0.83.2-beta] - 2026-12-17

### Corregido
- **Durante el entrenamiento nada tapa la descripción del ejercicio.** En el móvil los botones de abajo se ponían encima de la descripción, las series y «Siguiente». Ahora el reproductor ocupa justo la pantalla: la cabecera y los botones se quedan fijos y solo la parte central se desplaza si no cabe. En el móvil la descripción sube justo debajo del nombre y del material, sin el subtítulo repetido; los botones secundarios van en una sola fila y el anillo se ajusta a la altura de la pantalla.
- En escritorio (por ejemplo, un portátil de 768 px de alto) los botones ya no quedan fuera de la pantalla.
- Sin cambios en la base de datos. (El número de versión del ensamblado pasó directamente a 0.84.0 porque otra sesión lo cambió a la vez.)

## [0.83.1-beta] - 2026-12-17

### Corregido
- **La voz del entrenamiento vuelve a decir «Descanso» y el ejercicio siguiente.** Al acabar la cuenta atrás «3, 2, 1», la voz cortaba el último número para dar el aviso y el navegador (sobre todo Safari en iPhone) a veces descartaba el aviso. Ahora la voz nunca se corta: los números de la cuenta atrás solo suenan si no se está diciendo nada, y los avisos esperan a que acabe lo que suena. Vale también para el temporizador.
- Sin cambios en la base de datos.

## [0.83.0-beta] - 2026-12-17

### Cambiado
- **MA'S FOOD TRUCKER: al buscar, primero lo que ya has usado.** Los alimentos que ya has apuntado alguna vez y que contienen lo que escribes (sin importar tildes ni mayúsculas) salen los primeros, los más usados arriba, con la etiqueta «Ya usado» y las veces. Después van tus alimentos propios, los básicos y Open Food Facts, sin repetir ninguno.
- Sin cambios en la base de datos.

## [0.82.0-beta] - 2026-12-17

### Cambiado
- **MA'S FOOD TRUCKER: «Añadir alimento» ocupa toda la pantalla** en lugar de una ventana que sube desde abajo, para ver más resultados y recomendaciones de un vistazo. La cabecera (comida elegida y cerrar) se queda fija arriba al desplazarse. En el ordenador es una columna central a toda altura. La ventana de editar un alimento ya apuntado no cambia.
- Sin cambios en la base de datos.

## [0.81.0-beta] - 2026-12-17

### Cambiado
- **MA'S FOOD TRUCKER: tipografía más seria.** La letra redondeada y muy gruesa se sustituye por la del sistema (SF Pro en iPhone, Segoe UI en Windows, Roboto en Android), con pesos más ligeros y cifras de ancho fijo en calorías y macros. No se descarga ninguna fuente.
- Sin cambios en la base de datos.

## [0.80.0-beta] - 2026-12-17

### Añadido
- **MA'S FOOD TRUCKER: productos de los supermercados de España.**
  - El buscador de Open Food Facts muestra **primero los productos que se venden en España** (Hacendado, Eroski, Carrefour, Dia, Lidl…) y solo si salen pocos completa con los del resto del mundo.
  - Se puede **buscar por supermercado o marca propia** escribiéndolo junto al alimento: «yogur mercadona», «leche hacendado», «pan carrefour», «queso lidl», «galletas dia», «el corte inglés», Eroski, Consum, Alcampo, Aldi, bonÀrea, Froiz, Gadis, Ahorramas, Caprabo, Condis, Lupa…
  - La lista de alimentos básicos pasa de unos 95 a **245**: lo habitual del supermercado español con valores medios (embutidos, quesos, conservas, legumbres de bote, platos preparados como gazpacho, salmorejo, ensaladilla o tortilla, panadería y bollería, cereales, postres lácteos, salsas, picoteo, turrones y bebidas). Para un producto concreto, lo más exacto sigue siendo escanear su código de barras.
- Sin cambios en la base de datos.

## [0.79.0-beta] - 2026-12-17

### Añadido
- **MA'S FOOD TRUCKER tiene su propio inicio de sesión** (`/Food/Login.aspx`), con su estética: la cuenta y la contraseña son las mismas que en BST Training, pero ya no se sale a la pantalla de entrada de BST Training. Así la app instalada en la pantalla de inicio del móvil se abre y se entra desde ella misma.
  - «Recordarme» viene marcado para no tener que escribir la contraseña cada vez que se abre la app.
  - Si se entra sin sesión en cualquier página de la app (o caduca mientras se usa), se va a este inicio de sesión y, al entrar, se vuelve a la misma página.
  - Enlaces a «¿Has olvidado tu contraseña?» y «Crear una cuenta» (los de BST Training). Si la cuenta aún tiene que completar sus datos o cambiar una contraseña temporal, se hace en BST Training.
  - Una cuenta sin acceso (de momento, quien no es administrador) ve «Tu cuenta todavía no tiene acceso» y no entra.
- **Cerrar sesión** dentro de la app (al pie de cada página), que vuelve a su inicio de sesión.
- Sin cambios en la base de datos.

## [0.78.1-beta] - 2026-12-17

### Cambiado
- **BST Training**: el acceso a MA'S FOOD TRUCKER de la cabecera (menú de arriba y botón junto a Admin en el móvil) es **solo el icono del gato**, sin texto. El enlace del pie no cambia.
- Sin cambios en la base de datos.

## [0.78.0-beta] - 2026-12-17

### Añadido
- **MA'S FOOD TRUCKER** (`/Food/`): apartado nuevo para apuntar lo que comes y controlar calorías y macros, con estética propia (crema, tomate y el gato del ramen) y la misma cuenta que BST Training. **De momento solo lo ven los administradores**: pestaña «MA'S FOOD TRUCKER» en la barra de administración, enlace «Food Trucker» en el menú y en el pie, y acceso directo junto al botón Admin en el móvil.
  - **Diario del día**: Desayuno, Comida, Cena y Aperitivos. Anillo con las calorías que te quedan (objetivo − comida + ejercicio), barras de proteínas, hidratos y grasas, y días anteriores y siguientes con las flechas. Tocar un alimento deja cambiar los gramos, moverlo a otra comida o quitarlo; «Repetir lo del día anterior» copia esa comida.
  - **Añadir alimentos**: buscador (alimentos básicos de una lista propia, tus alimentos y los productos de **Open Food Facts**), «Recientes», **escanear el código de barras** con la cámara (también en iPhone) o escribirlo, y **crear un alimento propio** con los datos de la etiqueta. La cantidad se elige en gramos o en raciones.
  - **Objetivo de calorías** configurable, con reparto de macros en % y una calculadora a partir del peso, la altura, la edad y el sexo del perfil (Mifflin-St Jeor).
  - **Ejercicio de BST Training**: los entrenamientos completados y las sesiones de surf del día se suman solos (con las mismas calorías estimadas de BST Training); se puede desactivar en Objetivos.
  - **Calendario** del mes: calorías de cada día frente al objetivo (en tu objetivo, por encima o muy por debajo), ejercicio y medias del mes.
  - **Se instala como app aparte** en la pantalla de inicio del iPhone («Compartir → Añadir a pantalla de inicio») y en Android, con su propio icono y nombre («Food Trucker»).
- Base de datos: **script `019_food_trucker.sql`** (tablas `FoodProducts`, `FoodEntries` y `FoodGoals`). La app lo aplica sola al arrancar; en producción aplicar el script 019.
- Librería ZXing 0.21.3 (`Scripts/zxing/`, Apache-2.0) para leer códigos de barras en los navegadores sin lector propio (Safari en iPhone); solo se carga al abrir «Escanear».

## [0.77.0-beta] - 2026-12-17

### Cambiado
- **Surf**: las sesiones **ya no guardan las mareas** (no se piden a Open-Meteo) y la ventana del día ya no muestra la curva de mareas.
- Se quitan las descripciones interpretadas: el tamaño de la ola respecto al cuerpo («Por la cabeza», «Doble de la cabeza»… «(aprox.)»), el traje recomendado según el agua y la palabra del viento («Calma», «Flojo»…). Quedan solo los datos.
- Base de datos: sin cambios de esquema. La tabla `SurfTides` se queda sin uso (las mareas ya guardadas no se borran, solo dejan de mostrarse).

## [0.76.0-beta] - 2026-12-16

### Cambiado
- **El móvil ya no se bloquea**:
  - mientras el **mando del proyector** está conectado;
  - mientras está abierto el **temporizador** o el **reproductor del entrenamiento** (también en pausa).
- Si sales de la app y vuelves, se vuelve a activar (antes, en el entrenamiento, se perdía para siempre).
- En iPhone y en navegadores sin esta función se usa un vídeo invisible, negro y sin sonido para mantener la pantalla encendida.
- Sin cambios en la base de datos.

## [0.75.0-beta] - 2026-12-16

### Corregido
- **Voz en los entrenamientos**: al empezar cada ejercicio se dice en voz alta **su nombre** (lo primero), la serie y la cantidad; en cada descanso se dice **«Descanso»**, los segundos y el siguiente ejercicio.
- La voz a veces no se oía: al cortar la cuenta atrás «3, 2, 1» para anunciar lo siguiente, el navegador (Chrome y Safari en iPhone) descartaba el aviso. Ahora espera un instante antes de hablar. También mejora los avisos del temporizador («Trabajo», «Descanso», «Tiempo finalizado»).
- Sin cambios en la base de datos.

## [0.74.0-beta] - 2026-12-16

### Cambiado
- **Temporizador**: se quitan **Ciclos**, **Entre ciclos** y **Enfriamiento**; quedan Preparación, Trabajo, Descanso y Rondas.
- **Modo proyector**: el temporizador vuelve a las tarjetas con **«−» y «+»** (se manejan con el mando). Fuera del modo proyector sigue la lista con el selector de ruedas.
- **Voz**: al empezar cada fase dice «Trabajo» o «Descanso» (y «Prepárate» al principio), y al acabar dice **«Tiempo finalizado»**.
- Sin cambios en la base de datos.

## [0.73.0-beta] - 2026-12-16

### Cambiado
- **Temporizador rediseñado**: la configuración es una **lista** (punto de color, nombre, explicación y valor con «›»). Al tocar una fila se abre un **selector de ruedas** que se deslizan: minutos y segundos (de uno en uno) o el número de rondas/ciclos, con «Cancelar» y «Hecho». En el móvil sale desde abajo; con teclado se usan las flechas. Desaparecen los botones «−» y «+».

### Añadido
- **Ciclos**: repite todas las rondas varias veces.
- **Entre ciclos**: descanso al acabar cada ciclo (solo cuenta con más de un ciclo).
- **Enfriamiento**: tiempo al final del entrenamiento.
- Por defecto valen 1 ciclo, 0 y 0, así que lo de antes funciona igual. El reproductor muestra «Ronda X de Y · ciclo N de M», avisa por voz y la duración total los incluye.
- En móviles bajos se ocultan las explicaciones de cada fila para que quepa todo sin desplazar.
- Sin cambios en la base de datos.

## [0.72.1-beta] - 2026-12-16

### Corregido
- **Temporizador en el móvil**: los botones «−» y «+» tapaban los números. Ahora el número ocupa todo el ancho y los botones van debajo.
- **Selector de tiempo**: los desplegables muestran solo números (sin «min» ni «s»; ya lo dicen sus títulos) y los segundos van de uno en uno (00 a 59).
- Sin cambios en la base de datos.

## [0.72.0-beta] - 2026-12-16

### Añadido
- **Temporizador**: además de «−» y «+», al **pulsar el número** de Preparación, Trabajo o Descanso se abre una ventana con dos desplegables, **minutos y segundos** (de 5 en 5); en Rondas, un desplegable con el número de rondas. En el móvil se usa la rueda de selección del propio teléfono, así se configura rápido. Se respetan los mismos límites de siempre.
- Sin cambios en la base de datos.

## [0.71.0-beta] - 2026-12-16

### Cambiado
- **Temporizador en el móvil**: sin título ni párrafo arriba y sin los textos de ayuda, para que se vea todo sin desplazar. Las configuraciones rápidas (Tabata, HIIT, Boxeo, Circuito) van en una fila, los cuatro ajustes en dos columnas y la duración total junto al botón «Empezar». En el ordenador no cambia.
- Sin cambios en la base de datos.

## [0.70.0-beta] - 2026-12-16

### Cambiado
- **Iniciar sesión en el móvil**: arriba solo queda el logo; se quitan el título, la frase «Inicia sesión para…» y la lista de ventajas. El formulario sube y el botón «Entrar» se ve sin desplazar (también en pantallas pequeñas). «Recordarme» se queda sin su descripción en el móvil. En el ordenador y en «Crear cuenta» no cambia nada.
- Sin cambios en la base de datos.

## [0.69.0-beta] - 2026-12-16

### Cambiado
- **Inicio**: desaparece el botón «Ver mi semana». Ahora se pulsa **la tarjeta de la semana entera** (o su título) para entrar en esa semana. Los días de la tira y «Continuar» siguen llevando a su día.
- Sin cambios en la base de datos.

## [0.68.0-beta] - 2026-12-16

### Cambiado
- **Calendario de surf**: debajo del mes solo se ve el número de sesiones; ya no aparecen el tiempo en el agua ni las calorías del mes (las calorías de cada sesión siguen en la lista y en el detalle del día).
- Sin cambios en la base de datos.

## [0.67.0-beta] - 2026-12-16

### Cambiado
- **Inicio en el móvil**: arriba solo se ve el logo de BST Training, sin el título («Tu fuerza se construye…») ni el párrafo de presentación. Los botones «Crear la próxima semana» y «Ver mi semana» siguen debajo. En el ordenador no cambia.
- Sin cambios en la base de datos.

## [0.66.0-beta] - 2026-12-16

### Cambiado
- **Calendarios sin título ni descripción**: en Entrenamientos y en Surf la página empieza directamente por el selector «Entrenamientos / Surf».
- **Surf**: para apuntar una sesión hay un solo botón **«+»** a la derecha del selector (además del «+» de cada día).
- **Entrenamientos**: «Mover» y «Hoy» van a la derecha del selector. «Nueva semana» sigue en la cabecera (y en el «+» de la barra inferior del móvil).
- En el móvil, la cabecera del mes se reordena (mes y flechas en una línea, el resumen debajo a todo lo ancho) para que **el mes entero se vea al entrar, sin desplazar**. No se ha reducido el tamaño de nada.
- Sin cambios en la base de datos.

## [0.65.0-beta] - 2026-12-16

### Cambiado
- **Lista de sesiones del mes de surf**: cada sesión muestra
  - la **ola**: icono de ola, altura, periodo y una flecha con la dirección del mar;
  - el **viento**: icono de viento, flecha con su dirección, la dirección en letras (p. ej. «NO») y la velocidad en km/h.
- Desaparece la etiqueta suelta «Mar del …» (ahora es la flecha de la ola). Al pasar por encima se lee todo en texto.
- Sin cambios en la base de datos.

## [0.64.2-beta] - 2026-12-16

### Corregido
- En el móvil, el calendario de surf muestra **como mucho 4 gotas por día** (dos filas de dos) y sin «+N», para que se vean bien y no tapen el número del día. Todas las sesiones siguen en el detalle del día. En el ordenador no cambia.

## [0.64.1-beta] - 2026-12-16

### Corregido
- Las gotas (surf) y las mancuernas (entrenamientos) de cada día se colocan **en horizontal**, una al lado de otra; si no caben, pasan a la fila siguiente. En el móvil se veían una debajo de otra porque no cabían dos en la casilla: ahora son un poco más pequeñas y caben dos por fila.
- Sin cambios en la base de datos.

## [0.64.0-beta] - 2026-12-16

### Cambiado
- **Calendario de entrenamientos más limpio**: cada entrenamiento del día se ve como **una mancuerna** en lugar de su nombre, que descuadraba las casillas. El nombre y el estado salen al pasar por encima; pulsarla abre el día. Hecho = mancuerna en verde; suspendido = discontinua y apagada.
- Mover (arrastrar o el modo «Mover») funciona igual con las mancuernas.
- Sin cambios en la base de datos.

## [0.63.0-beta] - 2026-12-16

### Cambiado
- **Calendario de surf más limpio**: cada día muestra solo **una gota por sesión** (como mucho 4 y «+N»), en lugar de los minutos y la altura de ola, que descuadraban las casillas. Al pasar por encima de una gota se ve el spot y la duración; al pulsarla (o la casilla) se abre el detalle del día. En el móvil, en los días que ya tienen sesiones el «+» se quita para que no se monte con las gotas: se añade otra desde «+ Añadir» del detalle del día.
- Sin cambios en la base de datos.

## [0.62.0-beta] - 2026-12-16

### Cambiado
- **El mapa de spots ya no ocupa el formulario**: al apuntar una sesión de surf solo se ve el desplegable del spot y, a su derecha, un **botón con un icono de mapa** que abre el mapa en una ventana aparte (a pantalla casi completa en el móvil).
- En esa ventana, tocar un punto elige el spot (se ve «Elegido: …») y «Listo» vuelve al formulario. Tocar fuera de los puntos marca **«Otro sitio»** en ese lugar y, al volver, pide su nombre.
- El mapa solo se carga si se abre. Sin cambios en la base de datos.

## [0.61.0-beta] - 2026-12-16

### Quitado
- **Intensidad de las sesiones de surf**: ya no se pide al apuntar una sesión ni se muestra en el calendario, la lista ni el detalle del día. Las calorías se calculan siempre como una sesión normal (MET 4), también en las sesiones antiguas.
- La API (`Api/Sessions.ashx`) ya no devuelve `intensity` en las sesiones de surf.
- Sin cambios en la base de datos: la columna `SurfSessions.Intensity` se conserva (valor por defecto 2) y la app ya no la usa.

## [0.60.0-beta] - 2026-12-16

### Añadido
- **Detalle del día de surf**: al pulsar un día con sesiones en el calendario (o «Ver» en la lista) se abre una ventana con cada sesión y sus condiciones; en el móvil sale desde abajo y en el ordenador es una ventana ancha.
  - **Olas** en grande (media–máxima de 7 a 20 h), con su altura aproximada respecto al cuerpo («Por el pecho», «Por la cabeza»…) y una barra de tamaño.
  - **Mar de fondo** (altura, periodo y dirección) y **dirección del mar** (oleaje total, en texto y grados, con el periodo), con flechas que apuntan hacia donde va el mar.
  - **Viento**: fuerza (Calma, Flojo, Moderado…), km/h, dirección en texto y grados, rachas y flecha.
  - **Agua**: temperatura y qué traje llevar.
  - **Mareas del día**: curva con las horas de luz sombreadas y pleamares y bajamares con hora y altura.
  - Spot, zona, duración, intensidad, calorías, nota y «Borrar sesión».
- En el calendario, cada día con condiciones muestra la ola máxima; en la lista del mes, chips con la ola, la dirección del mar y el viento (sustituyen a la línea provisional de la 0.58).
- Sin cambios en la base de datos (la dirección del mar ya se guardaba).

## [0.59.0-beta] - 2026-12-16

### Cambiado
- **Surf empieza por el calendario**: al entrar en el apartado de surf se ve directamente el calendario del mes con las sesiones, a todo lo ancho.
- **«+» en cada día** (hoy y hasta un año atrás) para apuntar una sesión ese día, y un botón general **«+ Nueva sesión»** (para hoy) arriba.
- El formulario (fecha, duración, intensidad, spot con mapa y nota) se abre en una ventana; en el móvil sale desde abajo. Si falta algún dato, la ventana vuelve a abrirse con el aviso.
- Sin cambios en la base de datos.

## [0.58.0-beta] - 2026-12-16

### Añadido
- **Condiciones de cada sesión de surf**: al apuntarla se guardan las del día en ese spot (resumen de 7 a 20 h, hora local del spot):
  - **Olas**: altura media y máxima, periodo y dirección; también el mar de fondo.
  - **Viento**: fuerza media (km/h), rachas máximas y dirección en texto (N, NO, ONO…) y en grados.
  - **Mareas del día**: horas y alturas de las pleamares y bajamares (aproximadas).
  - Temperatura del agua.
- Fuente: [Open-Meteo](https://open-meteo.com) (gratis, sin clave; uso no comercial con atribución CC BY 4.0). Windguru no tiene una API para leer sus datos ni guarda el histórico, y Surfline solo da la previsión de hoy en adelante.
- Si Open-Meteo no responde, la sesión se guarda igual y las condiciones se completan solas al volver a Surf. Las sesiones con «Otro sitio» sin punto en el mapa no tienen condiciones.
- De momento se ven en una línea debajo de cada sesión del mes; cómo y dónde mostrarlas se decidirá más adelante.

### Base de datos
- Script **`018_condiciones_surf.sql`**: tablas `SurfConditions` (una fila por sesión) y `SurfTides` (pleamares y bajamares), borradas en cascada con la sesión. **Aplicar en producción** (después del 017).

## [0.57.0-beta] - 2026-12-16

### Añadido
- **Spot de surf en un mapa**: al apuntar una sesión de surf, el sitio se elige en un selector (agrupado por país y región) o tocando su punto en el mapa. Por defecto sale **Bakio**.
- **Lista mundial de spots propia** (unos 140: costa vasca, Cantábrico, Galicia, Canarias, Francia, Portugal, Europa, África, América, Asia y Oceanía). No se descarga de Surfline: Surfline no tiene una API pública, y los nombres y las coordenadas son datos geográficos públicos.
- **«Otro sitio»**: para un spot que no está en la lista, se escribe su nombre y, si se quiere, se toca en el mapa dónde fue.
- Mapa con [Leaflet](https://leafletjs.com) 1.9.4 (licencia BSD-2, copiado en `Scripts/leaflet/`, sin NuGet) y teselas de © OpenStreetMap. Las sesiones antiguas conservan el nombre que se escribió.

### Base de datos
- Script **`017_spot_surf.sql`**: columnas `SurfSessions.SpotKey`, `SpotLatitude` y `SpotLongitude` y restricción `CK_SurfSessions_Coords`. **Aplicar en producción.**

## [0.56.0-beta] - 2026-12-15

### Cambiado
- **Duración de 20 a 75 min** (de 5 en 5) al crear la semana y al añadir un entrenamiento desde el calendario.
- **Más minutos = más ejercicios**, no ejercicios más largos: las series y los descansos solo dependen de si la sesión es corta (20-35 min) o normal; el tiempo que falta se llena añadiendo ejercicios del material elegido a la fuerza, el circuito y el core (y a las combinaciones en los días de boxeo). Si sobra, se quitan ejercicios; solo con lo mínimo se baja alguna serie.
- **En la revisión de la semana** (paso 2) se puede cambiar la duración, y al desmarcar ejercicios baja la duración máxima posible («Con los ejercicios marcados, cada sesión puede durar hasta X min»); si la elegida ya no cabe, se baja sola.
- Sin cambios en la base de datos.

## [0.55.1-beta] - 2026-12-15

### Corregido
- En modo proyector, la etiqueta del material del bloque era demasiado grande, ocupaba dos líneas y empujaba hacia arriba el «Trabajo / Descanso», que quedaba cortado. Ahora va en una línea; sin material dice solo «Sin material».

## [0.55.0-beta] - 2026-12-15

### Añadido
- **Hora en el modo proyector**: mientras se entrena (reproductor de sesión, modo invitado y temporizador), debajo de la X de la esquina superior izquierda se ve la hora en formato 24 h (`HH:mm`). Fuera del modo proyector no se muestra.

## [0.54.0-beta] - 2026-12-15

### Añadido
- **Descanso en los entrenamientos del club** (admin, `AdminClubWorkouts.aspx`): junto a «Series por ejercicio», «Descanso entre series» para todos sus ejercicios (sin descanso, 10 s… 1 min) o «el de cada ejercicio (catálogo)», como hasta ahora. Se ve en la lista de propuestos. Una vez que alguien lo añade a su semana, puede seguir ajustando el descanso de cada ejercicio con «Editar».

### Base de datos
- Script **016** (`Database/Scripts/016_descanso_entrenos_club.sql`): columna `ClubWorkouts.RestSeconds INT NULL` con `CK_ClubWorkouts_Rest` (0-60). Los entrenamientos existentes quedan con NULL (el descanso del catálogo, sin cambios). La app la crea sola al arrancar.

## [0.53.0-beta] - 2026-12-15

### Cambiado
- En el reproductor, el **«Siguiente»** indica también cuánto es el próximo ejercicio: repeticiones o duración (p. ej. «Siguiente: Zancadas · 10 repeticiones · serie 1 de 4»). En el descanso también lo dice la voz. El mando del móvil lo ve igual.

## [0.52.0-beta] - 2026-12-15

### Cambiado
- **Descansos de 1 minuto como máximo** en todos los entrenamientos (`WorkoutGenerator.MaxRestSeconds` = 60): al generar la semana (antes la fuerza descansaba 90-120 s), con el ajuste según la semana anterior, al añadir un entrenamiento, en el modo invitado y en los entrenamientos del club.
  - Los planes ya guardados se muestran y se hacen con el descanso recortado a 60 s (los datos de la base de datos no se modifican).
  - Al editar un ejercicio, el descanso va de 0 a 60 s; en el catálogo de ejercicios (admin), también.
  - El temporizador independiente (`Timer.aspx`) no cambia: su descanso lo elige cada uno.
- Sin cambios en la base de datos.

## [0.51.0-beta] - 2026-12-15

### Añadido
- **Material antes de cada bloque**: en el descanso que va antes de un bloque nuevo, el reproductor dice y muestra el material que hace falta («Prepara el material»: mancuernas, banca…). Si no hay descanso antes (el primer bloque), se dice al empezarlo. Durante el bloque se ve una etiqueta con su material.
- En el detalle del día (y en el modo invitado), cada bloque indica su material o «Sin material: peso corporal».

## [0.50.0-beta] - 2026-12-15

### Añadido
- **Mando del propio proyector** (en modo proyector): las flechas del mando ya no mueven un cursor; saltan de botón en botón al más cercano en esa dirección (como en una tele), que se resalta en grande, y **OK** lo pulsa. Funciona en cualquier página, en las ventanas (solo dentro de la que está abierta) y en los reproductores.
  - Mientras se usa el mando se oculta el puntero del ratón; vuelve al mover el ratón.
  - En los campos de texto, izquierda/derecha siguen moviendo el cursor del texto, y en las listas desplegables las flechas cambian la opción.
  - El mando desde el móvil no cambia.

## [0.49.0-beta] - 2026-12-15

### Cambiado
- **La API pasa a ser solo para administradores** (de momento). El token ya no está en el perfil: cada admin lo genera en **Administración → API** (`AdminApi.aspx`).
  - Con el token de un admin se consulta cualquier usuario indicando su correo (`X-User-Email`); la respuesta incluye también su nombre. Correo inexistente → 404.
  - Si un admin deja de serlo, su token se revoca; si se desactiva, deja de valer.
  - Se quita la novedad de la 0.48 para los usuarios (ya no les afecta).
- Sin cambios en la base de datos.

## [0.48.0-beta] - 2026-12-15

### Añadido
- **API de sesiones** (`GET /Api/Sessions.ashx`): devuelve en JSON los entrenamientos completados y las sesiones de surf del usuario, cada una con tipo, fecha, título, duración y calorías, y los totales.
  - Acceso con el **correo** (`X-User-Email`) y un **token personal** (`Authorization: Bearer …`) que cada usuario genera en su perfil («Acceso a la API»). El token se muestra una sola vez; solo se guarda su hash. Se puede generar uno nuevo (el anterior deja de valer) o revocarlo.
  - Parámetros opcionales: `from` y `to` (`yyyy-MM-dd`; por defecto, los últimos 90 días; máximo 366) y `type` (`all`, `workout` o `surf`). El token nunca va en la URL.
  - Tras 10 intentos fallidos desde la misma IP, se bloquea 10 minutos.
- **Base de datos**: columnas `Users.ApiTokenHash`, `ApiTokenCreatedAt` y `ApiTokenLastUsedAt`. La aplicación las crea sola al arrancar; en producción, aplicar **`Database/Scripts/015_token_api.sql`** (o el `FORJA_completo.sql` regenerado).

## [0.47.0-beta] - 2026-12-15

### Añadido
- **Sesiones de surf** (nuevo apartado «Surf» del calendario, con pestañas Entrenamientos / Surf): apunta la fecha, la duración, la intensidad (suave, normal o intensa), el spot y una nota. Se ven en su propio calendario mensual, con el tiempo en el agua y las calorías aproximadas del mes, y se pueden borrar.
  - Calorías según tu peso: 3 MET suave, 4 normal y 5 intensa.
  - Solo sesiones ya hechas, hasta un año atrás.
- **Base de datos**: nueva tabla `SurfSessions`. La aplicación la crea sola al arrancar; en producción, aplicar **`Database/Scripts/014_sesiones_surf.sql`** (o el `FORJA_completo.sql` regenerado).

## [0.46.0-beta] - 2026-12-15

### Añadido
- **Calorías aproximadas de cada sesión**, según tu peso del perfil y el tipo de entrenamiento (fórmula MET × peso × horas; cada bloque tiene su intensidad: calentamiento, fuerza, core, metabólico, boxeo). El esfuerzo que valoras al terminar lo ajusta un poco.
  - Se ven al terminar la sesión, en el detalle del día completado y en el historial del calendario.
  - Sin peso en el perfil se calcula con 70 kg (el historial lo avisa).
  - Solo las ve cada usuario: no salen en la comunidad ni en las estadísticas del club.
- Sin cambios en la base de datos.

## [0.45.0-beta] - 2026-12-15

### Añadido
- **Añadir un entrenamiento desde el calendario**: cada día sin entrenamiento (vacío o de descanso, hasta dos meses antes o después de hoy) tiene un botón **+**. Se elige el tipo de sesión (piernas, tren superior, full body, acondicionamiento, boxeo…), la duración y el material, y se genera con ejercicios del catálogo. Después se abre su detalle, donde se puede editar como cualquier otro.
  - Si ese día era de descanso del plan, el descanso pasa a ser el entrenamiento. Si esa semana no tenía plan, se crea uno solo con ese entrenamiento.
- Sin cambios en la base de datos.

## [0.44.2-beta] - 2026-12-15

### Corregido
- **Detalle del día en el móvil**: los botones «Cambiar» y «Editar» de cada ejercicio se salían de la tarjeta y apretaban el nombre. En el móvil ahora solo se ve su icono (redondo, como el de YouTube).

## [0.44.1-beta] - 2026-12-15

### Corregido
- **Volver de modo proyector a pantalla normal**: en el pie, «Pantalla» era solo una etiqueta y el único botón decía «Modo proyector» aunque ya estuviera activo, así que no había una opción clara para volver. Ahora hay dos opciones, **Normal** y **Proyector**, como en el selector de tema.
- **«Mando del proyector» solo en el móvil**: el enlace del inicio de sesión y el del pie ya no salen en el ordenador ni en modo proyector. En el móvil, con la sesión iniciada, ahora sí se ve en el pie (antes quedaba oculto con el resto de enlaces del pie).

## [0.44.0-beta] - 2026-12-15

### Añadido
- **Editar los ejercicios de un entrenamiento** (detalle del día, mientras no esté hecho):
  - «Editar» en cada ejercicio: cambiar series (1-10), repeticiones (1-200) o segundos (5-900) y descanso (0-600 s); subirlo o bajarlo dentro de su bloque; o quitarlo (no el último del bloque: ese se cambia con «Cambiar»).
  - «Añadir ejercicio» al final de cada bloque: ejercicios del mismo tipo, con el material de esa semana y que no estén ya en el día.
  - Los minutos estimados del día se recalculan, y el temporizador usa los valores nuevos.
- Sin cambios en la base de datos.

## [0.43.0-beta] - 2026-12-15

### Añadido
- **Mover un entrenamiento a otro día**: en la semana («Mover» bajo cada entrenamiento) y en el detalle del día («Mover a otro día») se elige la nueva fecha (con atajos: un día antes, uno o dos días después, una semana después). Si ese día era de descanso de la misma semana, se intercambian.
  - **Desde el calendario**: en el ordenador se arrastra el entrenamiento a otra casilla; en el móvil (o en cualquier pantalla), «Mover» → tocar el entrenamiento → tocar el día nuevo.
  - Solo se mueven entrenamientos sin hacer (los completados son historial), y hasta dos meses antes o después de hoy.
- **Suspender un entrenamiento**: sigue en la semana y en el calendario marcado como **Suspendido** (tachado), no cuenta como pendiente ni para el progreso de la semana, ni para el ajuste automático de la semana siguiente. No se puede empezar hasta **reactivarlo** (en la semana o en el día).
- **Base de datos**: nueva columna `TrainingDays.IsSuspended`. La aplicación la crea sola al arrancar; en producción, aplicar **`Database/Scripts/013_suspender_entrenamientos.sql`** (o el `FORJA_completo.sql` regenerado).

## [0.42.0-beta] - 2026-12-15

### Añadido
- **Elegir qué días entrenar al crear la semana**: en lugar de decir cuántos días, se marcan los días concretos (de lunes a domingo, de 1 a 7 días). Los demás quedan de descanso. Se proponen marcados los días de tu última semana (o lunes, martes, jueves, viernes y sábado si es la primera).
  - Los tipos de sesión se reparten entre los días elegidos igual que antes (piernas, tren superior, full body…), y el boxeo va a los días elegidos que mejor encajan.
- Sin cambios de base de datos.

## [0.41.0-beta] - 2026-12-08

### Añadido
- **Iniciar sesión en el proyector desde el móvil**: en el mando, si el móvil tiene la sesión iniciada, «Iniciar sesión en el proyector» abre esa cuenta en el proyector. Si no la tiene, «Iniciar sesión» lleva al inicio de sesión del móvil y, al entrar, la cuenta se abre sola también en el proyector (el código se recuerda). Desde el móvil también se puede **cerrar la sesión del proyector**.
  - La sesión del proyector no se recuerda: se cierra al cerrar su navegador (pensado para ordenadores compartidos).
  - El inicio de sesión solo lo puede recoger el propio proyector (clave secreta que nunca sale de él), una sola vez y durante 60 segundos. La cuenta sale siempre de la sesión del móvil, nunca de lo que envía el navegador.
- **El código se ve siempre en el proyector**, aunque no haya ningún móvil conectado: en la pantalla de inicio de sesión aparece en grande junto al formulario, y en el resto de páginas en la cabecera del temporizador o abajo a la izquierda. Se mantiene al iniciar o cerrar sesión.
- Sin cambios de base de datos.

## [0.40.0-beta] - 2026-12-08

### Añadido
- **Mando del proyector desde el móvil**: en modo proyector, la pantalla muestra un **código de 4 cifras** (en la cabecera del temporizador o abajo a la izquierda). Desde el móvil, en el inicio de sesión → «Mando del proyector» (sin necesidad de entrar con cuenta), se escribe el código y se ve el estado del proyector (fase, ejercicio, tiempo, serie) con sus mismos botones: empezar, pausar/reanudar, saltar serie/ejercicio/bloque, parar y terminar. Funciona con el temporizador, el modo invitado y los entrenamientos del plan.
  - «Parar» se confirma en el móvil; el proyector no muestra ninguna ventana de confirmación.
  - El código se mantiene al cambiar de página en el proyector y desaparece al quitar el modo proyector. Cuando el móvil está conectado, el código se marca en verde.
  - La conexión vive solo en memoria del servidor y caduca sola a los 30 minutos sin actividad; no se guarda nada en la base de datos. Se limitan los intentos de código incorrectos por dirección.
  - Nota: si se empieza desde el móvil, algunos navegadores no reproducen los avisos de voz o sonido en el proyector hasta que alguien toca la pantalla del proyector una vez.
- Sin cambios de base de datos.

## [0.39.1-beta] - 2026-12-02

### Corregido
- **Modo proyector**: en un proyector 1080p todo era tan grande que los botones quedaban fuera de la pantalla. Ahora los tamaños se ajustan a la altura de la pantalla: el temporizador, los textos y los botones se ven grandes pero **todo cabe sin hacer scroll**, y los botones quedan siempre abajo a la vista.
  - En modo proyector se ocultan el subtítulo y los enlaces a vídeos (YouTube / «Ver animación»), y la explicación bajo el temporizador se limita a dos líneas (completa en el panel lateral).
  - El resto de páginas ya no cambian de tamaño en modo proyector.

### Base de datos
- Sin cambios.

## [0.39.0-beta] - 2026-12-02

### Añadido
- **Modo proyector**: para seguir el entrenamiento o el temporizador desde lejos en una pantalla grande o un proyector. El temporizador, el anillo, el nombre del ejercicio, las series, las explicaciones y todos los botones e iconos se ven mucho más grandes.
  - Se activa con el botón del proyector en la cabecera del reproductor de la sesión y del temporizador, o en el pie de página («Pantalla → Modo proyector»). También funciona en modo invitado.
  - **Se recuerda en ese dispositivo** (cookie del navegador durante 1 año): la próxima vez se abre directamente en modo proyector. No se guarda la IP ni nada en la base de datos, así que los demás dispositivos de la misma wifi no cambian.

### Base de datos
- Sin cambios.

## [0.38.0-beta] - 2026-12-02

### Añadido
- **Reproductor en modo escritorio**: junto al temporizador aparece, a un lado, la **animación (GIF o imagen) del ejercicio** si la tiene; si no tiene, su **descripción** en grande (y deja de repetirse debajo del temporizador).
  - En el **descanso** se muestra ya el ejercicio que viene a continuación, para prepararlo.
  - En modo móvil no cambia nada.

### Base de datos
- Sin cambios.

## [0.37.0-beta] - 2026-12-02

### Añadido
- **Modo invitado a medida** (`Guest.aspx`): antes de elegir el entrenamiento se elige:
  1. **Duración**: 10, 20, 30, 45 o 60 minutos. El entrenamiento se ajusta solo: cambia las series, quita o añade ejercicios y, en las sesiones largas, añade una vuelta a la calma con estiramientos y otra vuelta de los bloques principales.
  2. **Personas**: solo, en pareja o en grupo (3 o más). En pareja o en grupo, varios ejercicios se cambian por su versión **sincronizada** (sentadillas con choque de manos, burpees sincronizados, plancha frente a frente, ola de burpees, sombra en espejo…) y se añade un bloque final en equipo.
  3. **Grupo**: cuerpo completo, piernas y glúteos, core y abdominales, tren superior y remada, cardio y HIIT, boxeo, y surf y movilidad.
- **Más entrenamientos**: de 5 a 20, unos 3 por grupo (por ejemplo «Circuito total», «Glúteos y estabilidad», «Core anti-rotación», «Espalda para la remada», «HIIT sin material», «Cardio con comba», «Técnica y defensa», «Pop-up y equilibrio» o «Movilidad y estiramientos»).
- La última duración y número de personas elegidos se recuerdan en el navegador. Cada combinación también funciona sin conexión una vez abierta.
- Como siempre en modo invitado, no se guarda nada en la base de datos.

### Base de datos
- Sin cambios (los ejercicios en pareja, en grupo y de surf solo existen en el modo invitado).

## [0.36.0-beta] - 2026-11-28

### Añadido
- **Animaciones y detalles visuales** en toda la app:
  - Las tarjetas y bloques de cada página entran con un pequeño desplazamiento escalonado, y los que están más abajo aparecen al llegar a ellos con el scroll.
  - Las cifras de las estadísticas (inicio, estadísticas, progreso) cuentan desde cero hasta su valor.
  - Olas del mar moviéndose despacio en la cabecera del inicio y del detalle de día.
  - Las barras de progreso se rellenan al cargar; destello en los botones principales; las tarjetas se elevan al pasar por encima.
  - Barra del móvil: indicador bajo la pestaña activa, botón «+» con un pulso suave y respuesta al pulsar.
  - Transición suave al cambiar de página (en los navegadores que lo admiten) y entrada animada de las ventanas.
  - **Confeti** al completar un entrenamiento o el temporizador, con los colores del tema.
- Si el dispositivo tiene activado «Reducir movimiento», no se muestra ninguna animación.

### Base de datos
- Sin cambios.

## [0.35.3-beta] - 2026-11-28

### Corregido
- **Temporizador en modo móvil**: mientras está abierto el reproductor de la sesión (o el temporizador por intervalos) se oculta la barra de menú inferior, que tapaba los botones (pausa, saltar, terminar…). Además la pantalla se ajusta a la altura visible del móvil (sin las barras del navegador ni la zona inferior del iPhone) y los botones quedan siempre fijos abajo aunque haya que desplazarse.

### Base de datos
- Sin cambios.

## [0.35.2-beta] - 2026-11-27

### Cambiado
- **Icono de la app con el logo de BST Training**: el icono (pantalla de inicio del iPhone/Android, pestaña del navegador y app instalada) lleva ahora el logo completo de BST Training. Es cuadrado y sin transparencias, así que en iPhone ya no aparecen bordes blancos a la derecha y abajo.
  - Los enlaces a los iconos llevan versión para que el navegador no use los antiguos guardados.
  - En un iPhone que ya tenga la app en la pantalla de inicio hay que quitarla y volver a añadirla para ver el icono nuevo (iOS no lo actualiza solo).

### Base de datos
- Sin cambios.

## [0.35.1-beta] - 2026-11-27

### Cambiado
- **Modo móvil**: los administradores tienen un acceso «Admin» junto al logo de la cabecera (en móvil el menú principal no se muestra).

### Base de datos
- Sin cambios.

## [0.35.0-beta] - 2026-11-27

### Añadido
- **Icono de YouTube en cada ejercicio** (detalle del día, entrenamientos de prueba y reproductor): abre en otra pestaña la búsqueda de **Shorts** de YouTube de ese ejercicio («<nombre> ejercicio técnica #shorts»), para ver rápido cómo se hace.

### Base de datos
- Sin cambios.

## [0.34.0-beta] - 2026-11-27

### Cambiado
- **Animaciones de los ejercicios a demanda**: si un ejercicio tiene una animación o imagen (GIF, JPG, PNG, WebP), ya no se muestra directamente; aparece un **icono de ojo** junto al nombre que la abre en una ventana. Hasta que se pulsa, la animación ni siquiera se carga.
  - En el reproductor, durante el ejercicio, el botón «Ver animación» abre la misma ventana por encima del temporizador (que sigue corriendo).
  - Se cierra con la X, con Esc o pulsando fuera; al cerrarla se deja de cargar.
  - Los enlaces a vídeos (YouTube…) siguen como «Ver cómo se hace».

### Base de datos
- Sin cambios.

## [0.33.0-beta] - 2026-11-27

### Añadido
- **Entrenamientos del club** (Administración → Entrenos del club): el entrenador propone el entrenamiento de un día eligiendo ejercicios del catálogo (agrupados por tipo) y las series.
  - **Ese mismo día** les sale a todos en el **inicio**, con «Hacerlo hoy». Al aceptarlo se añade como un día más de su semana (si no tienen plan esa semana, se crea solo con ese día) y lo hacen con el reproductor guiado; cuenta en historial, estadísticas, insignias y retos.
  - Si ya lo añadieron, el inicio lleva directamente a él (o indica que ya está hecho).
  - El admin ve cuántas personas lo han hecho; puede editarlo o retirarlo (los cambios no afectan a quien ya lo añadió).
- El calendario muestra los dos entrenamientos si un día coinciden el del plan y el del club.

### Cambiado
- Los días de cada semana se ordenan por fecha. «Repetir la semana siguiente» no copia los entrenamientos del club (son de un día concreto).

### Base de datos
- Aplicar `012_entrenamientos_del_club.sql` (o `FORJA_completo.sql`): tablas `ClubWorkouts` y `ClubWorkoutExercises` y columna `TrainingDays.ClubWorkoutId`. La aplicación también los crea sola al arrancar.

## [0.32.0-beta] - 2026-11-27

### Añadido
- **Registro de errores** (Administración → Errores): los errores no controlados de la aplicación y los fallos al guardar una sesión se guardan con fecha, página, usuario y detalle técnico, para poder revisarlos. Se conservan 90 días y el admin puede vaciarlos.
  - No se guardan contraseñas, datos de formularios, cookies ni direcciones IP.
  - Las páginas inexistentes (404) no se registran.
- **Página de error amable** (`Error.aspx`): fuera del servidor, quien encuentre un fallo ve un mensaje claro con enlace al inicio en vez de la página técnica de ASP.NET (y otra para «página no encontrada»).

### Base de datos
- Aplicar `011_registro_de_errores.sql` (o `FORJA_completo.sql`): tabla `ErrorLog`. La aplicación también la crea sola al arrancar.

## [0.31.0-beta] - 2026-11-27

### Añadido
- **Tema «GTA VI»** en el selector de tema del pie, junto a Automático, Claro y Oscuro: tema oscuro con la paleta del logo de GTA VI (atardecer de rosa a naranja sobre violeta, con toques turquesa).
  - Botones principales, títulos grandes, barras de progreso y la línea de la cabecera con el degradado del atardecer; anillos del temporizador en rosa (trabajo) y turquesa (descanso).
  - Solo usa los colores: ni el logo ni la tipografía del juego.

### Base de datos
- Sin cambios.

## [0.30.0-beta] - 2026-11-27

### Añadido
- **Eventos del club** (Administración → Eventos): el admin añade días especiales al calendario de todos, por ejemplo cuando el local está reservado. Nombre, descripción, fechas, si el local está reservado y, opcionalmente, el día en que se avisa a todos.
  - **Al crear la semana** se avisa de los eventos de esa semana (y de que el local está reservado esos días).
  - Se ven en el **calendario**, en cada día de **Mi semana** (con aviso si un día con entrenamiento coincide con el local reservado) y en el **detalle del día**.
  - **Aviso a los usuarios** el día elegido: sale una vez al entrar en la app (como los avisos del club) y en Novedades hasta que termina el evento. Editar o desactivar el evento actualiza o retira su aviso.
- Pestaña «Eventos» en el panel de administración.

### Base de datos
- Aplicar `010_eventos_del_club.sql` (o `FORJA_completo.sql`): tabla `ClubEvents`. La aplicación también la crea sola al arrancar.

## [0.29.0-beta] - 2026-11-27

### Añadido
- **Guardar sesiones sin conexión**: si terminas un entrenamiento sin cobertura, la sesión (y su valoración) se guarda en el dispositivo y se envía sola en cuanto vuelve la conexión o abres la app con internet. Aviso en el reproductor y al enviarse.
  - Cada sesión pendiente va asociada a la cuenta que la hizo: en un móvil compartido solo la envía esa cuenta.
  - El servidor evita duplicados (mismo día y misma hora de inicio). **Corregido**: esta comprobación fallaba por la distinta precisión de `datetime` y `datetime2` y un reenvío podía duplicar la sesión. Si el servidor la rechaza tres veces (p. ej. el día se borró), se descarta con un aviso.

### Base de datos
- Sin cambios.

## [0.28.0-beta] - 2026-11-27

### Añadido
- **Cambio obligatorio de la contraseña temporal**: cuando un administrador genera una contraseña temporal («Nueva contraseña»), al entrar con ella la app lleva al usuario a elegir una suya y no deja usar el resto hasta hacerlo. Después vuelve al inicio con un aviso.
- «¿Has olvidado tu contraseña?» y el mensaje del administrador lo explican.

### Base de datos
- Aplicar `009_contrasena_temporal.sql` (o `FORJA_completo.sql`): columna `Users.MustChangePassword`. La aplicación también la añade sola al arrancar.

## [0.27.0-beta] - 2026-11-27

### Cambiado
- El reproductor de los entrenamientos (detalle del día y entrenamientos de prueba) también muestra el **anillo de progreso** alrededor de los números, como el temporizador:
  - Anillo grueso: el tiempo de la serie o del descanso actual (azul trabajo, arena descanso); en los ejercicios por repeticiones, las series hechas de ese ejercicio.
  - Anillo fino exterior: el entrenamiento completo.
  - Se atenúa en pausa y se pone verde al terminar.

### Base de datos
- Sin cambios.

## [0.26.0-beta] - 2026-11-27

### Cambiado
- **Recuperar la contraseña sin email** (no hay servidor SMTP): «¿Has olvidado tu contraseña?» explica que un administrador genera una contraseña temporal (Administración → Usuarios → «Nueva contraseña») y que después cada uno la cambia en *Mi perfil → Cambiar contraseña*.
- Se retira el envío de emails de la 0.17.0 (enlace por email, página `ResetPassword.aspx`, configuración SMTP en `Web.config`).

### Base de datos
- Se retira el script `005_recuperar_contrasena.sql` (nunca se publicó) y los siguientes pasan a numerarse `005` a `008`: `005_valoracion_de_sesiones.sql`, `006_video_de_ejercicios.sql`, `007_retos_del_club.sql` y `008_avisos_del_club.sql`.
- Si una base de datos de desarrollo llegó a tener la tabla `PasswordResets`, la aplicación la elimina al arrancar.

## [0.25.0-beta] - 2026-11-27

### Añadido
- **Avisos del club**: los administradores publican avisos («quedada el sábado», «el gimnasio cierra en Navidad») en Administración → Avisos, con fecha de publicación y, si se quiere, hasta cuándo se ven.
  - Cada usuario ve el aviso una vez al entrar, en la ventana de novedades (encima de las novedades de la app).
  - Mientras esté vigente, también aparece en la página Novedades.
  - El administrador ve cuántas personas lo han visto y puede retirarlo o volver a publicarlo.
- Pestaña «Avisos» en el panel de administración.

### Base de datos
- Aplicar `008_avisos_del_club.sql` (o `FORJA_completo.sql`): tablas `Announcements` y `AnnouncementReads`. La aplicación también las crea sola al arrancar.

## [0.24.0-beta] - 2026-11-27

### Añadido
- **Retos del club**: los administradores crean retos comunes («100 sesiones entre todos en diciembre») en Administración → Retos: qué se cuenta (sesiones, minutos o días activos), el objetivo y las fechas.
- En **Comunidad** se ven los retos en curso (y los terminados hace menos de una semana) con barra de progreso, lo que llevas tú y quién aporta más (solo quien comparte su progreso).
- Pestaña «Retos» en el panel de administración.

### Base de datos
- Aplicar `007_retos_del_club.sql` (o `FORJA_completo.sql`): tabla `Challenges`. La aplicación también la crea sola al arrancar.

## [0.23.0-beta] - 2026-11-27

### Añadido
- **Insignias**: 14 logros que se ganan entrenando (primera sesión; 10, 25, 50 y 100 sesiones; rachas de 3 y 7 días; semana completa; constancia de 4 semanas; 10 horas; boxeador; madrugador; nocturno; esfuerzo máximo).
  - «Mis insignias» en el perfil, con el progreso de las que faltan.
  - En el progreso de la comunidad se ven las insignias conseguidas de cada usuario que comparte su progreso.
  - Aviso «¡Nueva insignia!» al terminar la sesión que la consigue.
- Se calculan a partir de las sesiones guardadas: las sesiones anteriores también cuentan.

### Base de datos
- Sin cambios de esquema.

## [0.22.0-beta] - 2026-11-27

### Añadido
- **Vídeo o imagen de cada ejercicio**: los administradores pueden poner en el catálogo un enlace https a un vídeo (YouTube, Instagram…) o a una imagen o GIF.
  - Las imágenes se ven en el detalle del día; los vídeos, como enlace «Ver cómo se hace».
  - El reproductor también muestra «Ver cómo se hace» durante el ejercicio.
  - Solo se aceptan enlaces http(s).

### Base de datos
- Aplicar `006_video_de_ejercicios.sql` (o `FORJA_completo.sql`): columna `Exercises.MediaUrl`. La aplicación también la añade sola al arrancar.

## [0.21.0-beta] - 2026-11-27

### Añadido
- **Cambiar un ejercicio** desde el detalle del día: botón «Cambiar» en cada ejercicio con alternativas equivalentes (mismo tipo de bloque, material disponible esa semana, activas y que no estén ya en el día; primero las de la misma zona).
  - Si el nuevo ejercicio se mide igual (repeticiones o tiempo), conserva las series, repeticiones o segundos y el descanso del plan; si no, usa los valores del catálogo.

### Base de datos
- Sin cambios de esquema.

## [0.20.0-beta] - 2026-11-27

### Añadido
- **Repetir la semana siguiente** (en «Mi semana»): copia el plan que estás viendo (días, bloques y ejercicios) en la semana de después. Si esa semana ya tiene un plan sin sesiones, pide confirmación y lo sustituye; si ya tiene sesiones, el botón no aparece.
- En un día ya completado, el botón pasa a «Repetir entrenamiento» para volver a hacerlo.

### Base de datos
- Sin cambios de esquema.

## [0.19.0-beta] - 2026-11-27

### Añadido
- **La semana siguiente se adapta a la anterior**: al crear una semana, la app mira la semana previa (días completados y esfuerzo medio) y ajusta la intensidad:
  - Casi todo completado con esfuerzo asumible: +15 % repeticiones, +10 % tiempo de trabajo y −10 % descanso.
  - Menos de la mitad completada o esfuerzo muy alto: −15 % repeticiones, −10 % tiempo y +15 % descanso.
  - En otros casos se mantiene. El calentamiento no cambia.
- El resumen de «Crear semana» explica el ajuste y permite desactivarlo.

### Base de datos
- Sin cambios de esquema (usa `WorkoutSessions.Effort` de la 0.18.0).

## [0.18.0-beta] - 2026-11-27

### Añadido
- **Valoración al terminar un entrenamiento**: esfuerzo percibido del 1 (muy suave) al 10 (al máximo) y una nota opcional (hasta 300 caracteres), después de guardar la sesión.
- El historial del calendario muestra el esfuerzo (con color según lo duro que fue) y la nota de cada sesión.

### Base de datos
- Aplicar `005_valoracion_de_sesiones.sql` (o `FORJA_completo.sql`): columnas `WorkoutSessions.Effort` y `WorkoutSessions.Notes`. La aplicación también las añade sola al arrancar.

## [0.17.0-beta] - 2026-11-27

### Añadido
- **Recuperar la contraseña por email**: enlace «¿Has olvidado tu contraseña?» en el inicio de sesión. Se envía un enlace de un solo uso que caduca en 60 minutos para elegir una nueva.
  - No revela si un email está registrado (la respuesta es siempre la misma).
  - Límite de 3 enlaces por cuenta y 10 por conexión cada hora.
  - Solo se guarda el hash del código; al cambiar la contraseña se desbloquea la cuenta y se anulan los demás enlaces.
- Envío de emails configurable en `Web.config` (`system.net/mailSettings` y `Mail.From`). Sin servidor SMTP (en local) los emails se guardan en `App_Data\Mail`.

### Base de datos
- *(Retirado en la 0.26.0 antes de publicarse: no hay servidor de correo. Ni el script ni la tabla `PasswordResets` llegaron a producción.)*

## [0.16.0-beta] - 2026-11-27

### Añadido
- **Modo oscuro**: selector «Tema» en el pie de página con Automático (sigue al sistema del dispositivo), Claro y Oscuro. Se recuerda en cada dispositivo y se aplica antes de pintar la página (sin parpadeo).
- En modo oscuro se usa el logo con letras blancas.

### Cambiado
- Los colores de `app.css` pasan a variables (`--ink-rgb`, `--paper-rgb`, `--surface`…) para que los dos temas compartan los mismos estilos.

### Base de datos
- Sin cambios de esquema.

## [0.15.0-beta] - 2026-11-27

### Añadido
- **Avisos por voz** en el reproductor de entrenamientos y en el temporizador (voz del propio navegador, en español):
  - Ejercicio, serie o ronda y repeticiones o segundos al empezar cada serie; «descanso» y el siguiente ejercicio; cuenta atrás «3, 2, 1»; aviso al terminar.
  - Temporizador: «prepárate», «trabajo, ronda X de Y», «descanso» y cuenta atrás.
  - Botón de altavoz en la cabecera del reproductor para activarlos o desactivarlos (se recuerda en el dispositivo).

### Base de datos
- Sin cambios de esquema.

## [0.14.0-beta] - 2026-11-27

### Añadido
- **App instalable** (PWA): BST Training se puede instalar en el móvil o el ordenador y se abre a pantalla completa, con su icono.
  - Botón «Instalar app» en el pie (en iPhone explica cómo añadirla a la pantalla de inicio).
  - Accesos directos al temporizador y a la semana desde el icono.
  - Sin conexión funcionan el temporizador y los entrenamientos de prueba; el resto de páginas muestra un aviso «Sin conexión».
  - Por privacidad, las páginas con datos personales nunca se guardan en el dispositivo.
- Dentro de la app instalada, «Recordarme» viene marcado al iniciar sesión.

### Base de datos
- Sin cambios de esquema.

## [0.13.0-beta] - 2026-11-27

### Añadido
- Avisos de novedades: al entrar en la app, cada usuario ve una ventana con lo nuevo desde la última versión que vio (hasta 4 versiones; el resto, en la página de novedades). Se muestra una sola vez.
- Página **Novedades** (enlace en el pie) con el historial de cambios explicado para los usuarios.
- Las cuentas nuevas empiezan sin novedades pendientes.

### Base de datos
- Aplicar `004_novedades_por_usuario.sql` (o `FORJA_completo.sql`): añade `Users.LastSeenVersion`. La aplicación también lo aplica sola al arrancar.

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

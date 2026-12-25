Imports System.Globalization

''' <summary>Novedades de una versión, escritas para el usuario (no técnicas).</summary>
Public Class ReleaseNote
    Public Property Version As String
    Public Property ReleaseDate As Date
    Public Property Title As String
    Public Property Items As New List(Of String)

    Public ReadOnly Property Number As System.Version
        Get
            Return ReleaseNotes.ParseVersion(Version)
        End Get
    End Property

    Public ReadOnly Property VersionLabel As String
        Get
            Return "v" & Version
        End Get
    End Property

    Public ReadOnly Property DateText As String
        Get
            Return ReleaseDate.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("es-ES"))
        End Get
    End Property
End Class

''' <summary>
''' Novedades que se muestran a los usuarios al entrar (Site.Master) y en News.aspx.
''' Cada versión con cambios visibles añade aquí su entrada (la más nueva arriba); las versiones
''' sin cambios para el usuario (p. ej. configuración del servidor) se pueden omitir.
''' </summary>
Public NotInheritable Class ReleaseNotes

    ''' <summary>Máximo de versiones en la ventana de novedades; el resto, en News.aspx.</summary>
    Public Const MaxInPopup As Integer = 4

    Private Shared ReadOnly _all As New Lazy(Of List(Of ReleaseNote))(AddressOf Build)

    ''' <summary>Todas las notas hasta la versión actual, de la más nueva a la más antigua.</summary>
    Public Shared Function All() As List(Of ReleaseNote)
        Dim current = ParseVersion(AppVersion.Display)
        Return _all.Value.Where(Function(n) n.Number <= current).OrderByDescending(Function(n) n.Number).ToList()
    End Function

    ''' <summary>Notas posteriores a la última versión vista (todas si no ha visto ninguna).</summary>
    Public Shared Function Since(lastSeenVersion As String) As List(Of ReleaseNote)
        Dim notes = All()
        If String.IsNullOrWhiteSpace(lastSeenVersion) Then Return notes
        Dim seen = ParseVersion(lastSeenVersion)
        Return notes.Where(Function(n) n.Number > seen).ToList()
    End Function

    ''' <summary>"0.12.0-beta" → 0.12.0. Lo que no se entienda cuenta como 0.0.0.</summary>
    Public Shared Function ParseVersion(value As String) As System.Version
        Dim text = If(value, "").Trim().TrimStart("v"c, "V"c)
        Dim dash = text.IndexOf("-"c)
        If dash >= 0 Then text = text.Substring(0, dash)
        Dim parsed As System.Version = Nothing
        If System.Version.TryParse(text, parsed) Then
            Return New System.Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build))
        End If
        Return New System.Version(0, 0, 0)
    End Function

    Private Shared Function Note(version As String, year As Integer, month As Integer, day As Integer, title As String, ParamArray items As String()) As ReleaseNote
        Return New ReleaseNote With {.Version = version, .ReleaseDate = New Date(year, month, day), .Title = title, .Items = items.ToList()}
    End Function

    Private Shared Function Build() As List(Of ReleaseNote)
        Return New List(Of ReleaseNote) From {
            Note("0.161.0-beta", 2026, 12, 25, "Días favoritos",
                 "Pulsa la estrella junto al nombre de un entrenamiento para guardarlo entero en favoritos.",
                 "Para repetirlo, pulsa + en un día libre del calendario y elige «Favoritos»."),
            Note("0.160.0-beta", 2026, 12, 25, "Crea tu entrenamiento desde cero",
                 "En el + de un día libre del calendario, «Desde cero» solo te pide el material. Después añades los bloques que quieras.",
                 "Pulsa el nombre de un entrenamiento sin hacer para cambiarlo."),
            Note("0.157.0-beta", 2026, 12, 24, "En pareja, manoplas en vez de saco",
                 "En los entrenamientos en pareja, el saco se cambia por manoplas: uno las lleva y el otro pega 3 minutos. En la ronda siguiente, cambiáis."),
            Note("0.156.0-beta", 2026, 12, 24, "Saco de boxeo",
                 "Marca «Saco de boxeo» en el material al crear tu semana y los días de boxeo llevarán un bloque de saco.",
                 "Son asaltos de 3 minutos: técnica suave, 1-2, libre, combate cercano y jab con movimiento de pierna."),
            Note("0.154.0-beta", 2026, 12, 24, "Un minuto para prepararte antes de empezar",
                 "Al pulsar «Comenzar» tienes 1 minuto para preparar el material del primer bloque. Con «Empezar ya» te lo saltas.",
                 "Cambia ese tiempo en cada entrenamiento, en «Antes de empezar», encima del primer bloque."),
            Note("0.151.0-beta", 2026, 12, 24, "Entrena en pareja",
                 "Arriba de cada entrenamiento, pulsa «Individual» para pasarlo a «En pareja» y marca de qué material hay para los dos.",
                 "Synchro: los dos a la vez, cada uno con su material. I go, you go: primero uno y luego el otro, siempre por repeticiones.",
                 "En el proyector, el material se ve arriba a la izquierda con su icono.",
                 "En el móvil, S es Synchro y 1-1 es I go, you go. Tócalo para cambiar de modo, si se puede."),
            Note("0.150.1-beta", 2026, 12, 24, "La voz ya no dice la serie",
                 "Al empezar cada serie solo oirás el nombre del ejercicio."),
            Note("0.150.0-beta", 2026, 12, 23, "Edita tus bloques favoritos",
                 "En «Añadir bloque», pulsa el lápiz de un favorito para cambiar su nombre, su material y sus ejercicios.",
                 "Los entrenamientos que ya llevan ese bloque se quedan como estaban."),
            Note("0.149.0-beta", 2026, 12, 23, "Valora un entrenamiento cuando quieras",
                 "Si no lo hiciste al terminar, abre un entrenamiento hecho y pulsa «Valorar» para poner el esfuerzo y una nota.",
                 "También puedes cambiar una valoración que ya habías puesto."),
            Note("0.148.0-beta", 2026, 12, 23, "Valora desde el móvil lo que haces en el proyector",
                 "Al terminar, el mando del móvil te deja poner el esfuerzo y escribir la nota."),
            Note("0.147.0-beta", 2026, 12, 23, "La voz, más breve",
                 "Ya no dice las repeticiones, los segundos ni lo que dura el descanso: solo el ejercicio, la serie y lo que viene después."),
            Note("0.146.1-beta", 2026, 12, 23, "El número de cada ejercicio, arriba",
                 "En el entrenamiento del día, el número va arriba a la izquierda y los puntitos para arrastrar siguen en el centro."),
            Note("0.146.0-beta", 2026, 12, 23, "Barra de abajo más sencilla en el móvil",
                 "Abajo quedan Inicio, Semana, Calendario, Timer y «Más».",
                 "En «Más» están la comunidad, las estadísticas, tu perfil, el mando del proyector, la guía, las novedades y «Salir».",
                 "Para crear una semana, entra en «Semana» y pulsa «Nueva semana»."),
            Note("0.145.0-beta", 2026, 12, 22, "«Comenzar» siempre a mano",
                 "En el móvil, al bajar por los ejercicios del día, «Comenzar» se queda fijo abajo."),
            Note("0.144.0-beta", 2026, 12, 22, "Crear la semana, más corto",
                 "En el móvil empiezas directamente por el material y el botón para continuar está siempre a la vista."),
            Note("0.143.0-beta", 2026, 12, 22, "Ejercicios más limpios",
                 "En el móvil, las opciones de cada ejercicio (cambiar, editar, quitar) están en su botón «⋯»."),
            Note("0.142.0-beta", 2026, 12, 22, "El material, con iconos",
                 "En el entrenamiento del día, el material se ve con iconos, unidos con «+» si hay más de uno."),
            Note("0.141.2-beta", 2026, 12, 22, "Elegir el material, más rápido",
                 "Al crear la semana, la lista de material es más compacta."),
            Note("0.141.1-beta", 2026, 12, 22, "Resumen más limpio",
                 "En el resumen de un entrenamiento, las repeticiones salen solo con los números: «3 × 15»."),
            Note("0.141.0-beta", 2026, 12, 22, "El material, en el resumen",
                 "En el resumen de un entrenamiento hecho, cada ejercicio lleva al lado los iconos del material que usa."),
            Note("0.140.1-beta", 2026, 12, 22, "Los entrenamientos hechos no se cambian",
                 "En los entrenamientos que ya has hecho deja de salir la opción de cambiar un ejercicio por otro."),
            Note("0.140.0-beta", 2026, 12, 22, "Elimina un bloque entero",
                 "Pulsa la papelera que hay junto a la estrella del bloque, en los entrenamientos que aún no has hecho."),
            Note("0.139.0-beta", 2026, 12, 22, "Elige el material de un bloque",
                 "Pulsa el nombre de un bloque para cambiar también su material, en los entrenamientos que aún no has hecho."),
            Note("0.138.0-beta", 2026, 12, 22, "Tu música y la voz, a la vez",
                 "Los avisos por voz suenan sin parar la música del móvil.",
                 "Si tienes el iPhone en silencio, quítalo para oírlos."),
            Note("0.137.0-beta", 2026, 12, 22, "Reanuda un entrenamiento a medias",
                 "Si has terminado un entrenamiento por error, ábrelo y pulsa «Reanudar».",
                 "Elige por dónde seguir: lo que hagas se suma a la misma sesión."),
            Note("0.136.0-beta", 2026, 12, 22, "Guarda tus bloques favoritos",
                 "Pulsa la estrella de un bloque para guardarlo entero, con sus series y descansos.",
                 "En otro entrenamiento, pulsa «Añadir bloque» y elige uno de tus favoritos."),
            Note("0.135.0-beta", 2026, 12, 22, "Pon nombre a tus bloques",
                 "Pulsa el nombre de un bloque para cambiarlo, en los entrenamientos que aún no has hecho."),
            Note("0.134.1-beta", 2026, 12, 22, "Ordenar ejercicios, más cómodo",
                 "Para cambiar el orden de un ejercicio, arrástralo de los puntitos de su izquierda."),
            Note("0.130.0-beta", 2026, 12, 22, "Tu entrenamiento, lo primero",
                 "Al entrar ves directamente el entrenamiento de hoy (o el próximo) con un botón para ir a él.",
                 "En el móvil, la semana cabe mejor en la pantalla y las opciones de cada día (copiar, mover, suspender, eliminar) están en el botón «⋯»."),
            Note("0.129.2-beta", 2026, 12, 22, "Lo hecho, en verde",
                 "Los entrenamientos completados se ven siempre en verde, en el inicio, la semana y el calendario.",
                 "En el temporizador del móvil, los botones ya se leen enteros."),
            Note("0.122.1-beta", 2026, 12, 21, "La sesión se queda abierta",
                 "Ya no te pedirá entrar otra vez durante el día. «Recordarme» viene marcado y la sesión dura dos semanas sin usar la app (se alarga cada vez que entras)."),
            Note("0.119.0-beta", 2026, 12, 21, "Añade bloques a tu entrenamiento",
                 "En un día sin hacer, «Añadir bloque» crea un bloque nuevo al final: eliges el material y te salen los ejercicios que puedes hacer con él."),
            Note("0.104.2-beta", 2026, 12, 19, "Guía en el proyector",
                 "En el proyector, «Cómo usar la app» aparece arriba del todo en el inicio de sesión."),
            Note("0.104.1-beta", 2026, 12, 19, "Inicio de sesión en el móvil",
                 "En el móvil, el inicio de sesión ya no tiene la barra de arriba y la guía está en la esquina superior izquierda."),
            Note("0.104.0-beta", 2026, 12, 19, "Guía de uso",
                 "Nueva guía con capturas para aprender a usar la app en el móvil, en el proyector y en el ordenador. Está en el pie («Cómo se usa») y en el inicio de sesión (icono de información)."),
            Note("0.103.1-beta", 2026, 12, 19, "Inicio de sesión más limpio",
                 "Ya no aparece el aviso «Inicia sesión para continuar»."),
            Note("0.103.0-beta", 2026, 12, 19, "Resumen al terminar",
                 "En el proyector y en el móvil, al terminar verás un resumen compacto del entrenamiento que cabe entero en la pantalla."),
            Note("0.102.0-beta", 2026, 12, 19, "Copia entrenamientos y semanas",
                 "Copia un entrenamiento a otro día (también uno ya hecho) o una semana entera a la semana que elijas."),
            Note("0.101.0-beta", 2026, 12, 19, "Empieza desde el móvil",
                 "En el mando del proyector puedes elegir tu entrenamiento (el de hoy sale el primero) y empieza solo en el proyector."),
            Note("0.100.1-beta", 2026, 12, 19, "La voz en el proyector",
                 "En el proyector la voz vuelve a decir el nombre de cada ejercicio."),
            Note("0.100.0-beta", 2026, 12, 19, "Elimina un entrenamiento",
                 "Si creaste un entrenamiento por error, ahora puedes eliminarlo con «Eliminar», junto a «Suspender». Los que ya hiciste no se borran."),
            Note("0.99.0-beta", 2026, 12, 19, "Tus entrenamientos, de un vistazo",
                 "En el calendario, al tocar un día que ya entrenaste ves un resumen: duración, calorías, esfuerzo y los ejercicios que hiciste."),
            Note("0.98.1-beta", 2026, 12, 19, "Menú fijo en el iPhone",
                 "La barra de menú de abajo ya no se mueve al bajar por la página."),
            Note("0.98.0-beta", 2026, 12, 19, "Qué viene en el siguiente bloque",
                 "En el descanso entre bloques verás y oirás el material que tienes que preparar y los ejercicios que vas a hacer."),
            Note("0.97.0-beta", 2026, 12, 19, "Descanso entre bloques",
                 "Entre un bloque y el siguiente hay un descanso de 2 minutos. Puedes cambiarlo en el entrenamiento del día, justo entre los dos bloques."),
            Note("0.96.0-beta", 2026, 12, 19, "Ordena arrastrando",
                 "Para cambiar el orden de los ejercicios de un entrenamiento, arrastra cada uno desde su número, a la izquierda."),
            Note("0.95.0-beta", 2026, 12, 19, "Quita ejercicios desde la lista",
                 "En un entrenamiento, cada ejercicio tiene una papelera para quitarlo. Al cambiar algo, la página se queda donde estabas."),
            Note("0.94.0-beta", 2026, 12, 19, "Busca al añadir un ejercicio",
                 "Al añadir un ejercicio a un entrenamiento, escribe en la barra de búsqueda para encontrarlo antes."),
            Note("0.90.1-beta", 2026, 12, 18, "Inicio de sesión más limpio en el proyector",
                 "En modo proyector, la pantalla de inicio de sesión ya no tiene la barra de arriba: el código y los accesos sin cuenta quedan más a la vista."),
            Note("0.90.0-beta", 2026, 12, 18, "Entrar sin cuenta en el proyector",
                 "En modo proyector, la pantalla de inicio muestra arriba, junto al código del móvil, los botones del entrenamiento de prueba y del temporizador."),
            Note("0.89.2-beta", 2026, 12, 18, "Sesión de surf más limpia",
                 "Al ver una sesión de surf, ya no sale la barra debajo del tamaño de las olas."),
            Note("0.89.1-beta", 2026, 12, 18, "Final del entrenamiento en el proyector",
                 "En modo proyector, la pantalla de final del entrenamiento ya cabe entera: se ve el título, los botones del 1 al 10 quedan alineados y la hora no se sale por la izquierda."),
            Note("0.85.0-beta", 2026, 12, 17, "Series entrelazadas",
                 "Si un bloque tiene varios ejercicios, ahora haces una serie de cada uno por turnos en vez de todas las series de uno seguidas."),
            Note("0.83.2-beta", 2026, 12, 17, "Se ve la descripción del ejercicio",
                 "Durante el entrenamiento, los botones ya no tapan la descripción del ejercicio. En el móvil sale justo debajo del nombre."),
            Note("0.83.1-beta", 2026, 12, 17, "La voz ya no se salta avisos",
                 "Durante el entrenamiento, la voz vuelve a decir «Descanso» y el ejercicio siguiente al acabar la cuenta atrás."),
            Note("0.77.0-beta", 2026, 12, 17, "Condiciones de surf más limpias",
                 "Las sesiones de surf ya no guardan las mareas, y las condiciones muestran solo los datos: ola, mar, viento y agua, sin descripciones."),
            Note("0.76.0-beta", 2026, 12, 16, "La pantalla no se apaga",
                 "Mientras usas el móvil como mando del proyector, el temporizador o un entrenamiento, la pantalla se queda encendida."),
            Note("0.75.0-beta", 2026, 12, 16, "La voz te dice cada ejercicio",
                 "Durante el entrenamiento, la voz dice el nombre de cada ejercicio al empezarlo y avisa de cada descanso. Ahora se oye siempre, también después de la cuenta atrás."),
            Note("0.74.0-beta", 2026, 12, 16, "Temporizador más sencillo y con voz",
                 "El temporizador vuelve a tener solo preparación, trabajo, descanso y rondas. La voz avisa de «Trabajo», «Descanso» y «Tiempo finalizado». En modo proyector tienes otra vez los botones − y +."),
            Note("0.73.0-beta", 2026, 12, 16, "Temporizador nuevo: ruedas, ciclos y enfriamiento",
                 "Toca un ajuste y elige el tiempo deslizando las ruedas de minutos y segundos. Ahora también puedes repetir las rondas en ciclos, descansar entre ciclos y añadir un enfriamiento al final."),
            Note("0.72.0-beta", 2026, 12, 16, "Elige el tiempo de un toque",
                 "En el temporizador, pulsa un número y elige los minutos y segundos (o las rondas) en un desplegable. Los botones − y + siguen ahí."),
            Note("0.71.0-beta", 2026, 12, 16, "Temporizador a la vista en el móvil",
                 "En el móvil el temporizador cabe entero en la pantalla: elige, ajusta y pulsa «Empezar» sin desplazar."),
            Note("0.70.0-beta", 2026, 12, 16, "Entrar más rápido desde el móvil",
                 "La pantalla de inicio de sesión del móvil va al grano: logo, email, contraseña y «Entrar», sin tener que desplazar."),
            Note("0.69.0-beta", 2026, 12, 16, "Entra en tu semana desde la tarjeta",
                 "En el inicio, pulsa la tarjeta de tu semana para verla entera. Los días y «Continuar» siguen llevando a cada entrenamiento."),
            Note("0.68.0-beta", 2026, 12, 16, "Calendario de surf más simple",
                 "Debajo del mes de surf solo ves cuántas sesiones llevas."),
            Note("0.67.0-beta", 2026, 12, 16, "Inicio más limpio en el móvil",
                 "En el móvil, el inicio empieza con el logo de BST Training y vas directo a tus botones."),
            Note("0.66.0-beta", 2026, 12, 16, "El mes, de un vistazo",
                 "Los calendarios empiezan directamente por el mes, que en el móvil se ve entero sin desplazar. En surf, pulsa + junto al selector para apuntar una sesión."),
            Note("0.65.0-beta", 2026, 12, 16, "Olas y viento de un vistazo",
                 "En la lista de sesiones de surf del mes ves la ola (altura, periodo y dirección) y el viento (dirección y velocidad) con iconos y flechas."),
            Note("0.64.0-beta", 2026, 12, 16, "Calendarios más claros",
                 "En el calendario, cada entrenamiento es una mancuerna y cada sesión de surf una gota. Pasa por encima o púlsalas para ver qué son."),
            Note("0.62.0-beta", 2026, 12, 16, "El mapa, solo si lo quieres",
                 "Al apuntar una sesión de surf eliges el spot en la lista. Si prefieres el mapa, pulsa el icono del mapa que hay a su derecha."),
            Note("0.61.0-beta", 2026, 12, 16, "Apuntar surf más rápido",
                 "Ya no hace falta elegir la intensidad al apuntar una sesión de surf."),
            Note("0.60.0-beta", 2026, 12, 16, "Cómo estaba el mar",
                 "Pulsa un día de surf del calendario para ver tus sesiones con las olas, el mar de fondo, la dirección del mar, el viento, el agua y la curva de mareas del día."),
            Note("0.59.0-beta", 2026, 12, 16, "Tu calendario de surf",
                 "El apartado de surf empieza por el calendario. Pulsa + en un día para apuntar una sesión, o «Nueva sesión» para hoy."),
            Note("0.58.0-beta", 2026, 12, 16, "Las condiciones de tu sesión de surf",
                 "Al apuntar una sesión de surf guardamos cómo estaba el mar ese día en tu spot: olas, periodo, viento y mareas."),
            Note("0.57.0-beta", 2026, 12, 16, "Elige tu spot en el mapa",
                 "Al apuntar una sesión de surf, elige el spot en la lista o tocando su punto en el mapa. Por defecto sale Bakio.",
                 "Hay spots de todo el mundo, y si el tuyo no está puedes escribirlo y marcarlo en el mapa."),
            Note("0.56.0-beta", 2026, 12, 15, "Sesiones de hasta 75 minutos",
                 "Al crear la semana o añadir un entrenamiento puedes elegir de 20 a 75 minutos. Más minutos son más ejercicios, no ejercicios más largos.",
                 "Si quitas ejercicios de la lista, te decimos cuánto pueden durar como mucho las sesiones."),
            Note("0.55.0-beta", 2026, 12, 15, "La hora en el proyector",
                 "En modo proyector, mientras entrenáis se ve la hora debajo del botón de cerrar."),
            Note("0.53.0-beta", 2026, 12, 15, "Qué viene después",
                 "Durante el entrenamiento, el siguiente ejercicio muestra también sus repeticiones o su duración."),
            Note("0.52.0-beta", 2026, 12, 15, "Descansos más cortos",
                 "Los descansos de los entrenamientos ya no pasan de 1 minuto, también en los planes que ya tenías."),
            Note("0.51.0-beta", 2026, 12, 15, "El material de cada bloque",
                 "Antes de cada bloque, el entrenamiento te dice qué material vas a necesitar para que lo tengas preparado.",
                 "En el detalle del día cada bloque indica también su material."),
            Note("0.50.0-beta", 2026, 12, 15, "Usa el mando del proyector",
                 "En modo proyector, las flechas del mando del proyector saltan de botón en botón y OK lo pulsa: sin cursor.",
                 "El botón elegido se ve resaltado en grande para verlo desde lejos."),
            Note("0.47.0-beta", 2026, 12, 15, "Apunta tus sesiones de surf",
                 "En el calendario hay un apartado nuevo, «Surf», para apuntar cada sesión: fecha, duración, intensidad y spot.",
                 "Verás cuánto tiempo pasas en el agua cada mes y las calorías aproximadas que quemas surfeando."),
            Note("0.46.0-beta", 2026, 12, 15, "Calorías de cada sesión",
                 "Al terminar un entrenamiento verás las calorías aproximadas que has quemado, calculadas con tu peso y el tipo de sesión.",
                 "También aparecen en el historial del calendario. Añade tu peso en el perfil para que el cálculo sea más preciso."),
            Note("0.45.0-beta", 2026, 12, 15, "Añade entrenamientos desde el calendario",
                 "Pulsa el + de un día libre del calendario, elige el tipo de sesión, la duración y el material, y listo.",
                 "Si ese día era de descanso, pasa a ser de entrenamiento. Luego puedes editar sus ejercicios como cualquier otro."),
            Note("0.44.2-beta", 2026, 12, 15, "Ejercicios más limpios en el móvil",
                 "En el móvil, los botones para cambiar y editar cada ejercicio son ahora solo un icono y ya no se cortan."),
            Note("0.44.1-beta", 2026, 12, 15, "Salir del modo proyector, más fácil",
                 "Abajo del todo, en «Pantalla», eliges «Normal» o «Proyector».",
                 "El enlace «Mando del proyector» solo aparece en el móvil, que es donde se usa."),
            Note("0.44.0-beta", 2026, 12, 15, "Ajusta tus ejercicios",
                 "En el detalle de un entrenamiento, «Editar» te deja cambiar las series, repeticiones o segundos y el descanso de cada ejercicio.",
                 "También puedes cambiar el orden, quitar un ejercicio o añadir otro a cualquier bloque.",
                 "El tiempo estimado y el temporizador se actualizan solos."),
            Note("0.43.0-beta", 2026, 12, 15, "Mueve o suspende entrenamientos",
                 "¿No puedes entrenar ese día? Pulsa «Mover» en tu semana y elige otro día. Si era de descanso, se intercambian.",
                 "En el calendario puedes arrastrar el entrenamiento a otro día (en el móvil: «Mover», tocas el entrenamiento y luego el día).",
                 "Si no lo vas a hacer, «Suspender» lo deja marcado como suspendido y no cuenta como pendiente. Puedes reactivarlo cuando quieras."),
            Note("0.42.0-beta", 2026, 12, 15, "Tú eliges qué días entrenas",
                 "Al crear la semana, marca los días que quieres entrenar (también el domingo). Los demás serán de descanso."),
            Note("0.41.0-beta", 2026, 12, 8, "Entra en el proyector desde el móvil",
                 "En modo proyector, la pantalla de inicio de sesión muestra el código en grande.",
                 "Escríbelo en el «Mando del proyector» del móvil e inicia sesión: tu cuenta se abrirá también en el proyector, sin teclear la contraseña en él.",
                 "Al terminar, cierra la sesión del proyector desde el móvil."),
            Note("0.40.0-beta", 2026, 12, 8, "Controla el proyector desde el móvil",
                 "En modo proyector, la pantalla muestra un código de 4 cifras.",
                 "En el móvil, abre «Mando del proyector» (desde el inicio de sesión o el pie de página, sin necesidad de cuenta), escribe el código y podrás empezar, pausar, saltar o parar desde tu mano."),
            Note("0.39.1-beta", 2026, 12, 2, "Modo proyector sin scroll",
                 "En el modo proyector ahora todo cabe en la pantalla: temporizador grande y los botones siempre a la vista."),
            Note("0.39.0-beta", 2026, 12, 2, "Modo proyector",
                 "Si entrenáis mirando una pantalla grande o un proyector, activa el modo proyector (icono del proyector en el temporizador o en el pie de página): todo se ve mucho más grande.",
                 "Ese dispositivo lo recordará y la próxima vez se abrirá ya en modo proyector."),
            Note("0.38.0-beta", 2026, 12, 2, "Ve cómo se hace mientras entrenas",
                 "En el ordenador, durante la sesión verás la animación del ejercicio al lado del temporizador (o su explicación si no tiene), y en el descanso, la del siguiente."),
            Note("0.37.0-beta", 2026, 12, 2, "Entrenar sin cuenta, a tu medida",
                 "En el modo invitado eliges cuánto tiempo tienes (de 10 a 60 minutos) y el entrenamiento se ajusta solo.",
                 "Si entrenáis en pareja o en grupo, hay ejercicios sincronizados para hacerlos a la vez.",
                 "Hay 20 entrenamientos en 7 grupos: cuerpo completo, piernas, core, tren superior, cardio, boxeo y surf."),
            Note("0.36.0-beta", 2026, 11, 28, "Una app con más vida",
                 "Las pantallas aparecen con animaciones suaves, las cifras de tus estadísticas cuentan hasta su valor y hay olas en la cabecera.",
                 "Al terminar un entrenamiento o el temporizador, ¡confeti!"),
            Note("0.35.3-beta", 2026, 11, 28, "Botones del temporizador siempre visibles",
                 "En el móvil, al empezar un entrenamiento o el temporizador se oculta la barra de menú de abajo, así que ya se ven y se pueden pulsar todos los botones."),
            Note("0.35.2-beta", 2026, 11, 27, "Nuevo icono de la app",
                 "El icono de la app lleva ahora el logo de BST Training. Si la tienes en la pantalla de inicio del iPhone, quítala y vuelve a añadirla para verlo."),
            Note("0.35.0-beta", 2026, 11, 27, "Vídeos cortos de cada ejercicio",
                 "Junto a cada ejercicio hay un icono de YouTube que te lleva a vídeos cortos (Shorts) de ese ejercicio."),
            Note("0.34.0-beta", 2026, 11, 27, "Animaciones con un toque",
                 "Cuando un ejercicio tenga animación verás un ojo junto a su nombre: púlsalo y se abre en grande. También durante el entrenamiento («Ver animación»)."),
            Note("0.33.0-beta", 2026, 11, 27, "Entrenamientos del club",
                 "Cuando el entrenador proponga el entrenamiento del día, te saldrá en el inicio ese mismo día: pulsa «Hacerlo hoy» y se añade a tu semana.",
                 "Cuenta en tu historial, insignias y retos como cualquier otro."),
            Note("0.31.0-beta", 2026, 11, 27, "Nuevo tema GTA VI",
                 "En el pie de página, junto a Claro y Oscuro, tienes un tema nuevo con los colores del logo de GTA VI: atardecer rosa y naranja sobre violeta."),
            Note("0.30.0-beta", 2026, 11, 27, "Eventos del club en el calendario",
                 "Cuando el local esté reservado o haya algo especial lo verás en el calendario, en tu semana y al crearla.",
                 "También te avisaremos al entrar en la app."),
            Note("0.29.0-beta", 2026, 11, 27, "Entrena aunque te quedes sin cobertura",
                 "Si terminas un entrenamiento sin conexión, la sesión se guarda en tu móvil y se envía sola al recuperar internet."),
            Note("0.28.0-beta", 2026, 11, 27, "Contraseña temporal más segura",
                 "Si un administrador te da una contraseña temporal, al entrar te pediremos que la cambies por una tuya."),
            Note("0.27.0-beta", 2026, 11, 27, "Anillo de progreso en los entrenamientos",
                 "Durante un entrenamiento verás el anillo alrededor de los números, como en el temporizador: el grueso es la serie o el descanso y el fino, todo el entrenamiento."),
            Note("0.26.0-beta", 2026, 11, 27, "¿Olvidaste la contraseña?",
                 "Pide a un administrador del club una contraseña temporal; después cámbiala en Mi perfil → Cambiar contraseña."),
            Note("0.25.0-beta", 2026, 11, 27, "Avisos del club",
                 "Los avisos del club (quedadas, cambios de horario…) te aparecerán al entrar en la app y en la página de Novedades."),
            Note("0.24.0-beta", 2026, 11, 27, "Retos del club",
                 "En Comunidad verás los retos del club: un objetivo entre todos, con barra de progreso y lo que llevas tú.",
                 "Cada sesión que completas suma."),
            Note("0.23.0-beta", 2026, 11, 27, "Insignias",
                 "Gana insignias entrenando: rachas, semanas completas, número de sesiones, madrugador, boxeador…",
                 "Míralas en tu perfil; tus sesiones anteriores también cuentan."),
            Note("0.22.0-beta", 2026, 11, 27, "Ver cómo se hace cada ejercicio",
                 "Los ejercicios pueden tener un vídeo o una imagen de demostración: búscalos en el detalle del día y durante el entrenamiento («Ver cómo se hace»)."),
            Note("0.21.0-beta", 2026, 11, 27, "Cambia un ejercicio que no te encaje",
                 "En el detalle de un día, pulsa «Cambiar» junto a un ejercicio y elige otro equivalente con tu material."),
            Note("0.20.0-beta", 2026, 11, 27, "Repite lo que te funcionó",
                 "En «Mi semana», «Repetir la semana siguiente» copia el plan tal cual en la semana de después.",
                 "Un día que ya hiciste se puede repetir con «Repetir entrenamiento»."),
            Note("0.19.0-beta", 2026, 11, 27, "Tu semana se adapta a ti",
                 "Al crear la semana tenemos en cuenta cuántos días completaste la anterior y lo duro que te resultó: si vas sobrado sube un poco; si te costó, baja.",
                 "Puedes desactivar el ajuste en el resumen antes de crearla."),
            Note("0.18.0-beta", 2026, 11, 27, "¿Cómo de duro fue?",
                 "Al terminar un entrenamiento puedes puntuar el esfuerzo del 1 al 10 y dejar una nota.",
                 "Lo verás en tu historial del calendario."),
            Note("0.16.0-beta", 2026, 11, 27, "Modo oscuro",
                 "Elige el tema en el pie de página: Automático (como tu móvil), Claro u Oscuro.",
                 "Ideal para entrenar de noche sin deslumbrarte."),
            Note("0.15.0-beta", 2026, 11, 27, "Avisos por voz",
                 "El temporizador y el reproductor te dicen en voz alta el ejercicio, la serie, los descansos y la cuenta atrás: ya no hace falta mirar la pantalla.",
                 "Puedes silenciarlos con el botón del altavoz."),
            Note("0.14.0-beta", 2026, 11, 27, "Instala BST Training en tu móvil",
                 "Pulsa «Instalar app» en el pie de página (en iPhone: Compartir → Añadir a pantalla de inicio) y tendrás la app con su icono, a pantalla completa.",
                 "El temporizador y los entrenamientos de prueba funcionan incluso sin conexión."),
            Note("0.13.0-beta", 2026, 11, 27, "Avisos de novedades",
                 "Al entrar en la app verás qué ha cambiado desde tu última visita.",
                 "Puedes consultar todas las novedades cuando quieras desde «Novedades», en el pie de página."),
            Note("0.12.0-beta", 2026, 11, 27, "Modo invitado",
                 "Desde la pantalla de inicio de sesión se puede usar el temporizador o hacer un entrenamiento de prueba sin tener cuenta.",
                 "Hay cinco entrenamientos para elegir: Express sin material, Core y estabilidad, Piernas y potencia, Full body con mancuernas y Boxeo y cardio.",
                 "Perfecto para enseñar la app a alguien antes de que se registre."),
            Note("0.11.0-beta", 2026, 11, 27, "Modo móvil automático",
                 "La app detecta si entras desde el móvil o desde el ordenador y se adapta sola.",
                 "Si prefieres el otro modo, elígelo en la cabecera y se recordará."),
            Note("0.10.0-beta", 2026, 11, 27, "Temporizador con anillo",
                 "El progreso del temporizador se ve en un anillo alrededor de los números: el grueso es la fase actual y el fino, la sesión completa."),
            Note("0.9.0-beta", 2026, 11, 27, "Nuevo logo",
                 "Estrenamos el logo de BST Training en toda la aplicación."),
            Note("0.8.0-beta", 2026, 11, 27, "Versión visible",
                 "En el pie de página puedes ver qué versión de la app estás usando (de momento, beta)."),
            Note("0.7.0-beta", 2026, 11, 27, "Estadísticas y administración",
                 "Nueva sección de Estadísticas: usuarios más activos, ejercicios más realizados y sesiones por semana y por día, con filtros Club / Solo yo y por periodo.",
                 "Los administradores pueden gestionar usuarios, ejercicios y tipos de material."),
            Note("0.6.0-beta", 2026, 11, 26, "Tema claro",
                 "Fondos blancos y los colores del logo (azul y arena) en toda la app."),
            Note("0.5.0-beta", 2026, 11, 26, "Ahora somos BST Training",
                 "La app pasa a llamarse BST Training, con el logo y los colores de Bakio Surf Taldea."),
            Note("0.3.0-beta", 2026, 11, 26, "Temporizador por intervalos",
                 "Temporizador independiente: preparación, trabajo, rondas y descanso, con presets rápidos (Tabata, HIIT, boxeo, circuito)."),
            Note("0.2.0-beta", 2026, 11, 26, "Cuentas y comunidad",
                 "Cada uno tiene su cuenta y ve solo sus entrenamientos.",
                 "Comunidad: sigue el progreso de los compañeros que lo comparten."),
            Note("0.1.0-beta", 2026, 11, 15, "Primera versión",
                 "Crea tu semana de entrenamientos según el material que tengas, entrena con el temporizador guiado y consulta lo que has hecho en el calendario.")
        }
    End Function

End Class

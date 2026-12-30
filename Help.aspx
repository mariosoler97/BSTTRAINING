<%@ Page Title="Cómo usar BST Training" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Help.aspx.vb" Inherits="TESTOPENCLAUDE.HelpPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <%-- 0.104: guía de uso (pública, sin BD). Capturas en Content/help/. --%>
    <article class="help-doc">
        <header class="help-head">
            <span class="eyebrow">Guía</span>
            <h1>Cómo usar BST Training</h1>
            <p>BST Training prepara tus entrenamientos de la semana según el material que tengas, te guía en cada sesión con un temporizador y guarda lo que haces en un calendario. Elige dónde lo vas a usar:</p>
            <nav class="help-tabs" aria-label="Apartados">
                <a href="#movil" class="help-tab">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="6.5" y="2.5" width="11" height="19" rx="2.5"></rect><path d="M11 18h2"></path></svg>
                    Móvil
                </a>
                <a href="#proyector" class="help-tab">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="2.5" y="6" width="19" height="11" rx="2.5"></rect><circle cx="15.5" cy="11.5" r="2.5"></circle><path d="M6 10h4M6 13h3M7 17l-1 2.5M17 17l1 2.5"></path></svg>
                    Proyector
                </a>
                <a href="#escritorio" class="help-tab">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="2.5" y="4" width="19" height="13" rx="2"></rect><path d="M8.5 21h7M12 17v4"></path></svg>
                    Escritorio
                </a>
            </nav>
        </header>

        <%-- ============================================================ MÓVIL --%>
        <section class="help-section" id="movil" aria-labelledby="help-movil">
            <h2 id="help-movil">Móvil</h2>
            <p class="help-lead">En el móvil tienes la app completa: crea tu semana, entrena con el temporizador y lleva el mando del proyector del club. En la barra de abajo está lo de cada día y, en <strong>Más</strong>, la comunidad, las estadísticas, tu perfil y el resto.</p>
            <ol class="help-index">
                <li><a href="#movil-instalar">Instalar la app</a></li>
                <li><a href="#movil-crear">Crear tu semana</a></li>
                <li><a href="#movil-semana">Tu semana y cada día</a></li>
                <li><a href="#movil-pareja">Entrenar en pareja</a></li>
                <li><a href="#movil-entrenar">Hacer un entrenamiento</a></li>
                <li><a href="#movil-cambios">Mover, copiar, suspender o eliminar</a></li>
                <li><a href="#movil-calendario">Calendario e historial</a></li>
                <li><a href="#movil-mando">Usar el móvil como mando del proyector</a></li>
            </ol>

            <div class="help-item" id="movil-instalar">
                <div class="help-text">
                    <h3>Instalar la app</h3>
                    <p>Puedes usar BST Training como una app más del móvil, con su icono en la pantalla de inicio:</p>
                    <ul>
                        <li><strong>iPhone (Safari):</strong> pulsa Compartir y luego «Añadir a pantalla de inicio».</li>
                        <li><strong>Android (Chrome):</strong> pulsa «Instalar app» en el pie de la página o, en el menú ⋮, «Instalar aplicación».</li>
                    </ul>
                    <p>Marca «Recordarme» al iniciar sesión para no tener que entrar cada vez.</p>
                </div>
            </div>

            <div class="help-item" id="movil-crear">
                <div class="help-text">
                    <h3>Crear tu semana</h3>
                    <p>En <strong>Semana</strong>, pulsa <strong>+ Nueva semana</strong> (o «Crear la próxima semana» en el inicio) y sigue los pasos:</p>
                    <ol>
                        <li>Marca el material que tienes y los días que vas a entrenar.</li>
                        <li>Revisa la lista de ejercicios y quita los que no quieras.</li>
                        <li>Elige cuánto quieres que dure cada sesión y guarda el plan.</li>
                    </ol>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-crear.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-crear.jpg") %>" alt="Primer paso de crear la semana en el móvil: material y días" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>

            <div class="help-item" id="movil-semana">
                <div class="help-text">
                    <h3>Tu semana y cada día</h3>
                    <p>En <strong>Semana</strong> ves los entrenamientos de lunes a domingo, los hechos y los que quedan. Toca un día para ver su calentamiento, sus bloques y cada ejercicio con sus series y descansos.</p>
                    <p>En un día sin hacer puedes <strong>editar</strong> las series, las repeticiones y los descansos, <strong>cambiar</strong> un ejercicio por otro parecido, añadir o quitar ejercicios, añadir un bloque nuevo con el material que tengas y elegir el descanso entre bloques. Con el <strong>bocadillo</strong> al lado del descanso pones un aviso para esa pausa, como «Ponerse los guantes». Pulsa el <strong>nombre</strong> del entrenamiento para cambiarlo y <strong>Guardar día</strong>, arriba, para tenerlo entero en tus favoritos.</p>
                    <p>Si quitas un ejercicio o un bloque sin querer, pulsa <strong>Deshacer</strong> en el aviso que sale abajo.</p>
                    <p>Para añadir un entrenamiento suelto, pulsa <strong>+ Entrenamiento</strong> en Semana (o «Añadir entrenamiento» en el inicio), elige el día y cómo crearlo.</p>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-semana.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-semana.jpg") %>" alt="La semana en el móvil con los días hechos y pendientes" loading="lazy" width="390" height="844" /></a>
                </figure>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-dia.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-dia.jpg") %>" alt="Detalle de un día con el botón Comenzar" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>

            <div class="help-item" id="movil-pareja">
                <div class="help-text">
                    <h3>Entrenar en pareja</h3>
                    <p>Arriba del entrenamiento, pulsa <strong>Individual ⋯</strong>, elige <strong>En pareja</strong> y marca de qué material hay para los dos. La próxima vez sale propuesto lo mismo.</p>
                    <ul>
                        <li><strong>S (Synchro)</strong>: los dos a la vez, cada uno con su material.</li>
                        <li><strong>1-1 (I go, you go)</strong>: primero uno y luego el otro, siempre por repeticiones. Pulsa <strong>Completada por los dos</strong> cuando hayáis acabado ambos.</li>
                        <li>Lo que no hay para los dos se hace por turnos. Si el ejercicio iba por tiempo, pasa a repeticiones.</li>
                        <li><strong>M (Manoplas)</strong>: el saco se cambia por manoplas, siempre por tiempo. Uno las lleva y el otro pega; en la ronda siguiente, cambiáis.</li>
                        <li>En los demás ejercicios por repeticiones, toca la <strong>S</strong> o el <strong>1-1</strong> para cambiar de uno a otro.</li>
                    </ul>
                    <p>En el temporizador, el proyector y el mando se ve cómo toca hacer cada ejercicio.</p>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-pareja.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-pareja.jpg") %>" alt="Ventana para elegir individual o en pareja y el material que hay para los dos" loading="lazy" width="390" height="844" /></a>
                </figure>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-pareja-dia.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-pareja-dia.jpg") %>" alt="Ejercicios de un día en pareja, con la etiqueta 1-1" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>

            <div class="help-item" id="movil-entrenar">
                <div class="help-text">
                    <h3>Hacer un entrenamiento</h3>
                    <p>En el día, pulsa <strong>Comenzar</strong>. El temporizador te va guiando ejercicio a ejercicio:</p>
                    <ul>
                        <li>Antes del primer bloque tienes 1 minuto para preparar el material. Cámbialo en el día, en <strong>Antes de empezar</strong>, o pulsa <strong>Empezar ya</strong>.</li>
                        <li>En los ejercicios por repeticiones, pulsa <strong>Serie completada</strong> al acabar cada serie.</li>
                        <li>Los descansos y los ejercicios por tiempo cuentan solos, con avisos por voz (el altavoz de arriba los activa o los quita). Suenan a la vez que tu música; en el iPhone, quita el modo silencio para oírlos.</li>
                        <li>Puedes <strong>pausar</strong>, <strong>saltar</strong> una serie o un bloque, o <strong>parar</strong>: se guarda lo que hayas hecho.</li>
                        <li>Si lo has cerrado a medias, abre ese día y pulsa <strong>Reanudar</strong> (hasta 7 días después): eliges por dónde seguir y se suma a la misma sesión.</li>
                        <li>Al terminar, valora el esfuerzo y añade una nota. Con <strong>Cerrar y ver resumen</strong> ves el entrenamiento entero de un vistazo.</li>
                    </ul>
                    <p>La pantalla no se apaga mientras entrenas. Si te quedas sin conexión, la sesión se guarda en cuanto vuelva.</p>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-reproductor.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-reproductor.jpg") %>" alt="Temporizador del entrenamiento en el móvil" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>

            <div class="help-item" id="movil-cambios">
                <div class="help-text">
                    <h3>Mover, copiar, suspender o eliminar</h3>
                    <p>En cada día (y en las tarjetas de la semana), pulsa <strong>⋯</strong> y elige:</p>
                    <ul>
                        <li><strong>Mover a otro día:</strong> si el día nuevo es de descanso de la misma semana, se intercambian.</li>
                        <li><strong>Copiar a otro día:</strong> crea otro entrenamiento igual, también de uno ya hecho, para repetirlo.</li>
                        <li><strong>Suspender:</strong> queda tachado y no cuenta como pendiente. Puedes reactivarlo.</li>
                        <li><strong>Eliminar:</strong> por si lo creaste por error (solo si no está hecho).</li>
                    </ul>
                    <p>En <strong>Semana</strong>, el <strong>⋯</strong> de arriba tiene «Copiar semana», que la copia entera a la que elijas.</p>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-copiar.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-copiar.jpg") %>" alt="Ventana para copiar un entrenamiento a otro día" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>

            <div class="help-item" id="movil-calendario">
                <div class="help-text">
                    <h3>Calendario e historial</h3>
                    <p>En <strong>Calendario</strong> ves el mes con tus entrenamientos (la mancuerna) y tus sesiones de surf. Toca un entrenamiento hecho para ver su resumen: duración, series, calorías, esfuerzo, nota y ejercicios, con los iconos del material de cada uno. Con <strong>Valorar entrenamiento</strong> pones o cambias el esfuerzo y la nota cuando quieras.</p>
                    <p>Con el <strong>+</strong> de un día añades un entrenamiento suelto, y con «Mover» llevas uno a otra fecha. En la pestaña <strong>Surf</strong> apuntas tus baños: si es de hoy, se guarda sola la energía de las olas (kJ) de Surf-Forecast.</p>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-calendario.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-calendario.jpg") %>" alt="Calendario del mes en el móvil" loading="lazy" width="390" height="844" /></a>
                </figure>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-resumen.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-resumen.jpg") %>" alt="Resumen de un entrenamiento hecho" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>

            <div class="help-item" id="movil-mando">
                <div class="help-text">
                    <h3>Usar el móvil como mando del proyector</h3>
                    <ol>
                        <li>En el inicio de sesión del móvil (o en <strong>Más</strong>, en la barra de abajo), abre <strong>Mando del proyector</strong>.</li>
                        <li>Escribe el <strong>código de 4 cifras</strong> que se ve en el proyector.</li>
                        <li>Con tu sesión iniciada, pulsa <strong>Comenzar entrenamiento del…</strong> (el de hoy) o elige otro: el proyector abre tu cuenta y empieza solo.</li>
                        <li>Mientras entrenas, el móvil muestra el tiempo y los botones del proyector: pausar, saltar, parar…</li>
                        <li>Al terminar, pon el <strong>esfuerzo</strong> y una nota desde el móvil: se guardan en la cuenta abierta en el proyector.</li>
                    </ol>
                </div>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-mando.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-mando.jpg") %>" alt="Mando del proyector en el móvil con los entrenamientos para empezar" loading="lazy" width="390" height="844" /></a>
                </figure>
                <figure class="help-shot is-phone">
                    <a href="<%: ResolveUrl("~/Content/help/movil-mando-en-marcha.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/movil-mando-en-marcha.jpg") %>" alt="Mando del proyector durante un entrenamiento" loading="lazy" width="390" height="844" /></a>
                </figure>
            </div>
        </section>

        <%-- ============================================================ PROYECTOR --%>
        <section class="help-section" id="proyector" aria-labelledby="help-proyector">
            <h2 id="help-proyector">Proyector</h2>
            <p class="help-lead">En el club, el proyector muestra el entrenamiento en grande para todos y se maneja desde el móvil o con su mando.</p>
            <ol class="help-index">
                <li><a href="#proyector-activar">Activar el modo proyector</a></li>
                <li><a href="#proyector-conectar">Conectar el móvil y empezar</a></li>
                <li><a href="#proyector-entrenar">El entrenamiento en grande</a></li>
                <li><a href="#proyector-bloques">Descanso entre bloques</a></li>
                <li><a href="#proyector-mando">Con el mando del proyector</a></li>
                <li><a href="#proyector-resumen">Resumen al terminar</a></li>
            </ol>

            <div class="help-item is-wide" id="proyector-activar">
                <div class="help-text">
                    <h3>Activar el modo proyector</h3>
                    <p>En el ordenador del proyector, abre la web y elige <strong>Pantalla: Proyector</strong> en el pie de la página. Se queda guardado en ese equipo.</p>
                    <p>En el inicio de sesión verás en grande el <strong>código para el móvil</strong> y, arriba a la izquierda, esta guía («Cómo usar la app»), el entrenamiento de prueba y el temporizador para usarlos sin cuenta.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/proyector-inicio.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/proyector-inicio.jpg") %>" alt="Inicio de sesión en modo proyector con el código de 4 cifras" loading="lazy" width="1920" height="1080" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="proyector-conectar">
                <div class="help-text">
                    <h3>Conectar el móvil y empezar</h3>
                    <p>En tu móvil, abre <strong>Mando del proyector</strong> y escribe el código. Si en el móvil tienes la sesión iniciada, con <strong>Comenzar entrenamiento del…</strong> el proyector abre tu cuenta, carga ese día y empieza solo. No hace falta tocar el ordenador.</p>
                    <p>La cuenta del proyector se cierra al cerrar el navegador o con «Cerrar sesión en el proyector» desde el móvil.</p>
                </div>
            </div>

            <div class="help-item is-wide" id="proyector-entrenar">
                <div class="help-text">
                    <h3>El entrenamiento en grande</h3>
                    <p>El temporizador, el ejercicio y los botones se ven en grande para leerlos desde lejos. Arriba se ven la hora, el código del mando y, a la izquierda, el material del bloque. La voz anuncia cada ejercicio y cada descanso.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/proyector-reproductor.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/proyector-reproductor.jpg") %>" alt="Entrenamiento en marcha en el proyector" loading="lazy" width="1920" height="1080" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="proyector-bloques">
                <div class="help-text">
                    <h3>Descanso entre bloques</h3>
                    <p>Entre un bloque y el siguiente hay un descanso (2 minutos si no lo cambias en el día). Durante ese descanso, arriba a la izquierda se ve el <strong>material</strong> que hay que preparar y a la derecha los <strong>ejercicios</strong> del siguiente bloque. La voz también los dice. Si le has puesto un <strong>mensaje</strong> a la pausa en el día, se lee en grande. Lo mismo se ve al empezar, durante el tiempo de <strong>Antes de empezar</strong>.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/proyector-entre-bloques.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/proyector-entre-bloques.jpg") %>" alt="Descanso entre bloques con material a la izquierda y ejercicios a la derecha" loading="lazy" width="1920" height="1080" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="proyector-mando">
                <div class="help-text">
                    <h3>Con el mando del proyector</h3>
                    <p>Si usas el mando físico del proyector, las <strong>flechas</strong> mueven la selección por la pantalla y <strong>Enter</strong> pulsa el botón elegido. Al mover el ratón vuelve el puntero.</p>
                </div>
            </div>

            <div class="help-item is-wide" id="proyector-resumen">
                <div class="help-text">
                    <h3>Resumen al terminar</h3>
                    <p>Al acabar, <strong>Cerrar y ver resumen</strong> muestra el entrenamiento completo en una sola pantalla: duración, series, esfuerzo y los ejercicios de cada bloque.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/proyector-resumen.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/proyector-resumen.jpg") %>" alt="Resumen del entrenamiento en el proyector" loading="lazy" width="1920" height="1080" /></a>
                </figure>
            </div>
        </section>

        <%-- ============================================================ ESCRITORIO --%>
        <section class="help-section" id="escritorio" aria-labelledby="help-escritorio">
            <h2 id="help-escritorio">Escritorio</h2>
            <p class="help-lead">En el ordenador tienes más espacio para preparar la semana, ajustar los ejercicios y repasar tu historial.</p>
            <ol class="help-index">
                <li><a href="#escritorio-inicio">El inicio</a></li>
                <li><a href="#escritorio-crear">Crear la semana</a></li>
                <li><a href="#escritorio-semana">La semana</a></li>
                <li><a href="#escritorio-editar">Ajustar los ejercicios de un día</a></li>
                <li><a href="#escritorio-calendario">Calendario</a></li>
                <li><a href="#escritorio-temporizador">Temporizador</a></li>
                <li><a href="#escritorio-invitado">Entrenar sin cuenta</a></li>
            </ol>

            <div class="help-item is-wide" id="escritorio-inicio">
                <div class="help-text">
                    <h3>El inicio</h3>
                    <p>Lo primero es el <strong>entrenamiento de hoy</strong> (o el próximo, si hoy no toca) con el botón para ir a él. Al lado, tu semana con los días hechos en verde; debajo, tus sesiones, minutos y racha, y lo último que has hecho. Con <strong>Añadir entrenamiento</strong> pones uno suelto en el día que elijas.</p>
                    <p>Si acabas de empezar, verás también tus <strong>primeros pasos</strong>, que se van marcando solos.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-inicio.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-inicio.jpg") %>" alt="Página de inicio en el ordenador" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="escritorio-crear">
                <div class="help-text">
                    <h3>Crear la semana</h3>
                    <p>Con <strong>Nueva semana</strong> eliges material, días de entrenamiento, días de boxeo y duración. En el segundo paso revisas todos los ejercicios y quitas los que no quieras. Si marcas <strong>Saco de boxeo</strong>, los días de boxeo llevan un bloque de saco. La app ajusta la intensidad según cómo te fue la semana anterior.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-crear.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-crear.jpg") %>" alt="Asistente para crear la semana en el ordenador" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="escritorio-semana">
                <div class="help-text">
                    <h3>La semana</h3>
                    <p>Cada día lleva sus botones: <strong>Copiar</strong>, <strong>Mover</strong>, <strong>Suspender</strong> y <strong>Eliminar</strong>. Arriba, «Copiar semana» la copia entera a la semana que elijas y «Añadir entrenamiento» pone uno suelto en un día libre.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-semana.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-semana.jpg") %>" alt="Semana en el ordenador con los días y sus botones" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="escritorio-editar">
                <div class="help-text">
                    <h3>Ajustar los ejercicios de un día</h3>
                    <ul>
                        <li><strong>Arrastra</strong> los puntitos de la izquierda para cambiar el orden.</li>
                        <li>En el móvil, <strong>Editar</strong>, <strong>Cambiar</strong> y <strong>Quitar</strong> están en el <strong>⋯</strong> de cada ejercicio.</li>
                        <li><strong>Editar</strong>: series, repeticiones o segundos y descanso. En los de repeticiones puedes elegir <strong>Tiempo límite</strong> en vez de descanso: haces las que puedas en ese tiempo y, si acabas antes, pulsas <strong>Ya las tengo</strong> y descansas lo que quede.</li>
                        <li><strong>Cambiar</strong>: otro ejercicio del mismo tipo y con tu material, con buscador.</li>
                        <li><strong>Quitar</strong>, o <strong>añadir</strong> cualquiera del catálogo con el buscador; los recomendados para ese bloque salen primero.</li>
                        <li><strong>Nombre del entrenamiento</strong>: púlsalo para cambiarlo.</li>
                        <li><strong>Guardar día</strong> (arriba): guarda el entrenamiento entero en tus favoritos; púlsalo otra vez para quitarlo.</li>
                        <li><strong>Nombre del bloque</strong>: púlsalo para cambiar su nombre y su material.</li>
                        <li><strong>Estrella de un bloque</strong>: guarda el bloque entero en tus favoritos; púlsala otra vez para quitarlo.</li>
                        <li><strong>Papelera</strong>: elimina el bloque entero de ese entrenamiento.</li>
                        <li><strong>Deshacer</strong>: al quitar un ejercicio o un bloque, el aviso te deja recuperarlo unos segundos.</li>
                        <li><strong>Añadir bloque</strong> (debajo de los bloques): elige uno de tus favoritos (con el lápiz lo editas) o uno de los del club (con la etiqueta «Admin»), o crea uno nuevo con su nombre, el material y los ejercicios que puedes hacer con él.</li>
                        <li><strong>Antes de empezar</strong> (encima del primer bloque): el tiempo para preparar el material, 1 minuto si no lo cambias.</li>
                        <li>Entre bloques, el desplegable fija el descanso entre uno y otro.</li>
                    </ul>
                    <p>En el ordenador, el temporizador muestra al lado la animación o la explicación de cada ejercicio. Muchas animaciones son en 3D: arrástralas para girarlas; en rojo, los músculos que trabajan.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-editar.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-editar.jpg") %>" alt="Ejercicios de un día con los botones para editarlos" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="escritorio-calendario">
                <div class="help-text">
                    <h3>Calendario</h3>
                    <p>Arrastra un entrenamiento a otro día para moverlo, pulsa <strong>+</strong> en un día libre para añadir uno y toca uno hecho para ver su resumen. Al añadirlo puedes <strong>generarlo</strong>, crearlo <strong>desde cero</strong> (eliges el material y luego añades los bloques) o poner un <strong>día favorito</strong>: los tuyos y los del club, con la etiqueta «Admin». Abajo tienes el historial con el esfuerzo y las notas de cada sesión.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-calendario.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-calendario.jpg") %>" alt="Calendario mensual en el ordenador" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="escritorio-temporizador">
                <div class="help-text">
                    <h3>Temporizador</h3>
                    <p>Un temporizador por intervalos independiente de tus planes: preparación, trabajo, rondas y descanso. Recuerda tu última configuración y tiene ajustes rápidos.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-temporizador.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-temporizador.jpg") %>" alt="Temporizador por intervalos" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>

            <div class="help-item is-wide" id="escritorio-invitado">
                <div class="help-text">
                    <h3>Entrenar sin cuenta</h3>
                    <p>Desde el inicio de sesión, <strong>Entrenamiento de prueba</strong> te deja elegir duración, si entrenas solo, en pareja o en grupo, y un entrenamiento ya preparado. Sin cuenta no se guarda nada.</p>
                </div>
                <figure class="help-shot is-screen">
                    <a href="<%: ResolveUrl("~/Content/help/escritorio-invitado.jpg") %>"><img src="<%: ResolveUrl("~/Content/help/escritorio-invitado.jpg") %>" alt="Entrenamiento de prueba sin cuenta" loading="lazy" width="1440" height="900" /></a>
                </figure>
            </div>
        </section>

        <p class="help-back"><a href="#movil" class="link-btn" onclick="window.scrollTo({ top: 0, behavior: 'smooth' }); return false;">Volver arriba</a></p>
    </article>

</asp:Content>

<%@ Page Title="Temporizador" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Timer.aspx.vb" Inherits="TESTOPENCLAUDE.TimerPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <% If DirectCast(Master, TESTOPENCLAUDE.SiteMaster).IsGuestMode Then %>
    <div class="guest-note" role="note">
        <span class="guest-note-badge">Modo invitado</span>
        <span>El temporizador funciona igual sin cuenta.</span>
        <a href="<%: ResolveUrl("~/Guest.aspx") %>">Ver entrenamientos de prueba</a>
    </div>
    <% End If %>

    <div class="page-head timer-page-head">
        <div>
            <span class="eyebrow">Herramienta</span>
            <h1>Temporizador</h1>
            <p>Configura un temporizador por intervalos y úsalo para lo que quieras: boxeo, HIIT, circuitos o estiramientos.</p>
        </div>
    </div>

    <div class="timer-layout">
        <section class="panel timer-config">
            <div class="panel-head">
                <div>
                    <h2>Configuración</h2>
                    <p>Mantén pulsado + o − para cambiar el valor más rápido.</p>
                </div>
            </div>

            <div class="timer-presets" role="group" aria-label="Configuraciones rápidas">
                <button type="button" class="timer-preset" data-prep="10" data-work="20" data-rounds="8" data-rest="10">Tabata <span>20/10 × 8</span></button>
                <button type="button" class="timer-preset" data-prep="10" data-work="40" data-rounds="10" data-rest="20">HIIT <span>40/20 × 10</span></button>
                <button type="button" class="timer-preset" data-prep="10" data-work="180" data-rounds="3" data-rest="60">Boxeo <span>3′/1′ × 3</span></button>
                <button type="button" class="timer-preset" data-prep="10" data-work="60" data-rounds="6" data-rest="30">Circuito <span>60/30 × 6</span></button>
            </div>

            <div class="timer-settings">
                <div class="timer-setting is-prep" data-setting="prep" data-min="0" data-max="120" data-format="time">
                    <span class="timer-setting-label">Preparación</span>
                    <span class="timer-setting-help">Cuenta atrás antes de empezar</span>
                    <div class="timer-stepper">
                        <button type="button" class="timer-step" data-dir="-1" aria-label="Menos tiempo de preparación">−</button>
                        <button type="button" class="timer-value" aria-live="polite" title="Pulsa para elegir el valor">0:10</button>
                        <button type="button" class="timer-step" data-dir="1" aria-label="Más tiempo de preparación">+</button>
                    </div>
                </div>

                <div class="timer-setting is-work" data-setting="work" data-min="5" data-max="3600" data-format="time">
                    <span class="timer-setting-label">Trabajo</span>
                    <span class="timer-setting-help">Tiempo de ejercicio por ronda</span>
                    <div class="timer-stepper">
                        <button type="button" class="timer-step" data-dir="-1" aria-label="Menos tiempo de trabajo">−</button>
                        <button type="button" class="timer-value" aria-live="polite" title="Pulsa para elegir el valor">0:40</button>
                        <button type="button" class="timer-step" data-dir="1" aria-label="Más tiempo de trabajo">+</button>
                    </div>
                </div>

                <div class="timer-setting is-rounds" data-setting="rounds" data-min="1" data-max="99" data-format="count">
                    <span class="timer-setting-label">Rondas</span>
                    <span class="timer-setting-help">Número de rondas de trabajo</span>
                    <div class="timer-stepper">
                        <button type="button" class="timer-step" data-dir="-1" aria-label="Menos rondas">−</button>
                        <button type="button" class="timer-value" aria-live="polite" title="Pulsa para elegir el valor">8</button>
                        <button type="button" class="timer-step" data-dir="1" aria-label="Más rondas">+</button>
                    </div>
                </div>

                <div class="timer-setting is-rest" data-setting="rest" data-min="0" data-max="1800" data-format="time">
                    <span class="timer-setting-label">Descanso</span>
                    <span class="timer-setting-help">Entre rondas (0 = sin descanso)</span>
                    <div class="timer-stepper">
                        <button type="button" class="timer-step" data-dir="-1" aria-label="Menos descanso">−</button>
                        <button type="button" class="timer-value" aria-live="polite" title="Pulsa para elegir el valor">0:20</button>
                        <button type="button" class="timer-step" data-dir="1" aria-label="Más descanso">+</button>
                    </div>
                </div>
            </div>
        </section>

        <aside class="panel timer-summary">
            <span class="eyebrow">Resumen</span>
            <div class="timer-total-box">
                <div class="timer-total" id="itTotal">0:00</div>
                <span class="timer-total-label">duración total</span>
            </div>
            <ul class="summary-list" id="itSummary"></ul>
            <button type="button" class="btn btn-accent btn-lg btn-block" id="itStart">Empezar</button>
            <p class="fine-print">Avisos sonoros en los 3 últimos segundos de cada fase. La pantalla se mantiene encendida mientras el temporizador está activo (si el navegador lo permite).</p>
        </aside>
    </div>

    <%-- Selector de valor (0.72.0): se abre al pulsar un número de la configuración (interval-timer.js). --%>
    <dialog class="day-move-dialog timer-pick-dialog" data-timer-pick-dialog aria-labelledby="itPickTitle">
        <div class="day-move-form">
            <span class="eyebrow">Temporizador</span>
            <h2 class="day-move-title" id="itPickTitle" data-timer-pick-title>Trabajo</h2>

            <div class="timer-pick-fields" data-timer-pick-time>
                <div class="timer-pick-field">
                    <label class="day-move-label" for="itPickMin">Minutos</label>
                    <select class="form-select" id="itPickMin" data-timer-pick-min></select>
                </div>
                <span class="timer-pick-sep" aria-hidden="true">:</span>
                <div class="timer-pick-field">
                    <label class="day-move-label" for="itPickSec">Segundos</label>
                    <select class="form-select" id="itPickSec" data-timer-pick-sec></select>
                </div>
            </div>

            <div class="timer-pick-fields" data-timer-pick-count hidden>
                <div class="timer-pick-field">
                    <label class="day-move-label" for="itPickCount">Rondas</label>
                    <select class="form-select" id="itPickCount" data-timer-pick-rounds></select>
                </div>
            </div>

            <p class="day-move-hint" data-timer-pick-hint></p>

            <div class="day-move-actions">
                <button type="button" class="btn btn-ghost" data-timer-pick-cancel>Cancelar</button>
                <button type="button" class="btn btn-accent" data-timer-pick-ok>Aceptar</button>
            </div>
        </div>
    </dialog>

    <div id="intervalPlayer" class="workout-player interval-player" hidden aria-hidden="true">
        <div class="wp-shell">
            <header class="wp-header">
                <div class="wp-close-col">
                    <button type="button" class="wp-close" id="itClose" aria-label="Cerrar temporizador">
                        <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg>
                    </button>
                    <%-- Hora (24 h), solo en modo proyector (app.js). --%>
                    <time class="wp-clock" data-player-clock aria-label="Hora"></time>
                </div>
                <div class="wp-progress-wrap">
                    <div class="wp-progress-meta">
                        <span id="itElapsed">0:00 transcurrido</span>
                        <span id="itRemaining">0:00 restante</span>
                    </div>
                </div>
                <button type="button" class="wp-voice wp-projector" data-projector-toggle aria-pressed="false" aria-label="Modo proyector" title="Modo proyector: todo más grande">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="2.5" y="7" width="19" height="10" rx="2"></rect><circle cx="15.5" cy="12" r="2.6"></circle><path d="M6 10.5h4M6 13.5h3M6 17v2M18 17v2"></path></svg>
                </button>
                <button type="button" class="wp-voice" data-voice-toggle aria-pressed="true" aria-label="Avisos por voz">
                    <svg class="wp-voice-on" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.5v5h3.5L12 18.5v-13L7.5 9.5z"></path><path d="M15.5 9a4 4 0 0 1 0 6M18 6.5a7.5 7.5 0 0 1 0 11"></path></svg>
                    <svg class="wp-voice-off" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.5v5h3.5L12 18.5v-13L7.5 9.5z"></path><path d="m16 10 4 4M20 10l-4 4"></path></svg>
                </button>
            </header>

            <main class="wp-main" id="itMain">
                <div class="wp-phase" id="itPhase">Preparación</div>
                <div class="it-dial">
                    <!-- Anillo grueso: fase actual. Anillo fino exterior: sesión completa. pathLength=100 => dashoffset = 100 - % -->
                    <svg class="it-ring" viewBox="0 0 220 220" aria-hidden="true" focusable="false">
                        <circle class="it-ring-track is-total" cx="110" cy="110" r="105" pathLength="100"></circle>
                        <circle class="it-ring-total" id="itRingTotal" cx="110" cy="110" r="105" pathLength="100"></circle>
                        <circle class="it-ring-track" cx="110" cy="110" r="91" pathLength="100"></circle>
                        <circle class="it-ring-phase" id="itRingPhase" cx="110" cy="110" r="91" pathLength="100"></circle>
                    </svg>
                    <div class="wp-timer" id="itTimer" role="timer" aria-live="off">0:10</div>
                </div>
                <div class="wp-round" id="itRound"></div>
                <div class="wp-dots" id="itDots"></div>
                <p class="wp-next" id="itNext"></p>
            </main>

            <footer class="wp-controls">
                <button type="button" class="wp-btn" id="itPause">Pausar</button>
                <button type="button" class="wp-btn" id="itSkip">Saltar fase</button>
                <button type="button" class="wp-btn is-stop" id="itStop">Parar</button>
                <button type="button" class="wp-btn is-primary is-hidden" id="itRestart">Repetir</button>
            </footer>
        </div>
    </div>

    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/voice-coach.js") %>"></script>
    <script src="<%: TESTOPENCLAUDE.AppAssets.Url("~/Scripts/interval-timer.js") %>"></script>

</asp:Content>

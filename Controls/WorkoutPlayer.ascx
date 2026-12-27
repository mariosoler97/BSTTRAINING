<%@ Control Language="VB" %>
<%-- Reproductor de entrenamiento a pantalla completa (Scripts/workout-player.js). Lo usan Day.aspx y Guest.aspx. --%>
<div id="workoutPlayer" class="workout-player" hidden aria-hidden="true">
    <div class="wp-shell">
        <header class="wp-header">
            <div class="wp-close-col">
                <button type="button" class="wp-close" id="wpClose" aria-label="Cerrar entrenamiento">
                    <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg>
                </button>
                <%-- Hora (24 h), solo en modo proyector (app.js). --%>
                <time class="wp-clock" data-player-clock aria-label="Hora"></time>
                <%-- 0.151: material del bloque, solo en modo proyector: arriba a la izquierda, uno por línea con su icono. --%>
                <div class="wp-gear-side" id="wpGearSide" hidden><span class="wp-preview-label">Material</span><ul id="wpGearSideList"></ul></div>
            </div>
            <div class="wp-progress-wrap">
                <div class="wp-progress-meta">
                    <span id="wpBlockLabel">Entrenamiento</span>
                    <span id="wpProgressLabel">0%</span>
                </div>
                <div class="wp-progress"><div class="wp-progress-bar" id="wpProgressBar"></div></div>
            </div>
            <button type="button" class="wp-voice wp-projector" data-projector-toggle aria-pressed="false" aria-label="Modo proyector" title="Modo proyector: todo más grande">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="2.5" y="7" width="19" height="10" rx="2"></rect><circle cx="15.5" cy="12" r="2.6"></circle><path d="M6 10.5h4M6 13.5h3M6 17v2M18 17v2"></path></svg>
            </button>
            <button type="button" class="wp-voice" data-voice-toggle aria-pressed="true" aria-label="Avisos por voz">
                <svg class="wp-voice-on" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.5v5h3.5L12 18.5v-13L7.5 9.5z"></path><path d="M15.5 9a4 4 0 0 1 0 6M18 6.5a7.5 7.5 0 0 1 0 11"></path></svg>
                <svg class="wp-voice-off" viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 9.5v5h3.5L12 18.5v-13L7.5 9.5z"></path><path d="m16 10 4 4M20 10l-4 4"></path></svg>
            </button>
        </header>

        <main class="wp-main" id="wpMain">
            <div class="wp-phase" id="wpPhase">Trabajo</div>
            <h2 id="wpTitle">Prepárate</h2>
            <%-- 0.151: en pareja, «Synchro» o «I go, you go». --%>
            <p class="wp-pair" id="wpPair" hidden></p>
            <p class="wp-subtitle" id="wpSubtitle"></p>
            <p class="wp-gear" id="wpGear" hidden><svg viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M6.5 6.5v11M17.5 6.5v11M3.5 9v6M20.5 9v6M6.5 12h11"></path></svg><span id="wpGearText"></span></p>
            <%-- 0.98: en el descanso antes de un bloque nuevo, material (izquierda) y ejercicios (derecha) de ese bloque. --%>
            <div class="wp-dial-row" id="wpDialRow">
            <aside class="wp-preview wp-preview-gear" id="wpPrevGear" hidden aria-live="polite">
                <span class="wp-preview-label">Material</span>
                <ul class="wp-preview-list" id="wpPrevGearList"></ul>
            </aside>
            <div class="it-dial wp-dial" id="wpDial">
                <!-- Anillo grueso: serie o descanso actual (o series hechas si es por repeticiones). Fino exterior: entrenamiento completo. -->
                <svg class="it-ring" viewBox="0 0 220 220" aria-hidden="true" focusable="false">
                    <circle class="it-ring-track is-total" cx="110" cy="110" r="105" pathLength="100"></circle>
                    <circle class="it-ring-total" id="wpRingTotal" cx="110" cy="110" r="105" pathLength="100"></circle>
                    <circle class="it-ring-track" cx="110" cy="110" r="91" pathLength="100"></circle>
                    <circle class="it-ring-phase" id="wpRingPhase" cx="110" cy="110" r="91" pathLength="100"></circle>
                </svg>
                <div class="wp-dial-center">
                    <div class="wp-timer" id="wpTimer">00:30</div>
                    <span class="wp-timer-unit" id="wpTimerUnit">segundos</span>
                </div>
            </div>
            <aside class="wp-preview wp-preview-ex" id="wpPrevEx" hidden aria-live="polite">
                <span class="wp-preview-label" id="wpPrevExLabel">Ejercicios</span>
                <ul class="wp-preview-list" id="wpPrevExList"></ul>
            </aside>
            </div>
            <div class="wp-round" id="wpRound"></div>
            <div class="wp-dots" id="wpDots"></div>
            <p class="wp-instructions" id="wpInstructions"></p>
            <div class="wp-media-row">
                <button type="button" class="wp-media wp-media-eye" id="wpMediaEye" data-media="" data-model="" data-media-title="" hidden>
                    <svg viewBox="0 0 24 24" width="16" height="16" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.6-6.5 10-6.5S22 12 22 12s-3.6 6.5-10 6.5S2 12 2 12z"></path><circle cx="12" cy="12" r="3"></circle></svg>
                    Ver animación
                </button>
                <a class="wp-media wp-yt" id="wpYouTube" href="#" target="_blank" rel="noopener noreferrer" hidden>
                    <svg viewBox="0 0 24 24" width="16" height="16" aria-hidden="true"><rect x="2" y="5" width="20" height="14" rx="4" fill="currentColor"></rect><path d="M10 9v6l5-3z" fill="#fff"></path></svg>
                    YouTube
                </a>
                <a class="wp-media" id="wpMedia" href="#" target="_blank" rel="noopener noreferrer" hidden>
                    <svg viewBox="0 0 24 24" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 5.2v13.6c0 .8.9 1.3 1.6.9l10.1-6.8a1.1 1.1 0 0 0 0-1.8L9.6 4.3A1.1 1.1 0 0 0 8 5.2z"></path></svg>
                    Ver cómo se hace
                </a>
            </div>
            <p class="wp-next" id="wpNext"></p>
            <%-- Solo en modo escritorio: animación del ejercicio (o su descripción si no tiene), también en el descanso previo. --%>
            <aside class="wp-side" id="wpSide" hidden aria-live="polite">
                <span class="wp-side-label" id="wpSideLabel"></span>
                <div class="wp-side-3d" id="wpSide3d" hidden></div>
                <img class="wp-side-img" id="wpSideImg" alt="" hidden />
                <p class="wp-side-text" id="wpSideText" hidden></p>
            </aside>
            <p class="wp-save-state" id="wpSaveState"></p>
            <div class="wp-feedback" id="wpFeedback" data-feedback hidden>
                <p class="wp-feedback-title" id="wpFeedbackTitle">¿Cómo de duro ha sido?</p>
                <div class="wp-effort" id="wpEffort" role="radiogroup" aria-labelledby="wpFeedbackTitle"></div>
                <div class="wp-effort-scale"><span>Muy suave</span><span>Al máximo</span></div>
                <label class="visually-hidden" for="wpNotes">Nota de la sesión</label>
                <textarea class="wp-notes" id="wpNotes" maxlength="300" rows="2" placeholder="Nota (opcional): cómo te has sentido, cargas, molestias…"></textarea>
                <button type="button" class="wp-btn is-primary" id="wpFeedbackSave" data-feedback-save disabled>Guardar valoración</button>
                <p class="wp-feedback-state" id="wpFeedbackState" data-feedback-state aria-live="polite"></p>
            </div>
        </main>

        <footer class="wp-controls">
            <button type="button" class="wp-btn" id="wpPause">Pausar</button>
            <button type="button" class="wp-btn" id="wpSkip">Saltar</button>
            <button type="button" class="wp-btn" id="wpSkipExercise">Saltar ejercicio</button>
            <button type="button" class="wp-btn" id="wpSkipBlock">Saltar bloque</button>
            <button type="button" class="wp-btn is-stop" id="wpStop">Parar</button>
            <button type="button" class="wp-btn is-primary" id="wpDone">Serie completada</button>
        </footer>
    </div>
</div>

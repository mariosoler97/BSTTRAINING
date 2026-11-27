<%@ Control Language="VB" %>
<%-- Reproductor de entrenamiento a pantalla completa (Scripts/workout-player.js). Lo usan Day.aspx y Guest.aspx. --%>
<div id="workoutPlayer" class="workout-player" hidden aria-hidden="true">
    <div class="wp-shell">
        <header class="wp-header">
            <button type="button" class="wp-close" id="wpClose" aria-label="Cerrar entrenamiento">
                <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg>
            </button>
            <div class="wp-progress-wrap">
                <div class="wp-progress-meta">
                    <span id="wpBlockLabel">Entrenamiento</span>
                    <span id="wpProgressLabel">0%</span>
                </div>
                <div class="wp-progress"><div class="wp-progress-bar" id="wpProgressBar"></div></div>
            </div>
        </header>

        <main class="wp-main" id="wpMain">
            <div class="wp-phase" id="wpPhase">Trabajo</div>
            <h2 id="wpTitle">Prepárate</h2>
            <p class="wp-subtitle" id="wpSubtitle"></p>
            <div class="wp-timer" id="wpTimer">00:30</div>
            <span class="wp-timer-unit" id="wpTimerUnit">segundos</span>
            <div class="wp-round" id="wpRound"></div>
            <div class="wp-dots" id="wpDots"></div>
            <p class="wp-instructions" id="wpInstructions"></p>
            <p class="wp-next" id="wpNext"></p>
            <p class="wp-save-state" id="wpSaveState"></p>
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

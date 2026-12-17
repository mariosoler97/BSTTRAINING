/*
 * Avisos por voz para los temporizadores (Web Speech API del navegador, sin librerías).
 * window.bstVoice.say(texto) habla en español si la voz está activada. La preferencia se guarda en
 * este dispositivo (localStorage) y se cambia con cualquier botón [data-voice-toggle].
 */
(function () {
    "use strict";

    var STORAGE_KEY = "bst_voice";
    var synth = window.speechSynthesis;
    var supported = !!(synth && window.SpeechSynthesisUtterance);
    var voice = null;

    function readEnabled() {
        try { return window.localStorage.getItem(STORAGE_KEY) !== "off"; } catch (ignore) { return true; }
    }

    var enabled = supported && readEnabled();

    function pickVoice() {
        if (!supported) { return; }
        var voices = synth.getVoices() || [];
        var spanish = voices.filter(function (v) { return /^es([-_]|$)/i.test(v.lang || ""); });
        voice = spanish.filter(function (v) { return /^es[-_]ES/i.test(v.lang); })[0] || spanish[0] || null;
    }

    if (supported) {
        pickVoice();
        if (typeof synth.addEventListener === "function") { synth.addEventListener("voiceschanged", pickVoice); }
        else { synth.onvoiceschanged = pickVoice; }
    }

    // Nunca se corta lo que está sonando para decir otra cosa (0.84.0): Chrome y sobre todo Safari en
    // iPhone descartan a menudo lo que se pide después de cancel(), y así se perdían «Descanso» y el
    // ejercicio siguiente al acabar la cuenta atrás. Ahora:
    // - los avisos de poca prioridad (los números «3, 2, 1», { low: true }) solo suenan si no hay nada
    //   sonando ni esperando;
    // - el resto espera a que termine lo que suena (si llegan varios, solo el último) y, si el navegador
    //   se queda "hablando" más de MAX_WAIT_MS, se corta como último recurso.
    // La última frase se guarda para que el navegador no la libere antes de tiempo.
    var MAX_WAIT_MS = 7000;
    var POLL_MS = 80;
    var pendingText = null;
    var pendingOpts = null;
    var waitTimer = null;
    var waitStarted = 0;
    var lastUtterance = null;

    function busyNow() {
        try { return !!(synth.speaking || synth.pending); } catch (ignore) { return false; }
    }

    function speakNow(text, opts) {
        try {
            if (synth.paused) { synth.resume(); }
            var utterance = new window.SpeechSynthesisUtterance(String(text));
            utterance.lang = voice ? voice.lang : "es-ES";
            if (voice) { utterance.voice = voice; }
            utterance.rate = opts.rate || 1.05;
            utterance.pitch = 1;
            utterance.volume = 1;
            lastUtterance = utterance;
            synth.speak(utterance);
        } catch (ignore) { /* la voz es opcional */ }
    }

    function clearWait() {
        window.clearInterval(waitTimer);
        waitTimer = null;
        pendingText = null;
        pendingOpts = null;
    }

    function flush() {
        if (!pendingText || !enabled) { clearWait(); return; }
        var busy = busyNow();
        if (busy && Date.now() - waitStarted < MAX_WAIT_MS) { return; }
        if (busy) {
            try { synth.cancel(); } catch (ignore) { /* opcional */ }
        }
        var text = pendingText;
        var opts = pendingOpts;
        clearWait();
        speakNow(text, opts);
    }

    function say(text, options) {
        if (!enabled || !supported || !text) { return; }
        var opts = options || {};
        if (opts.low) {
            if (!pendingText && !busyNow()) { speakNow(text, opts); }
            return;
        }
        if (!pendingText && !busyNow()) { speakNow(text, opts); return; }
        pendingText = text;
        pendingOpts = opts;
        if (!waitTimer) {
            waitStarted = Date.now();
            waitTimer = window.setInterval(flush, POLL_MS);
        }
    }

    function cancel() {
        if (!supported) { return; }
        clearWait();
        try { synth.cancel(); } catch (ignore) { /* opcional */ }
    }

    // iOS solo permite hablar tras un toque del usuario: se "desbloquea" al empezar.
    function prime() {
        if (!enabled || !supported) { return; }
        try {
            var silent = new window.SpeechSynthesisUtterance(" ");
            silent.volume = 0;
            synth.speak(silent);
        } catch (ignore) { /* opcional */ }
    }

    function syncButtons() {
        Array.prototype.forEach.call(document.querySelectorAll("[data-voice-toggle]"), function (button) {
            button.hidden = !supported;
            button.setAttribute("aria-pressed", enabled ? "true" : "false");
            button.classList.toggle("is-off", !enabled);
            button.title = enabled ? "Avisos por voz activados" : "Avisos por voz desactivados";
            button.setAttribute("aria-label", button.title);
        });
    }

    function setEnabled(value) {
        enabled = supported && !!value;
        try { window.localStorage.setItem(STORAGE_KEY, enabled ? "on" : "off"); } catch (ignore) { /* sin almacenamiento */ }
        if (!enabled) { cancel(); }
        syncButtons();
    }

    document.addEventListener("click", function (event) {
        var button = event.target.closest ? event.target.closest("[data-voice-toggle]") : null;
        if (!button) { return; }
        setEnabled(!enabled);
        if (enabled) { say("Avisos por voz activados"); }
    });

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", syncButtons);
    } else {
        syncButtons();
    }

    window.bstVoice = {
        supported: supported,
        isEnabled: function () { return enabled; },
        setEnabled: setEnabled,
        say: say,
        cancel: cancel,
        prime: prime
    };
})();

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
        var spain = spanish.filter(function (v) { return /^es[-_]ES/i.test(v.lang); });
        // Primero una voz instalada en el equipo (0.100.1): las de red de Chrome («Google español») a veces
        // se quedan "hablando" sin terminar o se cortan, y entonces se perdían avisos.
        var local = function (list) { return list.filter(function (v) { return v.localService; })[0]; };
        voice = local(spain) || local(spanish) || spain[0] || spanish[0] || null;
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
    // - el resto espera a que termine lo que suena (si llegan varios, solo el último). Si pasa MAX_WAIT_MS,
    //   se pide igualmente sin cortar nada (el navegador lo pone en cola).
    // 0.100.1: "sonando" lo lleva la propia app (inicio/fin de cada frase, con un tope según su longitud) y
    // no synth.speaking, que en Chrome (p. ej. en el proyector) se queda a veces en true sin hablar: se
    // esperaba, se cortaba y Chrome descartaba justo el nombre del ejercicio.
    // La última frase se guarda para que el navegador no la libere antes de tiempo.
    var MAX_WAIT_MS = 7000;
    var POLL_MS = 80;
    var pendingText = null;
    var pendingOpts = null;
    var waitTimer = null;
    var waitStarted = 0;
    var lastUtterance = null;
    var activeUntil = 0;     // hasta cuándo se da por hecho que suena la última frase
    var cancelledAt = 0;     // tras cancel(), Chrome descarta lo que se pide enseguida: se espera un poco
    var AFTER_CANCEL_MS = 250;

    function busyNow() {
        return Date.now() < activeUntil;
    }

    // Tope de lo que puede durar una frase (≈ 14 letras por segundo a 1,05 de velocidad, con margen).
    function expectedMs(text) {
        return Math.min(15000, 1200 + String(text).length * 95);
    }

    function speakNow(text, opts) {
        var wait = cancelledAt + AFTER_CANCEL_MS - Date.now();
        if (wait > 0) {
            activeUntil = Date.now() + wait + expectedMs(text);
            window.setTimeout(function () { speakNow(text, opts); }, wait);
            return;
        }
        try {
            if (synth.paused) { synth.resume(); }
            var utterance = new window.SpeechSynthesisUtterance(String(text));
            utterance.lang = voice ? voice.lang : "es-ES";
            if (voice) { utterance.voice = voice; }
            utterance.rate = opts.rate || 1.05;
            utterance.pitch = 1;
            utterance.volume = 1;
            var finished = function () {
                if (lastUtterance === utterance) { activeUntil = 0; }
            };
            utterance.onend = finished;
            utterance.onerror = finished;
            lastUtterance = utterance;
            activeUntil = Date.now() + expectedMs(text);
            synth.speak(utterance);
        } catch (ignore) { activeUntil = 0; /* la voz es opcional */ }
    }

    function clearWait() {
        window.clearInterval(waitTimer);
        waitTimer = null;
        pendingText = null;
        pendingOpts = null;
    }

    function flush() {
        if (!pendingText || !enabled) { clearWait(); return; }
        if (busyNow() && Date.now() - waitStarted < MAX_WAIT_MS) { return; }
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
        activeUntil = 0;
        lastUtterance = null;
        cancelledAt = Date.now();
        try { synth.cancel(); } catch (ignore) { /* opcional */ }
    }

    // iOS solo permite hablar tras un toque del usuario: se "desbloquea" al empezar. Solo en iPhone/iPad
    // (0.100.1): en Chrome esa frase vacía a veces no termina nunca y bloqueaba la cola (y con ella el
    // nombre del primer ejercicio); ahí basta con el clic de «Comenzar».
    var isIOS = /iP(hone|ad|od)/.test(navigator.userAgent || "") ||
        (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);

    function prime() {
        if (!enabled || !supported || !isIOS) { return; }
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

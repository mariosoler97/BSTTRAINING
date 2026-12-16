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

    // Chrome y Safari (iOS) descartan a veces lo que se pide justo después de cancel() en el mismo
    // instante: pasaba al cortar la cuenta atrás «3, 2, 1» para decir el ejercicio siguiente (0.75.0).
    // Si había algo sonando, se corta y se habla un momento después; si llegan varios avisos seguidos,
    // solo suena el último. La última frase se guarda para que el navegador no la libere antes de tiempo.
    var CANCEL_GAP_MS = 120;
    var pendingTimer = null;
    var lastUtterance = null;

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

    function say(text, options) {
        if (!enabled || !supported || !text) { return; }
        var opts = options || {};
        window.clearTimeout(pendingTimer);
        pendingTimer = null;
        var busy = false;
        try { busy = synth.speaking || synth.pending; } catch (ignore) { busy = false; }
        if (opts.interrupt !== false && busy) {
            try { synth.cancel(); } catch (ignore) { /* opcional */ }
            pendingTimer = window.setTimeout(function () {
                pendingTimer = null;
                if (enabled) { speakNow(text, opts); }
            }, CANCEL_GAP_MS);
            return;
        }
        speakNow(text, opts);
    }

    function cancel() {
        if (!supported) { return; }
        window.clearTimeout(pendingTimer);
        pendingTimer = null;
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

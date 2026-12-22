/*
 * Avisos por voz para los temporizadores: audios propios (0.138) y, si falta alguno, la voz del navegador.
 * window.bstVoice.say(texto) habla en español si la voz está activada. La preferencia se guarda en
 * este dispositivo (localStorage) y se cambia con cualquier botón [data-voice-toggle].
 */
(function () {
    "use strict";

    var STORAGE_KEY = "bst_voice";
    var synth = window.speechSynthesis;
    // Vale con los audios propios (0.138) o con la voz del navegador.
    var supported = !!((synth && window.SpeechSynthesisUtterance) ||
        (window.bstVoiceClips && (window.AudioContext || window.webkitAudioContext)));
    var voice = null;

    function readEnabled() {
        try { return window.localStorage.getItem(STORAGE_KEY) !== "off"; } catch (ignore) { return true; }
    }

    var enabled = supported && readEnabled();

    function pickVoice() {
        if (!synth) { return; }
        var voices = synth.getVoices() || [];
        var spanish = voices.filter(function (v) { return /^es([-_]|$)/i.test(v.lang || ""); });
        var spain = spanish.filter(function (v) { return /^es[-_]ES/i.test(v.lang); });
        // Primero una voz instalada en el equipo (0.100.1): las de red de Chrome («Google español») a veces
        // se quedan "hablando" sin terminar o se cortan, y entonces se perdían avisos.
        var local = function (list) { return list.filter(function (v) { return v.localService; })[0]; };
        voice = local(spain) || local(spanish) || spain[0] || spanish[0] || null;
    }

    if (synth) {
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

    // ---------------------------------------------------------------- Audios propios (0.138)
    // Cada frase se compone con audios cortos (Content/voz/<clave>.mp3; la lista, en voice-clips.js) que suenan
    // por Web Audio, como los pitidos: en iPhone se mezclan con la música (la voz del navegador la para) y en el
    // proyector no hace falta haber tocado la pantalla. Si falta alguno, habla la voz del navegador.

    var clipNames = {};
    (window.bstVoiceClips || []).forEach(function (name) { clipNames[name] = true; });
    var script = document.currentScript;
    var clipBase = script && script.src ? script.src.replace(/\/Scripts\/voice-coach\.js/i, "/Content/voz/{0}.mp3") : "/Content/voz/{0}.mp3";
    var context = null;
    var buffers = {};      // clave → Promise<AudioBuffer>
    var playing = [];
    var turn = 0;          // cambia con cada frase y al cortar: lo que llega tarde no suena

    // «Mezclar con otros»: sin esto, iPhone para la música de otras apps (Safari 16.4 o posterior).
    try { if (navigator.audioSession) { navigator.audioSession.type = "ambient"; } } catch (ignore) { /* no disponible */ }

    function clipKey(text) {
        return String(text).toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "")
            .replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
    }

    // Trozos de una frase con la pausa que llevan detrás, o null si falta el audio de alguno.
    function clipParts(text) {
        var parts = [];
        var complete = true;

        function add(piece, pause) {
            var key = clipKey(piece);
            if (!key) { return true; }
            if (clipNames[key]) { parts.push({ key: key, pause: pause }); return true; }
            var separators = [" · ", " + ", " y "];
            for (var i = 0; i < separators.length; i += 1) {
                var at = piece.lastIndexOf(separators[i]);
                if (at > 0) {
                    var before = parts.length;
                    if (add(piece.slice(0, at), 0.08) && add(piece.slice(at + separators[i].length), pause)) { return true; }
                    parts.length = before;
                }
            }
            return false;
        }

        String(text).split(/([.,:!]+(?:\s+|$))/).forEach(function (piece, i, all) {
            if (i % 2 || !piece.trim()) { return; }
            var mark = all[i + 1] || "";
            if (!add(piece.trim(), /[.!]/.test(mark) ? 0.22 : 0.08)) { complete = false; }
        });
        return complete && parts.length ? parts : null;
    }

    function getContext() {
        if (!context) {
            var Ctx = window.AudioContext || window.webkitAudioContext;
            if (!Ctx) { return null; }
            context = new Ctx();
        }
        return context;
    }

    function loadClip(key) {
        if (!buffers[key]) {
            buffers[key] = window.fetch(clipBase.replace("{0}", key)).then(function (response) {
                if (!response.ok) { throw new Error("HTTP " + response.status); }
                return response.arrayBuffer();
            }).then(function (data) {
                return new Promise(function (resolve, reject) { getContext().decodeAudioData(data, resolve, reject); });
            });
            buffers[key].catch(function () { delete buffers[key]; });
        }
        return buffers[key];
    }

    // En marcha o no: sin un toque previo el navegador puede tenerlo parado (y en iPhone, tras una llamada).
    function resumeContext() {
        var ctx = getContext();
        if (!ctx) { return Promise.reject(new Error("sin audio")); }
        if (ctx.state === "running") { return Promise.resolve(ctx); }
        var timeout = new Promise(function (resolve) { window.setTimeout(resolve, 400); });
        return Promise.race([Promise.resolve(ctx.resume()).catch(function () { }), timeout]).then(function () {
            if (ctx.state !== "running") { throw new Error("audio bloqueado"); }
            return ctx;
        });
    }

    function stopClips() {
        turn += 1;
        playing.forEach(function (source) { try { source.stop(); } catch (ignore) { /* ya parado */ } });
        playing = [];
    }

    function playClips(parts, text, opts) {
        var mine = turn += 1;
        activeUntil = Date.now() + expectedMs(text);
        Promise.all([resumeContext()].concat(parts.map(function (p) { return loadClip(p.key); }))).then(function (loaded) {
            if (mine !== turn) { return; }
            var ctx = loaded[0];
            var at = ctx.currentTime + 0.02;
            playing = parts.map(function (part, i) {
                var source = ctx.createBufferSource();
                source.buffer = loaded[i + 1];
                source.connect(ctx.destination);
                source.start(at);
                at += source.buffer.duration + part.pause;
                return source;
            });
            activeUntil = Date.now() + Math.round((at - ctx.currentTime) * 1000);
        }).catch(function () {
            if (mine === turn) { speakWithBrowser(text, opts); }
        });
    }

    // Descarga antes de empezar los audios que harán falta, para que cada aviso salga al momento.
    function preload(texts) {
        if (!enabled) { return; }
        var keys = {};
        var missing = false;
        (texts || []).forEach(function (text) {
            var parts = clipParts(text);
            if (!parts) { missing = true; return; }
            parts.forEach(function (p) { keys[p.key] = true; });
        });
        if (missing && window.bstVoiceClips) { primeBrowser(); }
        Object.keys(keys).forEach(function (key) { loadClip(key).catch(function () { }); });
    }

    // La voz del navegador está bloqueada hasta que alguien toque la página (proyector empezado desde el móvil).
    var blockedShown = false;

    function showBlocked() {
        if (blockedShown) { return; }
        blockedShown = true;
        if (window.forjaToast) { window.forjaToast("Para oír la voz, pulsa una vez cualquier botón en esta pantalla.", "error"); }
    }

    function speakNow(text, opts) {
        var parts = clipParts(text);
        if (parts) { playClips(parts, text, opts); } else { speakWithBrowser(text, opts); }
    }

    function speakWithBrowser(text, opts) {
        if (!synth || !window.SpeechSynthesisUtterance) { activeUntil = 0; return; }
        var wait = cancelledAt + AFTER_CANCEL_MS - Date.now();
        if (wait > 0) {
            activeUntil = Date.now() + wait + expectedMs(text);
            var mine = turn;
            window.setTimeout(function () { if (mine === turn) { speakWithBrowser(text, opts); } }, wait);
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
            utterance.onerror = function (event) {
                finished();
                if (event && event.error === "not-allowed") { showBlocked(); }
            };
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
        stopClips();
        if (!lastUtterance) { return; } // solo sonaban audios: no hay que esperar tras cortar
        lastUtterance = null;
        cancelledAt = Date.now();
        try { if (synth) { synth.cancel(); } } catch (ignore) { /* opcional */ }
    }

    // iOS solo permite hablar tras un toque del usuario: se "desbloquea" al empezar. Solo en iPhone/iPad
    // (0.100.1): en Chrome esa frase vacía a veces no termina nunca y bloqueaba la cola (y con ella el
    // nombre del primer ejercicio); ahí basta con el clic de «Comenzar».
    var isIOS = /iP(hone|ad|od)/.test(navigator.userAgent || "") ||
        (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);

    function prime() {
        if (!enabled) { return; }
        resumeContext().catch(function () { }); // el toque de «Comenzar» activa el audio
        if (!window.bstVoiceClips) { primeBrowser(); }
    }

    // Con audios propios solo se hace si alguna frase no los tiene (preload): en iPhone corta la música.
    function primeBrowser() {
        if (!isIOS || !synth || !window.SpeechSynthesisUtterance) { return; }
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
        prime: prime,
        preload: preload
    };
})();

(function () {
    "use strict";

    // Temporizador por intervalos: preparación → (trabajo → descanso) × rondas → fin.
    // No hay descanso después de la última ronda. Todo ocurre en el cliente.

    var STORAGE_KEY = "forja_interval_timer";
    // Ciclos, descanso entre ciclos y enfriamiento (0.73.0): por defecto 1, 0 y 0 (como antes).
    var DEFAULTS = { prep: 10, work: 40, rounds: 8, rest: 20, cycles: 1, cycleRest: 0, cooldown: 0 };
    var KEYS = Object.keys(DEFAULTS);
    var MAX_DOTS = 20;

    var page = document.querySelector(".timer-settings");
    var player = document.getElementById("intervalPlayer");
    if (!page || !player) { return; }

    var settingEls = {};
    Array.prototype.forEach.call(document.querySelectorAll(".timer-setting"), function (el) {
        settingEls[el.getAttribute("data-setting")] = el;
    });

    var startBtn = document.getElementById("itStart");
    var totalEl = document.getElementById("itTotal");
    var summaryEl = document.getElementById("itSummary");

    var mainEl = document.getElementById("itMain");
    var phaseEl = document.getElementById("itPhase");
    var timerEl = document.getElementById("itTimer");
    var ringPhase = document.getElementById("itRingPhase");
    var ringTotal = document.getElementById("itRingTotal");
    var roundEl = document.getElementById("itRound");
    var dotsEl = document.getElementById("itDots");
    var nextEl = document.getElementById("itNext");
    var elapsedEl = document.getElementById("itElapsed");
    var remainingEl = document.getElementById("itRemaining");

    var pauseBtn = document.getElementById("itPause");
    var skipBtn = document.getElementById("itSkip");
    var stopBtn = document.getElementById("itStop");
    var restartBtn = document.getElementById("itRestart");
    var closeBtn = document.getElementById("itClose");

    var config = loadConfig();

    // ------------------------------------------------------------ Configuración

    function loadConfig() {
        var result = {};
        KEYS.forEach(function (key) { result[key] = DEFAULTS[key]; });
        try {
            var raw = window.localStorage.getItem(STORAGE_KEY);
            if (raw) {
                var saved = JSON.parse(raw);
                Object.keys(result).forEach(function (key) {
                    if (typeof saved[key] === "number" && isFinite(saved[key])) { result[key] = saved[key]; }
                });
            }
        } catch (ignore) { /* almacenamiento opcional */ }
        Object.keys(result).forEach(function (key) { result[key] = clamp(key, result[key]); });
        return result;
    }

    function saveConfig() {
        try { window.localStorage.setItem(STORAGE_KEY, JSON.stringify(config)); } catch (ignore) { /* opcional */ }
    }

    function limits(key) {
        var el = settingEls[key];
        return { min: parseInt(el.getAttribute("data-min"), 10), max: parseInt(el.getAttribute("data-max"), 10) };
    }

    function clamp(key, value) {
        var l = limits(key);
        return Math.max(l.min, Math.min(l.max, Math.round(value)));
    }

    // Paso variable: fino con valores pequeños y grueso con valores grandes.
    function stepFor(key, value, dir) {
        if (key === "rounds") { return 1; }
        var probe = dir > 0 ? value : value - 1;
        if (probe < 60) { return 5; }
        if (probe < 300) { return 15; }
        return 30;
    }

    function changeSetting(key, dir) {
        var current = config[key];
        var step = stepFor(key, current, dir);
        var next = current + dir * step;
        // Alinea al múltiplo del paso para que los valores sean "redondos".
        if (key !== "rounds") { next = dir > 0 ? Math.floor(next / step) * step : Math.ceil(next / step) * step; }
        next = clamp(key, next);
        if (next === current) { return false; }
        config[key] = next;
        renderConfig();
        saveConfig();
        return true;
    }

    function renderConfig() {
        Object.keys(settingEls).forEach(function (key) {
            var el = settingEls[key];
            var value = config[key];
            el.querySelector(".timer-value").textContent = el.getAttribute("data-format") === "count" ? String(value) : formatClock(value);
            el.setAttribute("aria-label", el.querySelector(".timer-setting-label").textContent + ": " + el.querySelector(".timer-value").textContent + ". Cambiar");
        });
        var cyclesHelp = document.querySelector("[data-cycles-help]");
        if (cyclesHelp) { cyclesHelp.textContent = "Un ciclo son " + config.rounds + (config.rounds === 1 ? " ronda" : " rondas"); }
        // El descanso entre ciclos solo cuenta con más de un ciclo.
        settingEls.cycleRest.classList.toggle("is-muted", config.cycles <= 1);

        Array.prototype.forEach.call(document.querySelectorAll(".timer-preset"), function (btn) {
            var match = KEYS.every(function (key) {
                return presetValue(btn, key) === config[key];
            });
            btn.classList.toggle("is-active", match);
        });

        totalEl.textContent = formatClock(totalSeconds(config));
        var rows = [
            ["Preparación", config.prep > 0 ? formatClock(config.prep) : "Sin preparación"],
            ["Trabajo", config.rounds + " × " + formatClock(config.work)],
            ["Descanso", config.rest > 0 && config.rounds > 1 ? (config.rounds - 1) * config.cycles + " × " + formatClock(config.rest) : "Sin descanso"]
        ];
        if (config.cycles > 1) {
            rows[1][1] = config.cycles + " ciclos × " + rows[1][1];
            rows.push(["Entre ciclos", config.cycleRest > 0 ? (config.cycles - 1) + " × " + formatClock(config.cycleRest) : "Sin descanso"]);
        }
        if (config.cooldown > 0) { rows.push(["Enfriamiento", formatClock(config.cooldown)]); }
        summaryEl.innerHTML = rows.map(function (row) {
            return '<li class="summary-row"><span>' + row[0] + "</span><strong>" + row[1] + "</strong></li>";
        }).join("");
    }

    function totalSeconds(c) {
        var cycle = c.work * c.rounds + c.rest * Math.max(0, c.rounds - 1);
        return c.prep + cycle * c.cycles + c.cycleRest * Math.max(0, c.cycles - 1) + c.cooldown;
    }

    // Los presets no traen ciclos ni enfriamiento: valen lo de por defecto.
    function presetValue(btn, key) {
        var raw = btn.getAttribute("data-" + key.replace(/[A-Z]/g, function (m) { return "-" + m.toLowerCase(); }));
        return raw === null ? DEFAULTS[key] : parseInt(raw, 10);
    }

    // Mantener pulsado para repetir.
    Array.prototype.forEach.call(document.querySelectorAll(".timer-step"), function (btn) {
        var key = btn.closest(".timer-setting").getAttribute("data-setting");
        var dir = parseInt(btn.getAttribute("data-dir"), 10);
        var holdTimer = null;
        var repeatTimer = null;

        function stopRepeat() {
            window.clearTimeout(holdTimer);
            window.clearInterval(repeatTimer);
            holdTimer = repeatTimer = null;
        }

        btn.addEventListener("pointerdown", function (e) {
            if (e.button !== undefined && e.button !== 0) { return; }
            changeSetting(key, dir);
            stopRepeat();
            holdTimer = window.setTimeout(function () {
                repeatTimer = window.setInterval(function () {
                    if (!changeSetting(key, dir)) { stopRepeat(); }
                }, 90);
            }, 420);
        });
        ["pointerup", "pointerleave", "pointercancel"].forEach(function (name) { btn.addEventListener(name, stopRepeat); });
        btn.addEventListener("contextmenu", function (e) { e.preventDefault(); });

        // Con ratón/táctil el cambio ya se hizo en pointerdown; un "click" de teclado
        // (Enter/Espacio) llega con detail = 0 y es el único que se procesa aquí.
        btn.addEventListener("click", function (e) {
            e.preventDefault();
            if (e.detail === 0) { changeSetting(key, dir); }
        });
    });

    Array.prototype.forEach.call(document.querySelectorAll(".timer-preset"), function (btn) {
        btn.addEventListener("click", function () {
            KEYS.forEach(function (key) {
                config[key] = clamp(key, presetValue(btn, key));
            });
            renderConfig();
            saveConfig();
        });
    });

    // ------------------------------------------------------------ Selector de ruedas (0.73.0)
    // Al tocar un ajuste se abre una hoja con ruedas que se deslizan (minutos y segundos, o un número).
    // Cada rueda es una lista con scroll-snap; el valor es el elemento centrado. Con teclado: flechas.

    var WHEEL_ITEM = 44;
    var pickDialog = document.querySelector("[data-timer-pick-dialog]");
    var wheelsEl = pickDialog ? pickDialog.querySelector("[data-timer-pick-wheels]") : null;
    var pickKey = null;
    var wheels = [];

    function range(from, to) {
        var list = [];
        for (var v = from; v <= to; v++) { list.push(v); }
        return list;
    }

    function friendly(sec) {
        if (sec >= 60 && sec % 60 === 0) { return (sec / 60) + " min"; }
        return sec < 60 ? sec + " s" : formatClock(sec);
    }

    function createWheel(values, selected, unit, format, label) {
        var col = document.createElement("div");
        col.className = "timer-wheel-col";
        var wheel = document.createElement("div");
        wheel.className = "timer-wheel";
        wheel.tabIndex = 0;
        wheel.setAttribute("role", "spinbutton");
        wheel.setAttribute("aria-label", label);
        wheel.setAttribute("aria-valuemin", String(values[0]));
        wheel.setAttribute("aria-valuemax", String(values[values.length - 1]));
        var list = document.createElement("div");
        list.className = "timer-wheel-list";
        values.forEach(function (v, i) {
            var item = document.createElement("div");
            item.className = "timer-wheel-item";
            item.textContent = format(v);
            item.addEventListener("click", function () { state.go(i, true); });
            list.appendChild(item);
        });
        wheel.appendChild(list);
        col.appendChild(wheel);
        if (unit) {
            var u = document.createElement("span");
            u.className = "timer-wheel-unit";
            u.textContent = unit;
            col.appendChild(u);
        }

        var state = {
            el: wheel,
            index: Math.max(0, values.indexOf(selected)),
            value: function () { return values[state.index]; },
            mark: function () {
                Array.prototype.forEach.call(list.children, function (item, i) { item.classList.toggle("is-selected", i === state.index); });
                wheel.setAttribute("aria-valuenow", String(values[state.index]));
                wheel.setAttribute("aria-valuetext", format(values[state.index]) + (unit ? " " + unit : ""));
            },
            go: function (i, smooth) {
                state.index = Math.max(0, Math.min(values.length - 1, i));
                state.mark();
                if (wheel.scrollTo) { wheel.scrollTo({ top: state.index * WHEEL_ITEM, behavior: smooth ? "smooth" : "auto" }); }
                else { wheel.scrollTop = state.index * WHEEL_ITEM; }
                updatePickHint();
            }
        };

        var settle = null;
        wheel.addEventListener("scroll", function () {
            var i = Math.round(wheel.scrollTop / WHEEL_ITEM);
            if (i !== state.index && i >= 0 && i < values.length) { state.index = i; state.mark(); updatePickHint(); }
            window.clearTimeout(settle);
            settle = window.setTimeout(function () { state.go(state.index, true); }, 140);
        }, { passive: true });
        wheel.addEventListener("keydown", function (e) {
            var delta = { ArrowUp: -1, ArrowDown: 1, PageUp: -5, PageDown: 5 }[e.key];
            if (e.key === "Home") { delta = -values.length; }
            if (e.key === "End") { delta = values.length; }
            if (delta === undefined) { return; }
            e.preventDefault();
            e.stopPropagation();
            state.go(state.index + delta, true);
        });

        wheelsEl.appendChild(col);
        wheels.push(state);
        return state;
    }

    function pickedValue() {
        if (!pickKey) { return 0; }
        if (settingEls[pickKey].getAttribute("data-format") === "count") { return wheels[0].value(); }
        return wheels[0].value() * 60 + wheels[1].value();
    }

    function updatePickHint() {
        if (!pickKey || wheels.length === 0) { return; }
        var l = limits(pickKey);
        var isCount = settingEls[pickKey].getAttribute("data-format") === "count";
        var raw = pickedValue();
        var text = isCount ? "Entre " + l.min + " y " + l.max + "." : "Entre " + friendly(l.min) + " y " + friendly(l.max) + ".";
        if (!isCount && raw !== clamp(pickKey, raw)) { text += " Se guardará " + formatClock(clamp(pickKey, raw)) + "."; }
        pickDialog.querySelector("[data-timer-pick-hint]").textContent = text;
    }

    function openPicker(key) {
        if (!pickDialog || typeof pickDialog.showModal !== "function") { return; }
        pickKey = key;
        var el = settingEls[key];
        var l = limits(key);
        var value = config[key];
        var label = el.querySelector(".timer-setting-label").textContent;
        pickDialog.querySelector("[data-timer-pick-title]").textContent = label;
        pickDialog.setAttribute("data-color", el.className.replace(/.*\b(is-[a-z-]+)\b.*/, "$1"));
        pickDialog.style.setProperty("--setting-color", window.getComputedStyle(el).getPropertyValue("--setting-color"));
        wheelsEl.innerHTML = "";
        wheels = [];
        if (el.getAttribute("data-format") === "count") {
            createWheel(range(l.min, l.max), value, key === "rounds" ? "rondas" : "ciclos", String, label);
        } else {
            createWheel(range(0, Math.floor(l.max / 60)), Math.floor(value / 60), "min", pad, "Minutos");
            createWheel(range(0, 59), value % 60, "s", pad, "Segundos");
        }
        pickDialog.showModal();
        wheels.forEach(function (w) { w.go(w.index, false); });
        wheels[0].el.focus();
    }

    function applyPicker() {
        if (!pickKey) { return; }
        var value = pickedValue();
        if (isFinite(value)) {
            config[pickKey] = clamp(pickKey, value);
            renderConfig();
            saveConfig();
        }
        pickDialog.close();
    }

    if (pickDialog) {
        Array.prototype.forEach.call(document.querySelectorAll(".timer-row"), function (row) {
            row.addEventListener("click", function () { openPicker(row.getAttribute("data-setting")); });
        });
        pickDialog.querySelector("[data-timer-pick-ok]").addEventListener("click", applyPicker);
        pickDialog.querySelector("[data-timer-pick-cancel]").addEventListener("click", function () { pickDialog.close(); });
        pickDialog.addEventListener("click", function (e) { if (e.target === pickDialog) { pickDialog.close(); } });
        pickDialog.addEventListener("close", function () {
            var key = pickKey;
            pickKey = null;
            if (key) { settingEls[key].focus(); }
        });
    }

    // ------------------------------------------------------------ Audio, vibración y pantalla

    var audioContext = null;
    var wakeLock = null;

    function initAudio() {
        try {
            if (!audioContext) {
                var Ctx = window.AudioContext || window.webkitAudioContext;
                if (Ctx) { audioContext = new Ctx(); }
            }
            if (audioContext && audioContext.state === "suspended") { audioContext.resume(); }
        } catch (ignore) { /* el audio es opcional */ }
    }

    function beep(frequency, duration, volume, delay) {
        if (!audioContext) { return; }
        try {
            var oscillator = audioContext.createOscillator();
            var gain = audioContext.createGain();
            var start = audioContext.currentTime + (delay || 0) / 1000;
            oscillator.type = "sine";
            oscillator.frequency.value = frequency;
            gain.gain.setValueAtTime(volume || 0.08, start);
            gain.gain.exponentialRampToValueAtTime(0.0001, start + duration / 1000);
            oscillator.connect(gain);
            gain.connect(audioContext.destination);
            oscillator.start(start);
            oscillator.stop(start + duration / 1000 + 0.02);
        } catch (ignore) { /* sin audio */ }
    }

    function vibrate(pattern) {
        if (navigator.vibrate) {
            try { navigator.vibrate(pattern); } catch (ignore) { /* opcional */ }
        }
    }

    function requestWakeLock() {
        if (!("wakeLock" in navigator) || wakeLock) { return; }
        try {
            navigator.wakeLock.request("screen").then(function (lock) {
                wakeLock = lock;
                lock.addEventListener("release", function () { wakeLock = null; });
            }).catch(function () { });
        } catch (ignore) { /* opcional */ }
    }

    function releaseWakeLock() {
        if (wakeLock) {
            try { wakeLock.release(); } catch (ignore) { /* opcional */ }
            wakeLock = null;
        }
    }

    // ------------------------------------------------------------ Ejecución

    var phases = [];
    var phaseIndex = 0;
    var phaseEndAt = 0;        // marca temporal (ms) en que termina la fase actual
    var pausedRemainingMs = 0; // tiempo restante de la fase al pausar
    var paused = false;
    var finished = false;
    var running = false;
    var tickId = null;
    var frameId = null;        // requestAnimationFrame que redibuja los anillos con suavidad
    var lastWholeSecond = null;
    var totalMs = 0;
    var run = null;            // copia de la configuración usada en esta ejecución

    var PHASE_INFO = {
        prep: { label: "Preparación", css: "is-prep" },
        work: { label: "Trabajo", css: "is-work" },
        rest: { label: "Descanso", css: "is-rest" },
        cycleRest: { label: "Entre ciclos", css: "is-rest" },
        cooldown: { label: "Enfriamiento", css: "is-cool" }
    };

    function buildPhases(c) {
        var list = [];
        if (c.prep > 0) { list.push({ type: "prep", seconds: c.prep, round: 0 }); }
        for (var cycle = 1; cycle <= c.cycles; cycle++) {
            for (var round = 1; round <= c.rounds; round++) {
                list.push({ type: "work", seconds: c.work, round: round, cycle: cycle });
                if (round < c.rounds && c.rest > 0) { list.push({ type: "rest", seconds: c.rest, round: round, cycle: cycle }); }
            }
            if (cycle < c.cycles && c.cycleRest > 0) { list.push({ type: "cycleRest", seconds: c.cycleRest, round: c.rounds, cycle: cycle }); }
        }
        if (c.cooldown > 0) { list.push({ type: "cooldown", seconds: c.cooldown, round: c.rounds, cycle: c.cycles }); }
        return list;
    }

    function speak(text) {
        if (window.bstVoice) { window.bstVoice.say(text); }
    }

    function start() {
        initAudio();
        if (window.bstVoice) { window.bstVoice.prime(); }
        run = {};
        KEYS.forEach(function (key) { run[key] = config[key]; });
        phases = buildPhases(run);
        totalMs = totalSeconds(run) * 1000;
        phaseIndex = 0;
        paused = false;
        finished = false;
        running = true;
        player.hidden = false;
        player.setAttribute("aria-hidden", "false");
        document.body.style.overflow = "hidden";
        document.body.classList.add("player-open");
        mainEl.classList.remove("is-done");
        pauseBtn.classList.remove("is-hidden");
        skipBtn.classList.remove("is-hidden");
        stopBtn.classList.remove("is-hidden");
        restartBtn.classList.add("is-hidden");
        pauseBtn.textContent = "Pausar";
        requestWakeLock();
        renderDots();
        enterPhase(Date.now());
        window.clearInterval(tickId);
        tickId = window.setInterval(tick, 100);
        startFrames();
    }

    // El intervalo de 100 ms lleva la lógica (fases, avisos); los anillos se redibujan en cada
    // fotograma para que avancen de forma continua y no a saltos.
    function startFrames() {
        if (frameId !== null || !window.requestAnimationFrame) { return; }
        var frame = function () {
            if (!running || finished) { frameId = null; return; }
            if (!paused && Date.now() < phaseEndAt) { render(Date.now()); }
            frameId = window.requestAnimationFrame(frame);
        };
        frameId = window.requestAnimationFrame(frame);
    }

    // Anillo SVG con pathLength=100: el porcentaje recorrido es 100 - dashoffset.
    function setRing(ring, percent) {
        var pct = Math.max(0, Math.min(100, percent));
        ring.style.strokeDashoffset = (100 - pct).toFixed(3);
    }

    function setTimerText(text) {
        timerEl.textContent = text;
        timerEl.classList.toggle("is-long", text.length > 5);
    }

    function enterPhase(startAt) {
        var phase = phases[phaseIndex];
        phaseEndAt = startAt + phase.seconds * 1000;
        lastWholeSecond = null;

        var info = PHASE_INFO[phase.type];
        phaseEl.textContent = info.label;
        phaseEl.className = "wp-phase " + info.css;
        timerEl.className = "wp-timer " + info.css;
        ringPhase.setAttribute("class", "it-ring-phase " + info.css);
        player.setAttribute("data-phase", phase.type);

        var cycleText = run.cycles > 1 ? " · ciclo " + phase.cycle + " de " + run.cycles : "";
        if (phase.type === "prep") {
            roundEl.textContent = run.rounds + (run.rounds === 1 ? " ronda" : " rondas") +
                (run.cycles > 1 ? " × " + run.cycles + " ciclos" : "") + " · prepárate";
            speak("Prepárate.");
        } else if (phase.type === "cycleRest") {
            roundEl.textContent = "Ciclo " + phase.cycle + " de " + run.cycles + " completado";
            speak("Descanso entre ciclos.");
        } else if (phase.type === "cooldown") {
            roundEl.textContent = "Entrenamiento completado · enfría";
            speak("Enfriamiento.");
        } else {
            roundEl.textContent = "Ronda " + phase.round + " de " + run.rounds + cycleText;
            speak(phase.type === "work"
                ? "Trabajo. Ronda " + phase.round + " de " + run.rounds + (run.cycles > 1 ? ", ciclo " + phase.cycle : "") + "."
                : "Descanso.");
        }

        var next = phases[phaseIndex + 1];
        if (!next) {
            nextEl.innerHTML = "Última fase";
        } else {
            nextEl.innerHTML = "Siguiente: <strong>" + PHASE_INFO[next.type].label.toLowerCase() + " · " + formatClock(next.seconds) + "</strong>";
        }

        updateDots();
        render(Date.now());
    }

    function cueForPhase(type) {
        if (type === "work") {
            beep(880, 420, 0.1);
            vibrate([180]);
        } else if (type === "rest" || type === "cycleRest" || type === "cooldown") {
            beep(440, 420, 0.09);
            vibrate([90, 60, 90]);
        }
    }

    function tick() {
        if (!running || paused || finished) { return; }
        var now = Date.now();

        // Si la pestaña estuvo en segundo plano, puede haber pasado más de una fase.
        var changed = false;
        while (now >= phaseEndAt) {
            var endedAt = phaseEndAt;
            if (phaseIndex >= phases.length - 1) {
                finish();
                return;
            }
            phaseIndex++;
            enterPhase(endedAt);
            changed = true;
        }
        if (changed) { cueForPhase(phases[phaseIndex].type); }

        render(now);
    }

    function render(now) {
        var remainingMs = paused ? pausedRemainingMs : Math.max(0, phaseEndAt - now);
        var phase = phases[phaseIndex];
        var whole = Math.ceil(remainingMs / 1000);
        setTimerText(formatClock(whole));

        // Aviso en los 3 últimos segundos de la fase.
        if (!paused && whole !== lastWholeSecond) {
            if (lastWholeSecond !== null && whole > 0 && whole <= 3) { beep(660, 130, 0.07); speak(String(whole)); }
            lastWholeSecond = whole;
        }

        var phaseMs = phase.seconds * 1000;
        setRing(ringPhase, phaseMs > 0 ? (1 - remainingMs / phaseMs) * 100 : 100);

        var doneMs = 0;
        for (var i = 0; i < phaseIndex; i++) { doneMs += phases[i].seconds * 1000; }
        doneMs += phaseMs - remainingMs;
        updateOverall(doneMs);
    }

    function updateOverall(doneMs) {
        var pct = totalMs > 0 ? Math.min(100, doneMs / totalMs * 100) : 100;
        setRing(ringTotal, pct);
        elapsedEl.textContent = formatClock(Math.floor(doneMs / 1000)) + " transcurrido";
        remainingEl.textContent = formatClock(Math.ceil(Math.max(0, totalMs - doneMs) / 1000)) + " restante";
    }

    function renderDots() {
        dotsEl.innerHTML = "";
        dotsEl.hidden = run.rounds > MAX_DOTS;
        if (dotsEl.hidden) { return; }
        for (var i = 1; i <= run.rounds; i++) {
            var dot = document.createElement("span");
            dot.className = "wp-dot";
            dotsEl.appendChild(dot);
        }
    }

    function updateDots() {
        if (dotsEl.hidden) { return; }
        var phase = phases[phaseIndex];
        Array.prototype.forEach.call(dotsEl.children, function (dot, index) {
            var round = index + 1;
            var allDone = phase.type === "cycleRest" || phase.type === "cooldown";
            var done = allDone || round < phase.round || (phase.type === "rest" && round === phase.round);
            dot.classList.toggle("is-done", done);
            dot.classList.toggle("is-current", phase.type === "work" && round === phase.round);
        });
    }

    function togglePause() {
        if (!running || finished) { return; }
        if (paused) {
            paused = false;
            phaseEndAt = Date.now() + pausedRemainingMs;
            pauseBtn.textContent = "Pausar";
            player.classList.remove("is-paused");
            requestWakeLock();
        } else {
            paused = true;
            pausedRemainingMs = Math.max(0, phaseEndAt - Date.now());
            pauseBtn.textContent = "Reanudar";
            player.classList.add("is-paused");
            if (window.bstVoice) { window.bstVoice.cancel(); }
        }
        render(Date.now());
    }

    function skipPhase() {
        if (!running || finished) { return; }
        if (phaseIndex >= phases.length - 1) {
            finish();
            return;
        }
        phaseIndex++;
        enterPhase(Date.now());
        if (paused) { pausedRemainingMs = phases[phaseIndex].seconds * 1000; render(Date.now()); }
        cueForPhase(phases[phaseIndex].type);
    }

    function finish() {
        finished = true;
        paused = false;
        player.classList.remove("is-paused");
        window.clearInterval(tickId);
        tickId = null;
        releaseWakeLock();

        phaseEl.textContent = "Completado";
        phaseEl.className = "wp-phase is-done";
        timerEl.className = "wp-timer";
        setTimerText(formatClock(0));
        ringPhase.setAttribute("class", "it-ring-phase is-done");
        setRing(ringPhase, 100);
        mainEl.classList.add("is-done");
        if (window.bstConfetti) { window.bstConfetti(); }
        roundEl.textContent = run.cycles > 1
            ? run.cycles + " ciclos de " + run.rounds + (run.rounds === 1 ? " ronda" : " rondas") + " completados"
            : run.rounds + (run.rounds === 1 ? " ronda completada" : " rondas completadas");
        nextEl.textContent = "Buen trabajo.";
        Array.prototype.forEach.call(dotsEl.children, function (dot) {
            dot.classList.add("is-done");
            dot.classList.remove("is-current");
        });
        updateOverall(totalMs);

        pauseBtn.classList.add("is-hidden");
        skipBtn.classList.add("is-hidden");
        stopBtn.classList.add("is-hidden");
        restartBtn.classList.remove("is-hidden");

        beep(880, 180, 0.09);
        beep(1100, 180, 0.09, 220);
        beep(1320, 380, 0.1, 440);
        speak("Terminado. ¡Buen trabajo!");
        vibrate([120, 80, 120, 80, 260]);
    }

    function close() {
        if (window.bstVoice) { window.bstVoice.cancel(); }
        running = false;
        finished = false;
        paused = false;
        window.clearInterval(tickId);
        tickId = null;
        releaseWakeLock();
        player.hidden = true;
        player.setAttribute("aria-hidden", "true");
        player.classList.remove("is-paused");
        document.body.style.overflow = "";
        document.body.classList.remove("player-open");
        startBtn.focus();
    }

    function confirmClose() {
        if (running && !finished && !window.confirm("¿Parar el temporizador?")) { return; }
        close();
    }

    startBtn.addEventListener("click", function (e) { e.preventDefault(); start(); });
    pauseBtn.addEventListener("click", togglePause);
    skipBtn.addEventListener("click", skipPhase);
    stopBtn.addEventListener("click", confirmClose);
    closeBtn.addEventListener("click", confirmClose);
    restartBtn.addEventListener("click", start);

    document.addEventListener("keydown", function (e) {
        if (player.hidden) { return; }
        if (e.key === " " || e.key === "Spacebar") {
            e.preventDefault();
            togglePause();
        } else if (e.key === "Escape") {
            e.preventDefault();
            confirmClose();
        }
    });

    // El bloqueo de pantalla se pierde al cambiar de pestaña; se vuelve a pedir al volver.
    document.addEventListener("visibilitychange", function () {
        if (document.visibilityState === "visible" && running && !paused && !finished) {
            requestWakeLock();
            tick();
        }
    });

    // ------------------------------------------------------------ Utilidades

    function formatClock(totalSecondsValue) {
        var s = Math.max(0, Math.round(totalSecondsValue));
        var hours = Math.floor(s / 3600);
        var minutes = Math.floor((s % 3600) / 60);
        var seconds = s % 60;
        if (hours > 0) { return hours + ":" + pad(minutes) + ":" + pad(seconds); }
        return minutes + ":" + pad(seconds);
    }

    function pad(value) {
        return value < 10 ? "0" + value : String(value);
    }

    renderConfig();
})();

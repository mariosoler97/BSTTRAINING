(function () {
    "use strict";

    var workout = window.WORKOUT_DATA;
    var startButton = document.getElementById("startWorkout");
    if (!workout || !startButton) { return; }

    var player = document.getElementById("workoutPlayer");
    var wpClose = document.getElementById("wpClose");
    var wpPause = document.getElementById("wpPause");
    var wpSkip = document.getElementById("wpSkip");
    var wpSkipExercise = document.getElementById("wpSkipExercise");
    var wpSkipBlock = document.getElementById("wpSkipBlock");
    var wpStop = document.getElementById("wpStop");
    var wpDone = document.getElementById("wpDone");
    var wpBlockLabel = document.getElementById("wpBlockLabel");
    var wpProgressLabel = document.getElementById("wpProgressLabel");
    var wpProgressBar = document.getElementById("wpProgressBar");
    var wpPhase = document.getElementById("wpPhase");
    var wpTitle = document.getElementById("wpTitle");
    var wpSubtitle = document.getElementById("wpSubtitle");
    var wpTimer = document.getElementById("wpTimer");
    var wpTimerUnit = document.getElementById("wpTimerUnit");
    var wpRingPhase = document.getElementById("wpRingPhase");
    var wpRingTotal = document.getElementById("wpRingTotal");
    var frameId = null;
    var wpRound = document.getElementById("wpRound");
    var wpDots = document.getElementById("wpDots");
    var wpInstructions = document.getElementById("wpInstructions");
    var wpNext = document.getElementById("wpNext");
    var wpGear = document.getElementById("wpGear");
    var wpGearText = document.getElementById("wpGearText");
    var wpSaveState = document.getElementById("wpSaveState");
    var wpMain = document.getElementById("wpMain");
    var wpMedia = document.getElementById("wpMedia");
    var wpMediaEye = document.getElementById("wpMediaEye");
    var wpYouTube = document.getElementById("wpYouTube");
    var wpSide = document.getElementById("wpSide");
    var wpSideLabel = document.getElementById("wpSideLabel");
    var wpSideImg = document.getElementById("wpSideImg");
    var wpSide3d = document.getElementById("wpSide3d");
    var wpSideText = document.getElementById("wpSideText");
    var wpFeedback = document.getElementById("wpFeedback");
    var wpEffort = document.getElementById("wpEffort");
    var wpNotes = document.getElementById("wpNotes");
    var wpFeedbackSave = document.getElementById("wpFeedbackSave");
    var wpFeedbackState = document.getElementById("wpFeedbackState");
    var savedSessionId = 0;
    var queuedId = null;   // sesión guardada en el dispositivo (sin conexión), pendiente de enviar
    var selectedEffort = 0;

    var steps = buildSteps(workout);
    if (steps.length === 0) { return; }

    var currentIndex = 0;
    var startedAt = null;
    var timerId = null;
    var timerEndAt = 0;
    var timerRemaining = 0;
    var running = false;
    var paused = false;
    var lastDisplayed = -1;
    var totalSetsCompleted = 0;
    var exercisesCompleted = 0;
    var setCounts = {};
    var countedExercises = {};
    var finished = false;
    var stoppedEarly = false;
    var saved = false;
    var saving = false;
    // Modo invitado: el entrenamiento se hace igual, pero no se guarda nada.
    var isGuest = !!workout.guest;
    var audioContext = null;
    // Reanudar (0.137): la última sesión del día, cerrada sin hacerlo todo. resumed = se está siguiendo esa sesión.
    var resumeInfo = isGuest ? null : (workout.resume || null);
    var resumed = null;
    var lastWork = null; // última serie hecha, para proponer por dónde seguir
    var STOP_KEY = "bst_stop_point";

    // Segundos de la sesión; al reanudar se suman los de antes.
    function elapsedSeconds() {
        var now = startedAt ? Math.max(1, Math.round((Date.now() - startedAt.getTime()) / 1000)) : 0;
        return now + (resumed ? resumed.durationSeconds : 0);
    }

    // Avisos por voz (Scripts/voice-coach.js); si no está cargado, no se habla.
    function speak(text) {
        if (window.bstVoice) { window.bstVoice.say(text); }
    }

    // Cuenta atrás «3, 2, 1»: solo si no se está diciendo nada (nunca tapa un anuncio).
    function speakLow(text) {
        if (window.bstVoice) { window.bstVoice.say(text, { low: true }); }
    }

    function stopSpeaking() {
        if (window.bstVoice) { window.bstVoice.cancel(); }
    }

    // Series de un bloque entrelazadas (0.85.0): si tiene varios ejercicios se hace una serie de cada uno
    // por turnos (flexiones 1, saltos 1, banca 1, flexiones 2…). Un ejercicio con menos series sale de
    // la rueda cuando las termina. Con un solo ejercicio es lo de siempre.
    function buildSteps(data) {
        var workSteps = [];
        var blocks = data.blocks || [];
        for (var b = 0; b < blocks.length; b += 1) {
            var block = blocks[b];
            var exercises = block.exercises || [];
            var maxSets = 0;
            for (var e = 0; e < exercises.length; e += 1) {
                maxSets = Math.max(maxSets, Math.max(1, parseInt(exercises[e].sets, 10) || 1));
            }
            for (var s = 1; s <= maxSets; s += 1) {
                for (var x = 0; x < exercises.length; x += 1) {
                    var exercise = exercises[x];
                    var sets = Math.max(1, parseInt(exercise.sets, 10) || 1);
                    if (s > sets) { continue; }
                    workSteps.push({
                        kind: "work",
                        block: block,
                        exercise: exercise,
                        blockIndex: b,
                        exerciseIndex: x,
                        exerciseKey: b + ":" + x,
                        set: s,
                        sets: sets
                    });
                }
            }
        }
        return startRest(data, workSteps).concat(withRests(workSteps));
    }

    // Tiempo antes del primer bloque (0.154: data.startRestSeconds; sin él, p. ej. en modo invitado, se empieza ya).
    // Es un descanso sin serie anterior (previous: null): se ve y se dice como el de antes de un bloque.
    function startRest(data, workSteps) {
        var seconds = Math.min(600, Math.max(0, parseInt(data.startRestSeconds, 10) || 0));
        if (!seconds || !workSteps.length) { return []; }
        return [{ kind: "rest", seconds: seconds, block: workSteps[0].block, previous: null, next: workSteps[0] }];
    }

    // Descanso después de cada serie (el del ejercicio que se acaba de hacer), salvo tras la última. Al
    // cambiar de bloque, el descanso entre bloques (0.97: block.restAfterSeconds, 2 min si no viene).
    function blockRest(block) {
        var value = parseInt(block && block.restAfterSeconds, 10);
        if (isNaN(value)) { value = 120; }
        return Math.min(600, Math.max(0, value));
    }

    function withRests(workSteps) {
        var result = [];
        for (var i = 0; i < workSteps.length; i += 1) {
            result.push(workSteps[i]);
            if (i < workSteps.length - 1) {
                var changesBlock = workSteps[i + 1].blockIndex !== workSteps[i].blockIndex;
                // Entre series, nunca más de 1 minuto (WorkoutGenerator.MaxRestSeconds).
                var restSeconds = changesBlock
                    ? blockRest(workSteps[i].block)
                    : Math.min(60, Math.max(0, parseInt(workSteps[i].exercise.restSeconds, 10) || 0));
                if (restSeconds > 0) {
                    result.push({
                        kind: "rest",
                        seconds: restSeconds,
                        block: workSteps[i].block,
                        previous: workSteps[i],
                        next: workSteps[i + 1]
                    });
                }
            }
        }
        return result;
    }

    // Tiempo límite por serie (0.173, capSeconds): cuenta atrás para llegar a las repeticiones. Si se marca antes
    // («Ya las tengo»), se descansa lo que quede; si se acaba, sigue solo. Por turnos, cada uno tiene su tiempo.
    var capTurn = 1;

    function capOf(step) {
        if (!step || step.kind !== "work" || step.exercise.metric === "time") { return 0; }
        return Math.min(300, Math.max(0, parseInt(step.exercise.capSeconds, 10) || 0));
    }

    function hasClock(step) {
        return !!step && (step.kind === "rest" || step.exercise.metric === "time" || capOf(step) > 0);
    }

    function capRound(step) {
        return step.exercise.pair === "turns" ? (capTurn === 1 ? " · primero uno" : " · ahora el otro") : "";
    }

    // Fin de la serie con límite: left = segundos que han sobrado.
    function finishCapped(step, left) {
        if (step.exercise.pair === "turns" && capTurn === 1) {
            capTurn = 2;
            wpRound.textContent = roundText(step) + capRound(step);
            speak(workSpeech(step));
            player.classList.remove("is-paused");
            wpPause.textContent = "Pausar";
            startTimer(capOf(step));
            return;
        }
        var next = steps[currentIndex + 1];
        if (left >= 3 && next && next.kind === "work") { // antes de otro bloque ya hay su propio descanso
            steps.splice(currentIndex + 1, 0, { kind: "rest", seconds: left, block: step.block, previous: step, next: next, isLeftover: true });
        }
        advance(true);
    }

    function roundText(step) {
        var isBoxing = String(step.block.type || "").toLowerCase().indexOf("boxeo") >= 0;
        return (isBoxing ? "Ronda " : "Serie ") + step.set + " de " + step.sets;
    }

    // Material que necesita un bloque: el de sus ejercicios, sin repetir ("Peso corporal" no cuenta).
    function blockGear(block) {
        if (block && Array.isArray(block.gear)) { return block.gear; } // puede estar elegido a mano (0.139)
        var names = [];
        (block && block.exercises || []).forEach(function (exercise) {
            String(exercise.equipment || "").split(/[·,]/).forEach(function (part) {
                var name = part.trim();
                if (name && name.toLowerCase() !== "peso corporal" && names.indexOf(name) < 0) { names.push(name); }
            });
        });
        return names;
    }

    function gearSentence(names) {
        if (!names.length) { return "Sin material."; }
        var list = names.length === 1 ? names[0] : names.slice(0, -1).join(", ") + " y " + names[names.length - 1];
        return "Material: " + list.toLowerCase() + ".";
    }

    function showGear(block, label) {
        if (!wpGear) { return; }
        var names = blockGear(block);
        wpGearText.textContent = names.length ? (label ? label + " " : "") + names.join(" · ") : "Sin material";
        wpGear.classList.toggle("is-empty", !names.length);
        wpGear.hidden = false;
        showGearSide(block);
    }

    // Último bloque cuyo material ya se ha dicho (en el descanso de antes o al empezarlo).
    var gearAnnouncedBlock = -1;

    // En pareja (0.151): «Synchro» o «I go, you go», debajo del nombre del ejercicio.
    var wpPair = document.getElementById("wpPair");

    // Con manoplas (0.157), en las rondas pares pega el otro.
    function showPair(exercise, set) {
        if (!wpPair) { return; }
        var mode = exercise ? exercise.pair : "";
        wpPair.hidden = !mode;
        wpMain.classList.toggle("has-pair", !!mode);
        wpPair.classList.toggle("is-turns", mode === "turns");
        wpPair.textContent = mode ? exercise.pairText + (mode === "mitts" ? (set % 2 ? " · empieza uno" : " · ahora pega el otro") : "") : "";
    }

    // Material con su icono, uno por línea (0.151). gearIcons lo manda el servidor (SVG propios).
    function gearItems(names) {
        return names.length
            ? names.map(function (name) { return { name: name, icon: (workout.gearIcons || {})[name] || "" }; })
            : [{ name: "Sin material" }];
    }

    // En modo proyector, el material del bloque va arriba a la izquierda (el CSS lo oculta en el resto).
    var wpGearSide = document.getElementById("wpGearSide");

    function showGearSide(block) {
        if (!wpGearSide) { return; }
        var names = block ? blockGear(block) : [];
        fillList(document.getElementById("wpGearSideList"), gearItems(names));
        wpGearSide.classList.toggle("is-empty", !names.length);
        wpGearSide.hidden = !block;
    }

    function hideGear() {
        if (wpGear) { wpGear.hidden = true; }
        showGearSide(null);
    }

    // ------------------------------------------------ Avance del bloque siguiente (0.98)
    // En el descanso entre bloques: material a la izquierda del anillo y ejercicios a la derecha.
    var wpPrevGear = document.getElementById("wpPrevGear");
    var wpPrevGearList = document.getElementById("wpPrevGearList");
    var wpPrevEx = document.getElementById("wpPrevEx");
    var wpPrevExLabel = document.getElementById("wpPrevExLabel");
    var wpPrevExList = document.getElementById("wpPrevExList");

    function fillList(list, items) {
        list.innerHTML = "";
        items.forEach(function (item) {
            var li = document.createElement("li");
            if (item.icon) {
                li.className = "has-icon";
                li.innerHTML = item.icon;
            }
            var name = document.createElement("span");
            name.className = "wp-preview-name";
            name.textContent = item.name;
            li.appendChild(name);
            if (item.detail) {
                var detail = document.createElement("span");
                detail.className = "wp-preview-detail";
                detail.textContent = item.detail;
                li.appendChild(detail);
            }
            list.appendChild(li);
        });
    }

    function shortAmount(exercise) {
        var sets = Math.max(1, parseInt(exercise.sets, 10) || 1);
        var amount = exercise.metric === "time"
            ? amountText(exercise)
            : Math.max(1, parseInt(exercise.reps, 10) || 10) + " reps" + capText(exercise);
        return (sets > 1 ? sets + " × " + amount : amount) + (exercise.pair ? " · " + exercise.pairText : "");
    }

    function showPreview(block) {
        if (!wpPrevGear || !wpPrevEx) { return; }
        var gear = blockGear(block);
        fillList(wpPrevGearList, gearItems(gear));
        showGearSide(block);
        wpPrevGear.classList.toggle("is-empty", !gear.length);
        wpPrevExLabel.textContent = "Ejercicios";
        fillList(wpPrevExList, (block.exercises || []).map(function (e) { return { name: e.name, detail: shortAmount(e) }; }));
        wpPrevGear.hidden = false;
        wpPrevEx.hidden = false;
        wpMain.classList.add("has-preview");
    }

    // Mensaje de la pausa de antes de un bloque (0.179: «Ponerse las vendas»…), o "".
    function prepMessage(block) {
        return String(block && block.prepMessage || "").trim();
    }

    function hidePreview() {
        if (wpPrevGear) { wpPrevGear.hidden = true; }
        if (wpPrevEx) { wpPrevEx.hidden = true; }
        wpMain.classList.remove("has-preview", "has-message");
    }

    function listSentence(names) {
        if (names.length <= 1) { return names.join(""); }
        return names.slice(0, -1).join(", ") + " y " + names[names.length - 1];
    }

    // Antes de un bloque nuevo: el descanso entre bloques o, si no lo hay, el primer paso del bloque.
    function isBlockChangeRest(step) {
        return step && step.kind === "rest" && step.next && (!step.previous || step.next.blockIndex !== step.previous.blockIndex);
    }

    function initAudio() {
        try {
            if (!audioContext) {
                var Ctx = window.AudioContext || window.webkitAudioContext;
                if (Ctx) { audioContext = new Ctx(); }
            }
            if (audioContext && audioContext.state === "suspended") { audioContext.resume(); }
        } catch (ignore) { /* el audio es opcional */ }
    }

    function beep(frequency, duration, volume) {
        if (!audioContext) { return; }
        try {
            var oscillator = audioContext.createOscillator();
            var gain = audioContext.createGain();
            oscillator.type = "sine";
            oscillator.frequency.value = frequency;
            gain.gain.value = volume || 0.06;
            oscillator.connect(gain);
            gain.connect(audioContext.destination);
            var now = audioContext.currentTime;
            gain.gain.setValueAtTime(gain.gain.value, now);
            gain.gain.exponentialRampToValueAtTime(0.0001, now + duration / 1000);
            oscillator.start(now);
            oscillator.stop(now + duration / 1000 + 0.02);
        } catch (ignore) { /* sin audio */ }
    }

    function vibrate(pattern) {
        if (navigator.vibrate) {
            try { navigator.vibrate(pattern); } catch (ignore) { /* opcional */ }
        }
    }

    // Pantalla encendida durante la sesión; bstKeepAwake (app.js, 0.76.0) la vuelve a pedir al volver
    // a la página. Antes se perdía para siempre al salir y volver.
    function requestWakeLock() {
        if (window.bstKeepAwake) { window.bstKeepAwake.acquire("workout-player"); }
    }

    function releaseWakeLock() {
        if (window.bstKeepAwake) { window.bstKeepAwake.release("workout-player"); }
    }

    // ---- Anillo de progreso (como el del temporizador) ----
    function setRing(ring, percent) {
        if (!ring) { return; }
        var pct = Math.max(0, Math.min(100, percent));
        ring.style.strokeDashoffset = (100 - pct).toFixed(3);
        // Con el extremo redondeado, un anillo a 0 % dibujaría un punto: se oculta mientras está vacío.
        ring.style.visibility = pct < 0.2 ? "hidden" : "";
    }

    function setRingKind(kind) {
        if (wpRingPhase) { wpRingPhase.setAttribute("class", "it-ring-phase" + (kind ? " is-" + kind : "")); }
    }

    // Parte hecha (0-1) del paso actual: por tiempo, lo transcurrido; por repeticiones, las series hechas del ejercicio.
    function stepFraction(now) {
        var step = steps[currentIndex];
        if (!step) { return 1; }
        if (hasClock(step)) {
            var total = step.kind === "rest" ? step.seconds : capOf(step) || Math.max(1, parseInt(step.exercise.seconds, 10) || 30);
            var remaining = running ? Math.max(0, (timerEndAt - now) / 1000) : (paused ? timerRemaining : total);
            return Math.max(0, Math.min(1, 1 - remaining / total));
        }
        return Math.min(1, (setCounts[step.exerciseKey] || 0) / Math.max(1, step.sets));
    }

    function updateRings(now) {
        wpTimer.classList.toggle("is-long", wpTimer.textContent.length > 5);
        if (finished) {
            setRing(wpRingPhase, 100);
            setRing(wpRingTotal, 100);
            return;
        }
        var step = steps[currentIndex];
        var fraction = stepFraction(now || Date.now());
        setRing(wpRingPhase, fraction * 100);
        // El paso de repeticiones cuenta como hecho al marcarlo, no a medias.
        var partial = hasClock(step) ? fraction : 0;
        setRing(wpRingTotal, ((currentIndex + partial) / steps.length) * 100);
    }

    function startFrames() {
        if (frameId !== null || !window.requestAnimationFrame) { return; }
        var frame = function () {
            if (player.hidden) { frameId = null; return; }
            updateRings(Date.now());
            frameId = window.requestAnimationFrame(frame);
        };
        frameId = window.requestAnimationFrame(frame);
    }

    function stopFrames() {
        if (frameId !== null && window.cancelAnimationFrame) { window.cancelAnimationFrame(frameId); }
        frameId = null;
    }

    function clearTimer() {
        if (timerId) {
            window.clearInterval(timerId);
            timerId = null;
        }
    }

    function shortTime(s) {
        if (s < 60) { return s + " s"; }
        return s % 60 === 0 ? (s / 60) + " min" : formatTime(s) + " min";
    }

    // « en 1 min» si va con tiempo límite.
    function capText(exercise) {
        var cap = exercise.metric === "time" ? 0 : parseInt(exercise.capSeconds, 10) || 0;
        return cap > 0 ? " en " + shortTime(cap) : "";
    }

    // Cuánto es un ejercicio: «10 repeticiones», «10 repeticiones en 1 min», «45 s», «2 min»… (para el «Siguiente»).
    function amountText(exercise) {
        if (exercise.metric === "time") { return shortTime(Math.max(1, parseInt(exercise.seconds, 10) || 30)); }
        var reps = Math.max(1, parseInt(exercise.reps, 10) || 10);
        return reps + (reps === 1 ? " repetición" : " repeticiones") + capText(exercise);
    }

    // La voz no dice repeticiones, segundos ni lo que dura el descanso (0.147), ni la serie o la ronda
    // (0.150.1): eso se lee en la pantalla.
    function workSpeech(step) {
        return step.exercise.name + ".";
    }

    function restSpeechOf(step) {
        var next = step.next;
        if (isBlockChangeRest(step)) {
            var names = (next.block.exercises || []).map(function (e) { return e.name; });
            var message = prepMessage(next.block);
            if (message && !/[.!?…]$/.test(message)) { message += "."; }
            return (step.previous ? "Descanso. " : "Prepárate. ") + (message ? message + " " : "") + (step.previous ? "Siguiente bloque: " : "") + (next.block.title || "") + ". " +
                gearSentence(blockGear(next.block)) + (names.length ? " Ejercicios: " + listSentence(names) + "." : "");
        }
        return "Descanso." + (next ? " Siguiente: " + next.exercise.name + "." : "");
    }

    // Todo lo que se dirá en la sesión, para tener los audios listos (voice-coach.js).
    function preloadVoice() {
        if (!window.bstVoice || !window.bstVoice.preload) { return; }
        var texts = ["3", "2", "1", "Entrenamiento detenido.", "Entrenamiento completado. ¡Buen trabajo!"];
        steps.forEach(function (step, i) {
            texts.push(step.kind === "rest" ? restSpeechOf(step) : workSpeech(step));
            var next = steps[i + 1];
            if (capOf(step) && next && next.kind === "work") { texts.push(restSpeechOf({ kind: "rest", previous: step, next: next })); }
        });
        (workout.blocks || []).forEach(function (block) { texts.push((block.title || "") + ". " + gearSentence(blockGear(block))); });
        window.bstVoice.preload(texts);
    }

    function nextHtml(next) {
        var isBoxing = String(next.block.type || "").toLowerCase().indexOf("boxeo") >= 0;
        return "Siguiente: <strong>" + escapeHtml(next.exercise.name) + "</strong> · <strong class=\"wp-next-amount\">" +
            escapeHtml(amountText(next.exercise)) + "</strong> · " + (isBoxing ? "ronda " : "serie ") + next.set + " de " + next.sets +
            (next.exercise.pair ? " · <strong>" + escapeHtml(next.exercise.pairText) + "</strong>" : "");
    }

    function formatTime(totalSeconds) {
        var seconds = Math.max(0, Math.floor(totalSeconds));
        var hours = Math.floor(seconds / 3600);
        var minutes = Math.floor((seconds % 3600) / 60);
        var secs = seconds % 60;
        if (hours > 0) {
            return hours + ":" + pad(minutes) + ":" + pad(secs);
        }
        return pad(minutes) + ":" + pad(secs);
    }

    function pad(value) {
        return value < 10 ? "0" + value : String(value);
    }

    function findNextWork(fromIndex) {
        for (var i = fromIndex + 1; i < steps.length; i += 1) {
            if (steps[i].kind === "work") { return steps[i]; }
        }
        return null;
    }

    function findNextBlockStart(blockIndex) {
        for (var i = currentIndex + 1; i < steps.length; i += 1) {
            var candidate = steps[i];
            if (candidate.kind === "work" && candidate.blockIndex !== blockIndex) { return i; }
        }
        return -1;
    }

    function setProgress() {
        var percent = Math.round((currentIndex / steps.length) * 100);
        if (finished) { percent = 100; }
        wpProgressBar.style.width = percent + "%";
        wpProgressLabel.textContent = percent + "%";
    }

    function setControls(options) {
        wpPause.classList.toggle("is-hidden", !options.pause);
        wpSkip.classList.toggle("is-hidden", !options.skip);
        wpSkipExercise.classList.toggle("is-hidden", !options.skipExercise);
        wpSkipBlock.classList.toggle("is-hidden", !options.skipBlock);
        wpStop.classList.toggle("is-hidden", !options.stop);
        wpDone.classList.toggle("is-hidden", !options.done);
        if (options.skipText) { wpSkip.textContent = options.skipText; }
        if (options.skipBlockText) { wpSkipBlock.textContent = options.skipBlockText; }
        if (options.doneText) { wpDone.textContent = options.doneText; }
        wpDone.disabled = false;
    }

    function renderDots(step, highlightedSet) {
        wpDots.innerHTML = "";
        if (!step) { return; }
        var sets = Math.max(1, step.sets || 1);
        var completed = setCounts[step.exerciseKey] || 0;
        for (var i = 1; i <= sets; i += 1) {
            var dot = document.createElement("span");
            dot.className = "wp-dot";
            if (i <= completed) { dot.className += " is-done"; }
            if (i === highlightedSet) { dot.className += " is-current"; }
            wpDots.appendChild(dot);
        }
    }

    function renderCurrent() {
        clearTimer();
        running = false;
        paused = false;
        capTurn = 1;
        player.classList.remove("is-paused"); // al saltar en pausa
        lastDisplayed = -1;
        var step = steps[currentIndex];

        if (!step) {
            finishWorkout();
            return;
        }

        hidePreview();
        wpPhase.classList.remove("is-rest", "is-done");
        wpTimer.classList.remove("is-rest", "is-reps");
        wpMain.classList.remove("is-done");
        wpSaveState.textContent = "";
        wpSaveState.classList.remove("is-error");
        wpPause.textContent = "Pausar";

        if (step.kind === "rest") {
            setRingKind("rest");
            renderRest(step);
            updateRings();
            return;
        }
        setRingKind(hasClock(step) ? "" : "reps");

        var exercise = step.exercise;
        showPair(exercise, step.set);
        var isTimed = exercise.metric === "time";
        var blockType = String(step.block.type || "").toLowerCase();
        var isBoxing = blockType.indexOf("boxeo") >= 0;
        var isWarmup = blockType.indexOf("calentamiento") >= 0;
        var canSkipBlock = findNextBlockStart(step.blockIndex) >= 0;
        var skipBlockText = isWarmup ? "Saltar calentamiento" : "Saltar bloque";

        wpBlockLabel.textContent = step.block.title || "Entrenamiento";
        wpPhase.textContent = isBoxing ? "Ronda" : (isTimed ? "Trabajo" : "Serie");
        wpTitle.textContent = exercise.name;
        wpSubtitle.textContent = (step.block.title || "") + " · " + (step.set === 1 ? "primera serie" : "serie " + step.set);
        var cap = capOf(step);
        wpRound.textContent = roundText(step) + (cap ? capRound(step) : "");
        wpInstructions.textContent = exercise.instructions || "";
        setMedia(exercise.media, exercise.mediaIsImage, exercise.name, exercise.model);
        setSide(exercise, "Cómo se hace");

        var next = findNextWork(currentIndex);
        wpNext.innerHTML = next ? nextHtml(next) : "Último bloque del entrenamiento.";

        renderDots(step, step.set);
        setProgress();

        // Al empezar un bloque se dice su material, salvo que ya se dijera en el descanso de antes.
        var firstOfBlock = step.exerciseIndex === 0 && step.set === 1;
        var announce = firstOfBlock && gearAnnouncedBlock !== step.blockIndex;
        if (firstOfBlock) { gearAnnouncedBlock = step.blockIndex; }
        showGear(step.block, "Material del bloque:");
        var intro = announce ? (step.block.title ? step.block.title + ". " : "") + gearSentence(blockGear(step.block)) + " " : "";

        updateRings();
        // Lo primero que se oye es el nombre del ejercicio (0.75.0); después, si empieza un bloque, su
        // material.
        speak(workSpeech(step) + (intro ? " " + intro : ""));

        if (isTimed) {
            wpTimerUnit.textContent = "segundos";
            wpTimer.textContent = formatTime(exercise.seconds || 30);
            setControls({
                pause: true,
                skip: true,
                skipText: isBoxing ? "Saltar ronda" : "Saltar serie",
                skipExercise: step.sets > 1,
                skipBlock: canSkipBlock,
                skipBlockText: skipBlockText,
                stop: true,
                done: false
            });
            startTimer(Math.max(1, parseInt(exercise.seconds, 10) || 30));
        } else if (cap) {
            wpTimerUnit.textContent = "objetivo: " + Math.max(1, parseInt(exercise.reps, 10) || 10) + (exercise.pair ? " cada uno" : " reps");
            setControls({
                pause: true,
                skip: true,
                skipText: isBoxing ? "Saltar ronda" : "Saltar serie",
                skipExercise: step.sets > 1,
                skipBlock: canSkipBlock,
                skipBlockText: skipBlockText,
                stop: true,
                done: true,
                doneText: "Ya las tengo"
            });
            startTimer(cap);
        } else {
            wpTimer.classList.add("is-reps");
            wpTimerUnit.textContent = exercise.pair ? "reps cada uno" : "repeticiones";
            wpTimer.textContent = String(Math.max(1, parseInt(exercise.reps, 10) || 10));
            setControls({
                pause: false,
                skip: true,
                skipText: isBoxing ? "Saltar ronda" : "Saltar serie",
                skipExercise: step.sets > 1,
                skipBlock: canSkipBlock,
                skipBlockText: skipBlockText,
                stop: true,
                done: true,
                doneText: exercise.pair === "turns" ? "Completada por los dos" : (isBoxing ? "Ronda completada" : "Serie completada")
            });
        }
    }

    // Enlace a la demostración del ejercicio (solo URLs http/https; el servidor ya las valida).
    // Animación o imagen: botón con el ojo que la abre en el visor (Scripts/media-viewer.js); vídeo: enlace.
    // Búsqueda de Shorts de YouTube del ejercicio (mismo formato que YouTubeShorts.SearchUrl en el servidor).
    function setYouTube(name) {
        if (!wpYouTube) { return; }
        var clean = String(name || "").trim();
        wpYouTube.hidden = !clean;
        wpYouTube.setAttribute("href", clean
            ? "https://www.youtube.com/results?search_query=" + encodeURIComponent(clean + " ejercicio técnica #shorts")
            : "#");
    }

    function setMedia(url, isImage, name, model) {
        setYouTube(name);
        var safe = typeof url === "string" && /^https?:\/\//i.test(url);
        var image = safe && !!isImage && !!wpMediaEye;
        if (wpMediaEye) {
            var model3d = window.bst3d && window.bst3d.usable(model) ? model : ""; // 0.174: antes que el GIF
            wpMediaEye.hidden = !image && !model3d;
            wpMediaEye.setAttribute("data-model", model3d);
            wpMediaEye.setAttribute("data-media", image ? url : "");
            wpMediaEye.setAttribute("data-media-title", name || "");
        }
        if (wpMedia) {
            wpMedia.hidden = !safe || image;
            wpMedia.setAttribute("href", safe && !image ? url : "#");
        }
    }

    // Panel lateral (modo escritorio): la animación 3D del ejercicio (0.174) o su GIF; si no tiene, su descripción.
    // En el descanso muestra el ejercicio que viene. En móvil el CSS lo oculta.
    var sideExercise = null;

    function setSide(exercise, label) {
        if (!wpSide) { return; }
        var url = exercise && typeof exercise.media === "string" && /^https?:\/\//i.test(exercise.media) && exercise.mediaIsImage ? exercise.media : "";
        var text = exercise ? String(exercise.instructions || "").trim() : "";
        var model = exercise && wpSide3d && window.bst3d && document.body.classList.contains("view-desktop") &&
            window.matchMedia("(min-width: 900px)").matches && window.bst3d.usable(exercise.model) ? exercise.model : "";
        sideExercise = exercise;
        if (wpSide3d && window.bst3d && !model) { window.bst3d.hide(wpSide3d); }
        if (!exercise || (!url && !text && !model)) {
            wpSide.hidden = true;
            wpMain.classList.remove("has-side", "side-is-text");
            if (wpSideImg) { wpSideImg.removeAttribute("src"); }
            return;
        }
        wpSideLabel.textContent = label;
        if (model) {
            wpSideImg.hidden = true;
            wpSideImg.removeAttribute("src");
            wpSideText.hidden = true;
            window.bst3d.show(wpSide3d, model, "Animación: " + (exercise.name || "ejercicio"), function () {
                if (sideExercise === exercise) { setSide(exercise, label); } // no se puede ver en 3D: el GIF o el texto
            });
        } else if (url) {
            if (wpSideImg.getAttribute("src") !== url) { wpSideImg.setAttribute("src", url); }
            wpSideImg.alt = "Animación: " + (exercise.name || "ejercicio");
            wpSideImg.hidden = false;
            wpSideText.hidden = true;
        } else {
            wpSideImg.hidden = true;
            wpSideImg.removeAttribute("src");
            wpSideText.textContent = text;
            wpSideText.hidden = false;
        }
        wpSide.hidden = false;
        wpMain.classList.add("has-side");
        wpMain.classList.toggle("side-is-text", !url && !model);
    }

    function renderRest(step) {
        showPair(null);
        setMedia("");
        setSide(step.next ? step.next.exercise : null, step.next ? "Siguiente: " + step.next.exercise.name : "");
        var next = step.next;
        var blockIndex = step.previous ? step.previous.blockIndex : -1;
        var isWarmup = String(step.block.type || "").toLowerCase().indexOf("calentamiento") >= 0;
        var canSkipBlock = blockIndex >= 0 && findNextBlockStart(blockIndex) >= 0;
        wpBlockLabel.textContent = step.block.title || "Entrenamiento";
        wpPhase.textContent = "Descanso";
        wpPhase.classList.add("is-rest");
        wpTimer.classList.add("is-rest");
        wpTitle.textContent = "Recupera";
        wpSubtitle.textContent = "Baja pulsaciones y prepárate para la siguiente serie.";
        wpRound.textContent = step.isLeftover ? "Lo que queda del límite" : "Descanso de " + formatTime(step.seconds);
        wpTimerUnit.textContent = "segundos";
        wpTimer.textContent = formatTime(step.seconds);
        wpInstructions.textContent = "Respira profundo. Mantén el movimiento suave si lo necesitas.";
        wpNext.innerHTML = next ? nextHtml(next) : "Última serie del entrenamiento.";
        if (next) { renderDots(next, next.set); } else { wpDots.innerHTML = ""; }
        setProgress();
        if (isBlockChangeRest(step)) {
            // Descanso antes de un bloque nuevo (0.98): material y ejercicios de ese bloque, en pantalla
            // (material a la izquierda del anillo, ejercicios a la derecha) y por voz.
            wpTitle.textContent = "Prepara el material";
            wpSubtitle.textContent = ""; // lo dice la línea de debajo del anillo
            hideGear();
            setSide(null, "");
            showPreview(next.block);
            var message = prepMessage(next.block);
            if (message) { // 0.179: el mensaje, en grande; el material sigue en su panel
                wpTitle.textContent = message;
                wpSubtitle.textContent = blockGear(next.block).length ? "Y prepara el material." : "";
                wpMain.classList.add("has-message");
            }
            if (!step.previous) {
                wpPhase.textContent = "Preparación";
                wpRound.textContent = "Preparación de " + formatTime(step.seconds);
            }
            wpInstructions.textContent = (step.previous ? "Siguiente bloque: " : "Primer bloque: ") + (next.block.title || "") + ".";
            wpNext.innerHTML = "";
            gearAnnouncedBlock = next.blockIndex;
            speak(restSpeechOf(step));
        } else {
            showGear(step.block, "Material del bloque:");
            speak(restSpeechOf(step));
        }
        setControls({ pause: true, skip: true, skipText: step.previous ? "Saltar descanso" : "Empezar ya", skipExercise: false, skipBlock: canSkipBlock, skipBlockText: isWarmup ? "Saltar calentamiento" : "Saltar bloque", stop: true, done: false });
        startTimer(Math.max(1, step.seconds));
    }

    function startTimer(seconds) {
        clearTimer();
        timerRemaining = Math.max(1, seconds);
        timerEndAt = Date.now() + timerRemaining * 1000;
        running = true;
        paused = false;
        lastDisplayed = -1;
        updateTimer(timerRemaining, true);
        timerId = window.setInterval(tick, 200);
    }

    function tick() {
        if (!running) { return; }
        updateRings(Date.now()); // además del bucle de fotogramas, por si el navegador no los pinta (pestaña oculta)
        var remaining = Math.max(0, Math.ceil((timerEndAt - Date.now()) / 1000));
        if (remaining !== lastDisplayed) {
            if (remaining > 0 && remaining <= 3) {
                beep(880, 80, 0.07);
                speakLow(String(remaining));
            }
            updateTimer(remaining, false);
        }
        if (Date.now() >= timerEndAt) {
            clearTimer();
            running = false;
            beep(1320, 260, 0.09);
            vibrate([100, 60, 180]);
            completeCurrent();
        }
    }

    function updateTimer(remaining, force) {
        if (!force && remaining === lastDisplayed) { return; }
        lastDisplayed = remaining;
        timerRemaining = remaining;
        var step = steps[currentIndex];
        if (!step) { return; }
        if (hasClock(step)) {
            wpTimer.textContent = formatTime(remaining);
        }
    }

    function pauseTimer() {
        if (!running) { return; }
        timerRemaining = Math.max(0, Math.ceil((timerEndAt - Date.now()) / 1000));
        clearTimer();
        running = false;
        paused = true;
        player.classList.add("is-paused");
        wpPause.textContent = "Reanudar";
        stopSpeaking();
    }

    function resumeTimer() {
        if (running || !paused) { return; }
        timerEndAt = Date.now() + Math.max(1, timerRemaining) * 1000;
        running = true;
        paused = false;
        player.classList.remove("is-paused");
        wpPause.textContent = "Pausar";
        timerId = window.setInterval(tick, 200);
    }

    function completeCurrent() {
        var step = steps[currentIndex];
        if (capOf(step)) { finishCapped(step, 0); return; }
        advance(true);
    }

    function advance(didCompleteWork) {
        var step = steps[currentIndex];
        if (!step) { return; }

        if (step.kind === "work" && didCompleteWork) {
            lastWork = step;
            totalSetsCompleted += 1;
            setCounts[step.exerciseKey] = (setCounts[step.exerciseKey] || 0) + 1;
            if (setCounts[step.exerciseKey] >= step.sets && !countedExercises[step.exerciseKey]) {
                countedExercises[step.exerciseKey] = true;
                exercisesCompleted += 1;
            }
        }

        clearTimer();
        running = false;
        paused = false;
        currentIndex += 1;
        if (currentIndex >= steps.length) {
            finishWorkout();
        } else {
            renderCurrent();
        }
    }

    function finishWorkout(stopped) {
        hideGear();
        hidePreview();
        setMedia("");
        setSide(null);
        finished = true;
        stoppedEarly = !!stopped;
        clearTimer();
        releaseWakeLock();
        var duration = elapsedSeconds();
        rememberStop();

        wpBlockLabel.textContent = stopped ? "Entrenamiento detenido" : "Entrenamiento completado";
        wpPhase.textContent = stopped ? "Detenido" : "Completado";
        wpPhase.classList.add("is-done");
        wpTitle.textContent = stopped ? "Entrenamiento detenido" : "¡Buen trabajo!";
        showPair(null);
        wpSubtitle.textContent = (workout.dayTitle || "Sesión") + " · " + totalSetsCompleted + " series completadas";
        wpTimer.classList.remove("is-rest", "is-reps");
        wpTimer.textContent = "✓";
        if (!stopped && window.bstConfetti) { window.bstConfetti(); }
        player.classList.remove("is-paused");
        setRingKind("done");
        updateRings();
        wpTimerUnit.textContent = stopped ? "sesión detenida" : "sesión terminada";
        wpRound.textContent = formatTime(duration) + " de trabajo";
        wpDots.innerHTML = "";
        wpInstructions.textContent = isGuest
            ? "Estás en modo invitado: esta sesión no se guarda. Crea una cuenta para llevar tu historial."
            : (stopped
                ? "Guardamos las series que has completado."
                : "Estamos guardando tu sesión en el historial.");
        wpNext.innerHTML = "";
        wpMain.classList.add("is-done");
        setProgress();
        setControls({ pause: false, skip: false, skipExercise: false, skipBlock: false, stop: false, done: true, doneText: "Guardando…" });
        wpDone.disabled = true;
        speak(stopped ? "Entrenamiento detenido." : "Entrenamiento completado. ¡Buen trabajo!");
        if (isGuest) {
            finishAsGuest();
            return;
        }
        saveSession(duration);
    }

    function finishAsGuest() {
        saved = true;
        wpSaveState.classList.remove("is-error");
        wpSaveState.textContent = "Modo invitado · no se guarda en ningún historial.";
        wpDone.textContent = "Cerrar";
        wpDone.disabled = false;
        wpDone.classList.add("is-primary");
        if (!stoppedEarly && window.forjaToast) { window.forjaToast("Entrenamiento terminado. ¡Buen trabajo!"); }
        beep(660, 180, 0.08);
        window.setTimeout(function () { beep(990, 260, 0.08); }, 220);
    }

    // Con las series entrelazadas, las que quedan de un ejercicio no van seguidas: se quitan todas las
    // que faltan y se rehacen los descansos de lo que queda por delante.
    function skipCurrentExercise() {
        var step = steps[currentIndex];
        if (!step) { return; }
        if (step.kind !== "work") {
            advance(false);
            return;
        }

        var key = step.exerciseKey;
        var remainingWork = steps.slice(currentIndex + 1).filter(function (candidate) {
            return candidate.kind === "work" && candidate.exerciseKey !== key;
        });
        steps = steps.slice(0, currentIndex).concat(withRests(remainingWork));

        clearTimer();
        running = false;
        paused = false;
        if (currentIndex >= steps.length) {
            finishWorkout();
        } else {
            renderCurrent();
        }
    }

    function skipCurrentBlock() {
        var step = steps[currentIndex];
        if (!step) { return; }
        var blockIndex = step.kind === "work" ? step.blockIndex : (step.previous ? step.previous.blockIndex : -1);
        if (blockIndex < 0) { advance(false); return; }

        var nextIndex = findNextBlockStart(blockIndex);
        if (nextIndex < 0) { return; }

        clearTimer();
        running = false;
        paused = false;
        currentIndex = nextIndex;
        if (currentIndex >= steps.length) {
            finishWorkout();
        } else {
            renderCurrent();
        }
    }

    function stopWorkout() {
        if (finished) { return; }
        if (totalSetsCompleted <= (resumed ? resumed.totalSets : 0)) {
            if (!window.confirm(resumed
                ? "¿Parar el entrenamiento? No has hecho ninguna serie desde que lo has reanudado."
                : "¿Parar el entrenamiento? No se ha completado ninguna serie.")) { return; }
            closePlayer(false);
            return;
        }
        if (!window.confirm(isGuest
            ? "¿Parar el entrenamiento?"
            : "¿Parar el entrenamiento? Se guardarán las series completadas.")) { return; }
        finishWorkout(true);
    }

    function saveSession(duration) {
        if (saving) { return; }
        saving = true;
        saved = false;
        wpSaveState.classList.remove("is-error");
        wpSaveState.textContent = "Guardando sesión…";
        wpDone.disabled = true;

        if (navigator.onLine === false) {
            queueOffline(duration);
            return;
        }

        if (typeof PageMethods === "undefined" || !PageMethods.CompleteWorkout) {
            handleSaveError("No está disponible el servicio de guardado.");
            return;
        }

        var onError = function (error) {
                // Sin respuesta del servidor (sin cobertura, tiempo agotado): se guarda en el dispositivo.
                var status = error && error.get_statusCode ? error.get_statusCode() : 0;
                var timedOut = error && error.get_timedOut ? error.get_timedOut() : false;
                if (navigator.onLine === false || timedOut || status <= 0 || status === 502 || status === 503 || status === 504) {
                    queueOffline(duration);
                    return;
                }
                var message = "Error de conexión.";
                if (error && error.get_message) { message = error.get_message(); }
                else if (error && error.message) { message = error.message; }
                handleSaveError(message);
        };
        var sets = savedTotal(totalSetsCompleted, plannedSets());
        var exercises = savedTotal(exercisesCompleted, plannedExercises());
        if (resumed) {
            PageMethods.ResumeWorkout(workout.dayId, resumed.sessionId, duration, sets, exercises, handleSaved, onError);
        } else {
            PageMethods.CompleteWorkout(workout.dayId, startedAt.toISOString(), duration, sets, exercises, handleSaved, onError);
        }
    }

    function plannedSets() {
        return buildSteps(workout).filter(function (s) { return s.kind === "work"; }).length;
    }

    function plannedExercises() {
        return (workout.blocks || []).reduce(function (sum, b) { return sum + (b.exercises || []).length; }, 0);
    }

    // Al reanudar desde antes de donde se dejó se repiten series: el total no pasa de lo que tiene el entrenamiento.
    function savedTotal(value, planned) {
        return resumed ? Math.min(planned, value) : value;
    }

    // Guarda la sesión en el dispositivo para enviarla sola al recuperar la conexión (app.js, bstPending).
    function queueOffline(duration) {
        var id = window.bstPending ? window.bstPending.add({
            dayId: workout.dayId,
            title: workout.dayTitle || "",
            startedAt: startedAt.toISOString(),
            durationSeconds: duration,
            totalSets: savedTotal(totalSetsCompleted, plannedSets()),
            exercisesCompleted: savedTotal(exercisesCompleted, plannedExercises()),
            resumeSessionId: resumed ? resumed.sessionId : 0
        }) : null;
        if (!id) {
            handleSaveError("No hay conexión y no se pudo guardar en este dispositivo.");
            return;
        }
        queuedId = id;
        saving = false;
        saved = true;
        wpSaveState.classList.remove("is-error");
        wpSaveState.classList.add("is-offline");
        wpSaveState.textContent = "Sin conexión: la sesión queda guardada en este dispositivo y se enviará sola cuando vuelvas a tener internet.";
        wpInstructions.textContent = "No cierres sesión en la app hasta que se envíe.";
        wpDone.textContent = "Cerrar";
        wpDone.disabled = false;
        wpDone.classList.add("is-primary");
        showFeedback(-1);
        if (window.forjaToast) { window.forjaToast("Sesión guardada sin conexión. Se enviará sola."); }
    }

    // Valoración al terminar: esfuerzo percibido 1-10 y nota (solo con cuenta; se guarda aparte).
    function buildEffortButtons() {
        if (!wpEffort || wpEffort.children.length > 0) { return; }
        for (var value = 1; value <= 10; value += 1) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "wp-effort-btn" + (value >= 8 ? " is-hard" : (value >= 5 ? " is-medium" : " is-easy"));
            button.textContent = String(value);
            button.setAttribute("role", "radio");
            button.setAttribute("aria-checked", "false");
            button.setAttribute("data-effort", String(value));
            wpEffort.appendChild(button);
        }
    }

    function showFeedback(sessionId) {
        if (!wpFeedback || isGuest || !(sessionId > 0 || (sessionId === -1 && queuedId))) { return; }
        buildEffortButtons();
        savedSessionId = sessionId;
        selectedEffort = 0;
        wpNotes.value = "";
        wpFeedbackState.textContent = "";
        wpFeedbackState.classList.remove("is-error");
        wpFeedbackSave.disabled = true;
        wpFeedbackSave.textContent = "Guardar valoración";
        Array.prototype.forEach.call(wpEffort.children, function (b) {
            b.classList.remove("is-selected");
            b.setAttribute("aria-checked", "false");
        });
        // Para el mando del móvil (remote-link.js, 0.148): qué sesión es y si ya está valorada.
        wpFeedback.setAttribute("data-session", String(sessionId));
        wpFeedback.removeAttribute("data-saved");
        wpFeedback.removeAttribute("data-rev");
        wpFeedback.hidden = false;
    }

    function markFeedbackSaved() {
        wpFeedbackSave.textContent = "Guardada";
        wpFeedback.setAttribute("data-saved", String(selectedEffort));
        wpFeedback.setAttribute("data-rev", String(Date.now()));
    }

    function hideFeedback() {
        if (wpFeedback) { wpFeedback.hidden = true; }
        savedSessionId = 0;
    }

    if (wpEffort) {
        wpEffort.addEventListener("click", function (event) {
            var button = event.target.closest("[data-effort]");
            if (!button) { return; }
            selectedEffort = parseInt(button.getAttribute("data-effort"), 10) || 0;
            Array.prototype.forEach.call(wpEffort.children, function (b) {
                var on = b === button;
                b.classList.toggle("is-selected", on);
                b.setAttribute("aria-checked", on ? "true" : "false");
            });
            wpFeedbackSave.disabled = false;
            wpFeedbackSave.textContent = "Guardar valoración";
        });
    }

    if (wpFeedbackSave) {
        wpFeedbackSave.addEventListener("click", function () {
            if (queuedId && selectedEffort && window.bstPending) {
                // Sin conexión: la valoración se envía junto con la sesión.
                window.bstPending.setFeedback(queuedId, selectedEffort, wpNotes.value || "");
                wpFeedbackState.classList.remove("is-error");
                wpFeedbackState.textContent = "Valoración guardada en este dispositivo; se enviará con la sesión.";
                markFeedbackSaved();
                wpFeedbackSave.disabled = true;
                return;
            }
            if (!savedSessionId || !selectedEffort || typeof PageMethods === "undefined" || !PageMethods.SaveFeedback) { return; }
            wpFeedbackSave.disabled = true;
            wpFeedbackState.classList.remove("is-error");
            wpFeedbackState.textContent = "Guardando…";
            PageMethods.SaveFeedback(savedSessionId, selectedEffort, wpNotes.value || "", function () {
                wpFeedbackState.textContent = "Valoración guardada. La tendremos en cuenta para tu próxima semana.";
                markFeedbackSaved();
            }, function (error) {
                wpFeedbackSave.disabled = false;
                wpFeedbackState.classList.add("is-error");
                wpFeedbackState.textContent = "No se pudo guardar: " + (error && error.get_message ? error.get_message() : "error de conexión");
            });
        });
    }

    function handleSaved(result) {
        saving = false;
        saved = true;
        var parts = String(result || "").split("|");
        var match = /^ok:(\d+)(?::(\d+))?$/.exec(parts[0]);
        showFeedback(match ? parseInt(match[1], 10) : 0);
        var kcal = match && match[2] ? parseInt(match[2], 10) : 0;
        // Insignias conseguidas con esta sesión.
        parts.slice(1).forEach(function (title, index) {
            if (!title) { return; }
            window.setTimeout(function () {
                if (window.forjaToast) { window.forjaToast("¡Nueva insignia: " + title + "!"); }
            }, 900 + index * 1200);
        });
        wpSaveState.classList.remove("is-error");
        wpSaveState.textContent = "Sesión guardada en tu historial." + (kcal > 0 ? " Has quemado unas " + kcal + " kcal." : "");
        wpInstructions.textContent = "Todo listo. Puedes cerrar y ver el resumen del día.";
        wpDone.textContent = "Cerrar y ver resumen";
        wpDone.disabled = false;
        wpDone.classList.add("is-primary");
        if (window.forjaToast) {
            window.forjaToast(stoppedEarly ? "Sesión guardada con lo completado." : "Entrenamiento guardado. ¡Buen trabajo!");
        }
        beep(660, 180, 0.08);
        window.setTimeout(function () { beep(990, 260, 0.08); }, 220);
    }

    function handleSaveError(message) {
        saving = false;
        saved = false;
        wpSaveState.classList.add("is-error");
        wpSaveState.textContent = "No se pudo guardar: " + message;
        wpDone.textContent = "Reintentar guardado";
        wpDone.disabled = false;
        wpDone.classList.add("is-primary");
    }

    function closePlayer(shouldReload) {
        if (window.bstMediaViewer) { window.bstMediaViewer.close(); }
        stopFrames();
        player.classList.remove("is-paused");
        stopSpeaking();
        clearTimer();
        releaseWakeLock();
        player.hidden = true;
        player.setAttribute("aria-hidden", "true");
        document.body.style.overflow = "";
        document.body.classList.remove("player-open");
        if (shouldReload) {
            window.location.reload();
        }
    }

    // ------------------------------------------------ Reanudar un entrenamiento cerrado (0.137)
    // El servidor solo guarda totales. Se propone la serie siguiente a la última hecha en este dispositivo o, si
    // no se sabe, la que toca por el número de series; se puede cambiar antes de seguir.

    function rememberStop() {
        if (isGuest || !lastWork) { return; }
        try {
            window.localStorage.setItem(STOP_KEY, JSON.stringify({
                day: workout.dayId, block: lastWork.blockIndex, exercise: lastWork.exerciseIndex, set: lastWork.set
            }));
        } catch (ignore) { /* sin almacenamiento */ }
    }

    function suggestedWork(work) {
        try {
            var stop = JSON.parse(window.localStorage.getItem(STOP_KEY) || "null");
            if (stop && stop.day === workout.dayId) {
                for (var i = 0; i < work.length - 1; i += 1) {
                    if (work[i].blockIndex === stop.block && work[i].exerciseIndex === stop.exercise && work[i].set === stop.set) { return i + 1; }
                }
            }
        } catch (ignore) { /* sin almacenamiento */ }
        return Math.min(work.length - 1, Math.max(0, resumeInfo.totalSets));
    }

    var resumeDialog = null;

    function openResume() {
        var work = buildSteps(workout).filter(function (s) { return s.kind === "work"; });
        if (!resumeDialog) {
            resumeDialog = document.createElement("dialog");
            resumeDialog.className = "day-move-dialog resume-dialog";
            resumeDialog.innerHTML =
                '<form method="dialog" class="day-move-form">' +
                '  <h2 class="day-move-title">Reanudar entrenamiento</h2>' +
                '  <p class="day-move-current" data-resume-done></p>' +
                '  <label class="day-move-label" for="resumeBlock">Bloque</label>' +
                '  <select id="resumeBlock" class="form-select" data-resume-block></select>' +
                '  <label class="day-move-label" for="resumeStep">Seguir por</label>' +
                '  <select id="resumeStep" class="form-select" data-resume-step></select>' +
                '  <div class="day-move-actions">' +
                '    <button type="button" class="btn btn-ghost" data-resume-close>Cancelar</button>' +
                '    <button type="submit" class="btn btn-accent">Reanudar</button>' +
                '  </div>' +
                '</form>';
            document.body.appendChild(resumeDialog);
            resumeDialog.addEventListener("click", function (event) { if (event.target === resumeDialog) { resumeDialog.close(); } });
            resumeDialog.querySelector("[data-resume-close]").addEventListener("click", function () { resumeDialog.close(); });
            resumeDialog.querySelector("[data-resume-block]").addEventListener("change", function () { fillSteps(-1); });
            resumeDialog.querySelector("form").addEventListener("submit", function (event) {
                event.preventDefault();
                var index = parseInt(resumeDialog.querySelector("[data-resume-step]").value, 10) || 0;
                resumeDialog.close();
                openPlayer(index);
            });
        }
        var blockSelect = resumeDialog.querySelector("[data-resume-block]");
        var stepSelect = resumeDialog.querySelector("[data-resume-step]");

        function option(select, value, text) {
            var o = document.createElement("option");
            o.value = String(value);
            o.textContent = text;
            select.appendChild(o);
        }

        function fillSteps(selected) {
            var block = parseInt(blockSelect.value, 10);
            stepSelect.textContent = "";
            work.forEach(function (s, i) {
                if (s.blockIndex === block) { option(stepSelect, i, s.exercise.name + " · serie " + s.set + " de " + s.sets); }
            });
            if (selected >= 0) { stepSelect.value = String(selected); }
        }

        blockSelect.textContent = "";
        (workout.blocks || []).forEach(function (b, i) {
            if ((b.exercises || []).length) { option(blockSelect, i, (i + 1) + ". " + (b.title || "Bloque")); }
        });
        var start = suggestedWork(work);
        blockSelect.value = String(work[start].blockIndex);
        fillSteps(start);
        resumeDialog.querySelector("[data-resume-done]").textContent = "Llevas " + resumeInfo.totalSets + " de " + work.length +
            " series. Comprueba por dónde quieres seguir: lo nuevo se suma a la misma sesión.";
        if (typeof resumeDialog.showModal === "function") { resumeDialog.showModal(); } else { resumeDialog.setAttribute("open", ""); }
    }

    // Coloca el reproductor en la serie elegida: las anteriores se ven como hechas y los totales parten de la sesión.
    function applyResume(workIndex) {
        resumed = resumeInfo;
        totalSetsCompleted = resumed.totalSets;
        exercisesCompleted = resumed.exercisesCompleted;
        var seen = 0;
        for (var i = 0; i < steps.length; i += 1) {
            var step = steps[i];
            if (step.kind !== "work") { continue; }
            if (seen === workIndex) { currentIndex = i; return; }
            seen += 1;
            setCounts[step.exerciseKey] = (setCounts[step.exerciseKey] || 0) + 1;
            if (setCounts[step.exerciseKey] >= step.sets) { countedExercises[step.exerciseKey] = true; }
        }
    }

    function openPlayer(resumeAt) {
        hideFeedback();
        queuedId = null;
        wpSaveState.classList.remove("is-offline");
        initAudio();
        if (window.bstVoice) { window.bstVoice.prime(); }
        startedAt = new Date();
        steps = buildSteps(workout); // «Saltar ejercicio» la recorta: se rehace al empezar
        currentIndex = 0;
        gearAnnouncedBlock = -1;
        totalSetsCompleted = 0;
        exercisesCompleted = 0;
        setCounts = {};
        countedExercises = {};
        resumed = null;
        lastWork = null;
        if (typeof resumeAt === "number" && resumeInfo) { applyResume(resumeAt); }
        finished = false;
        stoppedEarly = false;
        saved = false;
        saving = false;
        wpSaveState.textContent = "";
        wpSaveState.classList.remove("is-error");
        wpDone.classList.add("is-primary");
        player.hidden = false;
        player.setAttribute("aria-hidden", "false");
        document.body.style.overflow = "hidden";
        document.body.classList.add("player-open");
        requestWakeLock();
        preloadVoice();
        beep(520, 120, 0.06);
        renderCurrent();
        startFrames();
    }

    function escapeHtml(value) {
        return String(value || "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }

    startButton.addEventListener("click", function () { openPlayer(); });

    var resumeButton = document.getElementById("resumeWorkout");
    if (resumeButton && resumeInfo) { resumeButton.addEventListener("click", openResume); }

    // Empezado desde el mando del móvil (remote-link.js, 0.101): Day.aspx?id=…&play=1 en modo proyector
    // abre el reproductor solo. Se quita ?play=1 para que al recargar no vuelva a empezar.
    if (!workout.guest && /[?&]play=1(?:&|$)/.test(window.location.search) &&
        document.documentElement.classList.contains("is-projector")) {
        if (window.history && window.history.replaceState) {
            window.history.replaceState(null, "", window.location.pathname + window.location.search.replace(/([?&])play=1(&|$)/, function (m, a, b) { return b ? a : ""; }));
        }
        window.setTimeout(function () {
            if (player.hidden && !startButton.disabled) { startButton.click(); }
        }, 400);
    }

    wpPause.addEventListener("click", function () {
        if (finished) { return; }
        if (running) { pauseTimer(); } else { resumeTimer(); }
    });

    wpSkip.addEventListener("click", function () {
        if (finished) { return; }
        advance(false);
    });

    wpSkipExercise.addEventListener("click", function () {
        if (finished) { return; }
        beep(700, 90, 0.05);
        skipCurrentExercise();
    });

    wpSkipBlock.addEventListener("click", function () {
        if (finished) { return; }
        beep(620, 90, 0.05);
        skipCurrentBlock();
    });

    wpStop.addEventListener("click", stopWorkout);

    // 0.103: en modo proyector y en el móvil, «Cerrar y ver resumen» abre el resumen compacto del día
    // (calendar-day.js, el mismo del calendario) en lugar de volver a la página entera; al cerrarlo se recarga.
    function openCompactSummary() {
        if (isGuest || queuedId || !window.bstDaySummary || !workout.dayId) { return false; }
        var root = document.documentElement;
        if (!root.classList.contains("is-projector") && !document.body.classList.contains("view-mobile")) { return false; }
        closePlayer(false);
        return window.bstDaySummary.open(workout.dayId, {
            title: workout.dayTitle || "",
            href: window.location.pathname + window.location.search,
            onClose: function () { window.location.reload(); }
        });
    }

    wpDone.addEventListener("click", function () {
        if (finished) {
            if (saved) {
                if (openCompactSummary()) { return; }
                closePlayer(!isGuest && !queuedId);
            } else {
                saveSession(elapsedSeconds());
            }
            return;
        }

        var current = steps[currentIndex];
        if (current && current.kind === "work" && current.exercise.metric !== "time") {
            beep(760, 100, 0.06);
            if (capOf(current)) {
                finishCapped(current, Math.ceil(running ? (timerEndAt - Date.now()) / 1000 : timerRemaining));
                return;
            }
            advance(true);
        }
    });

    wpClose.addEventListener("click", function () {
        if (!finished) {
            if (!window.confirm(resumed
                ? "¿Salir del entrenamiento? Se perderá lo que has hecho desde que lo has reanudado."
                : "¿Salir del entrenamiento? Se perderá el progreso de esta sesión.")) { return; }
            closePlayer(false);
            return;
        }
        closePlayer(!isGuest && !queuedId);
    });

})();

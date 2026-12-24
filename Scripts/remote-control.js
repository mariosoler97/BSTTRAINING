/*
 * Mando del proyector, lado del móvil (Remote.aspx). Se conecta con el código de 4 cifras que muestra el
 * proyector, consulta su estado cada segundo (GetRemoteState) y envía los botones pulsados (SendRemoteCommand).
 * El código se recuerda en esta pestaña (sessionStorage) para no perderlo al recargar ni al iniciar sesión.
 * Cuenta: con la sesión iniciada en el móvil se puede abrir la misma cuenta en el proyector (LoginProjector);
 * sin ella, «Iniciar sesión» lleva al inicio de sesión y vuelve aquí con ?login=1 para hacerlo solo.
 * Empezar un entrenamiento (0.101): con la sesión iniciada se cargan los del usuario (GetMyWorkouts); el de
 * hoy sale como botón principal y el resto en «Elegir otro entrenamiento». StartOnProjector hace que el
 * proyector lo abra y empiece solo (con la cuenta del móvil, iniciándola antes si hace falta).
 * Valorar (0.148): si el proyector tiene una sesión recién guardada (state.feedback) sale el formulario de
 * esfuerzo y nota; SendRemoteFeedback lo manda y el proyector confirma en su siguiente estado (feedback.rev).
 */
(function () {
    "use strict";

    var app = document.getElementById("remoteApp");
    if (!app) { return; }

    var endpoint = app.getAttribute("data-endpoint");
    var STORAGE_KEY = "bst_remote_code";
    var POLL_MS = 1000;

    var connectPanel = document.getElementById("remoteConnect");
    var controlPanel = document.getElementById("remoteControl");
    var codeInput = document.getElementById("remoteCode");
    var connectBtn = document.getElementById("remoteConnectBtn");
    var errorEl = document.getElementById("remoteError");
    var linkState = document.getElementById("remoteLinkState");
    var linkText = document.getElementById("remoteLinkText");
    var disconnectBtn = document.getElementById("remoteDisconnect");
    var screen = document.getElementById("remoteScreen");
    var phaseEl = document.getElementById("remotePhase");
    var titleEl = document.getElementById("remoteTitle");
    var timerEl = document.getElementById("remoteTimer");
    var roundEl = document.getElementById("remoteRound");
    var pairEl = document.getElementById("remotePair");
    var nextEl = document.getElementById("remoteNext");
    var buttonsEl = document.getElementById("remoteButtons");
    var hintEl = document.getElementById("remoteHint");
    var accountText = document.getElementById("remoteAccountText");
    var loginBtn = document.getElementById("remoteLoginBtn");
    var loginLink = document.getElementById("remoteLoginLink");
    var logoutBtn = document.getElementById("remoteLogoutBtn");
    var workoutsEl = document.getElementById("remoteWorkouts");
    var todayBtn = document.getElementById("remoteToday");
    var pickEl = document.getElementById("remotePick");
    var pickLabel = document.getElementById("remotePickLabel");
    var pickList = document.getElementById("remotePickList");
    var feedbackEl = document.getElementById("remoteFeedback");
    var feedbackNotes = document.getElementById("remoteNotes");
    var feedbackSave = document.getElementById("remoteFeedbackSave");
    var feedbackState = document.getElementById("remoteFeedbackState");
    var FEEDBACK_WAIT_MS = 10000;
    var effortPicker = null;
    var lastFeedback = null;
    var feedbackSession = "";
    var feedbackRev = "";
    var feedbackSentAt = 0;   // enviada y sin confirmar por el proyector (0 = nada pendiente)
    var WORKOUTS_MS = 60000;
    var workouts = null;
    var workoutsAt = 0;
    var starting = false;
    var projectorOpen = false;

    var userName = app.getAttribute("data-user") || "";
    var autoLogin = /[?&]login=1(?:&|$)/.test(window.location.search) && !!userName;
    var loggingIn = false;

    var code = null;
    var pollId = null;
    var buttonsKey = "";
    var sending = false;

    var MESSAGES = {
        code: "No hay ningún proyector con ese código. Revisa que el modo proyector esté activado.",
        limit: "Demasiados intentos. Espera unos minutos y vuelve a probar.",
        network: "No se ha podido conectar. Revisa la conexión a internet."
    };

    function call(method, data) {
        return fetch(endpoint + "/" + method, {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=utf-8" },
            body: JSON.stringify(data),
            credentials: "same-origin",
            cache: "no-store"
        }).then(function (response) {
            if (!response.ok) { throw new Error("HTTP " + response.status); }
            return response.json();
        }).then(function (json) { return json.d; });
    }

    function remember(value) {
        try {
            if (value) { window.sessionStorage.setItem(STORAGE_KEY, value); }
            else { window.sessionStorage.removeItem(STORAGE_KEY); }
        } catch (e) { /* sin almacenamiento */ }
    }

    function stored() {
        try { return window.sessionStorage.getItem(STORAGE_KEY); } catch (e) { return null; }
    }

    function showError(message) {
        errorEl.textContent = message || "";
    }

    // ---------------------------------------------------------------- Conectar / desconectar

    function connect(value) {
        var candidate = String(value || "").replace(/\D/g, "");
        if (candidate.length !== 4) {
            showError("El código tiene 4 cifras.");
            return;
        }
        connectBtn.disabled = true;
        showError("");
        call("GetRemoteState", { code: candidate }).then(function (result) {
            connectBtn.disabled = false;
            if (!result.ok) {
                showError(MESSAGES[result.reason] || MESSAGES.code);
                remember(null);
                return;
            }
            code = candidate;
            remember(code);
            connectPanel.hidden = true;
            controlPanel.hidden = false;
            // Mientras el mando está conectado, el móvil no se bloquea (app.js, 0.76.0).
            if (window.bstKeepAwake) { window.bstKeepAwake.acquire("remote"); }
            render(result);
            loadWorkouts();
            if (navigator.vibrate) { navigator.vibrate(30); }
            poll();
            // Vuelta del inicio de sesión: se abre la cuenta en el proyector sin más pasos.
            if (autoLogin) {
                autoLogin = false;
                if (window.history && window.history.replaceState) {
                    window.history.replaceState(null, "", window.location.pathname);
                }
                loginProjector();
            }
        }).catch(function () {
            connectBtn.disabled = false;
            showError(MESSAGES.network);
        });
    }

    function disconnect(message) {
        window.clearTimeout(pollId);
        if (window.bstKeepAwake) { window.bstKeepAwake.release("remote"); }
        code = null;
        buttonsKey = "";
        remember(null);
        controlPanel.hidden = true;
        connectPanel.hidden = false;
        codeInput.value = "";
        showError(message || "");
        codeInput.focus();
    }

    // ---------------------------------------------------------------- Estado

    function poll() {
        window.clearTimeout(pollId);
        if (!code || document.hidden) { return; }
        call("GetRemoteState", { code: code }).then(function (result) {
            if (!code) { return; }
            if (!result.ok) {
                disconnect(result.reason === "limit" ? MESSAGES.limit : "El proyector ha cerrado la conexión. Escribe el código nuevo.");
                return;
            }
            render(result);
            pollId = window.setTimeout(poll, POLL_MS);
        }).catch(function () {
            setLink(false, "Sin conexión. Reintentando…");
            pollId = window.setTimeout(poll, 3000);
        });
    }

    function setLink(online, message) {
        linkState.classList.toggle("is-online", online);
        linkText.textContent = message;
    }

    function parseState(raw) {
        try { return JSON.parse(raw || "{}") || {}; } catch (e) { return {}; }
    }

    function render(result) {
        var state = parseState(result.state);
        setLink(!!result.online, result.online ? "Proyector conectado · " + code : "El proyector no responde…");
        screen.setAttribute("data-kind", state.open ? (state.kind || "work") : "idle");
        screen.classList.toggle("is-paused", !!state.paused);

        if (state.open) {
            phaseEl.textContent = state.paused ? "En pausa" : (state.phase || (state.kind === "done" ? "Terminado" : "En marcha"));
            titleEl.textContent = state.title || state.phase || "";
            timerEl.textContent = state.timer || "";
            timerEl.setAttribute("data-unit", state.unit || "");
            roundEl.textContent = state.round || "";
            nextEl.textContent = state.next || "";
            hintEl.textContent = "";
        } else {
            phaseEl.textContent = "Proyector listo";
            titleEl.textContent = state.title || "Esperando al proyector…";
            timerEl.textContent = "";
            roundEl.textContent = "";
            nextEl.textContent = "";
            hintEl.textContent = starting ? hintEl.textContent : (state.buttons || []).length
                ? "Pulsa para empezar en el proyector."
                : (userName && workouts && workouts.length
                    ? "Elige un entrenamiento y empezará solo en el proyector."
                    : "Abre en el proyector un entrenamiento o el temporizador.");
        }
        // En pareja (0.151): modo del ejercicio que se ve en el proyector.
        pairEl.hidden = !state.open || !state.pair;
        pairEl.classList.toggle("is-turns", /I go/.test(state.pair || ""));
        pairEl.textContent = state.pair || "";
        renderButtons(state.buttons || []);
        lastFeedback = state.feedback || null;
        renderFeedback(lastFeedback);
        renderAccount(state, !!result.online);
        projectorOpen = !!state.open;
        renderWorkouts(!!result.online);
        if (userName && Date.now() - workoutsAt > WORKOUTS_MS) { loadWorkouts(); }
    }

    // ---------------------------------------------------------------- Valorar lo que se acaba de hacer (0.148)

    function showFeedbackState(message, isError) {
        feedbackState.textContent = message;
        feedbackState.classList.toggle("is-error", !!isError);
    }

    function renderFeedback(info) {
        checkFeedbackTimeout();
        feedbackEl.hidden = !info;
        if (!info) { return; }
        if (!effortPicker) {
            effortPicker = window.bstEffortPicker(document.getElementById("remoteEffort"), function () {
                feedbackSave.disabled = feedbackSentAt > 0;
                showFeedbackState("");
            });
        }
        // Otra sesión: formulario limpio. Si es la misma (reproductor → resumen), se conserva lo escrito.
        if (info.session !== feedbackSession) {
            feedbackSession = info.session;
            feedbackSentAt = 0;
            feedbackNotes.value = "";
            effortPicker.set(info.saved);
            feedbackSave.disabled = !info.saved;
            showFeedbackState(info.saved ? "Valoración guardada. Puedes cambiarla." : "");
        }
        if (!feedbackSentAt) { return; }
        if (info.rev && info.rev !== feedbackRev) {
            feedbackSentAt = 0;
            feedbackSave.disabled = false;
            showFeedbackState("Valoración guardada.");
            if (navigator.vibrate) { navigator.vibrate(30); }
        } else if (info.error) {
            feedbackSentAt = 0;
            feedbackSave.disabled = false;
            showFeedbackState(info.error, true);
        }
    }

    function checkFeedbackTimeout() {
        if (!feedbackSentAt || Date.now() - feedbackSentAt < FEEDBACK_WAIT_MS) { return; }
        feedbackSentAt = 0;
        feedbackSave.disabled = false;
        showFeedbackState("El proyector no ha confirmado la valoración. Vuelve a intentarlo.", true);
    }

    function sendFeedback() {
        var effort = effortPicker ? effortPicker.get() : 0;
        if (!code || !effort || feedbackSentAt) { return; }
        var info = lastFeedback || {};
        feedbackRev = info.rev || "";
        feedbackSentAt = Date.now();
        feedbackSave.disabled = true;
        showFeedbackState("Guardando…");
        call("SendRemoteFeedback", { code: code, effort: effort, notes: feedbackNotes.value }).then(function (result) {
            if (!result.ok) {
                feedbackSentAt = 0;
                feedbackSave.disabled = false;
                disconnect(result.reason === "limit" ? MESSAGES.limit : "El proyector ha cerrado la conexión.");
            }
        }).catch(function () {
            feedbackSentAt = 0;
            feedbackSave.disabled = false;
            showFeedbackState("No se ha enviado. Revisa la conexión.", true);
        });
    }

    // ---------------------------------------------------------------- Entrenamientos del móvil

    function loadWorkouts() {
        if (!userName) { return; }
        workoutsAt = Date.now();
        call("GetMyWorkouts", {}).then(function (result) {
            workouts = result && result.ok ? (result.workouts || []) : [];
            buildWorkouts();
            renderWorkouts(linkState.classList.contains("is-online"));
        }).catch(function () { workoutsAt = 0; });
    }

    function workoutText(item) {
        return item.dateText + " · " + item.title + (item.minutes > 0 ? " · " + item.minutes + " min" : "") +
            (item.done ? " · hecho" : "");
    }

    function buildWorkouts() {
        var list = workouts || [];
        var today = null;
        list.forEach(function (item) { if (item.today && !today) { today = item; } });
        todayBtn.hidden = !today;
        if (today) {
            todayBtn.textContent = "";
            var main = document.createElement("span");
            main.className = "remote-today-main";
            main.textContent = (today.done ? "Repetir entrenamiento del " : "Comenzar entrenamiento del ") + today.dayName;
            var sub = document.createElement("span");
            sub.className = "remote-today-sub";
            sub.textContent = today.title + (today.minutes > 0 ? " · " + today.minutes + " min" : "");
            todayBtn.appendChild(main);
            todayBtn.appendChild(sub);
            todayBtn.onclick = function () { startWorkout(today); };
        }
        var others = list.filter(function (item) { return item !== today; });
        pickEl.hidden = others.length === 0;
        pickLabel.textContent = today ? "Elegir otro entrenamiento" : "Elegir entrenamiento";
        if (!today && others.length) { pickEl.open = true; }
        pickList.textContent = "";
        others.forEach(function (item) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "remote-pick-item";
            button.textContent = workoutText(item);
            button.addEventListener("click", function () { startWorkout(item); });
            pickList.appendChild(button);
        });
    }

    // Se ofrecen con el mando conectado, el proyector respondiendo y sin un entrenamiento abierto en él.
    function renderWorkouts(online) {
        var hasAny = !!workouts && workouts.length > 0;
        workoutsEl.hidden = !userName || !hasAny || projectorOpen;
        workoutsEl.classList.toggle("is-sending", starting || !online);
        todayBtn.disabled = starting || !online;
        Array.prototype.forEach.call(pickList.querySelectorAll("button"), function (b) { b.disabled = starting || !online; });
    }

    function startWorkout(item) {
        if (!code || starting) { return; }
        starting = true;
        renderWorkouts(true);
        if (navigator.vibrate) { navigator.vibrate(30); }
        call("StartOnProjector", { code: code, dayId: item.id }).then(function (result) {
            if (!result.ok) {
                starting = false;
                if (result.reason === "auth") {
                    userName = "";
                    window.location.href = app.getAttribute("data-login-url");
                    return;
                }
                if (result.reason === "day") {
                    hintEl.textContent = "Ese entrenamiento ya no se puede empezar.";
                    loadWorkouts();
                    return;
                }
                disconnect(result.reason === "limit" ? MESSAGES.limit : "El proyector ha cerrado la conexión.");
                return;
            }
            hintEl.textContent = "Abriendo «" + item.title + "» en el proyector…";
            pickEl.open = false;
            // El proyector cambia de página y empieza: el estado nuevo llega en las siguientes consultas.
            window.setTimeout(function () { starting = false; renderWorkouts(linkState.classList.contains("is-online")); }, 6000);
            window.clearTimeout(pollId);
            pollId = window.setTimeout(poll, 800);
        }).catch(function () {
            starting = false;
            renderWorkouts(false);
            setLink(false, "No se ha enviado. Revisa la conexión.");
        });
    }

    function renderAccount(state, online) {
        loginBtn.hidden = true;
        loginLink.hidden = true;
        logoutBtn.hidden = true;
        if (loggingIn) {
            accountText.textContent = "Abriendo tu cuenta en el proyector…";
        } else if (state.signedIn) {
            accountText.textContent = "El proyector tiene una sesión iniciada.";
            logoutBtn.hidden = false;
        } else if (userName) {
            accountText.textContent = "Abre tu cuenta (" + userName + ") en el proyector para hacer tus entrenamientos.";
            loginBtn.hidden = false;
        } else {
            accountText.textContent = "Inicia sesión en el móvil y se abrirá también en el proyector.";
            loginLink.hidden = false;
        }
        loginBtn.disabled = !online;
    }

    function loginProjector() {
        if (!code || loggingIn) { return; }
        loggingIn = true;
        accountText.textContent = "Abriendo tu cuenta en el proyector…";
        loginBtn.hidden = true;
        call("LoginProjector", { code: code }).then(function (result) {
            if (!result.ok) {
                loggingIn = false;
                if (result.reason === "auth") {
                    // La sesión del móvil ha caducado: hay que volver a entrar.
                    userName = "";
                    window.location.href = app.getAttribute("data-login-url");
                    return;
                }
                disconnect(result.reason === "limit" ? MESSAGES.limit : "El proyector ha cerrado la conexión.");
                return;
            }
            if (navigator.vibrate) { navigator.vibrate(30); }
            // El proyector la recoge en su siguiente sincronización y cambia de página.
            window.setTimeout(function () { loggingIn = false; }, 4000);
        }).catch(function () {
            loggingIn = false;
            setLink(false, "No se ha enviado. Revisa la conexión.");
        });
    }

    function renderButtons(buttons) {
        var key = buttons.map(function (b) { return b.id + ":" + b.label; }).join("|");
        if (key === buttonsKey) { return; }
        buttonsKey = key;
        buttonsEl.textContent = "";
        buttons.forEach(function (info) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "remote-btn" + (info.primary ? " is-primary" : "") + (info.stop ? " is-stop" : "");
            button.textContent = info.label || info.id;
            button.addEventListener("click", function () { send(info); });
            buttonsEl.appendChild(button);
        });
    }

    function send(info) {
        if (!code || sending) { return; }
        if (info.stop && !window.confirm("¿Parar en el proyector?")) { return; }
        sending = true;
        buttonsEl.classList.add("is-sending");
        if (navigator.vibrate) { navigator.vibrate(20); }
        call("SendRemoteCommand", { code: code, command: info.id }).then(function (result) {
            if (!result.ok && result.reason !== "command") {
                disconnect(result.reason === "limit" ? MESSAGES.limit : "El proyector ha cerrado la conexión.");
                return;
            }
            // El proyector la ejecuta en su siguiente sincronización: se consulta pronto para ver el cambio.
            window.clearTimeout(pollId);
            pollId = window.setTimeout(poll, 500);
        }).catch(function () {
            setLink(false, "No se ha enviado. Revisa la conexión.");
        }).then(function () {
            sending = false;
            buttonsEl.classList.remove("is-sending");
        });
    }

    // ---------------------------------------------------------------- Eventos

    codeInput.addEventListener("input", function () {
        var clean = codeInput.value.replace(/\D/g, "").slice(0, 4);
        if (clean !== codeInput.value) { codeInput.value = clean; }
        showError("");
        if (clean.length === 4) { connect(clean); }
    });

    // Intro no debe enviar el formulario de la página (Web Forms).
    codeInput.addEventListener("keydown", function (event) {
        if (event.key === "Enter") {
            event.preventDefault();
            connect(codeInput.value);
        }
    });

    connectBtn.addEventListener("click", function () { connect(codeInput.value); });
    feedbackSave.addEventListener("click", sendFeedback);
    loginBtn.addEventListener("click", loginProjector);
    logoutBtn.addEventListener("click", function () {
        if (window.confirm("¿Cerrar la sesión del proyector?")) { send({ id: "logout" }); }
    });
    disconnectBtn.addEventListener("click", function () { disconnect(""); });

    document.addEventListener("visibilitychange", function () {
        if (!document.hidden && code) { poll(); }
    });

    var previous = stored();
    if (previous) {
        codeInput.value = previous;
        connect(previous);
    }
})();

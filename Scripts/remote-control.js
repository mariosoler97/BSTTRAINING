/*
 * Mando del proyector, lado del móvil (Remote.aspx). Se conecta con el código de 4 cifras que muestra el
 * proyector, consulta su estado cada segundo (GetRemoteState) y envía los botones pulsados (SendRemoteCommand).
 * El código se recuerda en esta pestaña (sessionStorage) para no perderlo al recargar.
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
    var nextEl = document.getElementById("remoteNext");
    var buttonsEl = document.getElementById("remoteButtons");
    var hintEl = document.getElementById("remoteHint");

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
            render(result);
            if (navigator.vibrate) { navigator.vibrate(30); }
            poll();
        }).catch(function () {
            connectBtn.disabled = false;
            showError(MESSAGES.network);
        });
    }

    function disconnect(message) {
        window.clearTimeout(pollId);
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
            phaseEl.textContent = state.paused ? "En pausa" : (state.phase || "En marcha");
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
            hintEl.textContent = (state.buttons || []).length
                ? "Pulsa para empezar en el proyector."
                : "Abre en el proyector un entrenamiento o el temporizador.";
        }
        renderButtons(state.buttons || []);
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

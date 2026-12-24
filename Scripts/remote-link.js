/*
 * Mando del proyector, lado del proyector. Solo actúa en modo proyector (html.is-projector):
 * - Abre una sesión en el servidor (Remote.aspx/OpenLink) y muestra su código de 4 cifras.
 * - Cada segundo publica el estado del reproductor abierto (o el botón de empezar) y recoge las órdenes
 *   del móvil (Remote.aspx/SyncLink), que ejecuta pulsando el botón correspondiente si está visible.
 * - El código y su clave se guardan en sessionStorage: al cambiar de página en esta pestaña se conserva.
 * - El código se ve siempre (también sin móvil conectado): en la cabecera del reproductor, abajo a la
 *   izquierda o, en el inicio de sesión, en la tarjeta [data-remote-code].
 * - Inicio de sesión desde el móvil: si el móvil lo pide (SyncLink devuelve login), el proyector lo recoge
 *   con ClaimLogin (necesita su clave secreta) y abre la app con esa cuenta. La orden «logout» la cierra.
 * - Empezar desde el móvil (0.101): la orden «openDay:id» abre Day.aspx?id=…&play=1, que empieza solo.
 * - Valorar desde el móvil (0.148): con una sesión recién guardada o su resumen en pantalla, el estado lleva
 *   feedback y la orden «feedback:esfuerzo:nota» rellena ese formulario ([data-feedback]) y pulsa «Guardar».
 * El mando no guarda nada en la base de datos; la valoración la guarda la página del proyector, con su cuenta.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src
        ? script.src.replace(/\/Scripts\/remote-link\.js.*$/i, "/Remote.aspx")
        : "/Remote.aspx";
    var STORAGE_KEY = "bst_remote_link";
    var SYNC_MS = 1000;
    var root = document.documentElement;

    var link = null;       // { code, token }
    var timerId = null;
    var running = false;
    var badge = null;
    var remoteConnected = false;
    var leaving = false;   // cambiando de cuenta: no se hace nada más en esta página

    function isProjector() {
        return root.classList.contains("is-projector");
    }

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

    function load() {
        try { return JSON.parse(window.sessionStorage.getItem(STORAGE_KEY) || "null"); } catch (e) { return null; }
    }

    function save(value) {
        try {
            if (value) { window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(value)); }
            else { window.sessionStorage.removeItem(STORAGE_KEY); }
        } catch (e) { /* sin almacenamiento: el código cambia al cambiar de página */ }
    }

    function visible(el) {
        return !!el && !el.hidden && !el.disabled && !el.classList.contains("is-hidden") && el.getClientRects().length > 0;
    }

    function text(scope, selector) {
        var el = scope.querySelector(selector);
        return el && visible(el) ? el.textContent.replace(/\s+/g, " ").trim() : "";
    }

    function describe(button) {
        return {
            id: button.id,
            label: button.textContent.replace(/\s+/g, " ").trim(),
            primary: button.classList.contains("is-primary") || button.classList.contains("btn-accent"),
            stop: button.classList.contains("is-stop")
        };
    }

    function isSignedIn() {
        return !!document.body && document.body.hasAttribute("data-uid");
    }

    function openPlayer() {
        return document.querySelector(".workout-player:not([hidden])");
    }

    // Formulario de valoración disponible: el del reproductor al terminar o el del resumen del día.
    function feedbackForm() {
        var player = openPlayer();
        return player
            ? player.querySelector("[data-feedback]:not([hidden])")
            : document.querySelector("[data-day-summary-dialog][open] [data-feedback]:not([hidden])");
    }

    // La nota ya guardada no se manda: con el código de 4 cifras la vería cualquiera.
    function describeFeedback() {
        var form = feedbackForm();
        if (!form) { return null; }
        var state = form.querySelector("[data-feedback-state]");
        return {
            session: form.getAttribute("data-session") || "",
            saved: parseInt(form.getAttribute("data-saved"), 10) || 0,
            rev: form.getAttribute("data-rev") || "",
            error: state && state.classList.contains("is-error") ? state.textContent.trim() : ""
        };
    }

    function sendFeedback(effort, notes) {
        var form = feedbackForm();
        var button = form ? form.querySelector('[data-effort="' + effort + '"]') : null;
        var save = form ? form.querySelector("[data-feedback-save]") : null;
        if (!button || !save) { return false; }
        button.click();
        if (notes) { form.querySelector("textarea").value = notes; } // sin nota, se queda la que hubiera
        save.click();
        return true;
    }

    // Estado que verá el móvil: lo mismo que se ve en la pantalla y los botones que se pueden pulsar.
    function collect() {
        var player = openPlayer();
        if (player) {
            var phase = player.querySelector(".wp-phase");
            var kind = player.getAttribute("data-phase") || "";
            if (phase && phase.classList.contains("is-rest")) { kind = "rest"; }
            if (phase && phase.classList.contains("is-done")) { kind = "done"; }
            var buttons = Array.prototype.filter.call(player.querySelectorAll(".wp-controls button[id]"), visible);
            return {
                open: true,
                signedIn: isSignedIn(),
                kind: kind,
                paused: player.classList.contains("is-paused"),
                phase: text(player, ".wp-phase"),
                title: text(player, ".wp-main h2"),
                pair: text(player, "#wpPair"),
                timer: text(player, ".wp-timer"),
                unit: text(player, ".wp-timer-unit"),
                round: text(player, ".wp-round"),
                next: text(player, ".wp-next"),
                progress: text(player, ".wp-progress-meta"),
                feedback: describeFeedback(),
                buttons: buttons.map(describe)
            };
        }
        var start = document.getElementById("startWorkout") || document.getElementById("itStart");
        var heading = document.querySelector(".app-main h1");
        return {
            open: false,
            signedIn: isSignedIn(),
            title: heading ? heading.textContent.replace(/\s+/g, " ").trim() : document.title,
            feedback: describeFeedback(),
            buttons: visible(start) ? [describe(start)] : []
        };
    }

    // Pulsa el botón pedido por el móvil. La confirmación ya la ha pedido el móvil, así que aquí no se
    // muestra (nadie podría pulsarla en el proyector).
    function execute(command) {
        if (command === "logout") {
            if (!isSignedIn() || leaving) { return false; }
            leaving = true;
            call("SignOutProjector", {}).then(function (result) {
                window.location.href = result.url;
            }, function () { leaving = false; });
            return true;
        }
        // El móvil ha elegido uno de sus entrenamientos: se abre y empieza solo (workout-player.js, ?play=1).
        // El servidor solo la manda si el proyector está con la cuenta del móvil (si no, va por ClaimLogin).
        var openDay = /^openDay:(\d{1,9})$/.exec(command);
        if (openDay) {
            if (!isSignedIn() || leaving) { return false; }
            leaving = true;
            window.location.href = endpoint.replace(/Remote\.aspx$/i, "Day.aspx") + "?id=" + openDay[1] + "&play=1";
            return true;
        }
        var feedback = /^feedback:(\d{1,2}):([\s\S]*)$/.exec(command);
        if (feedback) { return sendFeedback(parseInt(feedback[1], 10), feedback[2]); }
        var button = document.getElementById(command);
        var player = openPlayer();
        var allowed = player
            ? !!button && player.contains(button) && !!button.closest(".wp-controls")
            : !!button && (command === "startWorkout" || command === "itStart");
        if (!allowed || !visible(button)) { return false; }
        var originalConfirm = window.confirm;
        window.confirm = function () { return true; };
        try { button.click(); } finally { window.confirm = originalConfirm; }
        return true;
    }

    // ---------------------------------------------------------------- Código en pantalla

    function ensureBadge() {
        if (badge) { return badge; }
        badge = document.createElement("div");
        badge.className = "remote-badge";
        badge.setAttribute("role", "status");
        badge.innerHTML =
            '<svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="6.5" y="2.5" width="11" height="19" rx="2.5"></rect><path d="M11 18h2"></path></svg>' +
            '<span class="remote-badge-text"><span class="remote-badge-label">Mando desde el móvil</span>' +
            '<strong class="remote-badge-code"></strong></span>';
        badge.title = "En el móvil: inicio de sesión → «Mando del proyector» y escribe este código.";
        return badge;
    }

    function placeBadge() {
        if (!link) { return; }
        var spaced = link.code.split("").join(" ");
        // Tarjeta del inicio de sesión (Login.aspx): ahí el código se ve en grande y sobra el flotante.
        var cards = document.querySelectorAll("[data-remote-code]");
        Array.prototype.forEach.call(cards, function (card) { card.textContent = spaced; });
        var el = ensureBadge();
        el.hidden = cards.length > 0 && !openPlayer();
        el.querySelector(".remote-badge-code").textContent = spaced;
        el.querySelector(".remote-badge-label").textContent = remoteConnected ? "Móvil conectado · código" : "Mando desde el móvil · código";
        el.classList.toggle("is-linked", remoteConnected);
        var player = openPlayer();
        var header = player ? player.querySelector(".wp-header") : null;
        if (header) {
            var anchor = header.querySelector("[data-projector-toggle]");
            if (el.parentNode !== header) { header.insertBefore(el, anchor || null); }
            el.classList.add("is-in-player");
        } else {
            if (el.parentNode !== document.body) { document.body.appendChild(el); }
            el.classList.remove("is-in-player");
        }
    }

    // ---------------------------------------------------------------- Bucle

    function schedule(ms) {
        window.clearTimeout(timerId);
        if (running) { timerId = window.setTimeout(tick, ms); }
    }

    function open() {
        var saved = link || load() || {};
        return call("OpenLink", { code: saved.code || "", token: saved.token || "" }).then(function (result) {
            link = { code: result.code, token: result.token };
            save(link);
            placeBadge();
        });
    }

    // El móvil ha pedido iniciar sesión con su cuenta: se recoge y se abre la app con ella.
    function claimLogin() {
        leaving = true;
        return call("ClaimLogin", { code: link.code, token: link.token }).then(function (result) {
            if (result && result.ok) {
                window.location.href = result.url;
                return;
            }
            leaving = false;
            schedule(SYNC_MS);
        }, function () {
            leaving = false;
            schedule(4000);
        });
    }

    function tick() {
        if (!running || leaving) { return; }
        if (!link) {
            open().then(function () { schedule(50); }, function () { schedule(5000); });
            return;
        }
        call("SyncLink", { code: link.code, token: link.token, state: JSON.stringify(collect()) }).then(function (result) {
            if (!result || !result.ok) {
                // La sesión se perdió (p. ej. reinicio del servidor): se vuelve a abrir con el mismo código si está libre.
                return open().then(function () { schedule(50); });
            }
            remoteConnected = !!result.remote;
            if (result.login) { return claimLogin(); }
            var acted = false;
            (result.commands || []).forEach(function (command) { acted = execute(command) || acted; });
            placeBadge();
            // Tras una orden, se publica enseguida el nuevo estado para que el móvil lo vea al momento.
            schedule(acted ? 150 : SYNC_MS);
        }).catch(function () {
            schedule(4000);
        });
    }

    function start() {
        if (running) { return; }
        running = true;
        tick();
    }

    function stop() {
        if (!running) { return; }
        running = false;
        window.clearTimeout(timerId);
        if (link) { call("CloseLink", { code: link.code, token: link.token }).catch(function () { }); }
        link = null;
        save(null);
        remoteConnected = false;
        if (badge && badge.parentNode) { badge.parentNode.removeChild(badge); }
    }

    function update() {
        if (isProjector()) { start(); } else { stop(); }
    }

    // El modo proyector se activa y desactiva con una clase en <html> (app.js).
    if (window.MutationObserver) {
        new MutationObserver(update).observe(root, { attributes: true, attributeFilter: ["class"] });
    }
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", update);
    } else {
        update();
    }
})();

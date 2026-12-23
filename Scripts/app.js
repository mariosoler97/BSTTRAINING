(function () {
    "use strict";

    window.forjaCheckAll = function (checked) {
        var boxes = document.querySelectorAll(".check-list input[type='checkbox']");
        for (var i = 0; i < boxes.length; i += 1) { boxes[i].checked = checked; }
        document.dispatchEvent(new CustomEvent("bst:checkall"));
    };

    window.forjaToast = function (message, type) {
        var stack = document.getElementById("toastStack");
        if (!stack || !message) { return; }
        var toast = document.createElement("div");
        toast.className = "toast" + (type === "error" ? " is-error" : "");
        toast.textContent = message;
        stack.appendChild(toast);
        window.setTimeout(function () {
            toast.style.opacity = "0";
            toast.style.transform = "translateY(6px)";
            toast.style.transition = "opacity .2s ease, transform .2s ease";
            window.setTimeout(function () { toast.remove(); }, 220);
        }, 4200);
    };

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest("[data-confirm]");
        if (!trigger) { return; }
        var message = trigger.getAttribute("data-confirm");
        if (message && !window.confirm(message)) {
            event.preventDefault();
            event.stopPropagation();
        }
    });

    document.addEventListener("DOMContentLoaded", function () {
        var url = new URL(window.location.href);
        if (url.searchParams.get("created") === "1") {
            var adapt = url.searchParams.get("adapt");
            window.forjaToast(adapt === "up"
                ? "Plan creado. Has cumplido: subimos un poco la intensidad."
                : (adapt === "down" ? "Plan creado con algo menos de carga para recuperar el ritmo." : "Plan semanal creado. ¡A por todas!"));
            url.searchParams.delete("created");
            url.searchParams.delete("adapt");
            window.history.replaceState({}, "", url.pathname + (url.search ? url.search : "") + url.hash);
        }
        if (url.searchParams.get("pwchanged") === "1") {
            window.forjaToast("Contraseña cambiada. ¡Bienvenido de nuevo!");
            url.searchParams.delete("pwchanged");
            window.history.replaceState({}, "", url.pathname + (url.search ? url.search : "") + url.hash);
        }
        if (url.searchParams.get("copied")) {
            window.forjaToast(url.searchParams.get("copied") === "1"
                ? "Semana copiada. Aquí la tienes."
                : "No se pudo copiar: esa semana ya tiene entrenamientos hechos.", url.searchParams.get("copied") === "1" ? undefined : "error");
            url.searchParams.delete("copied");
            window.history.replaceState({}, "", url.pathname + (url.search ? url.search : "") + url.hash);
        }

        var activeNav = document.querySelector(".mobile-tabbar .tab-item.is-active");
        if (activeNav && activeNav.tagName === "A") { activeNav.setAttribute("aria-current", "page"); }

        // «Más» de la barra inferior (0.146): se cierra al elegir, con «Cerrar» o tocando fuera.
        var moreTab = document.querySelector("[data-tab-more]");
        var moreDialog = document.querySelector("[data-tab-more-dialog]");
        if (moreTab && moreDialog) {
            moreTab.addEventListener("click", function () {
                if (typeof moreDialog.showModal === "function") { moreDialog.showModal(); } else { moreDialog.setAttribute("open", ""); }
            });
            moreDialog.addEventListener("click", function (event) {
                if (event.target === moreDialog || event.target.closest("a, button")) {
                    if (typeof moreDialog.close === "function") { moreDialog.close(); } else { moreDialog.removeAttribute("open"); }
                }
            });
        }

        var participants = document.getElementById("participantsSelect");
        if (participants) {
            participants.setAttribute("data-previous", participants.value);
            participants.addEventListener("change", function () {
                if (typeof PageMethods === "undefined" || !PageMethods.SetParticipants) {
                    window.forjaToast("No se pudo guardar el número de personas.", "error");
                    return;
                }
                var dayId = parseInt(participants.getAttribute("data-day-id"), 10);
                var value = parseInt(participants.value, 10);
                var previous = participants.getAttribute("data-previous");
                if (!dayId || !value) { return; }

                participants.disabled = true;
                PageMethods.SetParticipants(dayId, value, function () {
                    participants.disabled = false;
                    participants.setAttribute("data-previous", value);
                    var optionText = participants.options[participants.selectedIndex].text;
                    window.forjaToast(value > 1
                        ? "Entrenamiento para " + optionText + "."
                        : "Entrenamiento individual.");
                }, function (error) {
                    participants.disabled = false;
                    participants.value = previous;
                    var message = "No se pudo guardar el número de personas.";
                    if (error && error.get_message) { message = error.get_message(); }
                    window.forjaToast(message, "error");
                });
            });
        }
    });
})();

// Pantalla siempre encendida (0.76.0): window.bstKeepAwake.acquire("nombre") / release("nombre").
// Se usa en los dos temporizadores y en el mando del móvil. Pide la Wake Lock API y la vuelve a pedir
// al volver a la página (el navegador la suelta al pasar a segundo plano). Si no existe o falla, y
// siempre en iPhone/iPad (en la app instalada no funciona hasta iOS 18.4), reproduce en bucle un vídeo
// diminuto, negro y mudo, que impide que el teléfono se bloquee.
window.bstKeepAwake = (function () {
    "use strict";
    var VIDEO = "data:video/mp4;base64,AAAAIGZ0eXBpc29tAAACAGlzb21pc28yYXZjMW1wNDEAAAM0bW9vdgAAAGxtdmhkAAAAAAAAAAAAAAAAAAAD6AAAB9AAAQAAAQAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAgAAAl50cmFrAAAAXHRraGQAAAADAAAAAAAAAAAAAAABAAAAAAAAB9AAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAABAAAAAABAAAAAQAAAAAAAkZWR0cwAAABxlbHN0AAAAAAAAAAEAAAfQAAAAAAABAAAAAAHWbWRpYQAAACBtZGhkAAAAAAAAAAAAAAAAAABAAAAAgABVxAAAAAAALWhkbHIAAAAAAAAAAHZpZGUAAAAAAAAAAAAAAABWaWRlb0hhbmRsZXIAAAABgW1pbmYAAAAUdm1oZAAAAAEAAAAAAAAAAAAAACRkaW5mAAAAHGRyZWYAAAAAAAAAAQAAAAx1cmwgAAAAAQAAAUFzdGJsAAAAuXN0c2QAAAAAAAAAAQAAAKlhdmMxAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAABAAEABIAAAASAAAAAAAAAABFUxhdmM2My4yNC4xMDAgbGlieDI2NAAAAAAAAAAAAAAAGP//AAAAL2F2Y0MBQsAe/+EAFmdCwB7ZHsBEAAADAAQAAAMAEDxYuSABAAZoy4BlEyAAAAAQcGFzcAAAAAEAAAABAAAAFGJ0cnQAAAAAAAAKmAAAAAAAAAAYc3R0cwAAAAAAAAABAAAABAAAIAAAAAAUc3RzcwAAAAAAAAABAAAAAQAAABxzdHNjAAAAAAAAAAEAAAABAAAABAAAAAEAAAAkc3RzegAAAAAAAAAAAAAABAAAAoYAAAALAAAACwAAAAoAAAAUc3RjbwAAAAAAAAABAAADZAAAAGJ1ZHRhAAAAWm1ldGEAAAAAAAAAIWhkbHIAAAAAAAAAAG1kaXJhcHBsAAAAAAAAAAAAAAAALWlsc3QAAAAlqXRvbwAAAB1kYXRhAAAAAQAAAABMYXZmNjMuMTYuMTAwAAAACGZyZWUAAAKubWRhdAAAAnIGBf//btxF6b3m2Ui3lizYINkj7u94MjY0IC0gY29yZSAxNjUgcjMyMjMgMDQ4MGNiMCAtIEguMjY0L01QRUctNCBBVkMgY29kZWMgLSBDb3B5bGVmdCAyMDAzLTIwMjUgLSBodHRwOi8vd3d3LnZpZGVvbGFuLm9yZy94MjY0Lmh0bWwgLSBvcHRpb25zOiBjYWJhYz0wIHJlZj0zIGRlYmxvY2s9MTotMzotMyBhbmFseXNlPTB4MToweDExMSBtZT1oZXggc3VibWU9NyBwc3k9MSBwc3lfcmQ9Mi4wMDowLjcwIG1peGVkX3JlZj0xIG1lX3JhbmdlPTE2IGNocm9tYV9tZT0xIHRyZWxsaXM9MSA4eDhkY3Q9MCBjcW09MCBkZWFkem9uZT0yMSwxMSBmYXN0X3Bza2lwPTEgY2hyb21hX3FwX29mZnNldD0tNCB0aHJlYWRzPTEgbG9va2FoZWFkX3RocmVhZHM9MSBzbGljZWRfdGhyZWFkcz0wIG5yPTAgZGVjaW1hdGU9MSBpbnRlcmxhY2VkPTAgYmx1cmF5X2NvbXBhdD0wIGNvbnN0cmFpbmVkX2ludHJhPTAgYmZyYW1lcz0wIHdlaWdodHA9MCBrZXlpbnQ9MjUwIGtleWludF9taW49MiBzY2VuZWN1dD00MCBpbnRyYV9yZWZyZXNoPTAgcmNfbG9va2FoZWFkPTQwIHJjPWNyZiBtYnRyZWU9MSBjcmY9NTEuMCBxY29tcD0wLjYwIHFwbWluPTAgcXBtYXg9NjkgcXBzdGVwPTQgaXBfcmF0aW89MS40MCBhcT0xOjEuMjAAgAAAAAxliIQF85yYoAAhf4AAAAAHQZo4C+c6gAAAAAdBmlQC+c6gAAAABkGaYBXOdQ==";
    var owners = {};
    var lock = null;
    var requesting = false;
    var video = null;
    var isIos = /iP(hone|ad|od)/.test(navigator.userAgent) ||
        (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);

    function needed() { return Object.keys(owners).length > 0; }
    function visible() { return document.visibilityState === "visible"; }

    function startVideo() {
        if (!document.body) { return; }
        if (!video) {
            video = document.createElement("video");
            video.setAttribute("playsinline", "");
            video.setAttribute("muted", "");
            video.setAttribute("loop", "");
            video.setAttribute("aria-hidden", "true");
            video.setAttribute("tabindex", "-1");
            video.muted = true;
            video.loop = true;
            video.className = "keep-awake-video";
            video.src = VIDEO;
        }
        if (!video.parentNode) { document.body.appendChild(video); }
        try {
            var playing = video.play();
            if (playing && playing.catch) { playing.catch(function () { /* sin permiso: se reintenta al tocar */ }); }
        } catch (ignore) { /* opcional */ }
    }

    function stopVideo() {
        if (video) { try { video.pause(); } catch (ignore) { /* opcional */ } }
    }

    function request() {
        if (!needed() || !visible()) { return; }
        if (isIos || !("wakeLock" in navigator)) { startVideo(); }
        if (!("wakeLock" in navigator) || lock || requesting) { return; }
        requesting = true;
        try {
            navigator.wakeLock.request("screen").then(function (current) {
                requesting = false;
                if (!needed()) { current.release().catch(function () { }); return; }
                lock = current;
                if (!isIos) { stopVideo(); }
                current.addEventListener("release", function () {
                    if (lock === current) { lock = null; }
                    if (needed() && visible()) { request(); }
                });
            }).catch(function () {
                requesting = false;
                startVideo();
            });
        } catch (ignore) {
            requesting = false;
            startVideo();
        }
    }

    function acquire(owner) {
        owners[owner || "default"] = true;
        request();
    }

    function release(owner) {
        delete owners[owner || "default"];
        if (needed()) { return; }
        if (lock) {
            var current = lock;
            lock = null;
            try { current.release().catch(function () { }); } catch (ignore) { /* opcional */ }
        }
        stopVideo();
    }

    document.addEventListener("visibilitychange", function () {
        if (visible() && needed()) { request(); }
    });
    // Si el vídeo no pudo arrancar sin un toque (algunos navegadores), se reintenta con el primero.
    document.addEventListener("pointerdown", function () {
        if (needed() && video && video.paused && (isIos || !lock)) { startVideo(); }
    }, true);

    return { acquire: acquire, release: release, isActive: needed };
})();

// Tarjetas que se pulsan enteras ([data-card-link], 0.69.0): llevan al enlace [data-card-link-target]
// de dentro, salvo si se pulsa otro enlace o botón de la tarjeta.
document.addEventListener("click", function (e) {
    var card = e.target.closest ? e.target.closest("[data-card-link]") : null;
    if (!card || e.defaultPrevented || e.button !== 0) { return; }
    if (e.target.closest("a, button, input, select, textarea, label, summary")) { return; }
    if (window.getSelection && String(window.getSelection())) { return; }
    var target = card.querySelector("[data-card-link-target]");
    if (!target || !target.href) { return; }
    if (e.ctrlKey || e.metaKey) { window.open(target.href, "_blank"); return; }
    window.location.href = target.href;
});

// Novedades: Site.Master solo pinta la ventana cuando hay versiones nuevas para este usuario.
(function () {
    "use strict";
    var modal = document.getElementById("newsModal");
    if (!modal || !window.bootstrap || !window.bootstrap.Modal) { return; }
    function show() { window.bootstrap.Modal.getOrCreateInstance(modal).show(); }
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", show);
    } else {
        show();
    }
})();
// App instalable (PWA): registro del service worker y botón «Instalar app».
(function () {
    "use strict";
    var standalone = (window.matchMedia && window.matchMedia("(display-mode: standalone)").matches) || window.navigator.standalone === true;

    var swUrl = document.body ? document.body.getAttribute("data-sw") : null;
    var secure = window.location.protocol === "https:" || window.location.hostname === "localhost";
    if (swUrl && secure && "serviceWorker" in navigator) {
        window.addEventListener("load", function () {
            navigator.serviceWorker.register(swUrl, { scope: "/" }).catch(function () { /* la app funciona igual sin él */ });
        });
    }

    // Dentro de la app instalada, «Recordarme» viene marcado (al cerrarla, iOS puede perder la sesión).
    if (standalone) {
        var remember = document.querySelector(".auth-remember input[type=checkbox]");
        if (remember) { remember.checked = true; }
    }

    var box = document.getElementById("pwaInstall");
    var button = document.getElementById("pwaInstallButton");
    var help = document.getElementById("pwaInstallHelp");
    if (!box || !button || standalone) { return; }

    var deferred = null;
    window.addEventListener("beforeinstallprompt", function (event) {
        event.preventDefault();
        deferred = event;
        box.hidden = false;
    });
    window.addEventListener("appinstalled", function () {
        box.hidden = true;
        deferred = null;
        if (window.forjaToast) { window.forjaToast("App instalada. Ya la tienes en tu pantalla de inicio."); }
    });

    // iPhone/iPad (Safari) no tiene diálogo de instalación: se explica cómo hacerlo.
    var ua = navigator.userAgent || "";
    var isIos = /iPhone|iPad|iPod/.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1);
    if (isIos) { box.hidden = false; }

    button.addEventListener("click", function () {
        if (deferred) {
            deferred.prompt();
            deferred.userChoice.then(function () { deferred = null; box.hidden = true; });
            return;
        }
        if (help) { help.hidden = !help.hidden; }
    });
})();
// Tema claro / oscuro / automático (el script del <head> de Site.Master lo aplica antes de pintar).
(function () {
    "use strict";
    var root = document.documentElement;
    var media = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;

    function currentPref() {
        var pref = root.getAttribute("data-theme-pref") || "auto";
        return pref === "light" || pref === "dark" || pref === "gta" ? pref : "auto";
    }

    function apply(pref) {
        var gta = pref === "gta";
        var dark = gta || pref === "dark" || (pref === "auto" && media && media.matches);
        root.setAttribute("data-theme-pref", pref);
        root.setAttribute("data-theme", dark ? "dark" : "light");
        if (gta) { root.setAttribute("data-skin", "gta"); } else { root.removeAttribute("data-skin"); }
        var meta = document.querySelector('meta[name="theme-color"]');
        if (meta) { meta.setAttribute("content", gta ? "#170b2b" : (dark ? "#0b1620" : "#ffffff")); }
        Array.prototype.forEach.call(document.querySelectorAll("[data-theme-choice]"), function (button) {
            var active = button.getAttribute("data-theme-choice") === pref;
            button.classList.toggle("is-active", active);
            button.setAttribute("aria-pressed", active ? "true" : "false");
        });
    }

    document.addEventListener("click", function (event) {
        var button = event.target.closest ? event.target.closest("[data-theme-choice]") : null;
        if (!button) { return; }
        var pref = button.getAttribute("data-theme-choice");
        try { window.localStorage.setItem("bst_theme", pref); } catch (ignore) { /* sin almacenamiento */ }
        apply(pref);
    });

    if (media) {
        var onChange = function () { if (currentPref() === "auto") { apply("auto"); } };
        if (typeof media.addEventListener === "function") { media.addEventListener("change", onChange); }
        else if (typeof media.addListener === "function") { media.addListener(onChange); }
    }

    apply(currentPref());
})();
// Sesiones terminadas sin conexión: se guardan en este dispositivo (localStorage) y se envían solas
// al recuperar la conexión. Cada sesión va marcada con su usuario y solo la envía esa cuenta; el
// servidor evita duplicados (mismo día y misma hora de inicio).
(function () {
    "use strict";
    var KEY = "bst_pending_sessions";
    var MAX_ATTEMPTS = 3;
    var flushing = false;

    function read() {
        try {
            var list = JSON.parse(window.localStorage.getItem(KEY) || "[]");
            return Array.isArray(list) ? list : [];
        } catch (ignore) { return []; }
    }

    function write(list) {
        try {
            if (list.length) { window.localStorage.setItem(KEY, JSON.stringify(list)); }
            else { window.localStorage.removeItem(KEY); }
            return true;
        } catch (ignore) { return false; }
    }

    function currentUser() {
        return document.body ? document.body.getAttribute("data-uid") : null;
    }

    function add(entry) {
        var uid = currentUser();
        if (!uid) { return null; }
        entry.id = Date.now().toString(36) + Math.random().toString(36).slice(2, 8);
        entry.uid = uid;
        entry.queuedAt = new Date().toISOString();
        entry.attempts = 0;
        var list = read();
        list.push(entry);
        return write(list) ? entry.id : null;
    }

    function setFeedback(id, effort, notes) {
        var list = read();
        list.forEach(function (e) { if (e.id === id) { e.effort = effort; e.notes = notes; } });
        return write(list);
    }

    function remove(id) {
        write(read().filter(function (e) { return e.id !== id; }));
    }

    function post(method, payload) {
        return window.fetch("/Day.aspx/" + method, {
            method: "POST",
            credentials: "same-origin",
            redirect: "manual",
            headers: { "Content-Type": "application/json; charset=utf-8" },
            body: JSON.stringify(payload)
        });
    }

    function flush() {
        var uid = currentUser();
        if (flushing || !uid || navigator.onLine === false || !window.fetch) { return Promise.resolve(0); }
        var mine = read().filter(function (e) { return e.uid === uid; });
        if (!mine.length) { return Promise.resolve(0); }
        flushing = true;
        var sent = 0;
        var failed = [];

        function next(i) {
            if (i >= mine.length) { return Promise.resolve(); }
            var e = mine[i];
            // Reanudada (0.137): se suma a la sesión que ya existía.
            return (e.resumeSessionId ? post("ResumeWorkout", {
                dayId: e.dayId, sessionId: e.resumeSessionId, durationSeconds: e.durationSeconds,
                totalSets: e.totalSets, exercisesCompleted: e.exercisesCompleted
            }) : post("CompleteWorkout", {
                dayId: e.dayId, startedAt: e.startedAt, durationSeconds: e.durationSeconds,
                totalSets: e.totalSets, exercisesCompleted: e.exercisesCompleted
            })).then(function (res) {
                // Sin sesión iniciada el servidor redirige al login: se deja para más tarde.
                if (res.type === "opaqueredirect" || res.status === 0 || res.status === 401) { throw new Error("auth"); }
                if (res.ok) {
                    return res.json().then(function (json) {
                        var match = /^ok:(\d+)/.exec(String(json && json.d || ""));
                        if (!match) { throw new Error("respuesta"); }
                        var feedback = e.effort
                            ? post("SaveFeedback", { sessionId: parseInt(match[1], 10), effort: e.effort, notes: e.notes || "" }).catch(function () { })
                            : Promise.resolve();
                        return feedback.then(function () { remove(e.id); sent += 1; });
                    });
                }
                // El servidor la rechaza (p. ej. el día ya no existe): se reintenta un par de veces y se descarta.
                return res.json().catch(function () { return {}; }).then(function (json) {
                    var list = read();
                    list.forEach(function (x) { if (x.id === e.id) { x.attempts = (x.attempts || 0) + 1; e.attempts = x.attempts; } });
                    write(list);
                    if (e.attempts >= MAX_ATTEMPTS) {
                        remove(e.id);
                        failed.push(json && json.Message ? json.Message : "error del servidor");
                    }
                });
            }).then(function () { return next(i + 1); });
        }

        return next(0).catch(function () { /* sin conexión o sin sesión: se reintenta más tarde */ }).then(function () {
            flushing = false;
            if (window.forjaToast) {
                if (sent) { window.forjaToast(sent === 1 ? "Sesión hecha sin conexión guardada en tu historial." : sent + " sesiones hechas sin conexión guardadas en tu historial."); }
                failed.forEach(function (m) { window.forjaToast("No se pudo guardar una sesión hecha sin conexión: " + m, "error"); });
            }
            return sent;
        });
    }

    window.bstPending = {
        add: add,
        setFeedback: setFeedback,
        flush: flush,
        count: function () { var uid = currentUser(); return read().filter(function (e) { return e.uid === uid; }).length; }
    };

    window.addEventListener("online", function () { flush(); });
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", function () { flush(); });
    } else {
        flush();
    }
})();
/* Animaciones: aparición al hacer scroll, contadores de estadísticas y confeti. */
(function () {
    "use strict";

    var reduceMotion = !!(window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches);

    function cssVar(name, fallback) {
        var value = window.getComputedStyle(document.documentElement).getPropertyValue(name);
        return (value && value.trim()) || fallback;
    }

    // Confeti con los colores del tema. Lo lanzan los reproductores al completar una sesión.
    window.bstConfetti = function () {
        if (reduceMotion || !document.body || !Element.prototype.animate) { return; }
        var colors = [cssVar("--accent", "#2c78a6"), cssVar("--sand", "#c5af86"), cssVar("--orange", "#dc6a2c"),
            cssVar("--green", "#2e9a5a"), cssVar("--ocean", "#3b87b4")];
        var layer = document.createElement("div");
        layer.className = "bst-confetti";
        layer.setAttribute("aria-hidden", "true");
        document.body.appendChild(layer);
        var width = window.innerWidth;
        var height = window.innerHeight;
        var count = width < 600 ? 70 : 120;
        var longest = 0;
        for (var i = 0; i < count; i += 1) {
            var piece = document.createElement("i");
            piece.style.background = colors[i % colors.length];
            if (i % 3 === 0) { piece.style.borderRadius = "50%"; piece.style.height = "8px"; }
            layer.appendChild(piece);
            var startX = width * (0.2 + Math.random() * 0.6);
            var startY = height * 0.38;
            var dx = (Math.random() - 0.5) * width * 0.9;
            var peak = -(height * (0.2 + Math.random() * 0.3));
            var endY = height + 40;
            var spin = (Math.random() * 720 + 360) * (Math.random() < 0.5 ? -1 : 1);
            var duration = 1800 + Math.random() * 1400;
            var delay = Math.random() * 180;
            longest = Math.max(longest, duration + delay);
            piece.animate([
                { transform: "translate(" + startX + "px," + startY + "px) rotate(0deg)", opacity: 1 },
                { transform: "translate(" + (startX + dx * 0.6) + "px," + (startY + peak) + "px) rotate(" + (spin / 2) + "deg)", opacity: 1, offset: 0.3 },
                { transform: "translate(" + (startX + dx) + "px," + endY + "px) rotate(" + spin + "deg)", opacity: 0.9 }
            ], { duration: duration, delay: delay, easing: "cubic-bezier(.2,.6,.4,1)", fill: "both" });
        }
        window.setTimeout(function () { layer.remove(); }, longest + 200);
    };

    // Cuenta de 0 al valor en las tarjetas de estadísticas (solo números enteros, con o sin unidad).
    function countUp(el) {
        var text = (el.textContent || "").trim();
        var match = /^(\d{1,7})(\D*)$/.exec(text);
        if (!match) { return; }
        var target = parseInt(match[1], 10);
        var suffix = match[2];
        if (target < 2) { return; }
        var duration = Math.min(1400, 500 + target * 12);
        var start = null;
        el.textContent = "0" + suffix;
        function step(now) {
            if (start === null) { start = now; }
            var t = Math.min(1, (now - start) / duration);
            var eased = 1 - Math.pow(1 - t, 3);
            el.textContent = Math.round(target * eased) + suffix;
            if (t < 1) { window.requestAnimationFrame(step); } else { el.textContent = text; }
        }
        window.requestAnimationFrame(step);
    }

    document.addEventListener("DOMContentLoaded", function () {
        if (reduceMotion || !("IntersectionObserver" in window)) { return; }

        var statObserver = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) { return; }
                statObserver.unobserve(entry.target);
                countUp(entry.target);
            });
        }, { threshold: 0.4 });
        Array.prototype.forEach.call(document.querySelectorAll(".app-main .stat-value"), function (el) {
            statObserver.observe(el);
        });

        // Solo se ocultan los que están por debajo de la pantalla: lo que ya se ve no parpadea.
        var selector = ".app-main .panel, .app-main .stat-card, .app-main .day-card, .app-main .block-card, " +
            ".app-main .equipment-card, .app-main .activity-row, .app-main .history-row, .app-main .calendar-shell";
        var viewport = window.innerHeight || document.documentElement.clientHeight;
        var pending = [];
        Array.prototype.forEach.call(document.querySelectorAll(selector), function (el) {
            if (el.closest(".workout-player, .modal, .reveal")) { return; }
            if (el.getBoundingClientRect().top > viewport) {
                el.classList.add("reveal");
                pending.push(el);
            }
        });
        if (!pending.length) { return; }
        var revealObserver = new IntersectionObserver(function (entries) {
            var shown = 0;
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) { return; }
                revealObserver.unobserve(entry.target);
                entry.target.style.transitionDelay = Math.min(shown, 5) * 70 + "ms";
                entry.target.classList.add("is-in");
                // Al terminar, fuera la clase: el hover de cada tarjeta vuelve a su transición normal.
                (function (el) {
                    window.setTimeout(function () {
                        el.style.animation = "none"; // sin esto volvería a lanzarse la animación de entrada
                        el.classList.remove("reveal", "is-in");
                        el.style.transitionDelay = "";
                    }, 1100);
                })(entry.target);
                shown += 1;
            });
        }, { rootMargin: "0px 0px -8% 0px", threshold: 0.08 });
        pending.forEach(function (el) { revealObserver.observe(el); });
    });
})();

/* Modo proyector: temporizadores y botones más grandes. Se recuerda en este navegador (cookie bst_projector, 1 año);
   el script del <head> de Site.Master lo aplica antes de pintar. */
(function () {
    "use strict";

    var root = document.documentElement;

    function isOn() {
        return root.classList.contains("is-projector");
    }

    function sync() {
        Array.prototype.forEach.call(document.querySelectorAll("[data-projector-toggle]"), function (button) {
            button.setAttribute("aria-pressed", isOn() ? "true" : "false");
            button.classList.toggle("is-active", isOn());
        });
        // Selector del pie: «Normal» / «Proyector».
        Array.prototype.forEach.call(document.querySelectorAll("[data-projector-set]"), function (button) {
            var active = (button.getAttribute("data-projector-set") === "1") === isOn();
            button.setAttribute("aria-pressed", active ? "true" : "false");
            button.classList.toggle("is-active", active);
        });
    }

    function set(on) {
        root.classList.toggle("is-projector", on);
        document.cookie = on
            ? "bst_projector=1; max-age=31536000; path=/; SameSite=Lax"
            : "bst_projector=; max-age=0; path=/; SameSite=Lax";
        sync();
        if (window.forjaToast) {
            window.forjaToast(on
                ? "Modo proyector activado. Este dispositivo lo recordará."
                : "Modo proyector desactivado.");
        }
    }

    document.addEventListener("click", function (event) {
        if (!event.target.closest) { return; }
        var choice = event.target.closest("[data-projector-set]");
        if (choice) {
            event.preventDefault();
            var on = choice.getAttribute("data-projector-set") === "1";
            if (on !== isOn()) { set(on); }
            return;
        }
        var button = event.target.closest("[data-projector-toggle]");
        if (!button) { return; }
        event.preventDefault();
        set(!isOn());
    });

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", sync);
    } else {
        sync();
    }
})();

// Botones de esfuerzo del 1 al 10 (0.148): los usan el mando del móvil y el resumen de un entrenamiento.
// bstEffortPicker(contenedor, alElegir) los crea y devuelve { get, set }.
window.bstEffortPicker = function (container, onPick) {
    "use strict";
    var selected = 0;
    function set(value) {
        selected = value >= 1 && value <= 10 ? value : 0;
        Array.prototype.forEach.call(container.children, function (b) {
            var on = parseInt(b.getAttribute("data-effort"), 10) === selected;
            b.classList.toggle("is-selected", on);
            b.setAttribute("aria-checked", on ? "true" : "false");
        });
    }
    container.textContent = "";
    for (var value = 1; value <= 10; value += 1) {
        var button = document.createElement("button");
        button.type = "button";
        button.className = "wp-effort-btn" + (value >= 8 ? " is-hard" : (value >= 5 ? " is-medium" : " is-easy"));
        button.textContent = String(value);
        button.setAttribute("role", "radio");
        button.setAttribute("aria-checked", "false");
        button.setAttribute("data-effort", String(value));
        container.appendChild(button);
    }
    container.addEventListener("click", function (event) {
        var picked = event.target.closest("[data-effort]");
        if (!picked) { return; }
        set(parseInt(picked.getAttribute("data-effort"), 10));
        if (onPick) { onPick(selected); }
    });
    return { get: function () { return selected; }, set: set };
};

// Hora en formato 24 h debajo de la X de los reproductores, solo en modo proyector (0.55.0).
(function () {
    "use strict";
    function pad(value) { return (value < 10 ? "0" : "") + value; }
    function tick() {
        if (!document.documentElement.classList.contains("is-projector")) { return; }
        var clocks = document.querySelectorAll("[data-player-clock]");
        if (!clocks.length) { return; }
        var now = new Date();
        var text = pad(now.getHours()) + ":" + pad(now.getMinutes());
        Array.prototype.forEach.call(clocks, function (clock) {
            if (clock.textContent !== text) {
                clock.textContent = text;
                clock.setAttribute("datetime", text);
            }
        });
    }
    tick();
    window.setInterval(tick, 1000);
})();

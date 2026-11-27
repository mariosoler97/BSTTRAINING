(function () {
    "use strict";

    window.forjaCheckAll = function (checked) {
        var boxes = document.querySelectorAll(".check-list input[type='checkbox']");
        for (var i = 0; i < boxes.length; i += 1) { boxes[i].checked = checked; }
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
        if (url.searchParams.get("copied")) {
            window.forjaToast(url.searchParams.get("copied") === "1"
                ? "Semana copiada. Aquí la tienes."
                : "No se pudo copiar: la semana siguiente ya tiene sesiones.", url.searchParams.get("copied") === "1" ? undefined : "error");
            url.searchParams.delete("copied");
            window.history.replaceState({}, "", url.pathname + (url.search ? url.search : "") + url.hash);
        }

        var activeNav = document.querySelector(".mobile-tabbar .tab-item.is-active");
        if (activeNav) { activeNav.setAttribute("aria-current", "page"); }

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
        return pref === "light" || pref === "dark" ? pref : "auto";
    }

    function apply(pref) {
        var dark = pref === "dark" || (pref === "auto" && media && media.matches);
        root.setAttribute("data-theme-pref", pref);
        root.setAttribute("data-theme", dark ? "dark" : "light");
        var meta = document.querySelector('meta[name="theme-color"]');
        if (meta) { meta.setAttribute("content", dark ? "#0b1620" : "#ffffff"); }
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
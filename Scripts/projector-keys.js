/*
 * Mando físico del proyector (solo en modo proyector, html.is-projector).
 * Los mandos de los proyectores envían flechas, Enter (OK) y Escape / Atrás. En lugar de mover un cursor,
 * las flechas llevan el foco al botón o enlace más cercano en esa dirección (navegación espacial, como en
 * una tele) y OK lo pulsa. Mientras se usa el mando se oculta el puntero del ratón (html.is-key-nav);
 * vuelve al mover el ratón.
 * Ámbito: si hay una ventana abierta (dialog, modal) o un reproductor a pantalla completa, solo se navega
 * dentro de él. No interfiere con las teclas de los reproductores (espacio = pausa, Escape = cerrar).
 */
(function () {
    "use strict";

    var root = document.documentElement;
    var FOCUSABLE = "a[href], button, input:not([type=hidden]), select, textarea, summary, [tabindex]:not([tabindex='-1'])";
    var DIRECTIONS = { ArrowUp: "up", ArrowDown: "down", ArrowLeft: "left", ArrowRight: "right", Up: "up", Down: "down", Left: "left", Right: "right" };
    var lastMouse = null;

    function enabled() {
        return root.classList.contains("is-projector");
    }

    // Lo que está "encima": la ventana o el reproductor abiertos; si no, la página entera.
    function scope() {
        var dialogs = document.querySelectorAll("dialog[open]");
        if (dialogs.length) { return dialogs[dialogs.length - 1]; }
        var modal = document.querySelector(".modal.show");
        if (modal) { return modal; }
        var viewer = document.querySelector(".media-viewer:not([hidden])");
        if (viewer) { return viewer; }
        var player = document.querySelector(".workout-player:not([hidden])") || document.getElementById("intervalPlayer");
        if (player && !player.hidden) { return player; }
        return document.body;
    }

    // Los chips (casilla invisible + etiqueta) se miden, se ven y se desplazan por su etiqueta.
    function proxy(el) {
        if (el.tagName === "INPUT" && el.labels && el.labels.length) {
            var rect = el.getBoundingClientRect();
            if (rect.width < 4 || rect.height < 4 || parseFloat(window.getComputedStyle(el).opacity || "1") < 0.05) { return el.labels[0]; }
        }
        return el;
    }

    function box(el) {
        return proxy(el).getBoundingClientRect();
    }

    function isVisible(el) {
        if (el.disabled || el.closest("[hidden], [inert], [aria-hidden='true']")) { return false; }
        var target = proxy(el);
        var rect = target.getBoundingClientRect();
        if (rect.width < 4 || rect.height < 4) { return false; }
        // La opacidad no se mira: lo que está por debajo de la pantalla está a 0 hasta que aparece (.reveal).
        var style = window.getComputedStyle(target);
        return style.visibility !== "hidden" && style.display !== "none";
    }

    function candidates(container) {
        return Array.prototype.filter.call(container.querySelectorAll(FOCUSABLE), isVisible);
    }

    function center(rect) {
        return { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 };
    }

    // Hueco entre dos tramos de un eje (0 si se solapan).
    function gap(aStart, aEnd, bStart, bEnd) {
        return Math.max(0, bStart - aEnd, aStart - bEnd);
    }

    // El más cercano en la dirección pedida. La desviación es el hueco en el eje perpendicular (0 si están
    // en la misma fila o columna), así una fila ancha justo debajo gana a un botón pequeño lejano. En
    // horizontal solo cuenta lo que está dentro de un cono de 45°: «derecha» no salta al pie de la página.
    function best(fromRect, list, direction) {
        var from = center(fromRect);
        var horizontal = direction === "left" || direction === "right";
        var winner = null;
        var winnerScore = Infinity;
        list.forEach(function (el) {
            var rect = box(el);
            var to = center(rect);
            var primary;
            if (direction === "right") { if (to.x - from.x <= 2) { return; } primary = rect.left - fromRect.right; }
            else if (direction === "left") { if (to.x - from.x >= -2) { return; } primary = fromRect.left - rect.right; }
            else if (direction === "down") { if (to.y - from.y <= 2) { return; } primary = rect.top - fromRect.bottom; }
            else { if (to.y - from.y >= -2) { return; } primary = fromRect.top - rect.bottom; }
            var distance = Math.max(0, primary);
            var cross = horizontal
                ? gap(fromRect.top, fromRect.bottom, rect.top, rect.bottom)
                : gap(fromRect.left, fromRect.right, rect.left, rect.right);
            if (horizontal && cross > distance * 0.6 + 24) { return; }
            // Desempate: lo más alineado con el centro (p. ej. dos botones debajo, el que está justo debajo).
            var align = horizontal ? Math.abs(to.y - from.y) : Math.abs(to.x - from.x);
            var score = distance + cross * 3 + align * 0.05;
            if (score < winnerScore) { winnerScore = score; winner = el; }
        });
        return winner;
    }

    // Primer foco: el botón principal visible (Comenzar, Empezar…) o el primero que se vea en pantalla.
    function initial(container, list) {
        var selectors = ["#startWorkout", "#itStart", "#wpDone", "#wpFeedbackSave", "#wpPause", "#itPause", ".wp-btn.is-primary", "main .btn-accent, .app-main .btn-accent, .btn-accent"];
        for (var i = 0; i < selectors.length; i += 1) {
            var found = Array.prototype.filter.call(container.querySelectorAll(selectors[i]), function (el) {
                return list.indexOf(el) >= 0 && inViewport(box(el)) && !el.closest(".site-header");
            })[0];
            if (found) { return found; }
        }
        return list.filter(function (el) { return inViewport(box(el)) && !el.closest(".site-header"); })[0] || list[0] || null;
    }

    function inViewport(rect) {
        return rect.bottom > 0 && rect.top < window.innerHeight && rect.right > 0 && rect.left < window.innerWidth;
    }

    function focusEl(el) {
        try { el.focus({ preventScroll: true }); } catch (e) { el.focus(); }
        var rect = box(el);
        if (rect.top < 70 || rect.bottom > window.innerHeight - 20) {
            proxy(el).scrollIntoView({ block: "center", behavior: "smooth" });
        }
    }

    // En los campos de texto las flechas izquierda/derecha mueven el cursor del texto; en las listas cambian la opción.
    function keepsArrows(el, direction) {
        if (!el || !el.tagName) { return false; }
        var tag = el.tagName.toLowerCase();
        if (tag === "select" || tag === "textarea") { return true; }
        if (tag !== "input") { return false; }
        var type = (el.type || "text").toLowerCase();
        if (type === "range" || type === "number" || type === "date" || type === "time") { return true; }
        if (type === "checkbox" || type === "radio" || type === "button" || type === "submit") { return false; }
        return direction === "left" || direction === "right";
    }

    function setKeyNav(on) {
        root.classList.toggle("is-key-nav", on);
    }

    document.addEventListener("keydown", function (event) {
        if (!enabled() || event.altKey || event.ctrlKey || event.metaKey) { return; }
        var direction = DIRECTIONS[event.key];
        var active = document.activeElement;

        if (direction) {
            if (keepsArrows(active, direction)) { return; }
            var container = scope();
            var list = candidates(container);
            if (!list.length) { return; }
            event.preventDefault();
            setKeyNav(true);
            var current = active && active !== document.body && container.contains(active) && list.indexOf(active) >= 0 ? active : null;
            var next = current ? best(box(current), list, direction) : initial(container, list);
            if (next) { focusEl(next); }
            return;
        }

        if (event.key === "Enter") {
            setKeyNav(true);
            // Con el foco detrás de lo que está abierto (p. ej. «Comenzar» bajo el reproductor), OK no lo
            // pulsa: lleva el foco al botón principal de lo abierto.
            var opened = scope();
            if (opened !== document.body && (!active || !opened.contains(active))) {
                event.preventDefault();
                event.stopPropagation();
                var first = initial(opened, candidates(opened));
                if (first) { focusEl(first); }
                return;
            }
            // OK en una casilla o un chip: lo marca (con Enter no lo hacen solos).
            if (active && active.tagName === "INPUT" && (active.type === "checkbox" || active.type === "radio")) {
                event.preventDefault();
                active.click();
            }
        }
    }, true);

    // Al mover el ratón (de verdad, no un evento suelto al hacer scroll) vuelve el puntero.
    document.addEventListener("mousemove", function (event) {
        if (!root.classList.contains("is-key-nav")) { lastMouse = { x: event.clientX, y: event.clientY }; return; }
        if (lastMouse && Math.abs(event.clientX - lastMouse.x) + Math.abs(event.clientY - lastMouse.y) < 6) { return; }
        lastMouse = { x: event.clientX, y: event.clientY };
        setKeyNav(false);
    }, { passive: true });
})();

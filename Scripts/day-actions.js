/*
 * Mover y suspender entrenamientos (Week.aspx, Day.aspx, Calendar.aspx).
 * - [data-day-move]    abre una ventana para elegir la nueva fecha (Day.aspx/MoveDay).
 * - [data-day-suspend] "1" suspende y "0" reactiva (Day.aspx/SetSuspended).
 * - [data-day-delete] elimina un entrenamiento sin hacer, tras confirmarlo (Day.aspx/DeleteDay, 0.100). En la
 *   semana se recarga; desde el propio día se va a su semana.
 * - Calendario: los entrenamientos [data-cal-day] se arrastran a otra casilla [data-cal-date]; en el
 *   móvil, «Mover» ([data-cal-move-mode]) deja tocar el entrenamiento y después el día nuevo.
 * Todos necesitan data-day-id; el servidor comprueba que el día es del usuario y no está hecho.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/day-actions\.js.*$/i, "/Day.aspx") : "Day.aspx";
    var RANGE_DAYS = 60;
    var busy = false;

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
        }).then(function (json) { return json.d || {}; });
    }

    function toast(message, isError) {
        if (window.forjaToast) { window.forjaToast(message, isError ? "error" : ""); } else { window.alert(message); }
    }

    // Tras un cambio se recarga la página; el aviso se enseña al volver y se vuelve al mismo punto de la
    // página (0.95: el navegador no siempre lo recuerda, sobre todo en el iPhone). La usan también
    // day-edit.js y day-swap.js (window.bstDayReload).
    var SCROLL_KEY = "bst_day_scroll";

    function done(message) {
        try {
            if (message) { window.sessionStorage.setItem("bst_day_action", message); }
            window.sessionStorage.setItem(SCROLL_KEY, JSON.stringify({ url: window.location.pathname + window.location.search, y: Math.round(window.scrollY || window.pageYOffset || 0) }));
        } catch (e) { /* sin almacenamiento */ }
        window.location.reload();
    }

    window.bstDayReload = done;

    function restoreScroll() {
        var saved = null;
        try {
            saved = JSON.parse(window.sessionStorage.getItem(SCROLL_KEY) || "null");
            window.sessionStorage.removeItem(SCROLL_KEY);
        } catch (e) { saved = null; }
        if (!saved || saved.url !== window.location.pathname + window.location.search || !(saved.y > 0)) { return; }
        if ("scrollRestoration" in window.history) { window.history.scrollRestoration = "manual"; }
        var go = function () { window.scrollTo(0, saved.y); };
        if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", go); } else { go(); }
        // Otra vez al terminar de cargar (imágenes y fuentes pueden cambiar la altura).
        window.addEventListener("load", go);
    }

    restoreScroll();

    function run(method, data, success) {
        if (busy) { return; }
        busy = true;
        call(method, data).then(function (result) {
            if (result.ok) { done(success); return; }
            busy = false;
            toast(result.message || "No se ha podido hacer el cambio.", true);
        }).catch(function () {
            busy = false;
            toast("No se ha podido guardar. Revisa la conexión.", true);
        });
    }

    function pad(n) { return (n < 10 ? "0" : "") + n; }
    function iso(date) { return date.getFullYear() + "-" + pad(date.getMonth() + 1) + "-" + pad(date.getDate()); }
    function addDays(date, days) { var d = new Date(date.getTime()); d.setDate(d.getDate() + days); return d; }
    function parseIso(value) {
        var parts = String(value || "").split("-");
        return parts.length === 3 ? new Date(+parts[0], +parts[1] - 1, +parts[2]) : new Date();
    }
    function longDate(value) {
        try {
            return parseIso(value).toLocaleDateString("es-ES", { weekday: "long", day: "numeric", month: "long" });
        } catch (e) { return value; }
    }

    function move(dayId, newDate, title) {
        run("MoveDay", { dayId: dayId, newDate: newDate }, "«" + title + "» pasa al " + longDate(newDate) + ".");
    }

    // ---------------------------------------------------------------- Ventana para elegir fecha

    var dialog = null;

    function buildDialog() {
        dialog = document.createElement("dialog");
        dialog.className = "day-move-dialog";
        dialog.innerHTML =
            '<form method="dialog" class="day-move-form">' +
            '  <h2 class="day-move-title"></h2>' +
            '  <p class="day-move-current"></p>' +
            '  <label class="day-move-label" for="dayMoveDate">Nueva fecha</label>' +
            '  <input type="date" id="dayMoveDate" class="form-control day-move-date" required />' +
            '  <div class="day-move-quick" aria-label="Atajos"></div>' +
            '  <p class="day-move-hint">Si ese día es de descanso de la misma semana, se intercambian.</p>' +
            '  <div class="day-move-actions">' +
            '    <button type="button" class="btn btn-ghost" data-move-cancel>Cancelar</button>' +
            '    <button type="submit" class="btn btn-accent" data-move-ok>Mover</button>' +
            '  </div>' +
            '</form>';
        document.body.appendChild(dialog);
        dialog.querySelector("[data-move-cancel]").addEventListener("click", function () { dialog.close(); });
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { dialog.close(); } });
        dialog.querySelector("form").addEventListener("submit", function (event) {
            event.preventDefault();
            var input = dialog.querySelector(".day-move-date");
            if (!input.value) { input.focus(); return; }
            if (input.value === dialog.getAttribute("data-current")) { dialog.close(); return; }
            dialog.close();
            move(dialog.getAttribute("data-day-id"), input.value, dialog.getAttribute("data-title"));
        });
        return dialog;
    }

    function openMoveDialog(trigger) {
        var d = dialog || buildDialog();
        var title = trigger.getAttribute("data-day-title") || "Entrenamiento";
        var current = trigger.getAttribute("data-day-date") || iso(new Date());
        d.setAttribute("data-day-id", trigger.getAttribute("data-day-id"));
        d.setAttribute("data-title", title);
        d.setAttribute("data-current", current);
        d.querySelector(".day-move-title").textContent = "Mover «" + title + "»";
        d.querySelector(".day-move-current").textContent = "Ahora: " + longDate(current) + ".";
        var input = d.querySelector(".day-move-date");
        var today = new Date();
        input.min = iso(addDays(today, -RANGE_DAYS));
        input.max = iso(addDays(today, RANGE_DAYS));
        input.value = current;

        // Atajos: el día anterior y los siguientes al actual.
        var quick = d.querySelector(".day-move-quick");
        quick.textContent = "";
        [-1, 1, 2, 7].forEach(function (offset) {
            var value = iso(addDays(parseIso(current), offset));
            var chip = document.createElement("button");
            chip.type = "button";
            chip.className = "day-move-chip";
            chip.textContent = offset === -1 ? "Un día antes" : offset === 7 ? "Una semana después" : (offset === 1 ? "Un día después" : "Dos días después");
            chip.addEventListener("click", function () { input.value = value; });
            quick.appendChild(chip);
        });

        if (typeof d.showModal === "function") { d.showModal(); } else { d.setAttribute("open", ""); }
        input.focus();
    }

    // ---------------------------------------------------------------- Clics

    document.addEventListener("click", function (event) {
        var moveBtn = event.target.closest("[data-day-move]");
        if (moveBtn) {
            event.preventDefault();
            openMoveDialog(moveBtn);
            return;
        }
        var deleteBtn = event.target.closest("[data-day-delete]");
        if (deleteBtn) {
            event.preventDefault();
            var name = deleteBtn.getAttribute("data-day-title") || "este entrenamiento";
            if (!window.confirm("¿Eliminar «" + name + "»? Se borra con todos sus ejercicios y no se puede deshacer.")) { return; }
            if (busy) { return; }
            busy = true;
            call("DeleteDay", { dayId: deleteBtn.getAttribute("data-day-id") }).then(function (result) {
                if (!result.ok) {
                    busy = false;
                    toast(result.message || "No se ha podido eliminar.", true);
                    return;
                }
                var message = "«" + name + "» eliminado.";
                if (/\/Day\.aspx$/i.test(window.location.pathname) && result.url) {
                    try { window.sessionStorage.setItem("bst_day_action", message); } catch (e) { /* sin almacenamiento */ }
                    window.location.href = result.url;
                    return;
                }
                done(message);
            }).catch(function () {
                busy = false;
                toast("No se ha podido eliminar. Revisa la conexión.", true);
            });
            return;
        }
        var suspendBtn = event.target.closest("[data-day-suspend]");
        if (suspendBtn) {
            event.preventDefault();
            var suspend = suspendBtn.getAttribute("data-day-suspend") === "1";
            var title = suspendBtn.getAttribute("data-day-title") || "este entrenamiento";
            if (suspend && !window.confirm("¿Suspender «" + title + "»? Seguirá en tu semana marcado como suspendido y no contará como pendiente.")) { return; }
            run("SetSuspended", { dayId: suspendBtn.getAttribute("data-day-id"), suspended: suspend },
                suspend ? "«" + title + "» suspendido." : "«" + title + "» vuelve a estar en tu plan.");
        }
    });

    // ---------------------------------------------------------------- Calendario

    var grid = document.querySelector("[data-cal-grid]");
    if (grid) {
        var dragging = null;

        grid.addEventListener("dragstart", function (event) {
            var item = event.target.closest("[data-cal-day]");
            if (!item) { return; }
            dragging = item;
            item.classList.add("is-dragging");
            grid.classList.add("is-dropping");
            event.dataTransfer.effectAllowed = "move";
            try { event.dataTransfer.setData("text/plain", item.getAttribute("data-cal-day")); } catch (e) { /* IE */ }
        });
        grid.addEventListener("dragend", function () {
            if (dragging) { dragging.classList.remove("is-dragging"); }
            dragging = null;
            grid.classList.remove("is-dropping");
            Array.prototype.forEach.call(grid.querySelectorAll(".is-drop-target"), function (c) { c.classList.remove("is-drop-target"); });
        });
        grid.addEventListener("dragover", function (event) {
            var cell = event.target.closest("[data-cal-date]");
            if (!dragging || !cell) { return; }
            event.preventDefault();
            event.dataTransfer.dropEffect = "move";
            Array.prototype.forEach.call(grid.querySelectorAll(".is-drop-target"), function (c) { if (c !== cell) { c.classList.remove("is-drop-target"); } });
            cell.classList.add("is-drop-target");
        });
        grid.addEventListener("drop", function (event) {
            var cell = event.target.closest("[data-cal-date]");
            if (!dragging || !cell) { return; }
            event.preventDefault();
            var item = dragging;
            var target = cell.getAttribute("data-cal-date");
            if (target !== item.getAttribute("data-day-date")) {
                move(item.getAttribute("data-cal-day"), target, item.getAttribute("data-day-title") || "Entrenamiento");
            }
        });

        // Modo «tocar para mover» (sirve también en el móvil, donde no se puede arrastrar).
        var modeBtn = document.querySelector("[data-cal-move-mode]");
        var banner = document.querySelector("[data-cal-move-banner]");
        var bannerText = banner ? banner.querySelector("[data-cal-move-text]") : null;
        var selected = null;
        var modeOn = false;

        function setMode(on) {
            modeOn = on;
            selected = null;
            grid.classList.toggle("is-move-mode", on);
            Array.prototype.forEach.call(grid.querySelectorAll(".is-selected"), function (c) { c.classList.remove("is-selected"); });
            if (banner) { banner.hidden = !on; }
            if (bannerText) { bannerText.textContent = "Toca el entrenamiento que quieres mover."; }
            if (modeBtn) { modeBtn.setAttribute("aria-pressed", on ? "true" : "false"); }
        }

        if (modeBtn) { modeBtn.addEventListener("click", function () { setMode(!modeOn); }); }
        if (banner) {
            var cancel = banner.querySelector("[data-cal-move-cancel]");
            if (cancel) { cancel.addEventListener("click", function () { setMode(false); }); }
        }

        grid.addEventListener("click", function (event) {
            if (!modeOn) { return; }
            var item = event.target.closest("[data-cal-day]");
            if (!selected) {
                event.preventDefault();
                if (!item) { return; }
                selected = item;
                item.classList.add("is-selected");
                if (bannerText) { bannerText.textContent = "Ahora toca el día al que quieres llevar «" + (item.getAttribute("data-day-title") || "") + "»."; }
                return;
            }
            var cell = event.target.closest("[data-cal-date]");
            event.preventDefault();
            if (!cell) { return; }
            if (item === selected) { setMode(true); return; }
            var target = cell.getAttribute("data-cal-date");
            if (target === selected.getAttribute("data-day-date")) { return; }
            move(selected.getAttribute("data-cal-day"), target, selected.getAttribute("data-day-title") || "Entrenamiento");
        });
    }

    // Aviso del último cambio (tras recargar).
    try {
        var pending = window.sessionStorage.getItem("bst_day_action");
        if (pending) {
            window.sessionStorage.removeItem("bst_day_action");
            document.addEventListener("DOMContentLoaded", function () { toast(pending, false); });
            if (document.readyState !== "loading") { toast(pending, false); }
        }
    } catch (e) { /* sin almacenamiento */ }
})();

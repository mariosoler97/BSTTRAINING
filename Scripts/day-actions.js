/*
 * Mover y suspender entrenamientos (Week.aspx, Day.aspx, Calendar.aspx).
 * - [data-day-move]    abre una ventana para elegir la nueva fecha (Day.aspx/MoveDay).
 * - [data-day-suspend] "1" suspende y "0" reactiva (Day.aspx/SetSuspended).
 * - [data-day-copy]    copia un entrenamiento (hecho o no) a otra fecha con la misma ventana (Day.aspx/CopyDay, 0.102).
 * - [data-week-copy-open] abre la ventana «Copiar semana» de Week.aspx ([data-week-copy-dialog], postback).
 * - [data-day-delete] elimina un entrenamiento sin hacer, tras confirmarlo (Day.aspx/DeleteDay, 0.100). En la
 *   semana se recarga; desde el propio día se va a su semana.
 * - Calendario: los entrenamientos [data-cal-day] se arrastran a otra casilla [data-cal-date]; en el
 *   móvil, «Mover» ([data-cal-move-mode]) deja tocar el entrenamiento y después el día nuevo.
 * - [data-more-open]  abre el <dialog class="more-dialog"> de al lado con esas acciones (0.130, solo en el móvil:
 *   en escritorio sus botones están a la vista). Al elegir una se cierra; también tocando fuera o con «Cerrar».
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

    // undo (0.163): clave de «Deshacer» que devuelve el servidor al quitar un ejercicio o un bloque.
    function done(message, undo) {
        try {
            if (undo) { window.sessionStorage.setItem("bst_day_undo", undo); }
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

    function copy(dayId, newDate, title) {
        run("CopyDay", { dayId: dayId, newDate: newDate }, "«" + title + "» copiado al " + longDate(newDate) + ".");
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
            '  <label class="day-move-label" for="dayMoveDate" data-move-label>Nueva fecha</label>' +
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
            if (input.value === dialog.getAttribute("data-current")) {
                if (dialog.getAttribute("data-mode") === "copy") { toast("Elige otro día: este ya tiene este entrenamiento.", true); return; }
                dialog.close();
                return;
            }
            dialog.close();
            var action = dialog.getAttribute("data-mode") === "copy" ? copy : move;
            action(dialog.getAttribute("data-day-id"), input.value, dialog.getAttribute("data-title"));
        });
        return dialog;
    }

    // mode: "move" (mover) o "copy" (copiar a otra fecha; la misma ventana con otros textos).
    function openMoveDialog(trigger, mode) {
        var d = dialog || buildDialog();
        var isCopy = mode === "copy";
        var title = trigger.getAttribute("data-day-title") || "Entrenamiento";
        var current = trigger.getAttribute("data-day-date") || iso(new Date());
        d.setAttribute("data-mode", isCopy ? "copy" : "move");
        d.setAttribute("data-day-id", trigger.getAttribute("data-day-id"));
        d.setAttribute("data-title", title);
        d.setAttribute("data-current", current);
        d.querySelector(".day-move-title").textContent = (isCopy ? "Copiar «" : "Mover «") + title + "»";
        d.querySelector(".day-move-current").textContent = (isCopy ? "Es del " : "Ahora: ") + longDate(current) + ".";
        d.querySelector("[data-move-label]").textContent = isCopy ? "Copiar al día" : "Nueva fecha";
        d.querySelector(".day-move-hint").textContent = isCopy
            ? "Se crea otro entrenamiento igual, con sus ejercicios, series y descansos. Ese día no puede tener ya un entrenamiento."
            : "Si ese día es de descanso de la misma semana, se intercambian.";
        d.querySelector("[data-move-ok]").textContent = isCopy ? "Copiar" : "Mover";
        var input = d.querySelector(".day-move-date");
        var today = new Date();
        input.min = iso(addDays(today, -RANGE_DAYS));
        input.max = iso(addDays(today, RANGE_DAYS));
        // Al copiar se propone la semana siguiente (o mañana si eso queda fuera del margen).
        var proposed = isCopy ? iso(addDays(parseIso(current), 7)) : current;
        if (isCopy && (proposed > input.max || proposed < input.min)) { proposed = iso(addDays(today, 1)); }
        input.value = proposed;

        // Atajos: el día anterior y los siguientes al actual (al copiar, también hoy y mañana).
        var quick = d.querySelector(".day-move-quick");
        quick.textContent = "";
        var chips = isCopy
            ? [["Hoy", iso(today)], ["Mañana", iso(addDays(today, 1))], ["Un día después", iso(addDays(parseIso(current), 1))], ["Una semana después", iso(addDays(parseIso(current), 7))]]
            : [["Un día antes", iso(addDays(parseIso(current), -1))], ["Un día después", iso(addDays(parseIso(current), 1))], ["Dos días después", iso(addDays(parseIso(current), 2))], ["Una semana después", iso(addDays(parseIso(current), 7))]];
        chips.forEach(function (pair) {
            if (isCopy && pair[1] === current) { return; }
            var chip = document.createElement("button");
            chip.type = "button";
            chip.className = "day-move-chip";
            chip.textContent = pair[0];
            chip.addEventListener("click", function () { input.value = pair[1]; });
            quick.appendChild(chip);
        });

        if (typeof d.showModal === "function") { d.showModal(); } else { d.setAttribute("open", ""); }
        input.focus();
    }

    // ---------------------------------------------------------------- Clics

    // 0.145: «Comenzar» fijo en el móvil mientras el botón de la cabecera del día queda fuera de la pantalla.
    (function () {
        var bar = document.querySelector("[data-sticky-start]");
        var target = document.getElementById("resumeWorkout") || document.getElementById("startWorkout");
        if (!bar || !target || !("IntersectionObserver" in window)) { return; }
        bar.querySelector("button").addEventListener("click", function () { target.click(); });
        new IntersectionObserver(function (entries) {
            bar.hidden = entries[entries.length - 1].isIntersecting;
        }, { rootMargin: "-80px 0px 0px 0px" }).observe(target);
    })();

    // Antes que nada: la ventana «⋯» se cierra al elegir una acción, con «Cerrar» o tocando fuera.
    document.addEventListener("click", function (event) {
        var opener = event.target.closest("[data-more-open]");
        if (opener) {
            event.preventDefault();
            var menu = opener.parentNode.querySelector(".more-dialog");
            if (menu && typeof menu.showModal === "function") { menu.showModal(); } else if (menu) { menu.setAttribute("open", ""); }
            return;
        }
        var host = event.target.closest(".more-dialog[open]");
        if (host && (event.target === host || event.target.closest("button, a"))) { host.close(); }
    }, true);

    document.addEventListener("click", function (event) {
        var moveBtn = event.target.closest("[data-day-move]");
        if (moveBtn) {
            event.preventDefault();
            openMoveDialog(moveBtn, "move");
            return;
        }
        var copyBtn = event.target.closest("[data-day-copy]");
        if (copyBtn) {
            event.preventDefault();
            if (!copyBtn.getAttribute("data-day-id")) { return; }
            // Desde el resumen del calendario: se cierra esa ventana antes de abrir la de copiar.
            var host = copyBtn.closest("dialog[open]");
            if (host) { host.close(); }
            openMoveDialog(copyBtn, "copy");
            return;
        }
        var weekCopyOpen = event.target.closest("[data-week-copy-open]");
        if (weekCopyOpen) {
            event.preventDefault();
            var weekDialog = document.querySelector("[data-week-copy-dialog]");
            if (weekDialog && typeof weekDialog.showModal === "function") { weekDialog.showModal(); } else if (weekDialog) { weekDialog.setAttribute("open", ""); }
            return;
        }
        var weekCopyCancel = event.target.closest("[data-week-copy-cancel]");
        if (weekCopyCancel) {
            event.preventDefault();
            var openWeekDialog = weekCopyCancel.closest("dialog");
            if (openWeekDialog) { openWeekDialog.close(); }
            return;
        }
        var weekCopyOk = event.target.closest("[data-week-copy-ok]");
        if (weekCopyOk) {
            var select = document.querySelector("[data-week-copy-select]");
            var option = select && select.options[select.selectedIndex];
            if (option && option.getAttribute("data-has-plan") === "1" &&
                !window.confirm("La semana del " + option.textContent.replace(/ ·.*$/, "") + " ya tiene un plan. ¿Sustituirlo por una copia de esta semana?")) {
                event.preventDefault();
            }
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
            var undo = window.sessionStorage.getItem("bst_day_undo");
            window.sessionStorage.removeItem("bst_day_undo");
            var tell = function () {
                if (!undo || !window.forjaToast) { toast(pending, false); return; }
                window.forjaToast(pending, "", { label: "Deshacer", run: function () { run("Undo", { token: undo }, "Recuperado: está como antes."); } });
            };
            if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", tell); } else { tell(); }
        }
    } catch (e) { /* sin almacenamiento */ }
})();

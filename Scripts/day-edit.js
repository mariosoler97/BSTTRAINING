/*
 * Editar los ejercicios de un día (Day.aspx), solo si todavía no está hecho.
 * - [data-edit-ex]   abre una ventana para cambiar series, repeticiones o segundos y descanso, o quitarlo
 *                    (UpdateExercise, RemoveExercise).
 * - [data-drag-ex]   asa (el número) para ordenar arrastrando dentro del bloque (PlaceExercise) o con ↑/↓
 *                    (MoveExercise) (0.96).
 * - [data-remove-ex] quita el ejercicio desde el listado, tras confirmar (RemoveExercise, 0.95).
 * - [data-block-rest] (select entre bloques) cambia el descanso después del bloque (SetBlockRest, 0.97).
 * - [data-add-block] lista los ejercicios que se pueden añadir a ese bloque (GetAdditions, AddExercise),
 *                    con una búsqueda que filtra al momento por nombre, zona o material (0.94).
 * Tras cada cambio se recarga la página; el aviso lo muestra day-actions.js (sessionStorage bst_day_action).
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/day-edit\.js.*$/i, "/Day.aspx") : "Day.aspx";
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

    function run(method, data, success, onError) {
        if (busy) { return; }
        busy = true;
        call(method, data).then(function (result) {
            if (result.ok) {
                if (window.bstDayReload) { window.bstDayReload(success); return; } // vuelve al mismo punto
                try { window.sessionStorage.setItem("bst_day_action", success); } catch (e) { /* sin almacenamiento */ }
                window.location.reload();
                return;
            }
            busy = false;
            if (onError) { onError(result.message); } else { toast(result.message || "No se ha podido guardar.", true); }
        }).catch(function () {
            busy = false;
            toast("No se ha podido guardar. Revisa la conexión.", true);
        });
    }

    function makeDialog(className, html) {
        var dialog = document.createElement("dialog");
        dialog.className = "day-move-dialog " + className;
        dialog.innerHTML = html;
        document.body.appendChild(dialog);
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { dialog.close(); } });
        Array.prototype.forEach.call(dialog.querySelectorAll("[data-close]"), function (b) {
            b.addEventListener("click", function () { dialog.close(); });
        });
        return dialog;
    }

    function show(dialog) {
        if (typeof dialog.showModal === "function") { dialog.showModal(); } else { dialog.setAttribute("open", ""); }
    }

    // ---------------------------------------------------------------- Editar un ejercicio

    var editDialog = null;
    var current = null;

    function buildEdit() {
        editDialog = makeDialog("ex-edit-dialog",
            '<form method="dialog" class="day-move-form">' +
            '  <span class="eyebrow">Editar ejercicio</span>' +
            '  <h2 class="day-move-title" data-ex-title></h2>' +
            '  <div class="ex-edit-grid">' +
            '    <label class="ex-edit-field"><span class="day-move-label">Series</span>' +
            '      <input type="number" class="form-control" name="sets" min="1" max="10" step="1" required /></label>' +
            '    <label class="ex-edit-field"><span class="day-move-label" data-amount-label>Repeticiones</span>' +
            '      <input type="number" class="form-control" name="amount" min="1" step="1" required /></label>' +
            '    <label class="ex-edit-field"><span class="day-move-label">Descanso (s)</span>' +
            '      <input type="number" class="form-control" name="rest" min="0" max="60" step="5" required /></label>' +
            '  </div>' +
            '  <p class="ex-edit-error" role="alert"></p>' +
            '  <div class="ex-edit-tools">' +
            '    <button type="button" class="day-move-chip is-danger" data-remove>Quitar del entrenamiento</button>' +
            '  </div>' +
            '  <div class="day-move-actions">' +
            '    <button type="button" class="btn btn-ghost" data-close>Cancelar</button>' +
            '    <button type="submit" class="btn btn-accent">Guardar</button>' +
            '  </div>' +
            '</form>');

        var form = editDialog.querySelector("form");
        var error = editDialog.querySelector(".ex-edit-error");
        form.addEventListener("submit", function (event) {
            event.preventDefault();
            if (!form.reportValidity()) { return; }
            error.textContent = "";
            run("UpdateExercise", {
                trainingExerciseId: current.id,
                sets: parseInt(form.elements.sets.value, 10),
                amount: parseInt(form.elements.amount.value, 10),
                restSeconds: parseInt(form.elements.rest.value, 10)
            }, "«" + current.name + "» actualizado.", function (message) { error.textContent = message; });
        });
        editDialog.querySelector("[data-remove]").addEventListener("click", function () {
            if (!window.confirm("¿Quitar «" + current.name + "» de este entrenamiento?")) { return; }
            run("RemoveExercise", { trainingExerciseId: current.id }, "«" + current.name + "» quitado.",
                function (message) { error.textContent = message; });
        });
        return editDialog;
    }

    function openEdit(trigger) {
        var d = editDialog || buildEdit();
        var timed = trigger.getAttribute("data-ex-timed") === "1";
        current = { id: parseInt(trigger.getAttribute("data-edit-ex"), 10), name: trigger.getAttribute("data-ex-name") || "Ejercicio" };
        var form = d.querySelector("form");
        d.querySelector("[data-ex-title]").textContent = current.name;
        d.querySelector("[data-amount-label]").textContent = timed ? "Segundos" : "Repeticiones";
        form.elements.amount.min = timed ? "5" : "1";
        form.elements.amount.max = timed ? "900" : "200";
        form.elements.amount.step = timed ? "5" : "1";
        form.elements.sets.value = trigger.getAttribute("data-ex-sets") || "3";
        form.elements.amount.value = trigger.getAttribute("data-ex-amount") || (timed ? "30" : "10");
        form.elements.rest.value = trigger.getAttribute("data-ex-rest") || "30";
        d.querySelector(".ex-edit-error").textContent = "";
        show(d);
        form.elements.sets.focus();
    }

    // ---------------------------------------------------------------- Añadir a un bloque

    var addDialog = null;
    var addBlockId = 0;

    function buildAdd() {
        addDialog = makeDialog("ex-add-dialog",
            '<div class="day-move-form">' +
            '  <span class="eyebrow">Añadir ejercicio</span>' +
            '  <h2 class="day-move-title" data-add-title></h2>' +
            '  <label class="visually-hidden" for="exAddSearch">Buscar ejercicio</label>' +
            '  <input type="search" id="exAddSearch" class="form-control ex-add-search" data-add-search placeholder="Buscar ejercicio" autocomplete="off" hidden />' +
            '  <p class="swap-state" data-add-state aria-live="polite">Cargando ejercicios…</p>' +
            '  <p class="swap-state" data-add-none hidden>Ningún ejercicio coincide con la búsqueda.</p>' +
            '  <div class="swap-list ex-add-list" data-add-list></div>' +
            '  <div class="day-move-actions"><button type="button" class="btn btn-ghost" data-close>Cerrar</button></div>' +
            '</div>');
        var search = addDialog.querySelector("[data-add-search]");
        search.addEventListener("input", filterAdd);
        search.addEventListener("keydown", function (event) {
            if (event.key !== "Enter") { return; }
            event.preventDefault();
            // Enter con un solo resultado: se añade ese.
            var visible = Array.prototype.filter.call(addDialog.querySelectorAll("[data-add-list] .swap-option"), function (o) { return !o.hidden; });
            if (visible.length === 1) { visible[0].click(); }
        });
        return addDialog;
    }

    // Sin tildes ni mayúsculas; todas las palabras tienen que aparecer (nombre, zona o material).
    function normalize(text) {
        var clean = String(text || "").toLowerCase();
        return clean.normalize ? clean.normalize("NFD").replace(/[\u0300-\u036f]/g, "") : clean;
    }

    function filterAdd() {
        if (!addDialog) { return; }
        var words = normalize(addDialog.querySelector("[data-add-search]").value).split(/\s+/).filter(Boolean);
        var options = addDialog.querySelectorAll("[data-add-list] .swap-option");
        var shown = 0;
        Array.prototype.forEach.call(options, function (option) {
            var text = option.getAttribute("data-search") || "";
            option.hidden = !words.every(function (word) { return text.indexOf(word) >= 0; });
            if (!option.hidden) { shown += 1; }
        });
        addDialog.querySelector("[data-add-none]").hidden = shown > 0 || !options.length;
    }

    function openAdd(trigger) {
        var d = addDialog || buildAdd();
        addBlockId = parseInt(trigger.getAttribute("data-add-block"), 10);
        var blockTitle = trigger.getAttribute("data-block-title") || "el bloque";
        d.querySelector("[data-add-title]").textContent = "A «" + blockTitle + "»";
        var state = d.querySelector("[data-add-state]");
        var list = d.querySelector("[data-add-list]");
        var search = d.querySelector("[data-add-search]");
        state.textContent = "Cargando ejercicios…";
        state.hidden = false;
        list.textContent = "";
        search.value = "";
        search.hidden = true;
        d.querySelector("[data-add-none]").hidden = true;
        show(d);

        call("GetAdditions", { blockId: addBlockId }).then(function (result) {
            if (!result.ok) { state.textContent = result.message; return; }
            if (!result.items.length) { state.textContent = "No quedan más ejercicios de este tipo con tu material."; return; }
            state.hidden = true;
            search.hidden = false;
            // En el móvil no se enfoca solo, para no abrir el teclado encima de la lista.
            if (!document.body.classList.contains("view-mobile")) { search.focus(); }
            result.items.forEach(function (item) {
                var option = document.createElement("button");
                option.type = "button";
                option.className = "swap-option";
                option.setAttribute("data-search", normalize([item.name, item.focus, item.equipment].join(" ")));
                var name = document.createElement("strong");
                name.textContent = item.name;
                var meta = document.createElement("span");
                meta.textContent = [item.focus, item.equipment, item.metric].filter(Boolean).join(" · ");
                option.appendChild(name);
                option.appendChild(meta);
                option.addEventListener("click", function () {
                    run("AddExercise", { blockId: addBlockId, exerciseId: item.id }, "«" + item.name + "» añadido a «" + blockTitle + "».");
                });
                list.appendChild(option);
            });
        }).catch(function () {
            state.textContent = "No se han podido cargar. Revisa la conexión.";
        });
    }

    // ---------------------------------------------------------------- Ordenar arrastrando (0.96)
    // El número de cada ejercicio ([data-drag-ex]) es el asa: se arrastra con el ratón o el dedo dentro de
    // su bloque y al soltar se guarda la posición (PlaceExercise). Con el asa enfocada, ↑/↓ lo suben o bajan.

    var drag = null;
    var DRAG_THRESHOLD = 4;
    var EDGE = 70;

    function rowsOf(list) {
        return Array.prototype.filter.call(list.children, function (el) { return el.classList.contains("exercise-row"); });
    }

    function renumber(list) {
        rowsOf(list).forEach(function (row, index) {
            var label = row.querySelector("[data-drag-number]");
            if (label) { label.textContent = String(index + 1); }
        });
    }

    function placeRow(pointerY) {
        var rows = rowsOf(drag.list);
        for (var i = 0; i < rows.length; i += 1) {
            var other = rows[i];
            if (other === drag.row) { continue; }
            var box = other.getBoundingClientRect();
            var middle = box.top + box.height / 2;
            var before = rows.indexOf(drag.row) > i;
            if (before && pointerY < middle) { drag.list.insertBefore(drag.row, other); return; }
            if (!before && pointerY > middle) { drag.list.insertBefore(drag.row, other.nextSibling); }
        }
    }

    function paintDrag() {
        if (!drag) { return; }
        // Desplazamiento del dedo menos lo que la fila ya se ha movido en la lista y en la página.
        var moved = (drag.row.offsetTop - drag.startTop) - ((window.scrollY || 0) - drag.startScroll);
        drag.row.style.transform = "translateY(" + (drag.lastY - drag.startY - moved) + "px)";
    }

    function autoScroll() {
        if (!drag || !drag.active) { return; }
        var speed = 0;
        if (drag.lastY < EDGE) { speed = -Math.ceil((EDGE - drag.lastY) / 6); }
        else if (drag.lastY > window.innerHeight - EDGE) { speed = Math.ceil((drag.lastY - (window.innerHeight - EDGE)) / 6); }
        if (speed) {
            window.scrollBy(0, speed);
            placeRow(drag.lastY);
            paintDrag();
        }
        drag.frame = window.requestAnimationFrame(autoScroll);
    }

    function startDrag(event, handle) {
        if (busy || (event.pointerType === "mouse" && event.button !== 0)) { return; }
        var row = handle.closest(".exercise-row");
        var list = row && row.parentElement;
        if (!row || !list || rowsOf(list).length < 2) { return; }
        event.preventDefault();
        drag = {
            handle: handle,
            row: row,
            list: list,
            id: parseInt(handle.getAttribute("data-drag-ex"), 10),
            name: handle.getAttribute("data-ex-name") || "Ejercicio",
            from: rowsOf(list).indexOf(row),
            startY: event.clientY,
            lastY: event.clientY,
            startTop: row.offsetTop,
            startScroll: window.scrollY || 0,
            active: false,
            frame: 0
        };
        try { handle.setPointerCapture(event.pointerId); } catch (e) { /* opcional */ }
    }

    function moveDrag(event) {
        if (!drag) { return; }
        drag.lastY = event.clientY;
        if (!drag.active) {
            if (Math.abs(drag.lastY - drag.startY) < DRAG_THRESHOLD) { return; }
            drag.active = true;
            drag.row.classList.add("is-dragging");
            drag.list.classList.add("is-sorting");
            drag.frame = window.requestAnimationFrame(autoScroll);
        }
        event.preventDefault();
        placeRow(drag.lastY);
        paintDrag();
    }

    function endDrag() {
        if (!drag) { return; }
        var d = drag;
        drag = null;
        window.cancelAnimationFrame(d.frame);
        d.row.classList.remove("is-dragging");
        d.list.classList.remove("is-sorting");
        d.row.style.transform = "";
        if (!d.active) { return; }
        var to = rowsOf(d.list).indexOf(d.row);
        renumber(d.list);
        if (to === d.from) { return; }
        run("PlaceExercise", { trainingExerciseId: d.id, position: to + 1 }, "«" + d.name + "» pasa al puesto " + (to + 1) + ".", function (message) {
            toast(message || "No se ha podido cambiar el orden.", true);
            window.location.reload();
        });
    }

    document.addEventListener("pointerdown", function (event) {
        var handle = event.target.closest ? event.target.closest("[data-drag-ex]") : null;
        if (handle) { startDrag(event, handle); }
    });
    document.addEventListener("pointermove", moveDrag, { passive: false });
    document.addEventListener("pointerup", endDrag);
    document.addEventListener("pointercancel", endDrag);

    document.addEventListener("keydown", function (event) {
        var handle = event.target.closest ? event.target.closest("[data-drag-ex]") : null;
        if (!handle || (event.key !== "ArrowUp" && event.key !== "ArrowDown")) { return; }
        event.preventDefault();
        var direction = event.key === "ArrowUp" ? -1 : 1;
        var name = handle.getAttribute("data-ex-name") || "Ejercicio";
        run("MoveExercise", { trainingExerciseId: parseInt(handle.getAttribute("data-drag-ex"), 10), direction: direction },
            "«" + name + "» " + (direction < 0 ? "sube" : "baja") + " un puesto.");
    });

    // ---------------------------------------------------------------- Quitar desde el listado

    function removeFromList(trigger) {
        var id = parseInt(trigger.getAttribute("data-remove-ex"), 10);
        var name = trigger.getAttribute("data-ex-name") || "este ejercicio";
        if (!id || !window.confirm("¿Quitar «" + name + "» de este entrenamiento?")) { return; }
        run("RemoveExercise", { trainingExerciseId: id }, "«" + name + "» quitado.");
    }

    // ---------------------------------------------------------------- Descanso entre bloques (0.97)

    document.addEventListener("change", function (event) {
        var select = event.target.closest ? event.target.closest("[data-block-rest]") : null;
        if (!select) { return; }
        var seconds = parseInt(select.value, 10) || 0;
        var label = select.options[select.selectedIndex] ? select.options[select.selectedIndex].text : "";
        select.disabled = true;
        run("SetBlockRest", { blockId: parseInt(select.getAttribute("data-block-rest"), 10), seconds: seconds },
            seconds > 0 ? "Descanso entre bloques: " + label + "." : "Sin descanso entre esos bloques.",
            function (message) { select.disabled = false; toast(message || "No se ha podido guardar.", true); });
    });

    document.addEventListener("click", function (event) {
        var remove = event.target.closest("[data-remove-ex]");
        if (remove) { event.preventDefault(); removeFromList(remove); return; }
        var edit = event.target.closest("[data-edit-ex]");
        if (edit) { event.preventDefault(); openEdit(edit); return; }
        var add = event.target.closest("[data-add-block]");
        if (add) { event.preventDefault(); openAdd(add); }
    });
})();

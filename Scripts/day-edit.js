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
 * - [data-new-block] (0.119) crea un bloque nuevo al final: nombre, material (por defecto el de la semana) y
 *                    los ejercicios que se pueden hacer con ese material (GetNewBlockCatalog, AddBlock); o
 *                    añade uno de los bloques favoritos (GetFavoriteBlocks, AddFavoriteBlock, 0.136).
 * - [data-rename-block] (0.135) el nombre del bloque: abre una ventana para cambiar su nombre y su material
 *                    (0.139; data-block-mask = el que se ve ahora) (UpdateBlock).
 * - [data-delete-block] (0.140) papelera: elimina el bloque entero, tras confirmar (DeleteBlock).
 * - [data-fav-block] (0.136) estrella: guarda el bloque entero en favoritos o lo quita, sin recargar
 *                    (SetFavoriteBlock); data-fav-key = contenido, igual en los bloques iguales. También en días hechos.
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

    // ---------------------------------------------------------------- Bloque nuevo (0.119)

    var blockDialog = null;
    var blockState = null; // { dayId, picked: [ids en el orden elegido], names: {id: nombre}, request }
    var MAX_BLOCK_EXERCISES = 12;

    function buildBlockDialog(equipment) {
        var chips = equipment.map(function (item) {
            return '<label class="new-block-chip"><input type="checkbox" value="' + item.mask + '" data-nb-mask /> <span></span></label>';
        }).join("");
        blockDialog = makeDialog("ex-add-dialog new-block-dialog",
            '<div class="day-move-form">' +
            '  <span class="eyebrow">Nuevo bloque</span>' +
            '  <h2 class="day-move-title">Añadir bloque</h2>' +
            '  <div class="fav-tabs" role="group" aria-label="Qué bloque añadir">' +
            '    <button type="button" class="fav-tab" data-nb-tab="favorites" aria-pressed="false">Favoritos</button>' +
            '    <button type="button" class="fav-tab" data-nb-tab="new" aria-pressed="false">Crear nuevo</button>' +
            '  </div>' +
            '  <div data-nb-panel="favorites" hidden>' +
            '    <p class="swap-state" data-fav-state aria-live="polite"></p>' +
            '    <ul class="fav-list" data-fav-list></ul>' +
            '    <div class="day-move-actions"><button type="button" class="btn btn-ghost" data-close>Cancelar</button></div>' +
            '  </div>' +
            '  <div data-nb-panel="new">' +
            '  <label class="day-move-label" for="newBlockTitle">Nombre del bloque</label>' +
            '  <input type="text" id="newBlockTitle" class="form-control" maxlength="120" placeholder="Bloque extra" autocomplete="off" data-nb-title />' +
            '  <span class="day-move-label new-block-label">Material</span>' +
            '  <div class="new-block-chips" data-nb-chips>' + chips + '</div>' +
            '  <p class="new-block-hint">Los ejercicios sin material salen siempre.</p>' +
            '  <label class="visually-hidden" for="newBlockSearch">Buscar ejercicio</label>' +
            '  <input type="search" id="newBlockSearch" class="form-control ex-add-search" placeholder="Buscar ejercicio" autocomplete="off" data-nb-search />' +
            '  <p class="swap-state" data-nb-state aria-live="polite"></p>' +
            '  <div class="swap-list ex-add-list new-block-list" data-nb-list></div>' +
            '  <p class="ex-edit-error" role="alert" data-nb-error></p>' +
            '  <div class="day-move-actions">' +
            '    <button type="button" class="btn btn-ghost" data-close>Cancelar</button>' +
            '    <button type="button" class="btn btn-accent" data-nb-ok disabled>Crear bloque</button>' +
            '  </div>' +
            '  </div>' +
            '</div>');
        // Los nombres del material van por textContent (no por HTML).
        Array.prototype.forEach.call(blockDialog.querySelectorAll(".new-block-chip span"), function (span, i) {
            span.textContent = equipment[i].name;
        });
        Array.prototype.forEach.call(blockDialog.querySelectorAll("[data-nb-mask]"), function (box) {
            box.addEventListener("change", loadBlockCatalog);
        });
        blockDialog.querySelector("[data-nb-search]").addEventListener("input", filterBlockList);
        blockDialog.querySelector("[data-nb-ok]").addEventListener("click", createBlock);
        Array.prototype.forEach.call(blockDialog.querySelectorAll("[data-nb-tab]"), function (tab) {
            tab.addEventListener("click", function () { showBlockTab(tab.getAttribute("data-nb-tab")); });
        });
        return blockDialog;
    }

    // ---- Bloques favoritos (0.136)

    function showBlockTab(name) {
        Array.prototype.forEach.call(blockDialog.querySelectorAll("[data-nb-tab]"), function (tab) {
            tab.setAttribute("aria-pressed", tab.getAttribute("data-nb-tab") === name ? "true" : "false");
        });
        Array.prototype.forEach.call(blockDialog.querySelectorAll("[data-nb-panel]"), function (panel) {
            panel.hidden = panel.getAttribute("data-nb-panel") !== name;
        });
    }

    function paintStars(key, on) {
        Array.prototype.forEach.call(document.querySelectorAll("[data-fav-key]"), function (star) {
            if (star.getAttribute("data-fav-key") === key) { star.setAttribute("aria-pressed", on ? "true" : "false"); }
        });
    }

    function toggleFavorite(star) {
        if (star.disabled) { return; }
        var on = star.getAttribute("aria-pressed") !== "true";
        var title = star.getAttribute("data-block-title") || "Bloque";
        star.disabled = true;
        call("SetFavoriteBlock", { blockId: parseInt(star.getAttribute("data-fav-block"), 10), favorite: on }).then(function (result) {
            star.disabled = false;
            if (!result.ok) { toast(result.message || "No se ha podido guardar.", true); return; }
            paintStars(star.getAttribute("data-fav-key"), on);
            toast(on ? "«" + title + "» guardado en favoritos." : "«" + title + "» quitado de favoritos.");
        }).catch(function () {
            star.disabled = false;
            toast("No se ha podido guardar. Revisa la conexión.", true);
        });
    }

    function emptyFavorites() {
        var state = blockDialog.querySelector("[data-fav-state]");
        state.textContent = "Aún no tienes bloques favoritos. Pulsa la estrella de un bloque para guardarlo y añadirlo aquí cuando quieras.";
        state.hidden = false;
    }

    function favoriteRow(item) {
        var row = document.createElement("li");
        row.className = "fav-row";
        var add = document.createElement("button");
        add.type = "button";
        add.className = "swap-option fav-add";
        var name = document.createElement("strong");
        name.textContent = item.title;
        var meta = document.createElement("span");
        meta.textContent = [item.type, item.minutes + " min", item.equipment].filter(Boolean).join(" · ");
        var list = document.createElement("span");
        list.className = "fav-exercises";
        list.textContent = item.exercises.map(function (e) { return e.name + " (" + e.dose + ")"; }).join(", ");
        add.appendChild(name);
        add.appendChild(meta);
        add.appendChild(list);
        add.addEventListener("click", function () {
            run("AddFavoriteBlock", { dayId: blockState.dayId, favoriteBlockId: item.id }, "Bloque «" + item.title + "» añadido.");
        });
        var remove = document.createElement("button");
        remove.type = "button";
        remove.className = "fav-remove";
        remove.title = "Quitar de favoritos";
        remove.setAttribute("aria-label", "Quitar «" + item.title + "» de favoritos");
        remove.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3"></path></svg>';
        remove.addEventListener("click", function () {
            if (!window.confirm("¿Quitar «" + item.title + "» de tus favoritos? Los entrenamientos que ya lo tienen no cambian.")) { return; }
            remove.disabled = true;
            call("DeleteFavoriteBlock", { favoriteBlockId: item.id }).then(function (result) {
                if (!result.ok) { remove.disabled = false; toast(result.message, true); return; }
                var parent = row.parentElement;
                row.remove();
                paintStars(item.key, false);
                if (parent && !parent.children.length) { emptyFavorites(); }
            }).catch(function () {
                remove.disabled = false;
                toast("No se ha podido quitar. Revisa la conexión.", true);
            });
        });
        row.appendChild(add);
        row.appendChild(remove);
        return row;
    }

    function loadFavorites() {
        var state = blockDialog.querySelector("[data-fav-state]");
        var list = blockDialog.querySelector("[data-fav-list]");
        var request = blockState.favRequest = (blockState.favRequest || 0) + 1;
        var owner = blockState;
        list.textContent = "";
        state.textContent = "Cargando favoritos…";
        state.hidden = false;
        call("GetFavoriteBlocks", {}).then(function (result) {
            if (owner !== blockState || request !== owner.favRequest) { return; }
            if (!result.items || !result.items.length) { emptyFavorites(); return; }
            state.hidden = true;
            result.items.forEach(function (item) { list.appendChild(favoriteRow(item)); });
        }).catch(function () {
            if (owner === blockState) { state.textContent = "No se han podido cargar. Revisa la conexión."; }
        });
    }

    // ---- Cambiar el nombre (0.135) y el material (0.139) de un bloque

    var renameDialog = null;
    var renameId = 0;
    var renameMask = 0;    // material que se veía al abrir

    function weekEquipment() {
        var source = document.querySelector("[data-new-block][data-equipment]");
        try { return JSON.parse(source.getAttribute("data-equipment")) || []; } catch (e) { return []; }
    }

    // Material marcado; el que no sale en la lista (desactivado por un administrador) se conserva.
    function renameSelected() {
        var listed = 0;
        var selected = 0;
        Array.prototype.forEach.call(renameDialog.querySelectorAll("[data-rename-mask]"), function (box) {
            var bit = parseInt(box.value, 10) || 0;
            listed |= bit;
            if (box.checked) { selected |= bit; }
        });
        return selected | (renameMask & ~listed);
    }

    function openRename(trigger) {
        if (!renameDialog) {
            var equipment = weekEquipment();
            var chips = equipment.map(function (item) {
                return '<label class="new-block-chip"><input type="checkbox" value="' + (parseInt(item.mask, 10) || 0) + '" data-rename-mask /> <span></span></label>';
            }).join("");
            renameDialog = makeDialog("block-rename-dialog",
                '<form method="dialog" class="day-move-form">' +
                '  <h2 class="day-move-title">Editar bloque</h2>' +
                '  <label class="day-move-label" for="blockRenameInput">Nombre</label>' +
                '  <input type="text" id="blockRenameInput" class="form-control" maxlength="120" autocomplete="off" required data-rename-input />' +
                (chips ? '  <div role="group" aria-labelledby="blockRenameGear">' +
                '  <span class="day-move-label new-block-label" id="blockRenameGear">Material</span>' +
                '  <div class="new-block-chips">' + chips + '</div>' +
                '  <p class="new-block-hint">Es lo que se ve y se dice al llegar al bloque. Sin nada marcado: sin material.</p></div>' : '') +
                '  <p class="ex-edit-error" role="alert" data-rename-error></p>' +
                '  <div class="day-move-actions">' +
                '    <button type="button" class="btn btn-ghost" data-close>Cancelar</button>' +
                '    <button type="submit" class="btn btn-accent">Guardar</button>' +
                '  </div>' +
                '</form>');
            Array.prototype.forEach.call(renameDialog.querySelectorAll(".new-block-chip span"), function (span, i) {
                span.textContent = equipment[i].name;
            });
            renameDialog.querySelector("form").addEventListener("submit", function (event) {
                event.preventDefault();
                var title = renameDialog.querySelector("[data-rename-input]").value.trim();
                var error = renameDialog.querySelector("[data-rename-error]");
                if (!title) { error.textContent = "Escribe un nombre para el bloque."; return; }
                error.textContent = "";
                var mask = renameSelected();
                run("UpdateBlock", { blockId: renameId, title: title, equipmentMask: mask === renameMask ? -1 : mask }, "Bloque «" + title + "» guardado.",
                    function (message) { error.textContent = message || "No se ha podido guardar el bloque."; });
            });
        }
        renameId = parseInt(trigger.getAttribute("data-rename-block"), 10);
        renameMask = parseInt(trigger.getAttribute("data-block-mask"), 10) || 0;
        Array.prototype.forEach.call(renameDialog.querySelectorAll("[data-rename-mask]"), function (box) {
            box.checked = (renameMask & (parseInt(box.value, 10) || 0)) !== 0;
        });
        var input = renameDialog.querySelector("[data-rename-input]");
        input.value = trigger.getAttribute("data-block-title") || "";
        renameDialog.querySelector("[data-rename-error]").textContent = "";
        show(renameDialog);
        input.focus();
        input.select();
    }

    function selectedMask() {
        return Array.prototype.reduce.call(blockDialog.querySelectorAll("[data-nb-mask]:checked"), function (acc, box) {
            return acc | (parseInt(box.value, 10) || 0);
        }, 0);
    }

    function refreshBlockButton() {
        var ok = blockDialog.querySelector("[data-nb-ok]");
        var count = blockState.picked.length;
        ok.disabled = count === 0 || busy;
        ok.textContent = count ? "Crear bloque (" + count + (count === 1 ? " ejercicio)" : " ejercicios)") : "Crear bloque";
    }

    function filterBlockList() {
        var words = normalize(blockDialog.querySelector("[data-nb-search]").value).split(/\s+/).filter(Boolean);
        var shown = 0;
        var options = blockDialog.querySelectorAll("[data-nb-list] .swap-option");
        Array.prototype.forEach.call(options, function (option) {
            var text = option.getAttribute("data-search") || "";
            option.hidden = !words.every(function (word) { return text.indexOf(word) >= 0; });
            if (!option.hidden) { shown += 1; }
        });
        var state = blockDialog.querySelector("[data-nb-state]");
        if (options.length && !shown) { state.textContent = "Ningún ejercicio coincide con la búsqueda."; state.hidden = false; }
        else if (options.length) { state.hidden = true; }
    }

    function loadBlockCatalog() {
        var state = blockDialog.querySelector("[data-nb-state]");
        var list = blockDialog.querySelector("[data-nb-list]");
        var request = ++blockState.request;
        state.textContent = "Cargando ejercicios…";
        state.hidden = false;
        list.textContent = "";
        call("GetNewBlockCatalog", { dayId: blockState.dayId, equipmentMask: selectedMask() }).then(function (result) {
            if (request !== blockState.request) { return; }
            if (!result.ok) { state.textContent = result.message; return; }
            var available = {};
            result.items.forEach(function (item) { available[item.id] = true; });
            // Lo elegido que ya no se puede hacer con este material se quita.
            blockState.picked = blockState.picked.filter(function (id) { return available[id]; });
            if (!result.items.length) { state.textContent = "No hay ejercicios con ese material."; refreshBlockButton(); return; }
            state.hidden = true;
            result.items.forEach(function (item) {
                var option = document.createElement("button");
                option.type = "button";
                option.className = "swap-option new-block-option";
                option.setAttribute("aria-pressed", blockState.picked.indexOf(item.id) >= 0 ? "true" : "false");
                option.setAttribute("data-search", normalize([item.name, item.type, item.focus, item.equipment].join(" ")));
                var name = document.createElement("strong");
                name.textContent = item.name;
                var meta = document.createElement("span");
                meta.textContent = [item.type, item.equipment, item.metric].filter(Boolean).join(" · ");
                option.appendChild(name);
                option.appendChild(meta);
                option.addEventListener("click", function () {
                    var at = blockState.picked.indexOf(item.id);
                    var error = blockDialog.querySelector("[data-nb-error]");
                    error.textContent = "";
                    if (at >= 0) { blockState.picked.splice(at, 1); }
                    else if (blockState.picked.length >= MAX_BLOCK_EXERCISES) { error.textContent = "Como mucho " + MAX_BLOCK_EXERCISES + " ejercicios por bloque."; return; }
                    else { blockState.picked.push(item.id); }
                    option.setAttribute("aria-pressed", at >= 0 ? "false" : "true");
                    refreshBlockButton();
                });
                list.appendChild(option);
            });
            filterBlockList();
            refreshBlockButton();
        }).catch(function () {
            if (request === blockState.request) { state.textContent = "No se han podido cargar. Revisa la conexión."; }
        });
    }

    function createBlock() {
        if (!blockState.picked.length) { return; }
        var title = blockDialog.querySelector("[data-nb-title]").value.trim() || "Bloque extra";
        var error = blockDialog.querySelector("[data-nb-error]");
        error.textContent = "";
        run("AddBlock", { dayId: blockState.dayId, title: title, equipmentMask: selectedMask(), exerciseIds: blockState.picked },
            "Bloque «" + title + "» añadido.", function (message) { error.textContent = message || "No se ha podido crear el bloque."; refreshBlockButton(); });
    }

    function openNewBlock(trigger) {
        var equipment = [];
        try { equipment = JSON.parse(trigger.getAttribute("data-equipment") || "[]") || []; } catch (e) { equipment = []; }
        var d = blockDialog || buildBlockDialog(equipment);
        var weekMask = parseInt(trigger.getAttribute("data-week-mask"), 10) || 0;
        blockState = { dayId: parseInt(trigger.getAttribute("data-new-block"), 10), picked: [], request: blockState ? blockState.request : 0 };
        d.querySelector("[data-nb-title]").value = "";
        d.querySelector("[data-nb-search]").value = "";
        d.querySelector("[data-nb-error]").textContent = "";
        Array.prototype.forEach.call(d.querySelectorAll("[data-nb-mask]"), function (box) {
            box.checked = (weekMask & (parseInt(box.value, 10) || 0)) !== 0;
        });
        refreshBlockButton();
        // Con algún favorito se empieza por ellos; si no, por crear uno.
        showBlockTab(trigger.getAttribute("data-has-favorites") === "1" || document.querySelector('[data-fav-block][aria-pressed="true"]') ? "favorites" : "new");
        show(d);
        loadFavorites();
        loadBlockCatalog();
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

    function deleteBlock(trigger) {
        var id = parseInt(trigger.getAttribute("data-delete-block"), 10);
        var title = trigger.getAttribute("data-block-title") || "este bloque";
        if (!id || !window.confirm("¿Eliminar el bloque «" + title + "» con todos sus ejercicios? No se puede deshacer.")) { return; }
        run("DeleteBlock", { blockId: id }, "Bloque «" + title + "» eliminado.");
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
        if (add) { event.preventDefault(); openAdd(add); return; }
        var newBlock = event.target.closest("[data-new-block]");
        if (newBlock) { event.preventDefault(); openNewBlock(newBlock); return; }
        var trash = event.target.closest("[data-delete-block]");
        if (trash) { event.preventDefault(); deleteBlock(trash); return; }
        var rename = event.target.closest("[data-rename-block]");
        if (rename) { event.preventDefault(); openRename(rename); return; }
        var star = event.target.closest("[data-fav-block]");
        if (star) { event.preventDefault(); toggleFavorite(star); }
    });
})();

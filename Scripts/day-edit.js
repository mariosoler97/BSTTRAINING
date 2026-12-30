/*
 * Editar los ejercicios de un día (Day.aspx), solo si todavía no está hecho.
 * - [data-edit-ex]   abre una ventana para cambiar series, repeticiones o segundos y descanso, o quitarlo
 *                    (UpdateExercise, RemoveExercise). Por repeticiones se elige entre descanso y tiempo límite (0.173:
 *                    se tiene ese tiempo para llegar a las repeticiones; data-ex-cap, 0 = con descanso).
 * - [data-drag-ex]   asa (el número) para ordenar arrastrando dentro del bloque (PlaceExercise) o con ↑/↓
 *                    (MoveExercise) (0.96).
 * - [data-remove-ex] quita el ejercicio desde el listado (RemoveExercise, 0.95). Sin preguntar: el aviso lleva «Deshacer» (0.163).
 * - [data-block-rest] (select entre bloques) cambia el descanso después del bloque (SetBlockRest, 0.97).
 * - [data-add-block] lista los ejercicios que se pueden añadir a ese bloque (GetAdditions, AddExercise),
 *                    con una búsqueda que filtra al momento por nombre, tipo, zona o material (0.94). Desde la
 *                    0.171 salen todos los del catálogo: primero los del tipo del bloque con el material del día.
 * - [data-new-block] (0.119) crea un bloque nuevo al final: nombre, material (por defecto el de la semana) y
 *                    los ejercicios que se pueden hacer con ese material (GetNewBlockCatalog, AddBlock); o
 *                    añade uno de los bloques favoritos (GetFavoriteBlocks, AddFavoriteBlock, 0.136).
 * - [data-rename-block] (0.135) el nombre del bloque: abre una ventana para cambiar su nombre y su material
 *                    (0.139; data-block-mask = el que se ve ahora) (UpdateBlock).
 * - [data-delete-block] (0.140) papelera: elimina el bloque entero (DeleteBlock), también con «Deshacer».
 * - [data-prep-message] (botón junto a esos descansos) abre la ventana del mensaje de la pausa (SetPrepMessage, 0.179).
 * - [data-start-rest] (select antes del primer bloque) cambia la cuenta atrás de antes de empezar (SetStartRest, 0.154).
 * - [data-fav-block] (0.136) estrella: guarda el bloque entero en favoritos o lo quita, sin recargar
 *                    (SetFavoriteBlock); data-fav-key = contenido, igual en los bloques iguales. También en días hechos.
 * Tras cada cambio se recarga la página; el aviso lo muestra day-actions.js (sessionStorage bst_day_action).
 * - Favoritos → lápiz (0.150): nombre, material y ejercicios del favorito, todo en una ventana (GetFavoriteCatalog,
 *                    UpdateFavoriteBlock). Los entrenamientos que ya lo llevan no cambian.
 * - [data-fav-manage] (0.152, AdminFavorites.aspx): la lista de favoritos en la propia página, con búsqueda; tocar
 *                    uno lo edita en vez de añadirlo a un día. [data-fav-new] (0.153) crea uno desde cero con la misma
 *                    ventana (CreateFavoriteBlock).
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
                if (window.bstDayReload) { window.bstDayReload(success, result.undo); return; } // vuelve al mismo punto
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
            '    <div class="fav-tabs ex-edit-mode" role="group" aria-label="Descanso o tiempo límite" data-ex-modes>' +
            '      <button type="button" class="fav-tab" data-ex-mode="rest">Descanso</button>' +
            '      <button type="button" class="fav-tab" data-ex-mode="cap">Tiempo límite</button>' +
            '    </div>' +
            '    <label class="ex-edit-field" data-ex-field="rest"><span class="day-move-label">Descanso (s)</span>' +
            '      <input type="number" class="form-control" name="rest" min="0" max="60" step="5" required /></label>' +
            '    <label class="ex-edit-field" data-ex-field="cap"><span class="day-move-label">Segundos por serie</span>' +
            '      <input type="number" class="form-control" name="cap" min="15" max="300" step="5" required /></label>' +
            '  </div>' +
            '  <p class="ex-edit-hint" data-ex-hint>Haz las que puedas en ese tiempo. Si acabas antes, descansas lo que quede.</p>' +
            '  <label class="ex-edit-all" data-ex-all><input type="checkbox" name="all" /> <span></span></label>' +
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
                restSeconds: parseInt(form.elements.rest.value, 10),
                timeCapSeconds: current.mode === "cap" ? parseInt(form.elements.cap.value, 10) : 0,
                wholeBlock: !editDialog.querySelector("[data-ex-all]").hidden && form.elements.all.checked
            }, "«" + current.name + "» actualizado.", function (message) { error.textContent = message; });
        });
        Array.prototype.forEach.call(editDialog.querySelectorAll("[data-ex-mode]"), function (button) {
            button.addEventListener("click", function () { setEditMode(button.getAttribute("data-ex-mode")); });
        });
        editDialog.querySelector("[data-remove]").addEventListener("click", function () {
            run("RemoveExercise", { trainingExerciseId: current.id }, "«" + current.name + "» quitado.",
                function (message) { error.textContent = message; });
        });
        return editDialog;
    }

    // Descanso o tiempo límite: solo se ve (y se valida) el campo elegido. El otro conserva su valor.
    function setEditMode(mode) {
        var form = editDialog.querySelector("form");
        var cap = mode === "cap";
        current.mode = mode;
        Array.prototype.forEach.call(editDialog.querySelectorAll("[data-ex-mode]"), function (button) {
            button.setAttribute("aria-pressed", button.getAttribute("data-ex-mode") === mode ? "true" : "false");
        });
        editDialog.querySelector('[data-ex-field="rest"]').hidden = cap;
        editDialog.querySelector('[data-ex-field="cap"]').hidden = !cap;
        form.elements.rest.disabled = cap;
        form.elements.cap.disabled = !cap;
        editDialog.querySelector("[data-ex-hint]").hidden = !cap;
        // Para todo el bloque: al poner el límite o al quitarlo de un ejercicio que lo tenía.
        var all = editDialog.querySelector("[data-ex-all]");
        all.hidden = current.others < 1 || (!cap && !current.cap);
        all.querySelector("span").textContent = cap ? "Aplicar a todo el bloque" : "Quitar el límite de todo el bloque";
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
        current.cap = parseInt(trigger.getAttribute("data-ex-cap"), 10) || 0;
        form.elements.cap.value = String(current.cap || 60);
        form.elements.all.checked = false;
        // Los demás ejercicios por repeticiones de su bloque.
        var card = trigger.closest(".block-card");
        current.others = card ? card.querySelectorAll('[data-edit-ex][data-ex-timed="0"]').length - 1 : 0;
        d.querySelector("[data-ex-modes]").hidden = timed;
        d.querySelector(".ex-edit-grid").classList.toggle("has-modes", !timed);
        setEditMode(!timed && current.cap ? "cap" : "rest");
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
        // El título de un grupo se oculta si no le queda ninguno.
        Array.prototype.forEach.call(addDialog.querySelectorAll("[data-add-group]"), function (group) {
            group.hidden = !group.querySelector(".swap-option:not([hidden])");
        });
        addDialog.querySelector("[data-add-none]").hidden = shown > 0 || !options.length;
    }

    function addGroup(list, title) {
        var group = document.createElement("section");
        group.className = "swap-group";
        group.setAttribute("data-add-group", "");
        var heading = document.createElement("h3");
        heading.className = "swap-group-title";
        heading.textContent = title;
        group.appendChild(heading);
        list.appendChild(group);
        return group;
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
            if (!result.items.length) { state.textContent = "No quedan más ejercicios por añadir."; return; }
            state.hidden = true;
            search.hidden = false;
            // En el móvil no se enfoca solo, para no abrir el teclado encima de la lista.
            if (!document.body.classList.contains("view-mobile")) { search.focus(); }
            var groups = {};
            result.items.forEach(function (item) {
                var key = item.recommended ? "first" : "rest";
                if (!groups[key]) { groups[key] = addGroup(list, item.recommended ? "Recomendados para este bloque" : "Todos los demás"); }
                var option = document.createElement("button");
                option.type = "button";
                option.className = "swap-option";
                option.setAttribute("data-search", normalize([item.name, item.type, item.focus, item.equipment].join(" ")));
                var name = document.createElement("strong");
                name.textContent = item.name;
                var meta = document.createElement("span");
                meta.textContent = [item.recommended || item.type === item.focus ? "" : item.type, item.focus, item.equipment, item.metric].filter(Boolean).join(" · ");
                option.appendChild(name);
                option.appendChild(meta);
                option.addEventListener("click", function () {
                    run("AddExercise", { blockId: addBlockId, exerciseId: item.id }, "«" + item.name + "» añadido a «" + blockTitle + "».");
                });
                groups[key].appendChild(option);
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

    var manage = document.querySelector("[data-fav-manage]"); // lista en la página, sin entrenamiento (0.152)

    function favoritesHome() { return manage || blockDialog; }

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
        var state = favoritesHome().querySelector("[data-fav-state]");
        state.textContent = manage
            ? "Aún no tienes bloques favoritos. Pulsa + para crear uno, o la estrella de un bloque en un entrenamiento."
            : "Aún no tienes bloques favoritos. Pulsa la estrella de un bloque para guardarlo y añadirlo aquí cuando quieras.";
        state.hidden = false;
    }

    function filterFavorites() {
        var words = normalize(manage.querySelector("[data-fav-search]").value).split(/\s+/).filter(Boolean);
        var rows = manage.querySelectorAll(".fav-row");
        var shown = 0;
        Array.prototype.forEach.call(rows, function (row) {
            var text = normalize(row.textContent);
            row.hidden = !words.every(function (word) { return text.indexOf(word) >= 0; });
            if (!row.hidden) { shown += 1; }
        });
        if (!rows.length) { return; }
        var state = manage.querySelector("[data-fav-state]");
        state.textContent = "Ningún favorito coincide con la búsqueda.";
        state.hidden = shown > 0;
    }

    function favoriteRow(item) {
        var row = document.createElement("li");
        row.className = "fav-row";
        var add = document.createElement("button");
        add.type = "button";
        add.className = "swap-option fav-add";
        var name = document.createElement("strong");
        name.textContent = item.title;
        // Los de los administradores les salen a todos, con su etiqueta (0.178); en Administración todos son propios.
        if (item.admin && !manage) {
            var tag = document.createElement("span");
            tag.className = "fav-admin";
            tag.textContent = "Admin";
            name.appendChild(document.createTextNode(" "));
            name.appendChild(tag);
        }
        var meta = document.createElement("span");
        meta.textContent = [item.type, item.minutes + " min", item.equipment].filter(Boolean).join(" · ");
        var list = document.createElement("span");
        list.className = "fav-exercises";
        list.textContent = item.exercises.map(function (e) { return e.name + " (" + e.dose + ")"; }).join(", ");
        add.appendChild(name);
        add.appendChild(meta);
        add.appendChild(list);
        if (manage) { add.title = "Editar favorito"; }
        add.addEventListener("click", function () {
            if (manage) { openFavoriteEdit(item); return; }
            run("AddFavoriteBlock", { dayId: blockState.dayId, favoriteBlockId: item.id }, "Bloque «" + item.title + "» añadido.");
        });
        row.appendChild(add);
        if (!item.own) {
            row.classList.add("is-shared");
            return row;
        }
        var edit = document.createElement("button");
        edit.type = "button";
        edit.className = "fav-remove fav-edit";
        edit.title = "Editar favorito";
        edit.setAttribute("aria-label", "Editar «" + item.title + "»");
        edit.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-4-4L4 16v4z"></path><path d="m13.5 6.5 4 4"></path></svg>';
        edit.addEventListener("click", function () { openFavoriteEdit(item); });
        var remove = document.createElement("button");
        remove.type = "button";
        remove.className = "fav-remove";
        remove.title = "Quitar de favoritos";
        remove.setAttribute("aria-label", "Quitar «" + item.title + "» de favoritos");
        remove.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3"></path></svg>';
        remove.addEventListener("click", function () {
            if (!window.confirm("¿Quitar «" + item.title + "» de tus favoritos?" + (item.admin ? " Dejará de salirles a todos." : "") + " Los entrenamientos que ya lo tienen no cambian.")) { return; }
            remove.disabled = true;
            call("DeleteFavoriteBlock", { favoriteBlockId: item.id }).then(function (result) {
                if (!result.ok) { remove.disabled = false; toast(result.message, true); return; }
                var parent = row.parentElement;
                row.remove();
                paintStars(item.key, false);
                if (parent && !parent.children.length) { emptyFavorites(); } else if (manage) { filterFavorites(); }
                if (manage) { toast("«" + item.title + "» quitado de favoritos."); }
            }).catch(function () {
                remove.disabled = false;
                toast("No se ha podido quitar. Revisa la conexión.", true);
            });
        });
        row.appendChild(edit);
        row.appendChild(remove);
        return row;
    }

    function loadFavorites() {
        var state = favoritesHome().querySelector("[data-fav-state]");
        var list = favoritesHome().querySelector("[data-fav-list]");
        var request = blockState.favRequest = (blockState.favRequest || 0) + 1;
        var owner = blockState;
        // En la página, la lista de antes se queda hasta que llega la nueva: así no salta el desplazamiento.
        var keep = manage && list.children.length > 0;
        if (!keep) {
            list.textContent = "";
            state.textContent = "Cargando favoritos…";
            state.hidden = false;
        }
        call("GetFavoriteBlocks", {}).then(function (result) {
            if (owner !== blockState || request !== owner.favRequest) { return; }
            list.textContent = "";
            var items = (result.items || []).filter(function (item) { return item.own || !manage; });
            if (!items.length) { emptyFavorites(); return; }
            state.hidden = true;
            items.forEach(function (item) { list.appendChild(favoriteRow(item)); });
            if (manage) {
                filterFavorites();
            }
        }).catch(function () {
            if (owner !== blockState) { return; }
            state.textContent = "No se han podido cargar. Revisa la conexión.";
            state.hidden = false;
        });
    }

    // ---- Editar un favorito (0.150)

    var favDialog = null;
    var favState = null;    // { id, key, rows: [{ source, exerciseId, name, timed, sets, amount, rest, mask }], manualMask, touched }
    var favCatalog = null;  // Promise con los ejercicios del catálogo

    function icon(path) {
        return '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="' + path + '"></path></svg>';
    }

    function buildFavoriteDialog() {
        var equipment = weekEquipment();
        var chips = equipment.map(function (item) {
            return '<label class="new-block-chip"><input type="checkbox" value="' + (parseInt(item.mask, 10) || 0) + '" data-fe-mask /> <span></span></label>';
        }).join("");
        favDialog = makeDialog("ex-add-dialog new-block-dialog fav-edit-dialog",
            '<form method="dialog" class="day-move-form">' +
            '  <span class="eyebrow">Bloque favorito</span>' +
            '  <h2 class="day-move-title" data-fe-heading>Editar favorito</h2>' +
            '  <label class="day-move-label" for="favEditTitle">Nombre</label>' +
            '  <input type="text" id="favEditTitle" class="form-control" maxlength="120" autocomplete="off" required data-fe-title />' +
            (chips ? '  <div role="group" aria-labelledby="favEditGear"><span class="day-move-label new-block-label" id="favEditGear">Material</span>' +
            '  <div class="new-block-chips">' + chips + '</div></div>' : '') +
            '  <span class="day-move-label new-block-label">Ejercicios</span>' +
            '  <ol class="fav-edit-list" data-fe-list></ol>' +
            '  <button type="button" class="block-add" data-fe-add aria-expanded="false">' + icon("M12 5v14M5 12h14") + ' Añadir ejercicio</button>' +
            '  <div data-fe-picker hidden>' +
            '    <label class="visually-hidden" for="favEditSearch">Buscar ejercicio</label>' +
            '    <input type="search" id="favEditSearch" class="form-control ex-add-search" placeholder="Buscar ejercicio" autocomplete="off" data-fe-search />' +
            '    <p class="swap-state" data-fe-state aria-live="polite"></p>' +
            '    <div class="swap-list ex-add-list" data-fe-options></div>' +
            '  </div>' +
            '  <p class="new-block-hint" data-fe-hint>Los entrenamientos que ya llevan este bloque no cambian.</p>' +
            '  <p class="ex-edit-error" role="alert" data-fe-error></p>' +
            '  <div class="day-move-actions">' +
            '    <button type="button" class="btn btn-ghost" data-close>Cancelar</button>' +
            '    <button type="submit" class="btn btn-accent" data-fe-save>Guardar</button>' +
            '  </div>' +
            '</form>');
        Array.prototype.forEach.call(favDialog.querySelectorAll(".new-block-chip span"), function (span, i) { span.textContent = equipment[i].name; });
        Array.prototype.forEach.call(favDialog.querySelectorAll("[data-fe-mask]"), function (box) {
            box.addEventListener("change", function () {
                var bit = parseInt(box.value, 10) || 0;
                var mask = favoriteMask();
                favState.manualMask = box.checked ? mask | bit : mask & ~bit;
                favState.touched = true;
            });
        });
        favDialog.querySelector("[data-fe-add]").addEventListener("click", function () {
            var picker = favDialog.querySelector("[data-fe-picker]");
            toggleFavoritePicker(picker.hidden);
        });
        var search = favDialog.querySelector("[data-fe-search]");
        search.addEventListener("input", filterFavoriteOptions);
        search.addEventListener("keydown", function (event) { if (event.key === "Enter") { event.preventDefault(); } }); // no guarda el favorito
        favDialog.querySelector("form").addEventListener("submit", function (event) { event.preventDefault(); saveFavorite(); });
    }

    // Material: el elegido a mano o, si es automático, el de los ejercicios que hay ahora.
    function favoriteMask() {
        if (favState.manualMask >= 0) { return favState.manualMask; }
        return favState.rows.reduce(function (acc, row) { return acc | row.mask; }, 0);
    }

    function paintFavoriteMask() {
        var mask = favoriteMask();
        Array.prototype.forEach.call(favDialog.querySelectorAll("[data-fe-mask]"), function (box) {
            box.checked = (mask & (parseInt(box.value, 10) || 0)) !== 0;
        });
    }

    function favoriteField(row, label, name, min, max) {
        var field = document.createElement("label");
        field.className = "ex-edit-field";
        var text = document.createElement("span");
        text.className = "day-move-label";
        text.textContent = label;
        var input = document.createElement("input");
        input.type = "number";
        input.inputMode = "numeric";
        input.className = "form-control";
        input.min = String(min);
        input.max = String(max);
        input.step = "1";
        input.required = true;
        input.value = String(row[name]);
        input.setAttribute("data-fe-field", name);
        input.addEventListener("input", function () { row[name] = parseInt(input.value, 10); });
        field.appendChild(text);
        field.appendChild(input);
        return field;
    }

    // Descanso o tiempo límite de un ejercicio por repeticiones (0.173): el nombre del campo es un desplegable.
    function favoriteRestField(row) {
        var field = document.createElement("div");
        field.className = "ex-edit-field";
        var select = document.createElement("select");
        select.className = "fav-rest-mode";
        select.setAttribute("aria-label", "Descanso o tiempo límite: " + row.name);
        [["rest", "Desc. (s)"], ["cap", "Límite (s)"]].forEach(function (item) {
            var option = document.createElement("option");
            option.value = item[0];
            option.textContent = item[1];
            select.appendChild(option);
        });
        select.value = row.cap ? "cap" : "rest";
        var input = document.createElement("input");
        input.type = "number";
        input.inputMode = "numeric";
        input.className = "form-control";
        input.step = "1";
        input.required = true;
        function paint() {
            var cap = select.value === "cap";
            input.min = cap ? "15" : "0";
            input.max = cap ? "300" : "60";
            input.value = String(cap ? row.cap : row.rest);
            input.setAttribute("aria-label", (cap ? "Tiempo límite" : "Descanso") + " en segundos: " + row.name);
            input.setAttribute("data-fe-field", cap ? "cap" : "rest");
        }
        select.addEventListener("change", function () {
            if (select.value === "cap") { row.cap = row.lastCap || 60; } else { row.lastCap = row.cap; row.cap = 0; }
            paint();
        });
        input.addEventListener("input", function () { row[select.value] = parseInt(input.value, 10); });
        paint();
        field.appendChild(select);
        field.appendChild(input);
        return field;
    }

    function favoriteTool(label, path, disabled, action) {
        var button = document.createElement("button");
        button.type = "button";
        button.className = "fav-remove";
        button.title = label.split(":")[0];
        button.setAttribute("aria-label", label);
        button.disabled = disabled;
        button.innerHTML = icon(path);
        button.addEventListener("click", action);
        return button;
    }

    // focus: { index, tool } para no perder el foco al mover con el teclado.
    function renderFavoriteRows(focus) {
        var list = favDialog.querySelector("[data-fe-list]");
        var rows = favState.rows;
        list.textContent = "";
        rows.forEach(function (row, index) {
            var li = document.createElement("li");
            li.className = "fav-edit-row";
            var head = document.createElement("div");
            head.className = "fav-edit-head";
            var name = document.createElement("strong");
            name.textContent = row.name;
            head.appendChild(name);
            var move = function (step) {
                return function () {
                    rows.splice(index + step, 0, rows.splice(index, 1)[0]);
                    renderFavoriteRows({ index: index + step, tool: step < 0 ? 0 : 1 });
                };
            };
            head.appendChild(favoriteTool("Subir: " + row.name, "M12 19V5M6 11l6-6 6 6", index === 0, move(-1)));
            head.appendChild(favoriteTool("Bajar: " + row.name, "M12 5v14M6 13l6 6 6-6", index === rows.length - 1, move(1)));
            head.appendChild(favoriteTool("Quitar: " + row.name, "M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3", rows.length === 1 && favState.id > 0, function () {
                rows.splice(index, 1);
                renderFavoriteRows();
                filterFavoriteOptions();
            }));
            var grid = document.createElement("div");
            grid.className = "ex-edit-grid";
            grid.appendChild(favoriteField(row, "Series", "sets", 1, 10));
            grid.appendChild(favoriteField(row, row.timed ? "Segundos" : "Reps", "amount", row.timed ? 5 : 1, row.timed ? 900 : 200));
            grid.appendChild(row.timed ? favoriteField(row, "Desc. (s)", "rest", 0, 60) : favoriteRestField(row));
            li.appendChild(head);
            li.appendChild(grid);
            list.appendChild(li);
        });
        if (focus) {
            var tools = list.children[focus.index].querySelectorAll(".fav-remove");
            (tools[focus.tool].disabled ? tools[1 - focus.tool] : tools[focus.tool]).focus();
        }
        paintFavoriteMask();
    }

    function toggleFavoritePicker(on) {
        favDialog.querySelector("[data-fe-picker]").hidden = !on;
        favDialog.querySelector("[data-fe-add]").setAttribute("aria-expanded", on ? "true" : "false");
        if (!on) { return; }
        var state = favDialog.querySelector("[data-fe-state]");
        var options = favDialog.querySelector("[data-fe-options]");
        if (options.children.length) { filterFavoriteOptions(); return; }
        state.textContent = "Cargando ejercicios…";
        state.hidden = false;
        if (!favCatalog) { favCatalog = call("GetFavoriteCatalog", {}); }
        favCatalog.then(function (result) {
            if (options.children.length) { return; }
            result.items.forEach(function (item) {
                var option = document.createElement("button");
                option.type = "button";
                option.className = "swap-option";
                option.setAttribute("data-ex", String(item.id));
                option.setAttribute("data-search", normalize([item.name, item.type, item.focus, item.equipment].join(" ")));
                var name = document.createElement("strong");
                name.textContent = item.name;
                var meta = document.createElement("span");
                meta.textContent = [item.type, item.equipment, item.timed ? "Por tiempo" : "Por repeticiones"].filter(Boolean).join(" · ");
                option.appendChild(name);
                option.appendChild(meta);
                option.addEventListener("click", function () { addFavoriteExercise(item); });
                options.appendChild(option);
            });
            filterFavoriteOptions();
        }).catch(function () {
            favCatalog = null;
            state.textContent = "No se han podido cargar. Revisa la conexión.";
        });
    }

    function filterFavoriteOptions() {
        var words = normalize(favDialog.querySelector("[data-fe-search]").value).split(/\s+/).filter(Boolean);
        var used = {};
        favState.rows.forEach(function (row) { used[row.exerciseId] = true; });
        var options = favDialog.querySelectorAll("[data-fe-options] .swap-option");
        var shown = 0;
        Array.prototype.forEach.call(options, function (option) {
            var text = option.getAttribute("data-search");
            option.hidden = !!used[option.getAttribute("data-ex")] || !words.every(function (word) { return text.indexOf(word) >= 0; });
            if (!option.hidden) { shown += 1; }
        });
        if (!options.length) { return; }
        var state = favDialog.querySelector("[data-fe-state]");
        state.textContent = "Ningún ejercicio coincide con la búsqueda.";
        state.hidden = shown > 0;
    }

    function addFavoriteExercise(item) {
        var error = favDialog.querySelector("[data-fe-error]");
        error.textContent = "";
        if (favState.rows.length >= Math.max(MAX_BLOCK_EXERCISES, favState.originalCount)) {
            error.textContent = "Como mucho " + MAX_BLOCK_EXERCISES + " ejercicios por bloque.";
            return;
        }
        // El material elegido a mano suma el del ejercicio nuevo.
        if (favState.manualMask >= 0) { favState.manualMask |= item.mask; }
        favState.rows.push({ source: 0, exerciseId: item.id, name: item.name, timed: item.timed, sets: item.sets, amount: item.amount, rest: item.rest, cap: 0, mask: item.mask });
        renderFavoriteRows();
        favDialog.querySelector("[data-fe-search]").value = "";
        toggleFavoritePicker(false);
        favDialog.querySelector("[data-fe-list]").lastElementChild.scrollIntoView({ block: "nearest" });
        favDialog.querySelector("[data-fe-add]").focus({ preventScroll: true });
    }

    // Un favorito nuevo (0.153) es uno vacío con id 0.
    function openFavoriteCreate() {
        openFavoriteEdit({ id: 0, key: "", title: "", manualMask: -1, exercises: [] });
        toggleFavoritePicker(true);
    }

    function openFavoriteEdit(item) {
        if (!favDialog) { buildFavoriteDialog(); }
        favDialog.querySelector("[data-fe-heading]").textContent = item.id ? "Editar favorito" : "Nuevo favorito";
        favDialog.querySelector("[data-fe-hint]").hidden = !item.id;
        favState = {
            id: item.id, key: item.key, manualMask: item.manualMask, touched: false, originalCount: item.exercises.length,
            rows: item.exercises.map(function (e) {
                return { source: e.source, exerciseId: e.exerciseId, name: e.name, timed: e.timed, sets: e.sets, amount: e.amount, rest: e.rest, cap: e.cap, mask: e.mask };
            })
        };
        favDialog.querySelector("[data-fe-title]").value = item.title;
        favDialog.querySelector("[data-fe-error]").textContent = "";
        favDialog.querySelector("[data-fe-search]").value = "";
        favDialog.querySelector("[data-fe-save]").disabled = false;
        toggleFavoritePicker(false);
        renderFavoriteRows();
        show(favDialog);
        favDialog.scrollTop = 0;
    }

    function saveFavorite() {
        var form = favDialog.querySelector("form");
        var error = favDialog.querySelector("[data-fe-error]");
        var save = favDialog.querySelector("[data-fe-save]");
        if (save.disabled || !form.reportValidity()) { return; }
        var title = favDialog.querySelector("[data-fe-title]").value.trim();
        if (!title) { error.textContent = "Escribe un nombre para el bloque."; return; }
        var owner = favState;
        if (!owner.rows.length) { error.textContent = "Añade al menos un ejercicio."; return; }
        error.textContent = "";
        save.disabled = true;
        var data = {
            title: title,
            equipmentMask: owner.touched ? favoriteMask() : -1,
            exercises: owner.rows.map(function (r) { return { Source: r.source, ExerciseId: r.exerciseId, Sets: r.sets, Amount: r.amount, Rest: r.rest, TimeCap: r.cap || 0 }; })
        };
        if (owner.id) { data.favoriteBlockId = owner.id; data.key = owner.key; }
        call(owner.id ? "UpdateFavoriteBlock" : "CreateFavoriteBlock", data).then(function (result) {
            if (owner !== favState) { return; }
            save.disabled = false;
            if (!result.ok) { error.textContent = result.message || "No se ha podido guardar."; return; }
            if (owner.id) {
                paintStars(owner.key, false);
                paintStars(result.key, true);
            } else if (manage) {
                manage.querySelector("[data-fav-search]").value = ""; // el nuevo sale el primero, a la vista
            }
            favDialog.close();
            toast("Favorito «" + title + "» " + (owner.id ? "guardado." : "creado."));
            loadFavorites();
        }).catch(function () {
            if (owner !== favState) { return; }
            save.disabled = false;
            error.textContent = "No se ha podido guardar. Revisa la conexión.";
        });
    }

    // ---- Cambiar el nombre (0.135) y el material (0.139) de un bloque

    var renameDialog = null;
    var renameId = 0;
    var renameMask = 0;    // material que se veía al abrir

    function weekEquipment() {
        var source = document.querySelector("[data-new-block][data-equipment], [data-fav-manage][data-equipment]");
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

    // Nombre del entrenamiento (0.160).
    var dayNameDialog = null;

    function openRenameDay(trigger) {
        if (!dayNameDialog) {
            dayNameDialog = makeDialog("block-rename-dialog",
                '<form method="dialog" class="day-move-form">' +
                '  <h2 class="day-move-title">Nombre del entrenamiento</h2>' +
                '  <label class="visually-hidden" for="dayRenameInput">Nombre</label>' +
                '  <input type="text" id="dayRenameInput" class="form-control" maxlength="120" autocomplete="off" required />' +
                '  <p class="ex-edit-error" role="alert"></p>' +
                '  <div class="day-move-actions">' +
                '    <button type="button" class="btn btn-ghost" data-close>Cancelar</button>' +
                '    <button type="submit" class="btn btn-accent">Guardar</button>' +
                '  </div>' +
                '</form>');
            dayNameDialog.querySelector("form").addEventListener("submit", function (event) {
                event.preventDefault();
                var title = dayNameDialog.querySelector("input").value.trim();
                var error = dayNameDialog.querySelector(".ex-edit-error");
                error.textContent = title ? "" : "Escribe un nombre para el entrenamiento.";
                if (!title) { return; }
                run("RenameDay", { dayId: parseInt(trigger.getAttribute("data-rename-day"), 10), title: title }, "Ahora se llama «" + title + "».",
                    function (message) { error.textContent = message || "No se ha podido guardar el nombre."; });
            });
        }
        var input = dayNameDialog.querySelector("input");
        input.value = trigger.getAttribute("data-day-title") || "";
        dayNameDialog.querySelector(".ex-edit-error").textContent = "";
        show(dayNameDialog);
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
        if (!id) { return; }
        run("RemoveExercise", { trainingExerciseId: id }, "«" + name + "» quitado.");
    }

    function deleteBlock(trigger) {
        var id = parseInt(trigger.getAttribute("data-delete-block"), 10);
        var title = trigger.getAttribute("data-block-title") || "este bloque";
        if (!id) { return; }
        run("DeleteBlock", { blockId: id }, "Bloque «" + title + "» eliminado.");
    }

    // ---------------------------------------------------------------- Descanso entre bloques (0.97)

    document.addEventListener("change", function (event) {
        var select = event.target.closest ? event.target.closest("[data-block-rest], [data-start-rest]") : null;
        if (!select) { return; }
        var seconds = parseInt(select.value, 10) || 0;
        var label = select.options[select.selectedIndex] ? select.options[select.selectedIndex].text : "";
        var row = select.closest(".block-rest");
        var hidden = seconds === 0 && row && row.querySelector(".block-msg.is-set") ? " Sin pausa, su mensaje no se verá." : "";
        select.disabled = true;
        if (select.hasAttribute("data-start-rest")) {
            run("SetStartRest", { dayId: parseInt(select.getAttribute("data-start-rest"), 10), seconds: seconds },
                seconds > 0 ? "Antes de empezar: " + label + "." : "El primer bloque empezará sin espera." + hidden,
                function (message) { select.disabled = false; toast(message || "No se ha podido guardar.", true); });
            return;
        }
        run("SetBlockRest", { blockId: parseInt(select.getAttribute("data-block-rest"), 10), seconds: seconds },
            seconds > 0 ? "Descanso entre bloques: " + label + "." : "Sin descanso entre esos bloques." + hidden,
            function (message) { select.disabled = false; toast(message || "No se ha podido guardar.", true); });
    });

    // ---------------------------------------------------------------- Mensaje de la pausa (0.179)
    // Se ve en el reproductor durante el descanso de antes del bloque. Los predeterminados tienen audio (Content/voz).

    var PREP_MESSAGES = ["Ponerse las vendas", "Ponerse los guantes", "Quitarse los guantes", "Ponerse el casco y el bucal", "Beber agua"];
    var HIDDEN_MESSAGE = " Con esta pausa a cero no se verá: elige un tiempo.";
    var messageDialog = null;
    var messageTrigger = null;

    function pauseIsOff(row) {
        var select = row && row.querySelector("select");
        return !!select && (parseInt(select.value, 10) || 0) === 0;
    }

    function saveMessage(text) {
        var error = messageDialog.querySelector(".ex-edit-error");
        error.textContent = "";
        run("SetPrepMessage", { blockId: parseInt(messageTrigger.getAttribute("data-prep-message"), 10), message: text },
            text ? "Mensaje guardado: «" + text + "»." + (pauseIsOff(messageTrigger.closest(".block-rest")) ? HIDDEN_MESSAGE : "") : "Mensaje quitado.",
            function (message) { error.textContent = message || "No se ha podido guardar."; });
    }

    function buildMessage() {
        messageDialog = makeDialog("prep-dialog",
            '<form method="dialog" class="day-move-form">' +
            '  <h2 class="day-move-title">Mensaje de la pausa</h2>' +
            '  <p class="day-move-current">Se verá en grande durante la pausa, con el material y los ejercicios que vienen.</p>' +
            '  <div class="prep-options" role="group" aria-label="Mensajes predeterminados"></div>' +
            '  <label class="day-move-label" for="prepText">Otro mensaje</label>' +
            '  <input type="text" id="prepText" class="form-control" maxlength="60" autocomplete="off" placeholder="Escribe el tuyo" />' +
            '  <p class="ex-edit-error" role="alert"></p>' +
            '  <div class="day-move-actions">' +
            '    <button type="button" class="btn btn-ghost prep-clear" data-clear aria-label="Quitar el mensaje">Quitar</button>' +
            '    <button type="button" class="btn btn-ghost" data-close>Cancelar</button>' +
            '    <button type="submit" class="btn btn-accent">Guardar</button>' +
            '  </div>' +
            '</form>');
        var options = messageDialog.querySelector(".prep-options");
        PREP_MESSAGES.forEach(function (text) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "prep-option";
            button.textContent = text;
            button.addEventListener("click", function () { saveMessage(text); });
            options.appendChild(button);
        });
        messageDialog.querySelector("[data-clear]").addEventListener("click", function () { saveMessage(""); });
        messageDialog.querySelector("form").addEventListener("submit", function (event) {
            event.preventDefault();
            var text = messageDialog.querySelector("#prepText").value.replace(/\s+/g, " ").trim();
            if (!text && !messageTrigger.getAttribute("data-message")) {
                messageDialog.querySelector(".ex-edit-error").textContent = "Elige un mensaje o escribe el tuyo.";
                return;
            }
            // Con un predeterminado puesto y nada escrito, «Guardar» lo deja como está (para quitarlo, «Quitar»).
            if (!text && PREP_MESSAGES.indexOf(messageTrigger.getAttribute("data-message")) >= 0) {
                messageDialog.close();
                return;
            }
            saveMessage(text);
        });
    }

    function openMessage(trigger) {
        if (!messageDialog) { buildMessage(); }
        messageTrigger = trigger;
        var text = trigger.getAttribute("data-message") || "";
        var isPreset = PREP_MESSAGES.indexOf(text) >= 0;
        Array.prototype.forEach.call(messageDialog.querySelectorAll(".prep-option"), function (button) {
            button.setAttribute("aria-pressed", button.textContent === text ? "true" : "false");
        });
        messageDialog.querySelector("#prepText").value = isPreset ? "" : text;
        messageDialog.querySelector("[data-clear]").hidden = !text;
        messageDialog.querySelector(".ex-edit-error").textContent = "";
        show(messageDialog);
    }

    document.addEventListener("click", function (event) {
        var prep = event.target.closest("[data-prep-message]");
        if (prep) { event.preventDefault(); openMessage(prep); return; }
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
        var dayName = event.target.closest("[data-rename-day]");
        if (dayName) { event.preventDefault(); openRenameDay(dayName); return; }
        var rename = event.target.closest("[data-rename-block]");
        if (rename) { event.preventDefault(); openRename(rename); return; }
        var star = event.target.closest("[data-fav-block]");
        if (star) { event.preventDefault(); toggleFavorite(star); }
    });

    // ---------------------------------------------------------------- Favoritos en administración (0.152)

    if (manage) {
        var manageSearch = manage.querySelector("[data-fav-search]");
        manageSearch.addEventListener("input", filterFavorites);
        manageSearch.addEventListener("keydown", function (event) { if (event.key === "Enter") { event.preventDefault(); } }); // no envía el formulario
        var createButton = document.querySelector("[data-fav-new]");
        if (createButton) { createButton.addEventListener("click", openFavoriteCreate); }
        blockState = { dayId: 0 };
        loadFavorites();
    }
})();

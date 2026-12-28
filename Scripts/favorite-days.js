/*
 * Días favoritos (0.161): entrenamientos enteros guardados por el usuario (PageMethods de Day.aspx).
 * - [data-fav-day] (Day.aspx): «Guardar día» / «Día guardado» (0.164; data-saved) guarda el día o lo quita, sin recargar.
 * - window.bstFavoriteDays.load(box, onPick): llena la lista de box ([data-fd-list], [data-fd-state]); al tocar un día
 *   llama a onPick(item) (calendar-add.js lo pone en la fecha) o, sin onPick, lo abre para verlo y cambiarle el nombre.
 * - [data-fd-manage] y [data-fav-section] (AdminFavorites.aspx): apartados «Bloques» y «Días», con búsqueda.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/favorite-days\.js.*$/i, "/Day.aspx") : "Day.aspx";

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

    function normalize(text) {
        return String(text || "").toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "");
    }

    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (tag === "button") { node.type = "button"; }
        if (className) { node.className = className; }
        if (text) { node.textContent = text; }
        return node;
    }

    function iconButton(className, label, title, paths, onClick) {
        var button = el("button", className);
        button.title = title;
        button.setAttribute("aria-label", label);
        button.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="' + paths + '"></path></svg>';
        button.addEventListener("click", onClick);
        return button;
    }

    // ---- Estrella del entrenamiento

    document.addEventListener("click", function (event) {
        var star = event.target.closest ? event.target.closest("[data-fav-day]") : null;
        if (!star || star.disabled) { return; }
        event.preventDefault();
        var on = star.getAttribute("data-saved") !== "1";
        var title = star.getAttribute("data-day-title") || "Entrenamiento";
        star.disabled = true;
        call("SetFavoriteDay", { dayId: parseInt(star.getAttribute("data-fav-day"), 10), favorite: on }).then(function (result) {
            star.disabled = false;
            if (!result.ok) { toast(result.message || "No se ha podido guardar.", true); return; }
            star.setAttribute("data-saved", on ? "1" : "0");
            star.querySelector("[data-fav-label]").textContent = on ? "Día guardado" : "Guardar día";
            toast(on ? "«" + title + "» guardado en días favoritos. Para repetirlo: «Añadir entrenamiento» → «Favoritos»." : "«" + title + "» quitado de días favoritos.");
        }).catch(function () {
            star.disabled = false;
            toast("No se ha podido guardar. Revisa la conexión.", true);
        });
    });

    // ---- Ver un día favorito y cambiarle el nombre

    var dialog = null;
    var editing = null; // { item, done }

    function openEdit(item, done) {
        if (!dialog) {
            dialog = el("dialog", "day-move-dialog fav-day-dialog");
            dialog.innerHTML =
                '<form method="dialog" class="day-move-form">' +
                '  <span class="eyebrow">Día favorito</span>' +
                '  <label class="day-move-label" for="favDayTitle">Nombre</label>' +
                '  <input type="text" id="favDayTitle" class="form-control" maxlength="120" autocomplete="off" required />' +
                '  <div class="fav-day-blocks"></div>' +
                '  <p class="ex-edit-error" role="alert"></p>' +
                '  <div class="day-move-actions">' +
                '    <button type="button" class="btn btn-ghost" data-close>Cerrar</button>' +
                '    <button type="submit" class="btn btn-accent">Guardar nombre</button>' +
                '  </div>' +
                '</form>';
            document.body.appendChild(dialog);
            dialog.addEventListener("click", function (event) {
                if (event.target === dialog || event.target.closest("[data-close]")) { dialog.close(); }
            });
            dialog.querySelector("form").addEventListener("submit", function (event) {
                event.preventDefault();
                var title = dialog.querySelector("input").value.trim();
                var error = dialog.querySelector(".ex-edit-error");
                var save = dialog.querySelector("[type=submit]");
                error.textContent = title ? "" : "Escribe un nombre para el entrenamiento.";
                if (!title || save.disabled) { return; }
                save.disabled = true;
                call("RenameFavoriteDay", { favoriteDayId: editing.item.id, title: title }).then(function (result) {
                    save.disabled = false;
                    if (!result.ok) { error.textContent = result.message || "No se ha podido guardar."; return; }
                    dialog.close();
                    toast("«" + title + "» guardado.");
                    editing.done();
                }).catch(function () {
                    save.disabled = false;
                    error.textContent = "No se ha podido guardar. Revisa la conexión.";
                });
            });
        }
        editing = { item: item, done: done };
        dialog.querySelector("input").value = item.title;
        dialog.querySelector(".ex-edit-error").textContent = "";
        var box = dialog.querySelector(".fav-day-blocks");
        box.textContent = "";
        item.blocks.forEach(function (block) {
            box.appendChild(el("h3", "", block.title));
            var list = el("ul");
            block.exercises.forEach(function (text) { list.appendChild(el("li", "", text)); });
            box.appendChild(list);
        });
        if (typeof dialog.showModal === "function") { dialog.showModal(); } else { dialog.setAttribute("open", ""); }
    }

    // ---- Lista

    function showState(box, text) {
        var state = box.querySelector("[data-fd-state]");
        state.textContent = text;
        state.hidden = !text;
    }

    function showEmpty(box) {
        showState(box, "Aún no tienes días favoritos. Abre un entrenamiento y pulsa la estrella junto a su nombre para guardarlo entero.");
    }

    function filter(box) {
        var search = box.querySelector("[data-fd-search]");
        var rows = box.querySelectorAll(".fav-row");
        if (!search || !rows.length) { return; }
        var words = normalize(search.value).split(/\s+/).filter(Boolean);
        var shown = 0;
        Array.prototype.forEach.call(rows, function (row) {
            var text = normalize(row.textContent);
            row.hidden = !words.every(function (word) { return text.indexOf(word) >= 0; });
            if (!row.hidden) { shown += 1; }
        });
        showState(box, shown ? "" : "Ningún favorito coincide con la búsqueda.");
    }

    function rowOf(box, item, onPick) {
        var row = el("li", "fav-row");
        var reload = function () { load(box, onPick); };
        var edit = function () { openEdit(item, reload); };
        var main = el("button", "swap-option fav-add");
        var name = el("strong", "", item.title);
        // Los de los administradores les salen a todos, con su etiqueta (0.178); en Administración todos son propios.
        if (item.admin && onPick) {
            name.appendChild(document.createTextNode(" "));
            name.appendChild(el("span", "fav-admin", "Admin"));
        }
        main.appendChild(name);
        main.appendChild(el("span", "", [item.blocks.length + (item.blocks.length === 1 ? " bloque" : " bloques"), item.minutes + " min", item.equipment].filter(Boolean).join(" · ")));
        main.appendChild(el("span", "fav-exercises", item.blocks.map(function (b) { return b.title; }).join(", ")));
        // Los ejercicios no se ven en la lista, pero se pueden buscar.
        main.appendChild(el("span", "visually-hidden", item.blocks.map(function (b) { return b.exercises.join(", "); }).join(", ")));
        main.addEventListener("click", onPick ? function () { onPick(item); } : edit);
        row.appendChild(main);
        if (!item.own) {
            row.classList.add("is-shared");
            return row;
        }
        row.appendChild(iconButton("fav-remove fav-edit", "Ver «" + item.title + "» y cambiar su nombre", "Ver y cambiar el nombre", "M4 20h4l10.5-10.5a2.1 2.1 0 0 0-4-4L4 16v4zM13.5 6.5l4 4", edit));
        var remove = iconButton("fav-remove", "Quitar «" + item.title + "» de favoritos", "Quitar de favoritos", "M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3", function () {
            if (!window.confirm("¿Quitar «" + item.title + "» de tus días favoritos?" + (item.admin ? " Dejará de salirles a todos." : "") + " Los entrenamientos de tu calendario no cambian.")) { return; }
            remove.disabled = true;
            call("DeleteFavoriteDay", { favoriteDayId: item.id }).then(function (result) {
                if (!result.ok) { remove.disabled = false; toast(result.message, true); return; }
                row.remove();
                if (box.querySelector(".fav-row")) { filter(box); } else { showEmpty(box); }
                toast("«" + item.title + "» quitado de favoritos.");
            }).catch(function () {
                remove.disabled = false;
                toast("No se ha podido quitar. Revisa la conexión.", true);
            });
        });
        row.appendChild(remove);
        return row;
    }

    function load(box, onPick) {
        var list = box.querySelector("[data-fd-list]");
        if (!list.children.length) { showState(box, "Cargando favoritos…"); }
        call("GetFavoriteDays", {}).then(function (result) {
            list.textContent = "";
            var items = (result.items || []).filter(function (item) { return item.own || onPick; });
            if (!items.length) { showEmpty(box); return; }
            showState(box, "");
            items.forEach(function (item) { list.appendChild(rowOf(box, item, onPick)); });
            filter(box);
        }).catch(function () { showState(box, "No se han podido cargar. Revisa la conexión."); });
    }

    window.bstFavoriteDays = { load: load };

    // ---- Administración

    var manage = document.querySelector("[data-fd-manage]");
    if (manage) {
        var blocks = document.querySelector("[data-fav-manage]");
        var tabs = document.querySelectorAll("[data-fav-section]");
        var search = manage.querySelector("[data-fd-search]");
        search.addEventListener("input", function () { filter(manage); });
        search.addEventListener("keydown", function (event) { if (event.key === "Enter") { event.preventDefault(); } }); // no envía el formulario
        Array.prototype.forEach.call(tabs, function (tab) {
            tab.addEventListener("click", function () {
                var days = tab.getAttribute("data-fav-section") === "days";
                Array.prototype.forEach.call(tabs, function (t) { t.setAttribute("aria-pressed", t === tab ? "true" : "false"); });
                manage.hidden = !days;
                blocks.hidden = days;
                if (days) { load(manage); }
            });
        });
    }
})();

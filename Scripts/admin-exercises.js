/*
 * Catálogo de ejercicios del admin (AdminExercises.aspx).
 * - [data-ex-toggle] activa o desactiva el ejercicio sin recargar (AdminExercises.aspx/SetActive): la
 *   fila se queda donde está, marcada como «Inactivo», y no se pierde el scroll.
 * - [data-ex-delete] lo elimina del catálogo tras confirmar (AdminExercises.aspx/Delete, 0.92): los
 *   planes donde ya estaba no cambian.
 * - [data-ex-filter] filtran la lista al momento, sin recargar (0.93): búsqueda por nombre, tipo,
 *   material y estado.
 * - En el móvil (0.159) los desplegables están ocultos: [data-ex-filter-open] abre una ventana con sus
 *   opciones como botones y los filtros puestos salen como etiquetas que se quitan al tocarlas. Los
 *   desplegables siguen guardando el valor (también entre postbacks).
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/admin-exercises\.js.*$/i, "/AdminExercises.aspx") : "AdminExercises.aspx";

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

    // Mismo texto que AdminExercises.BindList: «N ejercicios · M inactivos».
    function updateCount() {
        var count = document.querySelector("[data-ex-count]");
        if (!count) { return; }
        var rows = document.querySelectorAll("[data-ex-row]");
        var total = 0;
        var inactive = 0;
        Array.prototype.forEach.call(rows, function (row) {
            if (row.hidden) { return; }
            total += 1;
            if (row.classList.contains("is-disabled")) { inactive += 1; }
        });
        count.textContent = total + " ejercicios" + (inactive > 0 ? " · " + inactive + " inactivos" : "");
    }

    function paintRow(row, active) {
        row.classList.toggle("is-disabled", !active);
        var tag = row.querySelector("[data-ex-inactive-tag]");
        if (tag) { tag.hidden = active; }
        var button = row.querySelector("[data-ex-toggle]");
        if (button) {
            button.setAttribute("data-active", active ? "1" : "0");
            button.textContent = active ? "Desactivar" : "Activar";
            button.classList.toggle("btn-danger-ghost", active);
        }
    }

    document.addEventListener("click", function (event) {
        var button = event.target.closest ? event.target.closest("[data-ex-toggle]") : null;
        if (!button || button.disabled) { return; }
        event.preventDefault();
        var row = button.closest("[data-ex-row]");
        var id = parseInt(button.getAttribute("data-id"), 10);
        if (!row || !id) { return; }
        var activate = button.getAttribute("data-active") !== "1";
        button.disabled = true;
        call("SetActive", { exerciseId: id, active: activate }).then(function (result) {
            if (!result.ok) { toast(result.message || "No se pudo cambiar el ejercicio.", true); return; }
            paintRow(row, !!result.active);
            updateCount();
            toast(result.message);
        }).catch(function () {
            toast("No se pudo cambiar el ejercicio. Revisa la conexión.", true);
        }).then(function () {
            button.disabled = false;
        });
    });

    // Eliminar del todo (AdminExercises.aspx/Delete): se pide confirmación y la fila desaparece.
    document.addEventListener("click", function (event) {
        var button = event.target.closest ? event.target.closest("[data-ex-delete]") : null;
        if (!button || button.disabled) { return; }
        event.preventDefault();
        var row = button.closest("[data-ex-row]");
        var id = parseInt(button.getAttribute("data-id"), 10);
        if (!row || !id) { return; }
        var name = button.getAttribute("data-name") || "este ejercicio";
        var used = parseInt(button.getAttribute("data-used"), 10) || 0;
        var question = "¿Eliminar «" + name + "» del catálogo? No se puede deshacer." +
            (used === 1 ? "\n\nEl plan donde ya está no cambia: lo sigue teniendo." : "") +
            (used > 1 ? "\n\nLos " + used + " planes donde ya está no cambian: lo siguen teniendo." : "") +
            "\n\nSi solo quieres que no salga en los planes nuevos, usa «Desactivar».";
        if (!window.confirm(question)) { return; }
        button.disabled = true;
        call("Delete", { exerciseId: id }).then(function (result) {
            if (!result.ok) { toast(result.message || "No se pudo eliminar el ejercicio.", true); return; }
            row.remove();
            updateCount();
            toast(result.message);
        }).catch(function () {
            toast("No se pudo eliminar el ejercicio. Revisa la conexión.", true);
        }).then(function () {
            button.disabled = false;
        });
    });

    // Filtros al momento (0.93): nombre (sin tildes ni mayúsculas), tipo, material y estado. Los valores
    // de los desplegables los conserva el servidor entre postbacks, así que se aplican también al cargar.
    function normalize(text) {
        var clean = String(text || "").toLowerCase();
        return clean.normalize ? clean.normalize("NFD").replace(/[\u0300-\u036f]/g, "") : clean;
    }

    function value(selector) {
        var field = document.querySelector(selector);
        return field ? field.value : "";
    }

    function applyFilters() {
        var words = normalize(value("[data-ex-filter='search']")).split(/\s+/).filter(Boolean);
        var type = value("[data-ex-filter='type']");
        var material = value("[data-ex-filter='equipment']");
        var status = value("[data-ex-filter='status']");
        var materialMask = parseInt(material, 10);
        var shown = 0;
        Array.prototype.forEach.call(document.querySelectorAll("[data-ex-row]"), function (row) {
            var name = normalize(row.getAttribute("data-name"));
            var mask = parseInt(row.getAttribute("data-mask"), 10) || 0;
            var active = !row.classList.contains("is-disabled");
            var visible = words.every(function (word) { return name.indexOf(word) >= 0; }) &&
                (!type || row.getAttribute("data-type") === type) &&
                (material === "" || (materialMask === 0 ? mask === 0 : (mask & materialMask) === materialMask)) &&
                (!status || (status === "active") === active);
            row.hidden = !visible;
            if (visible) { shown += 1; }
        });
        var empty = document.querySelector("[data-ex-empty]");
        if (empty) { empty.hidden = shown > 0; }
        updateCount();
        paintFilters(shown);
    }

    // ---- Filtros en el móvil (0.159) ----
    var sheet = null;
    var groups = [["type", "Tipo"], ["equipment", "Material"], ["status", "Estado"]];

    function selectOf(key) { return document.querySelector("[data-ex-filter='" + key + "']"); }

    function setFilter(key, newValue) {
        selectOf(key).value = newValue;
        applyFilters();
    }

    function element(tag, className, text) {
        var node = document.createElement(tag);
        if (tag === "button") { node.type = "button"; }
        if (className) { node.className = className; }
        if (text) { node.textContent = text; }
        return node;
    }

    function buildSheet() {
        sheet = element("dialog", "tab-more-dialog ex-filter-dialog");
        sheet.setAttribute("aria-label", "Filtros");
        var list = element("div", "tab-more-list");
        list.appendChild(element("h2", "tab-more-title", "Filtros"));
        groups.forEach(function (group) {
            list.appendChild(element("h3", "admin-menu-group", group[1]));
            var box = element("div", "ex-filter-options");
            box.setAttribute("role", "group");
            box.setAttribute("aria-label", group[1]);
            Array.prototype.forEach.call(selectOf(group[0]).options, function (option) {
                var button = element("button", "ex-filter-option", option.value === "" ? "Todos" : option.text);
                button.setAttribute("data-key", group[0]);
                button.setAttribute("data-value", option.value);
                button.addEventListener("click", function () { setFilter(group[0], option.value); });
                box.appendChild(button);
            });
            list.appendChild(box);
        });
        var actions = element("div", "ex-filter-actions");
        var clear = element("button", "btn btn-ghost", "Quitar filtros");
        clear.addEventListener("click", function () {
            groups.forEach(function (group) { selectOf(group[0]).value = ""; });
            applyFilters();
        });
        var done = element("button", "btn btn-accent");
        done.setAttribute("data-ex-filter-done", "");
        done.addEventListener("click", function () { sheet.close(); });
        actions.appendChild(clear);
        actions.appendChild(done);
        list.appendChild(actions);
        sheet.appendChild(list);
        sheet.addEventListener("click", function (event) { if (event.target === sheet) { sheet.close(); } });
        document.body.appendChild(sheet);
    }

    // Etiquetas y número de filtros puestos y, si se ha abierto, la ventana.
    function paintFilters(shown) {
        var tags = document.querySelector("[data-ex-filter-tags]");
        var badge = document.querySelector("[data-ex-filter-badge]");
        var opener = document.querySelector("[data-ex-filter-open]");
        if (!tags || !badge || !opener) { return; }
        tags.textContent = "";
        groups.forEach(function (group) {
            var select = selectOf(group[0]);
            if (!select || select.value === "") { return; }
            var text = select.options[select.selectedIndex].text;
            var tag = element("button", "ex-filter-tag", text + " ✕");
            tag.setAttribute("aria-label", "Quitar el filtro " + group[1] + ": " + text);
            tag.addEventListener("click", function () { setFilter(group[0], ""); opener.focus(); });
            tags.appendChild(tag);
        });
        var count = tags.children.length;
        tags.hidden = count === 0;
        badge.hidden = count === 0;
        badge.textContent = String(count);
        opener.setAttribute("aria-label", count ? "Filtros: " + count + " puestos" : "Filtros");
        if (!sheet) { return; }
        Array.prototype.forEach.call(sheet.querySelectorAll("[data-key]"), function (button) {
            button.setAttribute("aria-pressed", selectOf(button.getAttribute("data-key")).value === button.getAttribute("data-value") ? "true" : "false");
        });
        sheet.querySelector("[data-ex-filter-done]").textContent = "Ver " + shown + (shown === 1 ? " ejercicio" : " ejercicios");
    }

    document.addEventListener("click", function (event) {
        if (!event.target.closest) { return; }
        if (event.target.closest("[data-ex-filter-open]")) {
            if (!sheet) { buildSheet(); applyFilters(); }
            sheet.showModal();
        } else if (event.target.closest("[data-ex-new]")) {
            // El botón ancho del escritorio (postback) es el que crea.
            var create = document.querySelector(".ex-new-wide");
            if (create) { create.click(); }
        }
    });

    function initFilters() {
        Array.prototype.forEach.call(document.querySelectorAll("[data-ex-filter]"), function (field) {
            field.addEventListener(field.tagName === "SELECT" ? "change" : "input", applyFilters);
        });
        // Enter en la búsqueda no envía el formulario: ya está filtrado.
        var search = document.querySelector("[data-ex-filter='search']");
        if (search) {
            search.addEventListener("keydown", function (event) {
                if (event.key === "Enter") { event.preventDefault(); }
            });
        }
        applyFilters();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initFilters);
    } else {
        initFilters();
    }
})();

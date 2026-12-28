/*
 * Planes por defecto (AdminPlans.aspx, 0.176): lista y editor de los tipos de sesión de la semana (session) y de los
 * entrenamientos de prueba (guest, 0.177). En los de la semana, cada bloque lo rellena la app (auto) o lleva los
 * ejercicios elegidos; en los de prueba siempre van elegidos, con sus series, cantidad y descanso.
 */
(function () {
    "use strict";

    var root = document.querySelector("[data-plan-manage]");
    if (!root) { return; }

    var script = document.currentScript;
    var endpoint = script.src.replace(/\/Scripts\/admin-plans\.js.*$/i, "/AdminPlans.aspx");
    var INTRO = {
        session: "Son los tipos de entrenamiento que usa la app al crear la semana y en «Añadir entrenamiento». Los cambios valen para todos y solo en los entrenamientos nuevos.",
        guest: "Son los entrenamientos que se pueden hacer sin iniciar sesión. Después se adaptan a la duración y a las personas que se elijan."
    };
    var TYPES = [["Calentamiento", "Calentamiento"], ["Fuerza", "Fuerza"], ["Metabolico", "Metabólico"], ["Core", "Core"], ["Boxeo", "Boxeo"]];
    var ZONES = {
        Fuerza: [["Tren inferior", "Fuerza de tren inferior"], ["Tren superior", "Fuerza de tren superior"], ["Full body", "Fuerza de todo el cuerpo"]],
        Boxeo: [["golpeo", "Sombra, técnica y combinaciones"], ["saco", "Saco (si hay)"], ["comba", "Comba"]],
        Calentamiento: [["", "General"], ["boxeo", "Con asalto de boxeo"]],
        Metabolico: [["", "Acondicionamiento"]],
        Core: [["", "Core"]]
    };
    var UP = "M12 19V5M6 11l6-6 6 6";
    var DOWN = "M12 5v14M6 13l6 6 6-6";
    var BIN = "M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3";

    var kind = "session";
    var plans = [];
    var catalogs = {};   // kind → Promise con los ejercicios
    var dialog = null;
    var plan = null;     // plan que se edita
    var dirty = false;
    var nextId = 0;

    function call(method, data) {
        return fetch(endpoint + "/" + method, {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=utf-8" },
            body: JSON.stringify(data || {}),
            credentials: "same-origin",
            cache: "no-store"
        }).then(function (response) {
            if (!response.ok) { throw new Error("HTTP " + response.status); }
            return response.json();
        }).then(function (json) {
            var result = json.d || {};
            if (!result.ok) { var error = new Error("rejected"); error.userMessage = result.message; throw error; }
            return result;
        });
    }

    function messageOf(error, fallback) { return error.userMessage || fallback + " Revisa la conexión."; }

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

    function icon(path) {
        return '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="' + path + '"></path></svg>';
    }

    function tool(action, label, path, disabled, onClick) {
        var button = el("button", "fav-remove");
        button.title = action;
        button.setAttribute("aria-label", action + ": " + label);
        button.disabled = disabled;
        button.innerHTML = icon(path);
        button.addEventListener("click", onClick);
        return button;
    }

    // ---- Lista

    function renderList() {
        root.querySelector("[data-plan-intro]").textContent = INTRO[kind];
        var list = root.querySelector("[data-plan-list]");
        list.textContent = "";
        var group = "";
        var ul = null;
        plans.filter(function (p) { return p.kind === kind; }).forEach(function (p) {
            if (p.group !== group) {
                group = p.group;
                list.appendChild(el("h2", "plan-group", group));
                ul = el("ul", "plan-list");
                list.appendChild(ul);
            }
            var li = el("li");
            var button = el("button", "swap-option plan-card");
            var name = el("strong", "", p.title);
            if (p.edited) { name.appendChild(el("span", "plan-edited", "Cambiado")); }
            button.appendChild(name);
            button.appendChild(el("span", "", p.blocks));
            button.addEventListener("click", function () { open(p, button); });
            li.appendChild(button);
            ul.appendChild(li);
        });
    }

    function load() {
        var state = root.querySelector("[data-plan-state]");
        return call("GetPlans").then(function (result) {
            plans = result.items;
            state.hidden = true;
            renderList();
        }).catch(function (error) {
            state.hidden = false;
            state.textContent = messageOf(error, "No se han podido cargar.");
        });
    }

    function open(item, button) {
        button.disabled = true;
        call("GetPlan", { key: item.key }).then(function (result) {
            button.disabled = false;
            plan = result;
            plan.guest = item.kind === "guest";
            dirty = false;
            if (!dialog) { build(); }
            fill();
            if (dialog.showModal) { dialog.showModal(); } else { dialog.setAttribute("open", ""); }
            dialog.scrollTop = 0;
        }).catch(function (error) {
            button.disabled = false;
            toast(messageOf(error, "No se ha podido abrir."), true);
        });
    }

    // ---- Editor

    function build() {
        dialog = el("dialog", "day-move-dialog ex-add-dialog new-block-dialog fav-edit-dialog plan-dialog");
        dialog.setAttribute("aria-labelledby", "planHeading");
        dialog.innerHTML =
            '<form method="dialog" class="day-move-form" novalidate>' +
            '  <span class="eyebrow" data-plan-eyebrow></span>' +
            '  <h2 class="day-move-title" id="planHeading">Editar plan</h2>' +
            '  <label class="day-move-label" for="planTitle">Nombre</label>' +
            '  <input type="text" id="planTitle" class="form-control" maxlength="120" autocomplete="off" />' +
            '  <label class="day-move-label new-block-label" for="planFocus">Descripción</label>' +
            '  <input type="text" id="planFocus" class="form-control" maxlength="120" autocomplete="off" />' +
            '  <div data-plan-level><label class="day-move-label new-block-label" for="planLevel">Nivel</label>' +
            '  <input type="text" id="planLevel" class="form-control" maxlength="40" autocomplete="off" /></div>' +
            '  <span class="day-move-label new-block-label">Bloques</span>' +
            '  <ol class="plan-blocks" data-plan-blocks></ol>' +
            '  <button type="button" class="block-add" data-plan-add-block>' + icon("M12 5v14M5 12h14") + ' Añadir bloque</button>' +
            '  <p class="ex-edit-error" role="alert" data-plan-error></p>' +
            '  <button type="button" class="btn btn-ghost plan-reset" data-plan-reset>Volver al original</button>' +
            '  <div class="day-move-actions">' +
            '    <button type="button" class="btn btn-ghost" data-plan-close>Cancelar</button>' +
            '    <button type="submit" class="btn btn-accent" data-plan-save>Guardar</button>' +
            '  </div>' +
            '</form>';
        document.body.appendChild(dialog);
        [["planTitle", "title"], ["planFocus", "focus"], ["planLevel", "level"]].forEach(function (pair) {
            dialog.querySelector("#" + pair[0]).addEventListener("input", function () { plan[pair[1]] = this.value; dirty = true; });
        });
        dialog.querySelector("[data-plan-close]").addEventListener("click", close);
        dialog.addEventListener("cancel", function (event) { event.preventDefault(); close(); });
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { close(); } });
        dialog.addEventListener("keydown", function (event) {
            if (event.key === "Enter" && event.target.tagName === "INPUT") { event.preventDefault(); } // no guarda sin querer
        });
        dialog.querySelector("[data-plan-add-block]").addEventListener("click", function () {
            plan.blocks.push({ title: "", type: "Fuerza", zone: "Tren inferior", auto: !plan.guest, sets: 0, exercises: [] });
            dirty = true;
            renderBlocks();
            var fields = dialog.querySelectorAll("[data-plan-blocks] > li:last-child input");
            fields[0].focus();
        });
        dialog.querySelector("[data-plan-reset]").addEventListener("click", reset);
        dialog.querySelector("form").addEventListener("submit", function (event) { event.preventDefault(); save(); });
    }

    function close() {
        if (dirty && !window.confirm("Hay cambios sin guardar. ¿Salir sin guardarlos?")) { return; }
        dialog.close();
    }

    function setError(text) { dialog.querySelector("[data-plan-error]").textContent = text; }

    function fill() {
        dialog.querySelector("[data-plan-eyebrow]").textContent = plan.guest ? "Entrenamiento de prueba" : "Tipo de entrenamiento";
        dialog.querySelector("#planTitle").value = plan.title;
        dialog.querySelector("#planFocus").value = plan.focus;
        dialog.querySelector("#planLevel").value = plan.level || "";
        dialog.querySelector("[data-plan-level]").hidden = !plan.guest;
        dialog.querySelector("[data-plan-reset]").hidden = !plan.edited;
        dialog.querySelector("[data-plan-save]").disabled = false;
        setError("");
        renderBlocks();
    }

    function select(label, options, value, onChange) {
        var field = el("label", "ex-edit-field");
        field.appendChild(el("span", "day-move-label", label));
        var node = el("select", "form-select");
        options.forEach(function (o) {
            var option = el("option", "", o[1]);
            option.value = o[0];
            node.appendChild(option);
        });
        node.value = String(value);
        node.addEventListener("change", function () { dirty = true; onChange(node.value); });
        field.appendChild(node);
        return field;
    }

    function number(row, label, name, min, max) {
        var field = el("label", "ex-edit-field");
        field.appendChild(el("span", "day-move-label", label));
        var input = el("input", "form-control");
        input.type = "number";
        input.inputMode = "numeric";
        input.min = String(min);
        input.max = String(max);
        input.step = "1";
        input.required = true;
        input.value = String(row[name]);
        input.addEventListener("input", function () { row[name] = input.value === "" ? null : Number(input.value); dirty = true; });
        field.appendChild(input);
        return field;
    }

    // Mueve o quita dentro de una lista y repinta sin perder el foco. path: posición del botón que se pulsó.
    function change(list, index, step, focus) {
        var item = list.splice(index, 1)[0];
        if (step) { list.splice(index + step, 0, item); }
        dirty = true;
        renderBlocks();
        var target = focus && focus(index + step);
        if (target) { (target.disabled ? target.parentNode.querySelector(".fav-remove:not(:disabled)") : target).focus(); }
    }

    function tools(list, index, label, keepLast, find) {
        var box = document.createDocumentFragment();
        [["Subir", UP, index === 0, -1], ["Bajar", DOWN, index === list.length - 1, 1]].forEach(function (t, i) {
            box.appendChild(tool(t[0], label, t[1], t[2], function () {
                change(list, index, t[3], function (at) { return find(at, i); });
            }));
        });
        box.appendChild(tool("Quitar", label, BIN, keepLast && list.length === 1, function () { change(list, index, 0); }));
        return box;
    }

    function blockNode(index) { return dialog.querySelector("[data-plan-blocks]").children[index]; }

    function renderBlocks() {
        var top = dialog.scrollTop;
        var list = dialog.querySelector("[data-plan-blocks]");
        list.textContent = "";
        plan.blocks.forEach(function (block, index) { list.appendChild(renderBlock(block, index)); });
        dialog.scrollTop = top;
    }

    function renderBlock(block, index) {
        var li = el("li", "plan-block");
        var id = "planBlock" + (nextId += 1);
        var label = block.title || "Bloque " + (index + 1);
        var head = el("div", "fav-edit-head");
        head.appendChild(el("strong", "", "Bloque " + (index + 1)));
        head.appendChild(tools(plan.blocks, index, label, true, function (at, i) {
            return blockNode(at).querySelectorAll(":scope > .fav-edit-head .fav-remove")[i];
        }));
        li.appendChild(head);

        var name = el("input", "form-control");
        name.type = "text";
        name.id = id;
        name.maxLength = 120;
        name.autocomplete = "off";
        name.placeholder = "Nombre del bloque";
        name.setAttribute("aria-label", "Nombre del bloque " + (index + 1));
        name.value = block.title;
        name.addEventListener("input", function () { block.title = name.value; dirty = true; });
        li.appendChild(name);

        var grid = el("div", "plan-grid");
        var types = plan.guest ? TYPES.concat([["Movilidad", "Movilidad"]]) : TYPES;
        grid.appendChild(select("Tipo", types, block.type, function (value) {
            block.type = value;
            block.zone = ZONES[value] ? ZONES[value][0][0] : "";
            renderBlocks();
        }));
        if (!plan.guest) {
            var sets = [["0", "Automáticas"]];
            for (var i = 1; i <= 10; i += 1) { sets.push([String(i), String(i)]); }
            grid.appendChild(select("Series", sets, block.sets, function (value) { block.sets = Number(value); }));
        }
        li.appendChild(grid);

        if (!plan.guest) {
            li.appendChild(select("Ejercicios", [["auto", "Los elige la app"], ["own", "Los elijo yo"]], block.auto ? "auto" : "own", function (value) {
                block.auto = value === "auto";
                renderBlocks();
            }));
            if (block.auto && ZONES[block.type].length > 1) {
                li.appendChild(select("De qué tipo", ZONES[block.type], block.zone, function (value) { block.zone = value; }));
            }
        }
        if (!block.auto) { renderExercises(li, block, index); }
        return li;
    }

    function renderExercises(li, block, blockIndex) {
        if (!plan.guest) { li.appendChild(el("p", "new-block-hint", "Salen en este orden, sin los que no se puedan hacer con el material. Si no caben en la duración, se quitan los últimos.")); }
        var list = el("ol", "fav-edit-list");
        block.exercises.forEach(function (row, index) {
            var item = el("li", "fav-edit-row" + (plan.guest ? "" : " is-simple"));
            var head = el("div", "fav-edit-head");
            head.appendChild(el("strong", "", row.name));
            head.appendChild(tools(block.exercises, index, row.name, false, function (at, i) {
                return blockNode(blockIndex).querySelectorAll(".fav-edit-list > li")[at].querySelectorAll(".fav-remove")[i];
            }));
            item.appendChild(head);
            if (plan.guest) {
                var grid = el("div", "ex-edit-grid");
                grid.appendChild(number(row, "Series", "sets", 1, 10));
                grid.appendChild(number(row, row.timed ? "Segundos" : "Reps", "amount", row.timed ? 5 : 1, row.timed ? 900 : 200));
                grid.appendChild(number(row, "Desc. (s)", "rest", 0, 60));
                item.appendChild(grid);
            }
            list.appendChild(item);
        });
        li.appendChild(list);

        var add = el("button", "block-add");
        add.innerHTML = icon("M12 5v14M5 12h14") + " Añadir ejercicio";
        add.setAttribute("aria-expanded", "false");
        var picker = el("div");
        picker.hidden = true;
        add.addEventListener("click", function () {
            picker.hidden = !picker.hidden;
            add.setAttribute("aria-expanded", picker.hidden ? "false" : "true");
            if (!picker.hidden && !picker.firstChild) { fillPicker(picker, block, blockIndex); }
            if (!picker.hidden && picker.querySelector("input")) { picker.querySelector("input").focus(); }
        });
        li.appendChild(add);
        li.appendChild(picker);
    }

    function catalog() {
        var guest = plan.guest;
        if (!catalogs[guest]) {
            catalogs[guest] = call("GetExercises", { guest: guest });
            catalogs[guest].catch(function () { delete catalogs[guest]; });
        }
        return catalogs[guest];
    }

    function fillPicker(picker, block, blockIndex) {
        var search = el("input", "form-control ex-add-search");
        search.type = "search";
        search.placeholder = "Buscar por nombre, tipo o material";
        search.setAttribute("aria-label", "Buscar ejercicio");
        search.autocomplete = "off";
        var state = el("p", "swap-state", "Cargando ejercicios…");
        state.setAttribute("aria-live", "polite");
        var options = el("div", "swap-list ex-add-list");
        [search, state, options].forEach(function (n) { picker.appendChild(n); });
        catalog().then(function (result) {
            // Primero los del mismo tipo que el bloque.
            var items = result.items.slice().sort(function (a, b) { return (b.category === block.type) - (a.category === block.type); });
            items.forEach(function (item) {
                if (block.exercises.some(function (e) { return e.name === item.name; })) { return; }
                var option = el("button", "swap-option");
                option.setAttribute("data-search", normalize([item.name, item.type, item.equipment].join(" ")));
                option.appendChild(el("strong", "", item.name));
                option.appendChild(el("span", "", [item.type, item.equipment].filter(Boolean).join(" · ")));
                option.addEventListener("click", function () {
                    block.exercises.push({ id: item.id, name: item.name, category: item.category, timed: item.timed, sets: item.sets, amount: item.amount, rest: item.rest });
                    dirty = true;
                    renderBlocks();
                    var button = blockNode(blockIndex).querySelector(".block-add");
                    button.focus({ preventScroll: true });
                    button.scrollIntoView({ block: "nearest" });
                });
                options.appendChild(option);
            });
            filter();
        }).catch(function (error) { state.textContent = messageOf(error, "No se han podido cargar."); });

        function filter() {
            var words = normalize(search.value).split(/\s+/).filter(Boolean);
            var shown = 0;
            Array.prototype.forEach.call(options.children, function (option) {
                var text = option.getAttribute("data-search");
                option.hidden = !words.every(function (word) { return text.indexOf(word) >= 0; });
                if (!option.hidden) { shown += 1; }
            });
            state.textContent = "Ningún ejercicio coincide con la búsqueda.";
            state.hidden = shown > 0;
        }
        search.addEventListener("input", filter);
    }

    function finish(result) {
        dirty = false;
        dialog.close();
        toast(result.message);
        return load();
    }

    function save() {
        var button = dialog.querySelector("[data-plan-save]");
        if (button.disabled) { return; }
        var invalid = dialog.querySelector("input[type=number]:invalid");
        if (invalid) { invalid.reportValidity(); return; }
        setError("");
        button.disabled = true;
        var content = {
            Title: plan.title, Focus: plan.focus, Level: plan.level,
            Blocks: plan.blocks.map(function (b) {
                return {
                    Title: b.title, Type: b.type, Zone: b.zone, Auto: b.auto, Sets: b.sets,
                    Exercises: b.auto ? [] : b.exercises.map(function (e) {
                        return { ExerciseId: e.id, Name: e.name, Category: e.category, Sets: e.sets, Amount: e.amount, Rest: e.rest };
                    })
                };
            })
        };
        call("SavePlan", { key: plan.key, content: JSON.stringify(content) }).then(finish).catch(function (error) {
            button.disabled = false;
            setError(messageOf(error, "No se ha podido guardar."));
        });
    }

    function reset() {
        if (!window.confirm("¿Volver al plan original? Se pierden los cambios que has hecho en él.")) { return; }
        call("ResetPlan", { key: plan.key }).then(finish).catch(function (error) {
            setError(messageOf(error, "No se ha podido restaurar."));
        });
    }

    Array.prototype.forEach.call(document.querySelectorAll("[data-plan-kind]"), function (tab) {
        tab.addEventListener("click", function () {
            kind = tab.getAttribute("data-plan-kind");
            Array.prototype.forEach.call(document.querySelectorAll("[data-plan-kind]"), function (t) {
                t.setAttribute("aria-pressed", t === tab ? "true" : "false");
            });
            renderList();
        });
    });

    load();
}());

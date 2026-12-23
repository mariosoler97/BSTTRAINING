/*
 * Resumen de un entrenamiento hecho en el calendario (Calendar.aspx, 0.99).
 * Un clic en [data-day-summary="TrainingDayId"] (mancuerna de un día completado o fila del historial) abre
 * [data-day-summary-dialog] con lo esencial, para verlo de un vistazo sin desplazar: fecha, duración,
 * calorías, esfuerzo, nota y los ejercicios de cada bloque en líneas cortas (Calendar.aspx/GetDaySummary).
 * «Ver completo» lleva a Day.aspx. Ctrl/Cmd + clic sigue abriendo Day.aspx directamente.
 * En el modo «Mover» del calendario (day-actions.js) el clic ya llega cancelado y no se abre nada.
 * 0.103: la ventana la crea este script (también en Day.aspx) y window.bstDaySummary.open(dayId, { onClose })
 * la abre desde el reproductor al terminar («Cerrar y ver resumen» en modo proyector y en el móvil).
 * 0.141: a la izquierda de cada ejercicio, los iconos de su material (los de EquipmentOption.IconSvg; vienen en
 * data.icons); si el material del bloque se eligió a mano (0.139), también junto a su título.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/calendar-day\.js.*$/i, "/Calendar.aspx") : "Calendar.aspx";

    var dialog = document.querySelector("[data-day-summary-dialog]");
    if (!dialog) {
        dialog = document.createElement("dialog");
        dialog.className = "day-move-dialog day-summary-dialog";
        dialog.setAttribute("data-day-summary-dialog", "");
        dialog.setAttribute("aria-labelledby", "daySummaryTitle");
        dialog.innerHTML =
            '<div class="day-summary">' +
            '  <div class="day-summary-head">' +
            '    <div>' +
            '      <span class="eyebrow" data-ds-date></span>' +
            '      <h2 class="day-summary-title" id="daySummaryTitle" data-ds-title>Entrenamiento</h2>' +
            '    </div>' +
            '    <button type="button" class="day-summary-close" data-ds-close aria-label="Cerrar">' +
            '      <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg>' +
            '    </button>' +
            '  </div>' +
            '  <div class="day-summary-stats" data-ds-stats></div>' +
            '  <p class="day-summary-note" data-ds-note hidden></p>' +
            '  <div class="day-summary-blocks" data-ds-blocks></div>' +
            '  <p class="day-summary-state" data-ds-state hidden></p>' +
            '  <div class="day-summary-actions">' +
            '    <a class="btn btn-ghost btn-sm" href="#" data-ds-link>Ver completo</a>' +
            '    <button type="button" class="btn btn-ghost btn-sm" data-day-copy data-ds-copy aria-label="Copiar a otro día" title="Copiar a otro día">Copiar</button>' +
            '    <button type="button" class="btn btn-accent btn-sm" data-ds-close>Cerrar</button>' +
            '  </div>' +
            '</div>';
        document.body.appendChild(dialog);
    }
    var onClose = null;

    var dateEl = dialog.querySelector("[data-ds-date]");
    var titleEl = dialog.querySelector("[data-ds-title]");
    var statsEl = dialog.querySelector("[data-ds-stats]");
    var noteEl = dialog.querySelector("[data-ds-note]");
    var blocksEl = dialog.querySelector("[data-ds-blocks]");
    var stateEl = dialog.querySelector("[data-ds-state]");
    var linkEl = dialog.querySelector("[data-ds-link]");
    var requestId = 0;

    // Los <dialog> dentro de .app-shell se mueven a <body> (como el resto de ventanas).
    if (dialog.parentNode !== document.body) { document.body.appendChild(dialog); }

    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) { node.className = className; }
        if (text !== undefined && text !== null) { node.textContent = text; }
        return node;
    }

    function stat(value, label) {
        var node = el("span", "day-summary-stat", value);
        if (label) { node.appendChild(el("span", "", label)); }
        return node;
    }

    // Iconos del material, con sus nombres para lectores de pantalla y al pasar el ratón.
    function gearIcons(names, icons) {
        var node = el("span", "day-summary-gear");
        if (!names || !names.length) { return node; }
        var label = names.join(" · ");
        node.setAttribute("role", "img");
        node.setAttribute("aria-label", label);
        node.title = label;
        node.innerHTML = names.map(function (name) { return icons[name] || ""; }).join(""); // SVG fijos del servidor
        return node;
    }

    function showState(text) {
        stateEl.textContent = text;
        stateEl.hidden = !text;
    }

    function render(data) {
        dateEl.textContent = data.dateText + (data.time ? " · " + data.time : "");
        titleEl.textContent = data.title || "Entrenamiento";
        linkEl.href = data.url;
        // «Copiar a otro día» (0.102): lo abre day-actions.js con estos datos.
        var copyBtn = dialog.querySelector("[data-ds-copy]");
        if (copyBtn) {
            copyBtn.setAttribute("data-day-id", String(data.dayId || ""));
            copyBtn.setAttribute("data-day-date", data.dateParam || "");
            copyBtn.setAttribute("data-day-title", data.title || "Entrenamiento");
        }

        statsEl.innerHTML = "";
        statsEl.appendChild(stat(data.duration));
        if (data.sets > 0) { statsEl.appendChild(stat(String(data.sets), data.sets === 1 ? "serie" : "series")); }
        if (data.calories) { statsEl.appendChild(stat(data.calories)); }
        if (data.effort > 0) {
            var effort = stat(data.effortText);
            if (data.effortCss) { effort.classList.add("effort-pill", data.effortCss); }
            statsEl.appendChild(effort);
        }
        if (data.times > 1) { statsEl.appendChild(stat("Hecho " + data.times + " veces")); }

        noteEl.textContent = data.notes ? "«" + data.notes + "»" : "";
        noteEl.hidden = !data.notes;

        var icons = {};
        (data.icons || []).forEach(function (item) { icons[item.name] = item.svg; });

        blocksEl.innerHTML = "";
        (data.blocks || []).forEach(function (block) {
            var box = el("section", "day-summary-block" + (block.warmup ? " is-warmup" : ""));
            var heading = el("h3", "", block.title);
            if (block.gear && block.gear.length) { heading.appendChild(gearIcons(block.gear, icons)); }
            box.appendChild(heading);
            if (block.warmup) {
                var line = el("p");
                block.exercises.forEach(function (x, i) {
                    if (i) { line.appendChild(document.createTextNode(", ")); }
                    if (x.gear && x.gear.length) { line.appendChild(gearIcons(x.gear, icons)); }
                    line.appendChild(document.createTextNode(x.name));
                });
                box.appendChild(line);
            } else {
                var list = el("ul");
                // Mismo hueco en todas las filas del bloque, para que los nombres queden alineados.
                var most = Math.max.apply(null, block.exercises.map(function (x) { return (x.gear || []).length; }));
                list.style.setProperty("--ds-gear", String(most));
                block.exercises.forEach(function (x) {
                    var li = el("li");
                    if (most) { li.appendChild(gearIcons(x.gear, icons)); }
                    li.appendChild(el("span", "day-summary-name", x.name));
                    li.appendChild(el("span", "", x.amount));
                    list.appendChild(li);
                });
                box.appendChild(list);
            }
            blocksEl.appendChild(box);
        });
        showState("");
    }

    function open(trigger) {
        var dayId = parseInt(trigger.getAttribute("data-day-summary"), 10);
        if (!dayId) { return false; }
        onClose = null;
        return show(dayId, trigger.getAttribute("data-day-title"), trigger.getAttribute("href"));
    }

    function show(dayId, title, href) {
        var id = ++requestId;
        dateEl.textContent = "";
        titleEl.textContent = title || "Entrenamiento";
        statsEl.innerHTML = "";
        noteEl.hidden = true;
        blocksEl.innerHTML = "";
        linkEl.href = href || "#";
        showState("Cargando…");
        if (typeof dialog.showModal === "function") { dialog.showModal(); } else { dialog.setAttribute("open", ""); }

        fetch(endpoint + "/GetDaySummary", {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=utf-8" },
            body: JSON.stringify({ dayId: dayId }),
            credentials: "same-origin",
            cache: "no-store"
        }).then(function (response) {
            if (!response.ok) { throw new Error("HTTP " + response.status); }
            return response.json();
        }).then(function (json) {
            if (id !== requestId) { return; }
            var data = json.d || {};
            if (data.ok) { render(data); } else { showState(data.message || "No se ha podido cargar."); }
        }).catch(function () {
            if (id !== requestId) { return; }
            showState("No se ha podido cargar. Revisa la conexión.");
        });
        return true;
    }

    function close() {
        requestId += 1;
        if (typeof dialog.close === "function") { dialog.close(); } else { dialog.removeAttribute("open"); finishClose(); }
    }

    // Tras cerrar (botón, X, fuera o Esc) se avisa a quien la abrió (el reproductor recarga el día).
    function finishClose() {
        var callback = onClose;
        onClose = null;
        if (callback) { callback(); }
    }

    dialog.addEventListener("close", finishClose);

    window.bstDaySummary = {
        open: function (dayId, options) {
            dayId = parseInt(dayId, 10);
            if (!dayId) { return false; }
            options = options || {};
            onClose = typeof options.onClose === "function" ? options.onClose : null;
            return show(dayId, options.title, options.href);
        }
    };

    document.addEventListener("click", function (event) {
        if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) { return; }
        var trigger = event.target.closest ? event.target.closest("[data-day-summary]") : null;
        if (!trigger) { return; }
        if (open(trigger)) { event.preventDefault(); }
    });

    dialog.addEventListener("click", function (event) {
        if (event.target === dialog || event.target.closest("[data-ds-close]")) { close(); }
    });
}());

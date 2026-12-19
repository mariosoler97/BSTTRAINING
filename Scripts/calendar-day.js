/*
 * Resumen de un entrenamiento hecho en el calendario (Calendar.aspx, 0.99).
 * Un clic en [data-day-summary="TrainingDayId"] (mancuerna de un día completado o fila del historial) abre
 * [data-day-summary-dialog] con lo esencial, para verlo de un vistazo sin desplazar: fecha, duración,
 * calorías, esfuerzo, nota y los ejercicios de cada bloque en líneas cortas (Calendar.aspx/GetDaySummary).
 * «Ver completo» lleva a Day.aspx. Ctrl/Cmd + clic sigue abriendo Day.aspx directamente.
 * En el modo «Mover» del calendario (day-actions.js) el clic ya llega cancelado y no se abre nada.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/calendar-day\.js.*$/i, "/Calendar.aspx") : "Calendar.aspx";

    var dialog = document.querySelector("[data-day-summary-dialog]");
    if (!dialog) { return; }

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

        blocksEl.innerHTML = "";
        (data.blocks || []).forEach(function (block) {
            var box = el("section", "day-summary-block" + (block.warmup ? " is-warmup" : ""));
            box.appendChild(el("h3", "", block.title));
            if (block.warmup) {
                box.appendChild(el("p", "", block.exercises.map(function (x) { return x.name; }).join(", ")));
            } else {
                var list = el("ul");
                block.exercises.forEach(function (x) {
                    var li = el("li");
                    li.appendChild(el("span", "", x.name));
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
        var id = ++requestId;
        dateEl.textContent = "";
        titleEl.textContent = trigger.getAttribute("data-day-title") || "Entrenamiento";
        statsEl.innerHTML = "";
        noteEl.hidden = true;
        blocksEl.innerHTML = "";
        linkEl.href = trigger.getAttribute("href") || "#";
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
        if (typeof dialog.close === "function") { dialog.close(); } else { dialog.removeAttribute("open"); }
    }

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

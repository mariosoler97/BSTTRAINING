/*
 * MA'S FOOD TRACKER · herramientas del diario (Food/Default.aspx).
 * «Copiar un día entero aquí» (0.111): elige el día, enseña lo que tiene (PageMethod DayPreview) y lo copia
 * (CopyDay). «¿Qué ceno?» (0.112): ideas con lo que ya sueles comer que caben en lo que te queda
 * (Suggest) y «Apuntar» las añade de una vez (AddSuggestion). Los valores se calculan en el servidor.
 */
(function () {
    "use strict";

    var root = document.querySelector("[data-ft-diary]");
    var app = window.ftApp;
    if (!root || !app) { return; }

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/food-tools\.js.*$/i, "/Food/Default.aspx") : "Default.aspx";
    var day = root.getAttribute("data-day");
    var busy = false;

    function diaryUrl() { return endpoint + "?d=" + encodeURIComponent(day); }

    function openDialog(dialog) {
        if (typeof dialog.showModal === "function") { if (!dialog.open) { dialog.showModal(); } } else { dialog.setAttribute("open", ""); }
    }

    function closeDialog(dialog) {
        if (typeof dialog.close === "function" && dialog.open) { dialog.close(); } else { dialog.removeAttribute("open"); }
    }

    function wireClose(dialog) {
        Array.prototype.forEach.call(dialog.querySelectorAll("[data-ft-close]"), function (b) {
            b.addEventListener("click", function () { closeDialog(dialog); });
        });
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { closeDialog(dialog); } });
    }

    // ------------------------------------------------------------------ Copiar un día entero (0.111)

    var copyDialog = document.querySelector("[data-ft-copyday-dialog]");
    var copyOpen = document.querySelector("[data-ft-copyday-open]");
    if (copyDialog && copyOpen) {
        wireClose(copyDialog);
        var fromInput = copyDialog.querySelector("[data-ft-copyday-from]");
        var preview = copyDialog.querySelector("[data-ft-copyday-preview]");
        var copyError = copyDialog.querySelector("[data-ft-copyday-error]");
        var copyGo = copyDialog.querySelector("[data-ft-copyday-go]");
        var previewSeq = 0;

        var showPreview = function () {
            var seq = ++previewSeq;
            copyError.textContent = "";
            if (!fromInput.value) { preview.textContent = ""; copyGo.disabled = true; return; }
            if (fromInput.value === day) { preview.textContent = "Es este mismo día: elige otro."; copyGo.disabled = true; return; }
            preview.textContent = "Mirando…";
            copyGo.disabled = true;
            app.call(endpoint, "DayPreview", { day: fromInput.value }).then(function (result) {
                if (seq !== previewSeq) { return; }
                preview.textContent = result.message;
                copyGo.disabled = !(result.ok && result.count > 0);
            }).catch(function (e) { if (seq === previewSeq) { preview.textContent = e.message; } });
        };

        copyOpen.addEventListener("click", function () { openDialog(copyDialog); showPreview(); });
        fromInput.addEventListener("change", showPreview);
        copyGo.addEventListener("click", function () {
            if (busy) { return; }
            busy = true;
            copyGo.disabled = true;
            app.call(endpoint, "CopyDay", { fromDay: fromInput.value, toDay: day }).then(function (result) {
                busy = false;
                if (!result.ok) { copyGo.disabled = false; copyError.textContent = result.message; return; }
                closeDialog(copyDialog);
                app.reloadWith(result.message, diaryUrl());
            }).catch(function (e) { busy = false; copyGo.disabled = false; copyError.textContent = e.message; });
        });
    }
    // ------------------------------------------------------------------ ¿Qué ceno? (0.112)

    var MEALS = { 1: "desayuno", 2: "comida", 3: "cena", 4: "aperitivos" };
    var ideasDialog = document.querySelector("[data-ft-ideas-dialog]");
    var ideasOpen = document.querySelector("[data-ft-ideas-open]");
    if (ideasDialog && ideasOpen) {
        wireClose(ideasDialog);
        var ideasStatus = ideasDialog.querySelector("[data-ft-ideas-status]");
        var ideasList = ideasDialog.querySelector("[data-ft-ideas-list]");
        var ideasTitle = ideasDialog.querySelector("[data-ft-ideas-title]");
        var mealButtons = Array.prototype.slice.call(ideasDialog.querySelectorAll("[data-ft-ideas-meal]"));
        var ideasMeal = parseInt(root.getAttribute("data-default-meal"), 10) || 1;
        var ideasSeq = 0;

        var element = function (tag, className, text) {
            var node = document.createElement(tag);
            if (className) { node.className = className; }
            if (text !== undefined) { node.textContent = text; }
            return node;
        };

        var addIdea = function (idea, button) {
            if (busy) { return; }
            busy = true;
            button.disabled = true;
            var meal = ideasMeal;
            app.call(endpoint, "AddIdea", {
                day: day, meal: meal,
                keys: idea.items.map(function (i) { return i.key; }),
                grams: idea.items.map(function (i) { return i.grams; })
            }).then(function (result) {
                busy = false;
                if (!result.ok) { button.disabled = false; app.toast(result.message); return; }
                closeDialog(ideasDialog);
                app.reloadWith(result.message, diaryUrl(), "meal-" + meal);
            }).catch(function (e) { busy = false; button.disabled = false; app.toast(e.message); });
        };

        var renderIdeas = function (result) {
            ideasList.innerHTML = "";
            var ideas = result.ideas || [];
            ideasStatus.textContent = ideas.length
                ? "Para " + MEALS[ideasMeal] + " te tocan unas " + app.number(result.target) + " kcal."
                : (result.message || "Sin ideas por ahora.");
            ideas.forEach(function (idea) {
                var li = element("li", "ft-idea");
                var head = element("div", "ft-idea-head");
                head.appendChild(element("strong", "", idea.title));
                head.appendChild(element("span", "ft-idea-kcal", app.number(idea.kcal) + " kcal"));
                li.appendChild(head);
                var items = element("ul", "ft-idea-items");
                idea.items.forEach(function (item) {
                    var row = element("li");
                    row.appendChild(element("span", "", item.name + (item.brand ? " · " + item.brand : "")));
                    row.appendChild(element("em", "", app.number(item.grams) + " g"));
                    items.appendChild(row);
                });
                li.appendChild(items);
                var foot = element("div", "ft-idea-foot");
                var macros = element("span", "ft-entry-macros");
                macros.appendChild(element("i", "is-p", "P " + app.number(idea.protein)));
                macros.appendChild(element("i", "is-c", "H " + app.number(idea.carbs)));
                macros.appendChild(element("i", "is-f", "G " + app.number(idea.fat)));
                foot.appendChild(macros);
                var add = element("button", "ft-btn ft-btn-primary", "Apuntar en " + MEALS[ideasMeal]);
                add.type = "button";
                add.addEventListener("click", function () { addIdea(idea, add); });
                foot.appendChild(add);
                li.appendChild(foot);
                ideasList.appendChild(li);
            });
        };

        var loadIdeas = function () {
            var seq = ++ideasSeq;
            mealButtons.forEach(function (b) {
                var active = parseInt(b.getAttribute("data-ft-ideas-meal"), 10) === ideasMeal;
                b.setAttribute("aria-pressed", String(active));
                if (active) { ideasTitle.textContent = b.getAttribute("data-question"); }
            });
            ideasList.innerHTML = "";
            ideasStatus.textContent = "Pensando…";
            app.call(endpoint, "Suggest", { day: day, meal: ideasMeal }).then(function (result) {
                if (seq !== ideasSeq) { return; }
                if (!result.ok) { ideasStatus.textContent = result.message; return; }
                renderIdeas(result);
            }).catch(function (e) { if (seq === ideasSeq) { ideasStatus.textContent = e.message; } });
        };

        mealButtons.forEach(function (b) {
            b.addEventListener("click", function () { ideasMeal = parseInt(b.getAttribute("data-ft-ideas-meal"), 10); loadIdeas(); });
        });
        ideasOpen.addEventListener("click", function () { openDialog(ideasDialog); loadIdeas(); });
    }

})();

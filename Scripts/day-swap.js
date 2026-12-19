/* Cambiar un ejercicio del plan por otro equivalente (Day.aspx, PageMethods GetAlternatives / SwapExercise). */
// Bootstrap se carga al final de Site.Master, así que se inicia en DOMContentLoaded.
document.addEventListener("DOMContentLoaded", function () {
    "use strict";

    var modalEl = document.getElementById("swapModal");
    if (!modalEl || !window.bootstrap || !window.bootstrap.Modal) { return; }
    // Fuera de .app-shell (que crea su propio contexto de apilado), para quedar por encima del fondo del modal.
    document.body.appendChild(modalEl);
    var modal = window.bootstrap.Modal.getOrCreateInstance(modalEl);
    var listEl = document.getElementById("swapList");
    var stateEl = document.getElementById("swapState");
    var currentEl = document.getElementById("swapCurrent");
    var currentId = 0;

    function setState(text, isError) {
        stateEl.textContent = text;
        stateEl.hidden = !text;
        stateEl.classList.toggle("is-error", !!isError);
    }

    function errorText(error) {
        return error && error.get_message ? error.get_message() : "Error de conexión.";
    }

    function render(options) {
        listEl.innerHTML = "";
        if (!options || options.length === 0) {
            setState("No hay alternativas con el material de esta semana.", false);
            return;
        }
        setState("", false);
        options.forEach(function (option) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "swap-option";
            button.setAttribute("data-exercise", String(option.id));
            var name = document.createElement("strong");
            name.textContent = option.name;
            var meta = document.createElement("span");
            meta.textContent = [option.focus, option.equipment, option.metric].filter(Boolean).join(" · ");
            button.appendChild(name);
            button.appendChild(meta);
            listEl.appendChild(button);
        });
    }

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest ? event.target.closest("[data-swap]") : null;
        if (!trigger) { return; }
        if (typeof PageMethods === "undefined" || !PageMethods.GetAlternatives) { return; }
        currentId = parseInt(trigger.getAttribute("data-swap"), 10) || 0;
        currentEl.textContent = "Ahora: " + (trigger.getAttribute("data-swap-name") || "");
        listEl.innerHTML = "";
        setState("Cargando alternativas…", false);
        modal.show();
        PageMethods.GetAlternatives(currentId, render, function (error) { setState("No se pudieron cargar: " + errorText(error), true); });
    });

    listEl.addEventListener("click", function (event) {
        var option = event.target.closest("[data-exercise]");
        if (!option || !currentId) { return; }
        Array.prototype.forEach.call(listEl.children, function (b) { b.disabled = true; });
        setState("Cambiando…", false);
        PageMethods.SwapExercise(currentId, parseInt(option.getAttribute("data-exercise"), 10) || 0, function () {
            if (window.bstDayReload) { window.bstDayReload(""); } else { window.location.reload(); }
        }, function (error) {
            Array.prototype.forEach.call(listEl.children, function (b) { b.disabled = false; });
            setState("No se pudo cambiar: " + errorText(error), true);
        });
    });
});

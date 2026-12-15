/*
 * Añadir un entrenamiento en un día vacío del calendario (Calendar.aspx).
 * [data-cal-add="yyyy-MM-dd"] abre la ventana [data-cal-add-dialog] (tipo, duración y material);
 * Calendar.aspx/AddWorkout lo genera y se abre su detalle (Day.aspx), donde se puede editar.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/calendar-add\.js.*$/i, "/Calendar.aspx") : "Calendar.aspx";
    var months = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
    var weekdays = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];

    function longDate(iso) {
        var parts = iso.split("-");
        var d = new Date(parseInt(parts[0], 10), parseInt(parts[1], 10) - 1, parseInt(parts[2], 10));
        return weekdays[d.getDay()] + ", " + d.getDate() + " de " + months[d.getMonth()];
    }

    function init() {
        var dialog = document.querySelector("[data-cal-add-dialog]");
        if (!dialog) { return; }
        var form = dialog.querySelector("[data-cal-add-form]");
        var title = dialog.querySelector("[data-cal-add-title]");
        var error = dialog.querySelector("[data-cal-add-error]");
        var submit = form.querySelector("[data-cal-add-submit]");
        var minutes = document.getElementById("calAddMinutes");
        var currentDate = "";
        var busy = false;

        dialog.querySelector("[data-cal-add-cancel]").addEventListener("click", function () { dialog.close(); });
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { dialog.close(); } });

        document.addEventListener("click", function (event) {
            var button = event.target.closest ? event.target.closest("[data-cal-add]") : null;
            if (!button) { return; }
            var grid = button.closest("[data-cal-grid]");
            if (grid && grid.classList.contains("is-move-mode")) { return; }
            event.preventDefault();
            event.stopPropagation();
            currentDate = button.getAttribute("data-cal-add");
            title.textContent = "Para el " + longDate(currentDate);
            error.textContent = "";
            if (typeof dialog.showModal === "function") { dialog.showModal(); } else { dialog.setAttribute("open", ""); }
        });

        submit.addEventListener("click", function (event) {
            event.preventDefault();
            if (busy) { return; }
            var type = form.querySelector("input[name=calAddType]:checked");
            if (!type) { error.textContent = "Elige un tipo de sesión."; return; }
            var mask = 0;
            Array.prototype.forEach.call(form.querySelectorAll("input[name=calAddEquipment]:checked"), function (c) {
                mask |= parseInt(c.value, 10) || 0;
            });
            busy = true;
            submit.disabled = true;
            error.textContent = "";
            fetch(endpoint + "/AddWorkout", {
                method: "POST",
                headers: { "Content-Type": "application/json; charset=utf-8" },
                body: JSON.stringify({
                    newDate: currentDate,
                    sessionType: type.value,
                    minutes: parseInt(minutes.value, 10),
                    equipmentMask: mask
                }),
                credentials: "same-origin",
                cache: "no-store"
            }).then(function (response) {
                if (!response.ok) { throw new Error("HTTP " + response.status); }
                return response.json();
            }).then(function (json) {
                var result = json.d || {};
                if (result.ok) {
                    try {
                        window.sessionStorage.setItem("bst_day_action", "Entrenamiento añadido para el " + longDate(currentDate) + ". Puedes editar sus ejercicios.");
                    } catch (e) { /* sin almacenamiento */ }
                    window.location.href = result.url;
                    return;
                }
                busy = false;
                submit.disabled = false;
                error.textContent = result.message || "No se ha podido añadir.";
            }).catch(function () {
                busy = false;
                submit.disabled = false;
                error.textContent = "No se ha podido añadir. Revisa la conexión.";
            });
        });
    }

    if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", init); } else { init(); }
})();

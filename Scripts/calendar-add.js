/*
 * Añadir un entrenamiento (Controls/AddWorkoutDialog.ascx: calendario, inicio y semana).
 * [data-cal-add="yyyy-MM-dd"] abre la ventana [data-cal-add-dialog] para ese día; [data-cal-add-pick] (0.162), eligiendo
 * el día en ella ([data-cal-when-day] o la fecha). Tres formas de añadirlo ([data-cal-tab]):
 * - «Generar»: tipo, duración y material (Calendar.aspx/AddWorkout).
 * - «Desde cero» (0.160): vacío, solo con el material (AddEmptyWorkout); los bloques se añaden en su detalle.
 * - «Favoritos» (0.161): un día guardado (favorite-days.js, AddFavoriteDay).
 * Después se abre su detalle (Day.aspx), donde se puede editar.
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
        var mode = "generate";
        var hint = dialog.querySelector("[data-cal-hint]");
        var hints = {
            generate: "Se genera con ejercicios de tu catálogo y después puedes editarlo.",
            empty: "Elige el material y móntalo tú: después añades los bloques y le pones nombre.",
            favorites: "Toca uno para ponerlo en este día. Después puedes editarlo."
        };

        function showMode(name) {
            mode = name;
            hint.textContent = hints[name];
            error.textContent = "";
            submit.hidden = name === "favorites";
            submit.textContent = name === "empty" ? "Crear" : "Añadir";
            Array.prototype.forEach.call(dialog.querySelectorAll("[data-cal-tab]"), function (tab) {
                tab.setAttribute("aria-pressed", tab.getAttribute("data-cal-tab") === name ? "true" : "false");
            });
            Array.prototype.forEach.call(dialog.querySelectorAll("[data-cal-panel]"), function (panel) {
                panel.hidden = panel.getAttribute("data-cal-panel").split(" ").indexOf(name) < 0;
            });
            if (name === "favorites") {
                window.bstFavoriteDays.load(dialog.querySelector("[data-cal-panel=favorites]"), function (item) {
                    send("AddFavoriteDay", { newDate: currentDate, favoriteDayId: item.id }, "«" + item.title + "» añadido para el " + longDate(currentDate) + ".");
                });
            }
        }

        Array.prototype.forEach.call(dialog.querySelectorAll("[data-cal-tab]"), function (tab) {
            tab.addEventListener("click", function () { showMode(tab.getAttribute("data-cal-tab")); });
        });

        dialog.querySelector("[data-cal-add-cancel]").addEventListener("click", function () { dialog.close(); });
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { dialog.close(); } });

        // ---- Elegir el día (0.162)

        var when = dialog.querySelector("[data-cal-when]");
        var dateInput = document.getElementById("calAddDate");

        function setDate(iso) {
            currentDate = iso;
            title.textContent = iso ? "Para el " + longDate(iso) : "Elige un día";
            error.textContent = "";
            dateInput.value = iso;
            Array.prototype.forEach.call(when.querySelectorAll("[data-cal-when-day]"), function (chip) {
                chip.setAttribute("aria-pressed", chip.getAttribute("data-cal-when-day") === iso ? "true" : "false");
            });
        }

        when.addEventListener("click", function (event) {
            var chip = event.target.closest("[data-cal-when-day]");
            if (chip) { setDate(chip.getAttribute("data-cal-when-day")); }
        });
        dateInput.addEventListener("change", function () { setDate(dateInput.value); });

        document.addEventListener("click", function (event) {
            var button = event.target.closest ? event.target.closest("[data-cal-add], [data-cal-add-pick]") : null;
            if (!button) { return; }
            var grid = button.closest("[data-cal-grid]");
            if (grid && grid.classList.contains("is-move-mode")) { return; }
            event.preventDefault();
            event.stopPropagation();
            var pick = button.hasAttribute("data-cal-add-pick");
            var first = when.querySelector("[data-cal-when-day]");
            when.hidden = !pick;
            setDate(pick ? (first ? first.getAttribute("data-cal-when-day") : "") : button.getAttribute("data-cal-add"));
            showMode("generate");
            if (typeof dialog.showModal === "function") { dialog.showModal(); } else { dialog.setAttribute("open", ""); }
        });

        submit.addEventListener("click", function (event) {
            event.preventDefault();
            if (busy) { return; }
            var mask = 0;
            Array.prototype.forEach.call(form.querySelectorAll("input[name=calAddEquipment]:checked"), function (c) {
                mask |= parseInt(c.value, 10) || 0;
            });
            if (mode === "empty") {
                send("AddEmptyWorkout", { newDate: currentDate, equipmentMask: mask }, "Entrenamiento creado para el " + longDate(currentDate) + ". Añade sus bloques.");
                return;
            }
            var type = form.querySelector("input[name=calAddType]:checked");
            if (!type) { error.textContent = "Elige un tipo de sesión."; return; }
            send("AddWorkout", { newDate: currentDate, sessionType: type.value, minutes: parseInt(minutes.value, 10), equipmentMask: mask },
                "Entrenamiento añadido para el " + longDate(currentDate) + ". Puedes editar sus ejercicios.");
        });

        function send(method, data, success) {
            if (busy) { return; }
            if (!currentDate) { error.textContent = "Elige un día."; return; }
            busy = true;
            submit.disabled = true;
            error.textContent = "";
            fetch(endpoint + "/" + method, {
                method: "POST",
                headers: { "Content-Type": "application/json; charset=utf-8" },
                body: JSON.stringify(data),
                credentials: "same-origin",
                cache: "no-store"
            }).then(function (response) {
                if (!response.ok) { throw new Error("HTTP " + response.status); }
                return response.json();
            }).then(function (json) {
                var result = json.d || {};
                if (result.ok) {
                    try {
                        window.sessionStorage.setItem("bst_day_action", success);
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
        }
    }

    if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", init); } else { init(); }
})();

/* Calendario de surf (Surf.aspx, 0.59.0).
   [data-surf-add="yyyy-MM-dd"] (el «+» de cada día y «Nueva sesión») abre la ventana [data-surf-add-dialog]
   con esa fecha. El formulario es el de la página (Web Forms): «Guardar sesión» hace el postback normal.
   Si el servidor devuelve un error, la ventana llega con data-open="1" y se abre sola. */
(function () {
    "use strict";

    var months = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
    var weekdays = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];

    function longDate(iso) {
        var p = (iso || "").split("-");
        if (p.length !== 3) { return ""; }
        var d = new Date(parseInt(p[0], 10), parseInt(p[1], 10) - 1, parseInt(p[2], 10));
        return weekdays[d.getDay()] + ", " + d.getDate() + " de " + months[d.getMonth()];
    }

    function init() {
        var dialog = document.querySelector("[data-surf-add-dialog]");
        if (!dialog) { return; }
        var title = dialog.querySelector("[data-surf-add-title]");
        var dateInput = dialog.querySelector("[data-surf-date-input]");

        var slots = dialog.querySelector("[data-surf-slots]");

        function setTitle() {
            var text = dateInput && dateInput.value ? longDate(dateInput.value) : "";
            title.textContent = text ? text.charAt(0).toUpperCase() + text.slice(1) : "Nueva sesión";
            setSlots();
        }

        /* Parte del día (0.169): solo si la sesión es de hoy; se propone la de ahora. */
        function setSlots() {
            if (!slots) { return; }
            slots.hidden = !dateInput || dateInput.value !== slots.getAttribute("data-today");
            if (slots.hidden || slots.querySelector("input:checked")) { return; }
            var hour = new Date().getHours();
            slots.querySelector('input[value="' + (hour < 14 ? "AM" : hour < 21 ? "PM" : "Night") + '"]').checked = true;
        }

        function open(iso) {
            if (iso && dateInput) { dateInput.value = iso; }
            setTitle();
            if (typeof dialog.showModal === "function") { if (!dialog.open) { dialog.showModal(); } }
            else { dialog.setAttribute("open", ""); }
        }

        function close() {
            if (typeof dialog.close === "function") { dialog.close(); } else { dialog.removeAttribute("open"); }
        }

        Array.prototype.forEach.call(dialog.querySelectorAll("[data-surf-add-cancel]"), function (b) {
            b.addEventListener("click", close);
        });
        dialog.addEventListener("click", function (e) { if (e.target === dialog) { close(); } });
        if (dateInput) { dateInput.addEventListener("change", setTitle); }

        document.addEventListener("click", function (e) {
            var button = e.target.closest ? e.target.closest("[data-surf-add]") : null;
            if (!button) { return; }
            e.preventDefault();
            e.stopPropagation();
            open(button.getAttribute("data-surf-add"));
        });

        if (dialog.getAttribute("data-open") === "1") { open(null); }

        initEnergy();

        initDay(open);
    }

    /* Energía de las olas a mano (0.169): la ventana se abre sola con el motivo si no se pudo copiar de Surf-Forecast,
       o con [data-surf-energy-edit] en la tarjeta de la sesión. Guarda con Surf.aspx/SaveEnergy. */
    function initEnergy() {
        var dialog = document.querySelector("[data-surf-energy-dialog]");
        if (!dialog) { return; }
        var input = dialog.querySelector("#surfEnergyInput");
        var error = dialog.querySelector("[data-surf-energy-error]");
        var reason = dialog.querySelector("[data-surf-energy-reason]");
        var save = dialog.querySelector("[data-surf-energy-save]");
        var sessionId = 0;
        var month = (window.location.search.match(/[?&]month=(\d{4}-\d{2})/) || [])[1];
        var pageUrl = window.location.pathname + (month ? "?month=" + month : "");

        // Al recargar no se repite el aviso.
        if (/[?&]saved=/.test(window.location.search) && window.history.replaceState) {
            window.history.replaceState(null, "", pageUrl);
        }

        function setError(text) {
            error.textContent = text;
            error.hidden = !text;
            if (text) { input.setAttribute("aria-invalid", "true"); } else { input.removeAttribute("aria-invalid"); }
        }

        function open(id, value) {
            sessionId = id;
            input.value = value || "";
            setError("");
            if (typeof dialog.showModal === "function") { if (!dialog.open) { dialog.showModal(); } }
            else { dialog.setAttribute("open", ""); }
            input.focus();
            input.select();
        }

        function close() {
            if (typeof dialog.close === "function") { dialog.close(); } else { dialog.removeAttribute("open"); }
        }

        function send() {
            if (save.disabled) { return; }
            if (!input.value.trim() && !dialog.hasAttribute("data-can-clear")) {
                setError("Escribe la energía o pulsa «Ahora no».");
                input.focus();
                return;
            }
            save.disabled = true;
            setError("");
            fetch(window.location.pathname + "/SaveEnergy", {
                method: "POST",
                headers: { "Content-Type": "application/json; charset=utf-8" },
                body: JSON.stringify({ surfSessionId: sessionId, energy: input.value }),
                credentials: "same-origin",
                cache: "no-store"
            }).then(function (response) {
                if (!response.ok) { throw new Error("HTTP " + response.status); }
                return response.json();
            }).then(function (json) {
                var result = json.d || {};
                if (result.ok) {
                    window.location.href = pageUrl + (month ? "&" : "?") + "saved=energy";
                    return;
                }
                save.disabled = false;
                setError(result.message || "No se ha podido guardar.");
                input.focus();
            }).catch(function () {
                save.disabled = false;
                setError("No se ha podido guardar. Revisa la conexión y vuelve a intentarlo.");
            });
        }

        Array.prototype.forEach.call(dialog.querySelectorAll("[data-surf-energy-close]"), function (b) {
            b.addEventListener("click", close);
        });
        dialog.addEventListener("click", function (e) { if (e.target === dialog) { close(); } });
        save.addEventListener("click", send);
        // El campo está dentro del formulario de la página: Intro guarda la energía, no envía la página.
        input.addEventListener("keydown", function (e) { if (e.key === "Enter") { e.preventDefault(); send(); } });

        document.addEventListener("click", function (e) {
            var button = e.target.closest ? e.target.closest("[data-surf-energy-edit]") : null;
            if (!button) { return; }
            var value = button.getAttribute("data-value");
            dialog.querySelector("[data-surf-energy-eyebrow]").textContent = "Surf";
            dialog.querySelector("[data-surf-energy-title]").textContent = "Energía de las olas";
            dialog.querySelector("[data-surf-energy-later]").textContent = "Cancelar";
            reason.textContent = value ? "Déjala vacía para quitarla." : "Escribe el número de kJ de ese día.";
            if (value) { dialog.setAttribute("data-can-clear", ""); } else { dialog.removeAttribute("data-can-clear"); }
            open(parseInt(button.getAttribute("data-surf-energy-edit"), 10), value);
        });

        if (dialog.getAttribute("data-alert") === "1" && dialog.getAttribute("data-session") !== "0") {
            open(parseInt(dialog.getAttribute("data-session"), 10), dialog.getAttribute("data-suggested"));
        }
    }

    /* Detalle del día (0.60.0): [data-surf-day="yyyy-MM-dd"] abre [data-surf-day-dialog] con el contenido de
       <template data-surf-day-template> (tarjetas de SurfDayHtml). «Borrar sesión» rellena surfDeleteId y
       pulsa el botón oculto del servidor. */
    function initDay(openAdd) {
        var dialog = document.querySelector("[data-surf-day-dialog]");
        if (!dialog) { return; }
        var title = dialog.querySelector("[data-surf-day-title]");
        var body = dialog.querySelector("[data-surf-day-body]");
        var addButton = dialog.querySelector("[data-surf-day-add]");
        var deleteId = document.querySelector("[data-surf-delete-id]");
        var deleteSubmit = document.querySelector("[data-surf-delete-submit]");
        var currentIso = "";

        function close() {
            if (typeof dialog.close === "function") { dialog.close(); } else { dialog.removeAttribute("open"); }
        }

        function show(iso) {
            var template = document.querySelector('template[data-surf-day-template="' + iso + '"]');
            if (!template) { return false; }
            currentIso = iso;
            title.textContent = template.getAttribute("data-title") || iso;
            addButton.hidden = template.getAttribute("data-can-add") !== "1";
            body.innerHTML = "";
            body.appendChild(document.importNode(template.content, true));
            if (typeof dialog.showModal === "function") { if (!dialog.open) { dialog.showModal(); } }
            else { dialog.setAttribute("open", ""); }
            body.scrollTop = 0;
            return true;
        }

        dialog.querySelector("[data-surf-day-close]").addEventListener("click", close);
        dialog.addEventListener("click", function (e) { if (e.target === dialog) { close(); } });
        addButton.addEventListener("click", function () { close(); openAdd(currentIso); });

        body.addEventListener("click", function (e) {
            var del = e.target.closest ? e.target.closest("[data-surf-delete]") : null;
            if (!del || !deleteId || !deleteSubmit) { return; }
            if (!window.confirm("¿Borrar esta sesión de surf?")) { return; }
            deleteId.value = del.getAttribute("data-surf-delete");
            deleteSubmit.click();
        });

        document.addEventListener("click", function (e) {
            if (!e.target.closest || e.target.closest("[data-surf-add]") || e.target.closest("dialog")) { return; }
            var trigger = e.target.closest("[data-surf-day]");
            // En el calendario, toda la casilla de un día con sesiones abre su detalle.
            if (!trigger) {
                var cell = e.target.closest(".cal-cell.has-surf[data-surf-date]");
                if (cell) { trigger = cell.querySelector("[data-surf-day]"); }
            }
            if (!trigger) { return; }
            if (show(trigger.getAttribute("data-surf-day"))) { e.preventDefault(); }
        });
    }

    if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", init); }
    else { init(); }
})();

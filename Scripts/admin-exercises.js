/*
 * Catálogo de ejercicios del admin (AdminExercises.aspx).
 * - [data-ex-toggle] activa o desactiva el ejercicio sin recargar (AdminExercises.aspx/SetActive): la
 *   fila se queda donde está, marcada como «Inactivo», y no se pierde el scroll.
 * - [data-ex-delete] lo elimina del catálogo tras confirmar (AdminExercises.aspx/Delete, 0.92): los
 *   planes donde ya estaba no cambian.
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
})();

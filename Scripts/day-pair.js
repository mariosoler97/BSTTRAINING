/*
 * Entrenar solo o en pareja (0.151), en Day.aspx:
 * - [data-pair-open] abre [data-pair-dialog]: Individual / En pareja y de qué material hay para los dos.
 *   Se guarda con el PageMethod SetPair y se recarga el día.
 * - [data-pair-ex] cambia un ejercicio por repeticiones entre «Synchro» y «I go, you go» (SetPairMode).
 */
(function () {
    "use strict";

    var dialog = document.querySelector("[data-pair-dialog]");
    var opener = document.querySelector("[data-pair-open]");
    var busy = false;

    function toast(message, isError) {
        if (window.forjaToast) { window.forjaToast(message, isError ? "error" : undefined); }
    }

    function call(method, args, done) {
        if (busy) { return; }
        busy = true;
        window.PageMethods[method].apply(window.PageMethods, args.concat([function (result) {
            busy = false;
            if (!result || !result.ok) { toast((result && result.message) || "No se ha podido guardar.", true); return; }
            window.bstDayReload(done);
        }, function () {
            busy = false;
            toast("No se ha podido guardar. Revisa la conexión.", true);
        }]));
    }

    document.addEventListener("click", function (event) {
        var button = event.target.closest ? event.target.closest("[data-pair-ex]") : null;
        if (!button) { return; }
        var next = button.getAttribute("data-pair-mode") === "2" ? 1 : 2;
        call("SetPairMode", [parseInt(button.getAttribute("data-pair-ex"), 10), next],
            next === 2 ? "Ahora va por turnos: I go, you go." : "Ahora va a la vez: Synchro.");
    });

    if (!dialog || !opener) { return; }
    var gear = dialog.querySelector("[data-pair-gear]");

    function isPair() {
        return dialog.querySelector('[name="pairMode"][value="2"]').checked;
    }

    function refresh() { gear.hidden = !isPair(); }

    opener.addEventListener("click", function () {
        refresh();
        if (typeof dialog.showModal === "function") { dialog.showModal(); } else { dialog.setAttribute("open", ""); }
    });
    dialog.addEventListener("change", refresh);
    dialog.addEventListener("click", function (event) {
        if (event.target === dialog || event.target.closest("[data-pair-close]")) { dialog.close(); return; }
        if (!event.target.closest("[data-pair-save]")) { return; }
        var mask = 0;
        Array.prototype.forEach.call(dialog.querySelectorAll("[data-pair-mask]:checked"), function (box) {
            mask |= parseInt(box.value, 10) || 0;
        });
        call("SetPair", [parseInt(opener.getAttribute("data-day-id"), 10), isPair(), mask],
            isPair() ? "Entrenamiento en pareja." : "Entrenamiento individual.");
    });
})();

/*
 * MA'S FOOD TRUCKER · objetivos (Food/Goals.aspx): gramos de cada macro en vivo, repartos habituales,
 * aviso si los porcentajes no suman 100 y calculadora (metabolismo basal del perfil × actividad ± objetivo).
 */
(function () {
    "use strict";

    var root = document.querySelector("[data-ft-goals]");
    if (!root) { return; }
    var kcalInput = root.querySelector("[data-ft-goal-kcal]");
    var pct = {
        p: root.querySelector("[data-ft-goal-pct=p]"),
        c: root.querySelector("[data-ft-goal-pct=c]"),
        f: root.querySelector("[data-ft-goal-pct=f]")
    };
    var KCAL_PER_GRAM = { p: 4, c: 4, f: 9 };
    var sumText = root.querySelector("[data-ft-goal-sum]");

    function value(input) {
        var n = parseInt(input && input.value, 10);
        return isNaN(n) ? 0 : n;
    }

    function refresh() {
        var kcal = value(kcalInput);
        var total = 0;
        Object.keys(pct).forEach(function (key) {
            var p = value(pct[key]);
            total += p;
            var grams = root.querySelector("[data-ft-goal-grams=" + key + "]");
            if (grams) { grams.textContent = kcal > 0 ? Math.round(kcal * p / 100 / KCAL_PER_GRAM[key]) + " g al día" : ""; }
            var bar = root.querySelector("[data-ft-split=" + key + "]");
            if (bar) { bar.style.flexGrow = String(Math.max(p, 0)); }
        });
        Array.prototype.forEach.call(root.querySelectorAll("[data-ft-preset]"), function (chip) {
            var parts = chip.getAttribute("data-ft-preset").split(",");
            chip.classList.toggle("is-active", value(pct.p) === +parts[0] && value(pct.c) === +parts[1] && value(pct.f) === +parts[2]);
        });
        sumText.textContent = total === 100 ? "Suma 100 %." : "Ahora suman " + total + " %: tienen que sumar 100 %.";
        sumText.classList.toggle("is-error", total !== 100);
    }

    Array.prototype.forEach.call(root.querySelectorAll("[data-ft-preset]"), function (chip) {
        chip.addEventListener("click", function () {
            var parts = chip.getAttribute("data-ft-preset").split(",");
            pct.p.value = parts[0];
            pct.c.value = parts[1];
            pct.f.value = parts[2];
            refresh();
        });
    });
    [kcalInput, pct.p, pct.c, pct.f].forEach(function (input) { if (input) { input.addEventListener("input", refresh); } });

    // Calculadora.
    var bmr = parseFloat(root.getAttribute("data-bmr"));
    var activity = root.querySelector("[data-ft-calc-activity]");
    var plan = root.querySelector("[data-ft-calc-plan]");
    var result = root.querySelector("[data-ft-calc-result]");
    var use = root.querySelector("[data-ft-calc-use]");
    function suggestion() {
        if (isNaN(bmr) || !activity || !plan) { return 0; }
        var kcal = Math.round((bmr * parseFloat(activity.value) + parseInt(plan.value, 10)) / 50) * 50;
        return Math.min(6000, Math.max(1000, kcal));
    }
    function refreshCalc() {
        var kcal = suggestion();
        if (result) { result.textContent = kcal ? kcal.toLocaleString("es-ES") : "—"; }
    }
    if (activity && plan) {
        activity.addEventListener("change", refreshCalc);
        plan.addEventListener("change", refreshCalc);
        use.addEventListener("click", function () {
            var kcal = suggestion();
            if (!kcal) { return; }
            kcalInput.value = String(kcal);
            refresh();
            kcalInput.focus();
            if (window.ftApp) { window.ftApp.toast("Pulsa «Guardar objetivo» para quedártelo."); }
        });
    }

    refresh();
    refreshCalc();
})();

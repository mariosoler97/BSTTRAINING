/*
 * MA'S FOOD TRACKER · peso (0.128): al pasar, enfocar o tocar un punto de la gráfica, su fecha y su peso
 * en un aviso encima (el <title> de cada punto queda para quien no use el ratón ni el táctil).
 */
(function () {
    "use strict";

    var wrap = document.querySelector(".ft-wchart-wrap");
    var tip = document.querySelector("[data-ft-wtip]");
    if (!wrap || !tip) { return; }

    function show(point) {
        var dot = point.querySelector(".ft-wchart-dot");
        var box = wrap.getBoundingClientRect();
        var r = dot.getBoundingClientRect();
        tip.textContent = point.getAttribute("data-ft-wpoint");
        tip.hidden = false;
        var left = r.left + r.width / 2 - box.left;
        var half = tip.offsetWidth / 2;
        tip.style.left = Math.max(half, Math.min(box.width - half, left)) + "px";
        tip.style.top = (r.top - box.top - 8) + "px";
        Array.prototype.forEach.call(wrap.querySelectorAll(".ft-wchart-pt.is-active"), function (p) { p.classList.remove("is-active"); });
        point.classList.add("is-active");
    }

    function hide() {
        tip.hidden = true;
        Array.prototype.forEach.call(wrap.querySelectorAll(".ft-wchart-pt.is-active"), function (p) { p.classList.remove("is-active"); });
    }

    Array.prototype.forEach.call(wrap.querySelectorAll("[data-ft-wpoint]"), function (point) {
        point.addEventListener("pointerenter", function () { show(point); });
        point.addEventListener("focus", function () { show(point); });
        point.addEventListener("click", function () { show(point); });
        point.addEventListener("blur", hide);
    });
    wrap.addEventListener("pointerleave", function (event) { if (event.pointerType === "mouse") { hide(); } });
})();

/*
 * MA'S FOOD TRACKER · colección de gatos (0.113).
 * En Food/Cats.aspx guarda cuántos gatos has visto ya; en el calendario, la tarjeta de la colección
 * ([data-ft-cats-card]) dice «¡Nuevo!» si hay más conseguidos que vistos. Solo localStorage del navegador.
 */
(function () {
    "use strict";

    var KEY = "ft_cats_seen";

    function seen() {
        try { return parseInt(window.localStorage.getItem(KEY), 10) || 0; } catch (e) { return 0; }
    }

    var page = document.querySelector("[data-ft-cats]");
    if (page) {
        try { window.localStorage.setItem(KEY, page.getAttribute("data-unlocked") || "0"); } catch (e) { /* sin almacenamiento */ }
    }

    var card = document.querySelector("[data-ft-cats-card]");
    if (card) {
        var unlocked = parseInt(card.getAttribute("data-unlocked"), 10) || 0;
        var badge = card.querySelector("[data-ft-cats-new]");
        if (badge) { badge.hidden = !(unlocked > seen()); }
    }
})();

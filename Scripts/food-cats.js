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
        // 0.122: si hay más conseguidos que la última vez, el gato lo celebra.
        var now = parseInt(page.getAttribute("data-unlocked"), 10) || 0;
        var fresh = now - seen();
        var party = page.querySelector("[data-ft-cats-party]");
        if (party && fresh > 0) {
            party.querySelector("[data-ft-cats-party-text]").textContent = fresh === 1
                ? "Has conseguido un gato desde la última vez."
                : "Has conseguido " + fresh + " gatos desde la última vez.";
            if (fresh > 1) { party.querySelector("[data-ft-cats-party-title]").textContent = "¡Gatos nuevos!"; }
            party.hidden = false;
        }
        try { window.localStorage.setItem(KEY, page.getAttribute("data-unlocked") || "0"); } catch (e) { /* sin almacenamiento */ }
    }

    var card = document.querySelector("[data-ft-cats-card]");
    if (card) {
        var unlocked = parseInt(card.getAttribute("data-unlocked"), 10) || 0;
        var badge = card.querySelector("[data-ft-cats-new]");
        if (badge) { badge.hidden = !(unlocked > seen()); }
    }
})();

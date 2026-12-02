/*
 * Modo invitado: selector de duración y personas (Guest.aspx).
 * - Paso 1 (data-reload="0"): actualiza los enlaces a los grupos con las opciones elegidas.
 * - Pasos 2 y 3 (data-reload="1"): vuelve a cargar la página con las nuevas opciones.
 * La última elección se recuerda en este navegador (localStorage). No se envía nada al servidor.
 */
(function () {
    "use strict";

    var STORAGE_KEY = "bst_guest_config";

    function readStored() {
        try {
            var value = JSON.parse(window.localStorage.getItem(STORAGE_KEY) || "null");
            return value && typeof value === "object" ? value : null;
        } catch (e) {
            return null;
        }
    }

    function store(config) {
        try { window.localStorage.setItem(STORAGE_KEY, JSON.stringify(config)); } catch (e) { /* sin almacenamiento */ }
    }

    function selected(root, name) {
        var input = root.querySelector("input[name='" + name + "']:checked");
        return input ? input.value : null;
    }

    function select(root, name, value) {
        var input = root.querySelector("input[name='" + name + "'][value='" + String(value) + "']");
        if (input) { input.checked = true; }
        return !!input;
    }

    function withOptions(href, config) {
        var url = new URL(href, window.location.href);
        url.searchParams.set("min", config.min);
        url.searchParams.set("p", config.p);
        return url.pathname + url.search + url.hash;
    }

    document.addEventListener("DOMContentLoaded", function () {
        var root = document.querySelector("[data-guest-config]");
        if (!root) { return; }
        var reload = root.getAttribute("data-reload") === "1";

        function current() {
            return { min: selected(root, "guestMin") || "30", p: selected(root, "guestPeople") || "1" };
        }

        function updateLinks() {
            var config = current();
            var links = document.querySelectorAll("[data-guest-link]");
            for (var i = 0; i < links.length; i += 1) {
                links[i].setAttribute("href", withOptions(links[i].getAttribute("data-guest-link"), config));
            }
        }

        // En el paso 1, sin opciones en la URL, se recupera la última elección.
        if (!reload && root.getAttribute("data-explicit") !== "1") {
            var stored = readStored();
            if (stored) {
                select(root, "guestMin", stored.min);
                select(root, "guestPeople", stored.p);
            }
        }
        updateLinks();

        root.addEventListener("change", function () {
            var config = current();
            store(config);
            if (reload) {
                window.location.href = withOptions(window.location.href, config);
            } else {
                updateLinks();
            }
        });
    });
})();

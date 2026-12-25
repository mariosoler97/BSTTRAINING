/*
 * MA'S FOOD TRACKER · común a todas sus páginas (Food/Food.Master).
 * - window.ftApp.call(endpoint, método, datos): llama a un PageMethod y devuelve su resultado (json.d).
 * - window.ftApp.toast(texto) y ftApp.reloadWith(texto, url, ancla): aviso tras recargar la página.
 * - Registra el mismo service worker que BST Training (no guarda páginas con datos personales).
 * - Ayuda para instalarla: en iPhone, «Compartir → Añadir a pantalla de inicio»; en Android, el botón del navegador.
 */
(function () {
    "use strict";

    var FLASH_KEY = "ft_flash";
    var toastTimer = null;

    function toast(text) {
        var box = document.getElementById("ftToast");
        if (!box || !text) { return; }
        // Con una ventana abierta (0.168), dentro de ella: fuera quedaría tapado y sin leer. Al cerrarla vuelve a la página.
        var open = document.querySelectorAll("dialog[open]");
        var host = open.length ? open[open.length - 1] : document.body;
        if (box.parentNode !== host) {
            host.appendChild(box);
            if (host !== document.body) { host.addEventListener("close", function () { document.body.appendChild(box); }, { once: true }); }
        }
        box.textContent = text;
        box.hidden = false;
        box.classList.remove("is-visible");
        void box.offsetWidth;
        box.classList.add("is-visible");
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(function () {
            box.classList.remove("is-visible");
            window.setTimeout(function () { box.hidden = true; }, 250);
        }, 3200);
    }

    // Sesión caducada: al inicio de sesión de la propia app (no al de BST Training), volviendo luego aquí.
    function goToLogin() {
        var login = document.body ? document.body.getAttribute("data-login") : null;
        if (!login) { return; }
        var back = window.location.pathname + window.location.search;
        window.setTimeout(function () {
            window.location.href = login + "?ReturnUrl=" + encodeURIComponent(back);
        }, 1200);
    }

    function call(endpoint, method, data) {
        return fetch(endpoint + "/" + method, {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=utf-8" },
            body: JSON.stringify(data || {}),
            credentials: "same-origin",
            cache: "no-store"
        }).then(function (response) {
            // Sin sesión, Forms Authentication redirige al login (llega su HTML en lugar de JSON).
            var type = response.headers.get("Content-Type") || "";
            if (response.status === 401 || response.status === 403 || response.redirected || (response.ok && type.indexOf("json") < 0)) {
                goToLogin();
                throw new Error("Tu sesión ha caducado. Vuelve a entrar.");
            }
            if (!response.ok) { throw new Error("No se ha podido conectar. Inténtalo otra vez."); }
            return response.json();
        }).then(function (json) {
            return json && json.d ? json.d : {};
        }, function (error) {
            if (error && error.message) { throw error; }
            throw new Error("Sin conexión. Inténtalo otra vez.");
        });
    }

    // Recarga la página y muestra el aviso al volver (y baja hasta el ancla, si la hay).
    function reloadWith(text, url, anchor) {
        try { window.sessionStorage.setItem(FLASH_KEY, JSON.stringify({ text: text || "", anchor: anchor || "" })); } catch (e) { /* sin almacenamiento */ }
        if (url && url !== window.location.href) { window.location.href = url; } else { window.location.reload(); }
    }

    function showFlash() {
        var raw = null;
        try {
            raw = window.sessionStorage.getItem(FLASH_KEY);
            window.sessionStorage.removeItem(FLASH_KEY);
        } catch (e) { /* sin almacenamiento */ }
        if (!raw) { return; }
        var flash;
        try { flash = JSON.parse(raw); } catch (e) { return; }
        if (flash.anchor) {
            var target = document.getElementById(flash.anchor);
            if (target) { target.scrollIntoView({ block: "center" }); target.classList.add("is-flash"); }
        }
        if (flash.text) { toast(flash.text); }
    }

    function number(value, decimals) {
        var n = Number(value) || 0;
        var factor = Math.pow(10, decimals || 0);
        return (Math.round(n * factor) / factor).toLocaleString("es-ES", { maximumFractionDigits: decimals || 0 });
    }

    window.ftApp = { call: call, toast: toast, reloadWith: reloadWith, number: number };

    // Tema (0.132, Food/Settings.aspx): automático, claro u oscuro; window.ftTheme está en el <head> de Food.Master.
    (function () {
        var buttons = Array.prototype.slice.call(document.querySelectorAll("[data-ft-theme-set]"));
        if (buttons.length === 0 || !window.ftTheme) { return; }
        function paint() {
            buttons.forEach(function (b) { b.setAttribute("aria-pressed", String(b.getAttribute("data-ft-theme-set") === window.ftTheme.get())); });
        }
        buttons.forEach(function (b) {
            b.addEventListener("click", function () {
                window.ftTheme.set(b.getAttribute("data-ft-theme-set"));
                paint();
            });
        });
        paint();
    })();

    // Animaciones sí / no (0.121): interruptor de Ajustes; se guarda en este dispositivo (ft_motion = on | off).
    // El script del <head> de Food.Master aplica html.ft-no-motion antes de pintar.
    (function () {
        var input = document.querySelector("[data-ft-motion]");
        if (!input) { return; }
        var html = document.documentElement;
        input.checked = !html.classList.contains("ft-no-motion");
        input.addEventListener("change", function () {
            html.classList.toggle("ft-no-motion", !input.checked);
            try { window.localStorage.setItem("ft_motion", input.checked ? "on" : "off"); } catch (e) { }
            toast(input.checked ? "Animaciones activadas." : "Animaciones desactivadas.");
        });
    })();

    // Logros nuevos (0.126): Food.Master pone lo conseguido en #ftAchievements; si hay algo más que en la última
    // visita (ft_cats_known, por dispositivo), sale un aviso con el gato saltando. La primera vez solo se guarda.
    (function () {
        var data = document.getElementById("ftAchievements");
        if (!data) { return; }
        var items;
        try { items = JSON.parse(data.textContent || "[]"); } catch (e) { return; }
        var KNOWN = "ft_cats_known";
        var current = {};
        items.forEach(function (item) { current[item.k] = item.l; });
        var known = null;
        try { known = JSON.parse(window.localStorage.getItem(KNOWN) || "null"); } catch (e) { known = null; }
        try { window.localStorage.setItem(KNOWN, JSON.stringify(current)); } catch (e) { return; }
        // En la propia colección ya lo celebra su página.
        if (!known || typeof known !== "object" || document.querySelector("[data-ft-cats]")) { return; }
        var fresh = items.filter(function (item) { return item.l > (known[item.k] || 0); });
        if (fresh.length === 0) { return; }

        var first = fresh[0];
        var title = fresh.length > 1 ? "¡" + fresh.length + " logros nuevos!"
            : first.t ? "¡Medalla de " + first.t.toLowerCase() + "!" : "¡Gato nuevo!";
        var text = fresh.map(function (item) { return (item.b ? item.b + " " : "") + item.n; }).join(" · ");

        var box = document.createElement("a");
        box.className = "ft-achieve";
        box.href = data.getAttribute("data-cats-url") || "#";
        box.setAttribute("role", "status");
        var sprite = document.createElement("span");
        sprite.className = "ft-sprite ft-achieve-cat";
        sprite.setAttribute("aria-hidden", "true");
        sprite.style.backgroundImage = "url('" + data.getAttribute("data-party") + "')";
        var copy = document.createElement("span");
        copy.className = "ft-achieve-text";
        var strong = document.createElement("strong");
        strong.textContent = title;
        var small = document.createElement("span");
        small.textContent = text;
        var more = document.createElement("em");
        more.textContent = "Ver la colección";
        copy.appendChild(strong);
        copy.appendChild(small);
        copy.appendChild(more);
        box.appendChild(sprite);
        box.appendChild(copy);
        window.setTimeout(function () {
            document.body.appendChild(box);
            window.requestAnimationFrame(function () { box.classList.add("is-in"); });
            window.setTimeout(function () {
                box.classList.remove("is-in");
                window.setTimeout(function () { box.remove(); }, 400);
            }, 7000);
        }, 900);
    })();

    // Intro en un campo de una ventana: nunca envía el formulario de Web Forms.
    document.addEventListener("keydown", function (event) {
        if (event.key !== "Enter") { return; }
        var target = event.target;
        if (!target || target.tagName !== "INPUT" || !target.closest("dialog")) { return; }
        event.preventDefault();
        target.dispatchEvent(new CustomEvent("ft-enter", { bubbles: true }));
    });

    // Service worker: el mismo de BST Training, con su versión en la URL.
    var swUrl = document.body ? document.body.getAttribute("data-sw") : null;
    var secure = window.isSecureContext || window.location.hostname === "localhost";
    if (swUrl && secure && "serviceWorker" in navigator) {
        window.addEventListener("load", function () {
            navigator.serviceWorker.register(swUrl, { scope: "/" }).catch(function () { /* funciona igual sin él */ });
        });
    }

    // Instalar: en iPhone no hay botón; se explica. En Android/Chrome se usa el aviso del navegador.
    var install = document.querySelector("[data-ft-install]");
    var standalone = (window.matchMedia && window.matchMedia("(display-mode: standalone)").matches) || window.navigator.standalone === true;
    if (install && !standalone) {
        var ua = navigator.userAgent || "";
        var isIos = /iPhone|iPad|iPod/.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1);
        if (isIos) {
            install.hidden = false;
            install.querySelector("[data-ft-install-ios]").hidden = false;
        }
        var deferred = null;
        var button = install.querySelector("[data-ft-install-button]");
        window.addEventListener("beforeinstallprompt", function (event) {
            event.preventDefault();
            deferred = event;
            install.hidden = false;
            button.hidden = false;
        });
        button.addEventListener("click", function () {
            if (!deferred) { return; }
            deferred.prompt();
            deferred.userChoice.then(function () { deferred = null; button.hidden = true; install.hidden = true; });
        });
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", showFlash);
    } else {
        showFlash();
    }
})();

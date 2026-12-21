/*
 * MA'S FOOD TRACKER · cheat day del diario (Food/Default.aspx, 0.105).
 * «Marcar como cheat day» abre la ventana de confirmación; al confirmar se guarda (PageMethod SetCheatDay),
 * el gato cae sobre su montaña de sushi con confeti (.ft-party, CSS) y se recarga el día.
 * «Quitar cheat day» lo desmarca y recarga. Sin animación si el sistema pide reducir el movimiento.
 */
(function () {
    "use strict";

    var root = document.querySelector("[data-ft-diary]");
    var app = window.ftApp;
    if (!root || !app) { return; }

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/food-cheat\.js.*$/i, "/Food/Default.aspx") : "Default.aspx";
    var day = root.getAttribute("data-day");
    var dialog = document.querySelector("[data-ft-cheat-dialog]");
    var busy = false;

    function diaryUrl() { return endpoint + "?d=" + encodeURIComponent(day); }

    function reducedMotion() {
        return document.documentElement.classList.contains("ft-no-motion");
    }

    function openDialog() {
        if (!dialog) { return; }
        var error = dialog.querySelector("[data-ft-cheat-error]");
        if (error) { error.textContent = ""; }
        if (typeof dialog.showModal === "function") { if (!dialog.open) { dialog.showModal(); } } else { dialog.setAttribute("open", ""); }
    }

    function closeDialog() {
        if (!dialog) { return; }
        if (typeof dialog.close === "function" && dialog.open) { dialog.close(); } else { dialog.removeAttribute("open"); }
    }

    // Celebración: el gato cae y rebota, salen sus «rayitas» de alegría, confeti y el rótulo.
    function party(imageSrc) {
        var overlay = document.createElement("div");
        overlay.className = "ft-party";
        overlay.setAttribute("role", "status");
        overlay.setAttribute("aria-live", "polite");

        var stage = document.createElement("div");
        stage.className = "ft-party-stage";

        var burst = document.createElement("div");
        burst.className = "ft-party-burst";
        burst.setAttribute("aria-hidden", "true");
        var colors = ["is-tomato", "is-orange", "is-noodle", "is-green", "is-pink"];
        for (var i = 0; i < 28; i++) {
            var bit = document.createElement("i");
            var angle = (i / 28) * Math.PI * 2 + (Math.random() - 0.5) * 0.4;
            var distance = 120 + Math.random() * 120;
            bit.className = colors[i % colors.length] + (i % 3 === 0 ? " is-round" : "");
            bit.style.setProperty("--x", Math.round(Math.cos(angle) * distance) + "px");
            bit.style.setProperty("--y", Math.round(Math.sin(angle) * distance - 40) + "px");
            bit.style.setProperty("--r", Math.round(Math.random() * 540 - 270) + "deg");
            bit.style.animationDelay = (0.55 + Math.random() * 0.18).toFixed(2) + "s";
            burst.appendChild(bit);
        }

        // 0.122: si el diario trae la animación del gato comiendo sushi (data-party), va con ella; si no, la imagen.
        var sprite = dialog ? dialog.getAttribute("data-party") : "";
        var cat;
        if (sprite) {
            cat = document.createElement("span");
            cat.className = "ft-party-cat";
            var frames = document.createElement("span");
            frames.className = "ft-sprite ft-sprite-sushi";
            frames.style.backgroundImage = "url('" + sprite + "')";
            cat.appendChild(frames);
        } else {
            cat = document.createElement("img");
            cat.className = "ft-party-cat";
            cat.src = imageSrc;
            cat.alt = "";
        }

        var title = document.createElement("p");
        title.className = "ft-party-title";
        title.textContent = "¡Cheat day!";

        stage.appendChild(burst);
        stage.appendChild(cat);
        stage.appendChild(title);
        overlay.appendChild(stage);
        document.body.appendChild(overlay);
        if (navigator.vibrate) { try { navigator.vibrate([30, 60, 30]); } catch (e) { /* sin vibración */ } }
    }

    function confirmCheat(button) {
        if (busy) { return; }
        busy = true;
        button.disabled = true;
        app.call(endpoint, "SetCheatDay", { day: day, isCheat: true }).then(function (result) {
            if (!result.ok) {
                busy = false;
                button.disabled = false;
                var error = dialog.querySelector("[data-ft-cheat-error]");
                if (error) { error.textContent = result.message || "No se ha podido guardar."; }
                return;
            }
            var preview = dialog.querySelector(".ft-cheat-preview");
            closeDialog();
            var quiet = reducedMotion();
            party(preview ? preview.src : "");
            window.setTimeout(function () { app.reloadWith(result.message, diaryUrl(), ""); }, quiet ? 1200 : 2600);
        }).catch(function (e) {
            busy = false;
            button.disabled = false;
            app.toast(e.message);
        });
    }

    function removeCheat(button) {
        if (busy) { return; }
        busy = true;
        button.disabled = true;
        app.call(endpoint, "SetCheatDay", { day: day, isCheat: false }).then(function (result) {
            if (!result.ok) { busy = false; button.disabled = false; app.toast(result.message); return; }
            app.reloadWith(result.message, diaryUrl(), "");
        }).catch(function (e) { busy = false; button.disabled = false; app.toast(e.message); });
    }

    var openButton = document.querySelector("[data-ft-cheat-open]");
    if (openButton) { openButton.addEventListener("click", openDialog); }

    var offButton = document.querySelector("[data-ft-cheat-off]");
    if (offButton) { offButton.addEventListener("click", function () { removeCheat(offButton); }); }

    if (dialog) {
        Array.prototype.forEach.call(dialog.querySelectorAll("[data-ft-close]"), function (b) {
            b.addEventListener("click", closeDialog);
        });
        dialog.addEventListener("click", function (event) { if (event.target === dialog && !busy) { closeDialog(); } });
        var confirmButton = dialog.querySelector("[data-ft-cheat-confirm]");
        if (confirmButton) { confirmButton.addEventListener("click", function () { confirmCheat(confirmButton); }); }
    }
})();

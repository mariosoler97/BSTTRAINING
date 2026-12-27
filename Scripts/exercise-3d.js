/*
 * Animaciones 3D de los ejercicios (0.174): window.bst3d.
 *   bst3d.usable(modelo)            false si no hay WebGL, si ese modelo falló o si el equipo va demasiado lento
 *   bst3d.show(caja, modelo, texto, alFallar)   pinta el modelo dentro de la caja (un reproductor por caja)
 *   bst3d.hide(caja)                lo para y lo oculta
 * El reproductor (three.js, exercise-3d-player.js) solo se descarga la primera vez que hace falta. Los modelos
 * (Content/ejercicios-3d) se preparan con Tools/ejercicios-3d. Si algo falla se llama a alFallar, que pone el GIF.
 */
(function () {
    "use strict";

    var script = document.currentScript;
    var playerUrl = script.getAttribute("data-player");
    var dataUrl = script.getAttribute("data-models");
    var body = script.getAttribute("data-body") === "female" ? "female" : "male";
    var SLOW_KEY = "bst_3d_slow";
    var failed = {};
    var boxes = [];
    var loading = null;
    var webgl = null;
    var slow = false;
    try { slow = sessionStorage.getItem(SLOW_KEY) === "1"; } catch (e) { /* sin almacenamiento */ }

    function hasWebgl() {
        if (webgl === null) {
            try {
                var gl = document.createElement("canvas").getContext("webgl2");
                webgl = !!gl;
                var lose = gl && gl.getExtension("WEBGL_lose_context");
                if (lose) { lose.loseContext(); }
            } catch (e) { webgl = false; }
        }
        return webgl;
    }

    function usable(model) {
        return !!model && !slow && !failed[model] && hasWebgl();
    }

    function loadPlayer() {
        if (window.bst3dPlayer) { return Promise.resolve(); }
        if (!loading) {
            loading = new Promise(function (resolve, reject) {
                var tag = document.createElement("script");
                tag.src = playerUrl;
                tag.onload = resolve;
                tag.onerror = function () { loading = null; tag.remove(); reject(new Error("player")); };
                document.head.appendChild(tag);
            });
        }
        return loading;
    }

    function find(host) {
        return boxes.filter(function (box) { return box.host === host; })[0] || null;
    }

    function create(host) {
        var box = { host: host, model: "", ready: false, visible: false, frames: 0, player: null, timer: 0 };
        box.canvas = document.createElement("canvas");
        box.canvas.setAttribute("role", "img");
        host.appendChild(box.canvas);
        box.player = new window.bst3dPlayer.ExercisePlayer(box.canvas, {
            data: dataUrl,
            onFrame: function () { box.frames += 1; }
        });
        box.canvas.addEventListener("webglcontextlost", function () { fail(box); });
        // Fuera de la vista (o con la ventana cerrada) no gasta batería.
        new IntersectionObserver(function (entries) {
            box.visible = entries[entries.length - 1].isIntersecting;
            run(box);
        }).observe(box.canvas);
        boxes.push(box);
        return box;
    }

    function run(box) {
        clearTimeout(box.timer);
        if (!box.ready || !box.visible) {
            box.player.controls.autoRotate = false;
            box.player.pause();
            return;
        }
        box.player.controls.autoRotate = !matchMedia("(prefers-reduced-motion: reduce)").matches;
        box.player.play();
        // Un equipo que no llega a 6 imágenes por segundo se queda con el GIF durante esta visita.
        var before = box.frames;
        var started = Date.now();
        box.timer = setTimeout(function () {
            var seconds = (Date.now() - started) / 1000;
            if (document.hidden || seconds > 8) { return; }
            if ((box.frames - before) / seconds < 6) {
                slow = true;
                try { sessionStorage.setItem(SLOW_KEY, "1"); } catch (e) { /* sin almacenamiento */ }
                fail(box);
            }
        }, 5000);
    }

    function fail(box) {
        var callback = box.onFail;
        var model = box.model;
        failed[model] = true;
        hide(box.host);
        if (callback) { callback(model); }
    }

    function show(host, model, label, onFail) {
        host.hidden = false;
        host.setAttribute("data-3d", model); // lo último pedido
        host.classList.add("is-loading");
        loadPlayer().then(function () {
            if (host.getAttribute("data-3d") !== model) { return undefined; }
            var box = find(host) || create(host);
            box.onFail = onFail;
            box.canvas.setAttribute("aria-label", label);
            if (box.model === model && box.ready) {
                host.classList.remove("is-loading");
                run(box);
                return undefined;
            }
            box.model = model;
            box.ready = false;
            return box.player.load(model, body).then(function (done) {
                if (!done || host.getAttribute("data-3d") !== model) { return; }
                box.ready = true;
                host.classList.remove("is-loading");
                run(box);
            });
        }).catch(function (error) {
            if (error && error.name === "AbortError") { return; } // se pidió otro mientras cargaba
            if (host.getAttribute("data-3d") !== model) { return; }
            failed[model] = true;
            hide(host);
            if (onFail) { onFail(model); }
        });
    }

    function hide(host) {
        var box = find(host);
        host.hidden = true;
        host.removeAttribute("data-3d");
        host.classList.remove("is-loading");
        if (box) {
            clearTimeout(box.timer);
            box.player.controls.autoRotate = false;
            box.player.pause();
        }
    }

    window.bst3d = { usable: usable, show: show, hide: hide };
})();

/*
 * Visor de la animación de un ejercicio: cualquier botón [data-media] lo abre con su modelo 3D (data-model, 0.174,
 * exercise-3d.js) o, si no tiene o no se puede ver, con su GIF o imagen, en una ventana por encima de todo (también del reproductor). La imagen solo se carga al abrirla y se
 * descarga al cerrarla. Se cierra con la X, la tecla Esc o pulsando fuera.
 */
(function () {
    "use strict";

    var viewer = null;
    var img = null;
    var box3d = null;
    var hint = null;
    var title = null;
    var lastTrigger = null;

    function build() {
        viewer = document.createElement("div");
        viewer.className = "media-viewer";
        viewer.id = "mediaViewer";
        viewer.hidden = true;
        viewer.setAttribute("role", "dialog");
        viewer.setAttribute("aria-modal", "true");
        viewer.setAttribute("aria-labelledby", "mediaViewerTitle");
        viewer.innerHTML =
            '<div class="media-viewer-card">' +
            '  <div class="media-viewer-head">' +
            '    <strong id="mediaViewerTitle"></strong>' +
            '    <button type="button" class="media-viewer-close" aria-label="Cerrar">' +
            '      <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M6 6l12 12M18 6 6 18"></path></svg>' +
            '    </button>' +
            '  </div>' +
            '  <div class="media-viewer-body"><div class="media-viewer-3d" hidden></div><img alt="" referrerpolicy="no-referrer" />' +
            '    <p class="media-viewer-hint" hidden></p></div>' +
            '</div>';
        document.body.appendChild(viewer);
        img = viewer.querySelector("img");
        box3d = viewer.querySelector(".media-viewer-3d");
        hint = viewer.querySelector(".media-viewer-hint");
        title = viewer.querySelector("#mediaViewerTitle");
        viewer.addEventListener("click", function (event) {
            if (event.target === viewer || event.target.closest(".media-viewer-close")) { close(); }
        });
    }

    function showImage(url) {
        var safe = /^https?:\/\//i.test(url || "");
        viewer.classList.remove("is-3d");
        img.hidden = !safe;
        if (safe) { img.src = url; }
        hint.hidden = safe;
        hint.textContent = "La animación no se puede ver en este dispositivo.";
    }

    function open(url, name, trigger, model) {
        var use3d = !!(model && window.bst3d && window.bst3d.usable(model));
        if (!use3d && !model && !/^https?:\/\//i.test(url || "")) { return; }
        if (!viewer) { build(); }
        lastTrigger = trigger || null;
        title.textContent = name || "Cómo se hace";
        img.alt = "Animación de " + (name || "el ejercicio");
        viewer.hidden = false;
        if (use3d) {
            viewer.classList.add("is-3d");
            img.hidden = true;
            hint.hidden = false;
            hint.textContent = "Arrastra para girarlo. En rojo, los músculos que trabajan.";
            window.bst3d.show(box3d, model, img.alt, function () { if (!viewer.hidden) { showImage(url); } });
        } else {
            showImage(url);
        }
        viewer.querySelector(".media-viewer-close").focus();
    }

    function close() {
        if (!viewer || viewer.hidden) { return; }
        viewer.hidden = true;
        img.removeAttribute("src");
        if (window.bst3d) { window.bst3d.hide(box3d); }
        if (lastTrigger && lastTrigger.focus) { lastTrigger.focus(); }
    }

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest ? event.target.closest("[data-media]") : null;
        if (!trigger) { return; }
        event.preventDefault();
        open(trigger.getAttribute("data-media"), trigger.getAttribute("data-media-title"), trigger, trigger.getAttribute("data-model"));
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && viewer && !viewer.hidden) {
            event.stopPropagation();
            close();
        }
    }, true);

    window.bstMediaViewer = { open: open, close: close };
})();

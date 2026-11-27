/*
 * Visor de la animación (GIF o imagen) de un ejercicio: cualquier botón [data-media] lo abre en una
 * ventana por encima de todo (también del reproductor). La imagen solo se carga al abrirla y se
 * descarga al cerrarla. Se cierra con la X, la tecla Esc o pulsando fuera.
 */
(function () {
    "use strict";

    var viewer = null;
    var img = null;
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
            '  <div class="media-viewer-body"><img alt="" referrerpolicy="no-referrer" /></div>' +
            '</div>';
        document.body.appendChild(viewer);
        img = viewer.querySelector("img");
        title = viewer.querySelector("#mediaViewerTitle");
        viewer.addEventListener("click", function (event) {
            if (event.target === viewer || event.target.closest(".media-viewer-close")) { close(); }
        });
    }

    function open(url, name, trigger) {
        if (!/^https?:\/\//i.test(url || "")) { return; }
        if (!viewer) { build(); }
        lastTrigger = trigger || null;
        title.textContent = name || "Cómo se hace";
        img.alt = "Animación de " + (name || "el ejercicio");
        img.src = url;
        viewer.hidden = false;
        viewer.querySelector(".media-viewer-close").focus();
    }

    function close() {
        if (!viewer || viewer.hidden) { return; }
        viewer.hidden = true;
        img.removeAttribute("src");
        if (lastTrigger && lastTrigger.focus) { lastTrigger.focus(); }
    }

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest ? event.target.closest("[data-media]") : null;
        if (!trigger) { return; }
        event.preventDefault();
        open(trigger.getAttribute("data-media"), trigger.getAttribute("data-media-title"), trigger);
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && viewer && !viewer.hidden) {
            event.stopPropagation();
            close();
        }
    }, true);

    window.bstMediaViewer = { open: open, close: close };
})();

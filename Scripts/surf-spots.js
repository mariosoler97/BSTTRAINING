/* Selector de spot (Surf.aspx).
   0.57: lista propia de spots (SurfSpots.vb) en #surfSpotsData y mapa Leaflet con teselas de OpenStreetMap.
   0.62: el mapa ya no está en el formulario: el botón del mapa ([data-surf-map-open]) lo abre en su propia
   ventana ([data-surf-map-dialog]) y se crea la primera vez que se abre. Tocar un punto elige ese spot;
   tocar fuera de los puntos marca «Otro sitio» en ese lugar. */
(function () {
    "use strict";

    var DEFAULT_VIEW = [43.43, -2.81];

    function init() {
        var root = document.querySelector("[data-surf-spot]");
        var select = root && root.querySelector("[data-surf-spot-select]");
        if (!root || !select) { return; }

        var custom = root.querySelector("[data-surf-custom]");
        var customStatus = root.querySelector("[data-surf-custom-status]");
        var latInput = root.querySelector("[data-surf-lat]");
        var lonInput = root.querySelector("[data-surf-lon]");
        var openButton = root.querySelector("[data-surf-map-open]");
        var dialog = document.querySelector("[data-surf-map-dialog]");
        var mapEl = dialog && dialog.querySelector("[data-surf-map]");
        var selectedText = dialog && dialog.querySelector("[data-surf-map-selected]");
        var dataEl = document.getElementById("surfSpotsData");
        var spots = [];
        try { spots = JSON.parse((dataEl && dataEl.textContent) || "[]"); } catch (e) { spots = []; }
        var byKey = {};
        spots.forEach(function (s) { byKey[s[0]] = s; });

        function isCustom() { return select.value === "custom"; }
        function hasPoint() { return isFinite(parseFloat(latInput.value)) && isFinite(parseFloat(lonInput.value)); }

        function refreshForm() {
            var on = isCustom();
            if (custom) { custom.hidden = !on; }
            if (customStatus) {
                customStatus.textContent = on && hasPoint()
                    ? "Sitio marcado en el mapa. Puedes cambiarlo con el botón del mapa."
                    : "Si quieres, márcalo en el mapa con el botón del mapa (opcional).";
            }
            if (selectedText) {
                var s = byKey[select.value];
                selectedText.textContent = s ? "Elegido: " + s[1]
                    : (on ? (hasPoint() ? "Elegido: otro sitio (marcado)" : "Elegido: otro sitio (toca donde surfeaste)") : "");
            }
        }

        // ---------------------------------------------------------------- Mapa (al abrir la ventana)
        var L = window.L;
        var map = null;
        var markers = {};
        var customMarker = null;
        var current = null;
        var normalIcon, selectedIcon, customIcon;

        function closeZoom() {
            var z = map.getZoom();
            return isFinite(z) ? Math.max(z, 10) : 11;
        }

        function icon(cls) {
            return L.divIcon({ className: "", html: '<span class="surf-pin ' + cls + '"></span>', iconSize: [18, 18], iconAnchor: [9, 9] });
        }

        function setCustomPoint(lat, lon) {
            latInput.value = lat.toFixed(5);
            lonInput.value = lon.toFixed(5);
            if (!map) { return; }
            if (!customMarker) {
                customMarker = L.marker([lat, lon], { icon: customIcon, title: "Sitio marcado", keyboard: true }).addTo(map);
            } else {
                customMarker.setLatLng([lat, lon]);
            }
        }

        function clearCustomPoint() {
            latInput.value = "";
            lonInput.value = "";
            if (customMarker) { map.removeLayer(customMarker); customMarker = null; }
        }

        function showSelected(fly) {
            if (!map) { return; }
            if (current && markers[current]) { markers[current].setIcon(normalIcon).setZIndexOffset(0); }
            current = null;
            if (isCustom()) {
                if (customMarker) { map.setView(customMarker.getLatLng(), closeZoom()); }
                else if (!isFinite(map.getZoom())) { map.setView(DEFAULT_VIEW, 6); }
                return;
            }
            if (customMarker) { map.removeLayer(customMarker); customMarker = null; }
            var m = markers[select.value];
            if (!m) { if (!isFinite(map.getZoom())) { map.setView(DEFAULT_VIEW, 6); } return; }
            current = select.value;
            m.setIcon(selectedIcon).setZIndexOffset(1000);
            if (fly && isFinite(map.getZoom())) { map.flyTo(m.getLatLng(), 11, { duration: 0.6 }); }
            else { map.setView(m.getLatLng(), 11); }
        }

        function chooseKey(key) {
            select.value = key;
            select.dispatchEvent(new Event("change", { bubbles: true }));
        }

        function createMap() {
            map = L.map(mapEl, { worldCopyJump: true, zoomControl: true });
            L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
                maxZoom: 18,
                attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>'
            }).addTo(map);
            normalIcon = icon("");
            selectedIcon = icon("is-selected");
            customIcon = icon("is-custom is-selected");
            spots.forEach(function (s) {
                var m = L.marker([s[3], s[4]], { icon: normalIcon, title: s[1] + " · " + s[2], keyboard: true });
                m.on("click", function () { chooseKey(s[0]); });
                m.addTo(map);
                markers[s[0]] = m;
            });
            // Tocar fuera de los puntos: «Otro sitio» en ese lugar.
            map.on("click", function (e) {
                var p = e.latlng.wrap();
                if (!isCustom()) { select.value = "custom"; }
                setCustomPoint(p.lat, p.lng);
                showSelected(false);
                refreshForm();
            });
            if (isCustom() && hasPoint()) { setCustomPoint(parseFloat(latInput.value), parseFloat(lonInput.value)); }
        }

        function openMap() {
            if (!dialog || typeof L === "undefined") { return; }
            if (typeof dialog.showModal === "function") { if (!dialog.open) { dialog.showModal(); } }
            else { dialog.setAttribute("open", ""); }
            if (!map) { createMap(); }
            setTimeout(function () { map.invalidateSize(); showSelected(false); }, 30);
            refreshForm();
        }

        function closeMap() {
            if (!dialog) { return; }
            if (typeof dialog.close === "function") { dialog.close(); } else { dialog.removeAttribute("open"); }
            if (isCustom() && custom) {
                var name = custom.querySelector("input");
                if (name && !name.value) { name.focus(); }
            }
        }

        if (openButton) {
            if (!dialog || typeof L === "undefined") {
                // Sin Leaflet (p. ej. sin conexión): solo el selector.
                openButton.hidden = true;
            } else {
                openButton.addEventListener("click", openMap);
            }
        }
        if (dialog) {
            Array.prototype.forEach.call(dialog.querySelectorAll("[data-surf-map-close], [data-surf-map-done]"), function (b) {
                b.addEventListener("click", closeMap);
            });
            dialog.addEventListener("click", function (e) { if (e.target === dialog) { closeMap(); } });
        }

        select.addEventListener("change", function () {
            if (!isCustom()) {
                if (map) { clearCustomPoint(); } else { latInput.value = ""; lonInput.value = ""; }
            }
            showSelected(true);
            refreshForm();
        });

        refreshForm();
    }

    if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", init); }
    else { init(); }
})();

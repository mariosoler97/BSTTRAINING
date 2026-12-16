/* Selector de spot con mapa (Surf.aspx, 0.57.0).
   Lista propia de spots (SurfSpots.vb) en #surfSpotsData; mapa Leaflet con teselas de OpenStreetMap.
   Tocar un punto elige el spot; con «Otro sitio» se escribe el nombre y se toca en el mapa dónde fue. */
(function () {
    "use strict";

    function init() {
        var root = document.querySelector("[data-surf-spot]");
        var select = root && root.querySelector("[data-surf-spot-select]");
        var mapEl = root && root.querySelector("[data-surf-map]");
        var dataEl = document.getElementById("surfSpotsData");
        if (!root || !select || !mapEl || !dataEl) { return; }

        var custom = root.querySelector("[data-surf-custom]");
        var hint = root.querySelector("[data-surf-map-hint]");
        var latInput = root.querySelector("[data-surf-lat]");
        var lonInput = root.querySelector("[data-surf-lon]");
        var spots = [];
        try { spots = JSON.parse(dataEl.textContent || "[]"); } catch (e) { spots = []; }

        function isCustom() { return select.value === "custom"; }

        function toggleCustom() {
            var on = isCustom();
            if (custom) { custom.hidden = !on; }
            if (hint) {
                hint.textContent = on
                    ? "Toca en el mapa dónde surfeaste (opcional)."
                    : "Toca un punto del mapa para elegir el spot.";
            }
        }
        toggleCustom();

        if (typeof window.L === "undefined") {
            // Sin Leaflet (p. ej. sin conexión): queda el selector.
            mapEl.hidden = true;
            if (hint) { hint.hidden = true; }
            select.addEventListener("change", toggleCustom);
            return;
        }

        var L = window.L;
        var map = L.map(mapEl, { worldCopyJump: true, zoomControl: true, scrollWheelZoom: false });
        L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 18,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener">OpenStreetMap</a>'
        }).addTo(map);
        map.on("focus", function () { map.scrollWheelZoom.enable(); });
        map.on("blur", function () { map.scrollWheelZoom.disable(); });

        function icon(cls) {
            return L.divIcon({ className: "", html: '<span class="surf-pin ' + cls + '"></span>', iconSize: [18, 18], iconAnchor: [9, 9] });
        }
        var normalIcon = icon("");
        var selectedIcon = icon("is-selected");
        var customIcon = icon("is-custom is-selected");

        var markers = {};
        spots.forEach(function (s) {
            var m = L.marker([s[3], s[4]], { icon: normalIcon, title: s[1] + " · " + s[2], keyboard: true });
            m.on("click", function () {
                select.value = s[0];
                select.dispatchEvent(new Event("change", { bubbles: true }));
            });
            m.addTo(map);
            markers[s[0]] = m;
        });

        // Antes de la primera vista, getZoom() no tiene valor.
        function closeZoom() {
            var z = map.getZoom();
            return isFinite(z) ? Math.max(z, 10) : 11;
        }

        var customMarker = null;
        function setCustomPoint(lat, lon, pan) {
            latInput.value = lat.toFixed(5);
            lonInput.value = lon.toFixed(5);
            if (!customMarker) {
                customMarker = L.marker([lat, lon], { icon: customIcon, title: "Sitio marcado", keyboard: true }).addTo(map);
            } else {
                customMarker.setLatLng([lat, lon]);
            }
            if (pan) { map.setView([lat, lon], closeZoom()); }
        }
        function clearCustomPoint() {
            latInput.value = "";
            lonInput.value = "";
            if (customMarker) { map.removeLayer(customMarker); customMarker = null; }
        }

        var current = null;
        function showSelected(fly) {
            if (current && markers[current]) { markers[current].setIcon(normalIcon).setZIndexOffset(0); }
            current = null;
            if (isCustom()) {
                if (customMarker) { map.setView(customMarker.getLatLng(), closeZoom()); }
                else if (!isFinite(map.getZoom())) { map.setView([43.43, -2.81], 6); }
                return;
            }
            clearCustomPoint();
            var m = markers[select.value];
            if (!m) { return; }
            current = select.value;
            m.setIcon(selectedIcon).setZIndexOffset(1000);
            if (fly) { map.flyTo(m.getLatLng(), 11, { duration: 0.8 }); }
            else { map.setView(m.getLatLng(), 11); }
        }

        map.on("click", function (e) {
            if (!isCustom()) { return; }
            var p = e.latlng.wrap();
            setCustomPoint(p.lat, p.lng, false);
        });

        select.addEventListener("change", function () {
            toggleCustom();
            showSelected(true);
            if (isCustom() && custom) {
                var name = custom.querySelector("input");
                if (name && !name.value) { name.focus(); }
            }
        });

        // Al volver con un error se conserva el punto marcado.
        var lat0 = parseFloat(latInput.value), lon0 = parseFloat(lonInput.value);
        if (isCustom() && isFinite(lat0) && isFinite(lon0)) { setCustomPoint(lat0, lon0, false); }
        showSelected(false);

        // El mapa se crea antes de que el panel tenga su tamaño final en algunos móviles.
        setTimeout(function () { map.invalidateSize(); }, 200);

        // Ventana de nueva sesión (surf-calendar.js): al abrirse, el mapa ya tiene tamaño.
        document.addEventListener("bst:surf-dialog-shown", function () {
            setTimeout(function () {
                map.invalidateSize();
                if (isCustom()) {
                    if (customMarker) { map.setView(customMarker.getLatLng(), closeZoom()); }
                } else if (markers[select.value]) {
                    map.setView(markers[select.value].getLatLng(), 11);
                }
            }, 60);
        });
    }

    if (document.readyState === "loading") { document.addEventListener("DOMContentLoaded", init); }
    else { init(); }
})();

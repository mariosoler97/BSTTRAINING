/*
 * Service worker de BST Training (app instalable).
 * - La versión llega en la URL de registro (sw.js?v=0.14.0-beta): cada versión usa su propia caché.
 * - Archivos estáticos (CSS, JS, imágenes): desde la caché; sus URLs ya llevan versión.
 * - Temporizador y entrenamientos de invitado: se guarda una copia SIN sesión (anónima) para usarlos sin conexión.
 * - Páginas con datos personales: siempre desde el servidor y nunca se guardan (privacidad en móviles compartidos).
 * - Formularios y guardado de sesiones (POST): nunca pasan por aquí.
 */
"use strict";

var VERSION = new URL(self.location.href).searchParams.get("v") || "0";
var CACHE = "bst-" + VERSION;
var OFFLINE_URL = "/Offline.html";
var OFFLINE_PAGES = ["/Timer.aspx", "/Guest.aspx"];
var STATIC_PREFIXES = ["/Content/", "/Scripts/", "/bundles/", "/fonts/", "/ScriptResource.axd", "/WebResource.axd"];

function isStatic(url) {
    return STATIC_PREFIXES.some(function (prefix) { return url.pathname.indexOf(prefix) === 0; });
}

function offlinePageKey(url) {
    var path = url.pathname.toLowerCase();
    for (var i = 0; i < OFFLINE_PAGES.length; i += 1) {
        if (path === OFFLINE_PAGES[i].toLowerCase()) {
            // Guest.aspx guarda por separado cada grupo (g) o entrenamiento (w) con su duración (min)
            // y personas (p); el resto de parámetros se ignora y el orden es siempre el mismo.
            var parts = [];
            ["g", "w", "min", "p"].forEach(function (name) {
                var value = url.searchParams.get(name);
                if (value) { parts.push(name + "=" + encodeURIComponent(value)); }
            });
            return OFFLINE_PAGES[i] + (parts.length ? "?" + parts.join("&") : "");
        }
    }
    return null;
}

// Copia anónima de una página pública y de sus recursos, para que funcione sin conexión.
function cacheAnonymousPage(cache, path) {
    return fetch(path, { credentials: "omit", cache: "no-store" }).then(function (response) {
        if (!response.ok || response.redirected) { return undefined; }
        return response.clone().text().then(function (html) {
            var assets = [];
            var pattern = /(?:src|href)="(\/(?:Content|Scripts|bundles|ScriptResource\.axd|WebResource\.axd)[^"]*)"/g;
            var match = pattern.exec(html);
            while (match !== null) {
                assets.push(match[1].replace(/&amp;/g, "&"));
                match = pattern.exec(html);
            }
            return Promise.all(assets.map(function (asset) {
                return cache.match(asset).then(function (hit) {
                    if (hit) { return undefined; }
                    return fetch(asset, { credentials: "omit" })
                        .then(function (r) { return r.ok ? cache.put(asset, r) : undefined; })
                        .catch(function () { return undefined; });
                });
            })).then(function () { return cache.put(path, response); }).then(function () { return html; });
        });
    }).catch(function () { return undefined; });
}

self.addEventListener("install", function (event) {
    event.waitUntil(caches.open(CACHE).then(function (cache) {
        return fetch(OFFLINE_URL, { cache: "no-store" })
            .then(function (r) { return r.ok ? cache.put(OFFLINE_URL, r) : undefined; })
            .then(function () { return cacheAnonymousPage(cache, "/Timer.aspx"); })
            .then(function () { return cacheAnonymousPage(cache, "/Guest.aspx"); })
            .then(function (html) {
                // También cada entrenamiento de prueba de la lista.
                var links = [];
                var pattern = /href="(\/Guest\.aspx\?w=[a-z0-9-]+)"/g;
                var match = pattern.exec(html || "");
                while (match !== null) {
                    if (links.indexOf(match[1]) < 0) { links.push(match[1]); }
                    match = pattern.exec(html);
                }
                return Promise.all(links.map(function (link) { return cacheAnonymousPage(cache, link); }));
            });
    }).then(function () { return self.skipWaiting(); }));
});

self.addEventListener("activate", function (event) {
    event.waitUntil(caches.keys().then(function (keys) {
        return Promise.all(keys
            .filter(function (key) { return key.indexOf("bst-") === 0 && key !== CACHE; })
            .map(function (key) { return caches.delete(key); }));
    }).then(function () { return self.clients.claim(); }));
});

self.addEventListener("fetch", function (event) {
    var request = event.request;
    if (request.method !== "GET") { return; }
    var url = new URL(request.url);
    if (url.origin !== self.location.origin) { return; }

    if (isStatic(url)) {
        event.respondWith(caches.open(CACHE).then(function (cache) {
            return cache.match(request).then(function (hit) {
                if (hit) { return hit; }
                return fetch(request).then(function (response) {
                    if (response.ok && response.type === "basic") { cache.put(request, response.clone()); }
                    return response;
                });
            });
        }));
        return;
    }

    if (request.mode !== "navigate") { return; }

    var key = offlinePageKey(url);
    event.respondWith(fetch(request).then(function (response) {
        // Con conexión se usa siempre la respuesta real (con sesión). En segundo plano se renueva
        // la copia anónima de las páginas que funcionan sin conexión.
        if (key && response.ok) {
            caches.open(CACHE).then(function (cache) { return cacheAnonymousPage(cache, key); });
        }
        return response;
    }).catch(function () {
        return caches.open(CACHE).then(function (cache) {
            return (key ? cache.match(key) : Promise.resolve(undefined)).then(function (hit) {
                return hit || cache.match(OFFLINE_URL);
            });
        });
    }));
});

/*
 * MA'S FOOD TRACKER · diario (Food/Default.aspx).
 * Ventana «Añadir»: buscar (alimentos básicos, guardados y Open Food Facts), recientes, escanear el código
 * de barras (BarcodeDetector del navegador o, si no lo tiene, como en iPhone, ZXing cargado al usarlo)
 * y crear un alimento propio; después se elige la cantidad (gramos o raciones) y se apunta.
 * Ventana «Editar»: cambiar los gramos o la comida, o quitarlo. Deslizar un alimento a la izquierda (0.116) muestra «Eliminar»; pasada la mitad, lo elimina. Todo va por PageMethods de Food/Default.aspx;
 * los valores nutricionales se calculan siempre en el servidor (aquí solo se muestran).
 */
(function () {
    "use strict";

    var root = document.querySelector("[data-ft-diary]");
    var app = window.ftApp;
    if (!root || !app) { return; }

    var script = document.currentScript;
    var endpoint = script && script.src ? script.src.replace(/\/Scripts\/food-diary\.js.*$/i, "/Food/Default.aspx") : "Default.aspx";
    var zxingUrl = script ? script.getAttribute("data-zxing") : null;
    var day = root.getAttribute("data-day");
    var MEALS = { 1: "Desayuno", 2: "Comida", 3: "Cena", 4: "Aperitivos" };

    var addDialog = document.querySelector("[data-ft-add-dialog]");
    var editDialog = document.querySelector("[data-ft-edit-dialog]");
    if (!addDialog || !editDialog) { return; }

    function $(selector, scope) { return (scope || addDialog).querySelector(selector); }
    function $all(selector, scope) { return Array.prototype.slice.call((scope || addDialog).querySelectorAll(selector)); }

    function diaryUrl() {
        return endpoint + "?d=" + encodeURIComponent(day);
    }

    function parseNumber(value) {
        if (value === null || value === undefined) { return NaN; }
        var text = String(value).trim().replace(",", ".");
        return text === "" ? NaN : Number(text);
    }

    function openDialog(dialog) {
        if (typeof dialog.showModal === "function") {
            if (!dialog.open) { dialog.showModal(); }
        } else {
            dialog.setAttribute("open", "");
        }
    }

    function closeDialog(dialog) {
        if (typeof dialog.close === "function" && dialog.open) { dialog.close(); } else { dialog.removeAttribute("open"); }
    }

    // ------------------------------------------------------------------ Estado de «Añadir»

    var state = { meal: 1, tab: "search", product: null, searchSeq: 0, recentLoaded: false, busy: false, editId: 0 };

    function setMeal(meal) {
        state.meal = MEALS[meal] ? meal : 1;
        $("[data-ft-meal-label]").textContent = MEALS[state.meal];
        $all("[data-ft-meal-choice]").forEach(function (b) {
            b.setAttribute("aria-pressed", String(parseInt(b.getAttribute("data-ft-meal-choice"), 10) === state.meal));
        });
        var save = $("[data-ft-amount-save]");
        if (save) { save.textContent = "Añadir a " + MEALS[state.meal].toLowerCase(); }
        // Al cambiar de comida, lo sugerido y el orden de la búsqueda cambian con ella (0.109).
        if (typeof runSearch === "function" && addDialog.open) { runSearch(); }
    }

    function showPanel(name) {
        $all("[data-ft-panel]").forEach(function (panel) { panel.hidden = panel.getAttribute("data-ft-panel") !== name; });
        var isAmount = name === "amount";
        $("[data-ft-tabs]").hidden = isAmount;
        $("[data-ft-back]").hidden = !isAmount;
        if (name !== "scan") { stopScanner(); }
    }

    function selectTab(name, keepFocus) {
        state.tab = name;
        $all("[data-ft-tab]").forEach(function (b) {
            var active = b.getAttribute("data-ft-tab") === name;
            b.classList.toggle("is-active", active);
            b.setAttribute("aria-selected", String(active));
            b.tabIndex = active ? 0 : -1;
        });
        showPanel(name);
        if (name === "search" && !keepFocus) { window.setTimeout(function () { $("[data-ft-search]").focus(); }, 60); }
        if (name === "recent") { loadRecent(); }
        if (name === "create") { loadOwn(); }
        if (name === "scan") { startScanner(); }
    }

    function openAdd(meal) {
        // Un cheat day (0.105.1) no admite comidas nuevas: el servidor también las rechaza.
        if (root.classList.contains("is-cheat")) {
            app.toast("Es cheat day: no se pueden añadir comidas. Quita el cheat day si quieres apuntar algo.");
            return;
        }
        setMeal(meal);
        state.product = null;
        if (state.editId) { resetCreate(); }
        state.recentLoaded = false;
        openDialog(addDialog);
        selectTab("search");
        runSearch();
    }

    // Los botones «Añadir alimento» de cada comida están en la página, no dentro de la ventana.
    $all("[data-ft-add]", document).forEach(function (button) {
        button.addEventListener("click", function () { openAdd(parseInt(button.getAttribute("data-ft-add"), 10)); });
    });
    $all("[data-ft-meal-choice]").forEach(function (button) {
        button.addEventListener("click", function () { setMeal(parseInt(button.getAttribute("data-ft-meal-choice"), 10)); });
    });
    $all("[data-ft-tab]").forEach(function (button) {
        button.addEventListener("click", function () { selectTab(button.getAttribute("data-ft-tab")); });
    });
    // Pestañas con el teclado (0.168): flechas, Inicio y Fin.
    $("[data-ft-tabs]").addEventListener("keydown", function (event) {
        var tabs = $all("[data-ft-tab]");
        var i = tabs.indexOf(event.target);
        var next = { ArrowRight: i + 1, ArrowLeft: i - 1, Home: 0, End: tabs.length - 1 }[event.key];
        if (i < 0 || next === undefined) { return; }
        event.preventDefault();
        var tab = tabs[(next + tabs.length) % tabs.length];
        tab.focus();
        selectTab(tab.getAttribute("data-ft-tab"), true);
    });
    $("[data-ft-back]").addEventListener("click", function () { selectTab(state.tab === "amount" ? "search" : state.tab); });

    // El «+» de la barra inferior abre la ventana sin recargar.
    Array.prototype.forEach.call(document.querySelectorAll("[data-ft-add-shortcut]"), function (link) {
        link.addEventListener("click", function (event) {
            event.preventDefault();
            openAdd(parseInt(root.getAttribute("data-default-meal"), 10) || 1);
        });
    });

    [addDialog, editDialog].forEach(function (dialog) {
        $all("[data-ft-close]", dialog).forEach(function (b) { b.addEventListener("click", function () { closeDialog(dialog); }); });
        // Tocar fuera del contenido cierra.
        dialog.addEventListener("click", function (event) { if (event.target === dialog) { closeDialog(dialog); } });
        dialog.addEventListener("close", stopScanner);
    });

    // ------------------------------------------------------------------ Lista de productos

    var SOURCE_LABEL = { custom: "Tuyo", generic: "Básico", off: "" };

    function productLine(item) {
        var parts = [];
        if (item.brand) { parts.push(item.brand); }
        if (item.servingGrams) {
            parts.push((item.servingText || "1 ración") + " · " + app.number(item.kcal * item.servingGrams / 100) + " kcal");
        } else {
            parts.push("100 g · " + app.number(item.kcal) + " kcal");
        }
        return parts.join(" · ");
    }

    // Logotipo del supermercado o marca (BrandLogo.ashx) o, si no hay, un icono del tipo de alimento (food-icons.js).
    function fillAvatar(avatar, item) {
        avatar.className = "ft-avatar is-" + (item.source || "off");
        if (window.ftFoodIcon) {
            avatar.innerHTML = window.ftFoodIcon(item.name);
            avatar.className += " is-icon";
        } else {
            avatar.textContent = avatarText(item.name);
        }
        avatar.removeAttribute("title");
        avatar.setAttribute("data-logo", item.logo || "");
        if (!item.logo) { return; }
        var img = document.createElement("img");
        img.alt = "";
        img.width = 44;
        img.height = 44;
        img.decoding = "async";
        img.addEventListener("load", function () {
            if (avatar.getAttribute("data-logo") !== item.logo) { return; } // ya muestra otro alimento
            avatar.textContent = "";
            avatar.appendChild(img);
            avatar.className = avatar.className.replace(" is-icon", "") + " is-logo";
        });
        img.src = item.logo;
        if (item.brand) { avatar.title = item.brand; }
    }

    function avatarText(name) {
        var letter = (name || "?").trim().charAt(0);
        return letter ? letter.toUpperCase() : "?";
    }

    // Cantidad que apunta el «+» sin abrir la ventana (0.117): la de la última vez o, si no hay, 1 ración o 100 g.
    function quickGrams(item) {
        return item.lastGrams || item.servingGrams || 100;
    }

    function quickText(item) {
        if (item.lastGrams) { return "+ " + app.number(item.lastGrams, 1) + " g, como la última vez"; }
        if (item.servingGrams) { return "+ " + (item.servingText || "1 ración") + " (" + app.number(item.servingGrams, 1) + " g)"; }
        return "+ 100 g";
    }

    // Cada fila: tocar el alimento abre la cantidad; el «+» lo apunta directamente con quickGrams (0.117).
    function renderList(list, items) {
        list.innerHTML = "";
        items.forEach(function (item) {
            var li = document.createElement("li");
            li.className = "ft-result-row";
            var button = document.createElement("button");
            button.type = "button";
            button.className = "ft-result is-" + (item.source || "off");
            var avatar = document.createElement("span");
            avatar.setAttribute("aria-hidden", "true");
            fillAvatar(avatar, item);
            var main = document.createElement("span");
            main.className = "ft-result-main";
            var name = document.createElement("span");
            name.className = "ft-result-name";
            name.textContent = item.name;
            // Lo ya apuntado sale primero (lo ordena el servidor) y se marca con las veces que se ha usado.
            var used = item.used > 0;
            var label = used ? (item.used > 1 ? "Ya usado \u00b7 " + item.used : "Ya usado") : SOURCE_LABEL[item.source];
            if (used) { button.className += " is-used"; }
            if (label) {
                var badge = document.createElement("em");
                badge.className = "ft-badge" + (used ? " is-used" : "");
                badge.textContent = label;
                name.appendChild(document.createTextNode(" "));
                name.appendChild(badge);
            }
            var sub = document.createElement("span");
            sub.className = "ft-result-sub";
            sub.textContent = productLine(item);
            var qtyLine = document.createElement("span");
            qtyLine.className = "ft-result-qty";
            qtyLine.textContent = quickText(item);
            main.appendChild(name);
            main.appendChild(sub);
            main.appendChild(qtyLine);
            button.appendChild(avatar);
            button.appendChild(main);
            button.addEventListener("click", function () { showAmount(item); });
            var plus = document.createElement("button");
            plus.type = "button";
            plus.className = "ft-result-add";
            plus.textContent = "+";
            plus.setAttribute("aria-label", "Apuntar " + app.number(quickGrams(item), 1) + " g de " + item.name);
            plus.addEventListener("click", function () { quickAdd(item, plus); });
            li.appendChild(button);
            li.appendChild(plus);
            list.appendChild(li);
        });
    }

    // ------------------------------------------------------------------ Buscar

    var searchInput = $("[data-ft-search]");
    var searchStatus = $("[data-ft-search-status]");
    var searchList = $("[data-ft-results]");
    var searchCat = $("[data-ft-search-cat]");

    // 0.122: el gato de la lupa mientras se busca.
    function setSearching(on) { if (searchCat) { searchCat.hidden = !on; } }
    var searchTimer = null;

    function runSearch() {
        window.clearTimeout(searchTimer);
        var query = searchInput.value.trim();
        var seq = ++state.searchSeq;
        if (query.length < 2) {
            searchList.innerHTML = "";
            searchStatus.textContent = "Escribe al menos 2 letras. Busca en alimentos básicos y en miles de productos del súper.";
            setSearching(false);
            showUsual();
            return;
        }
        usualBox.hidden = true;
        searchStatus.textContent = "Buscando…";
        setSearching(true);
        app.call(endpoint, "Search", { query: query, meal: state.meal }).then(function (result) {
            if (seq !== state.searchSeq) { return; }
            var items = result.items || [];
            setSearching(false);
            renderList(searchList, items);
            var text = items.length ? "" : "Sin resultados. Prueba con otras palabras, escanea el código o créalo tú.";
            if (result.notice) { text = (text ? text + " " : "") + result.notice; }
            searchStatus.textContent = text;
        }).catch(function (error) {
            if (seq !== state.searchSeq) { return; }
            setSearching(false);
            searchStatus.textContent = error.message;
        });
    }

    searchInput.addEventListener("input", function () {
        window.clearTimeout(searchTimer);
        if (searchInput.value.trim().length < 2) { runSearch(); return; }
        searchTimer = window.setTimeout(runSearch, 350);
    });
    searchInput.addEventListener("ft-enter", runSearch);

    // ------------------------------------------------------------------ Lo que sueles tomar (0.109)

    var usualBox = $("[data-ft-usual-box]");
    var usualList = $("[data-ft-usual]");
    var usualCache = {};

    // Con el buscador vacío, lo más repetido en esta comida; su «+» lo apunta con los gramos de la última vez.
    function showUsual() {
        if (searchInput.value.trim().length >= 2) { usualBox.hidden = true; return; }
        var meal = state.meal;
        $("[data-ft-usual-meal]").textContent = MEALS[meal].toLowerCase();
        var render = function (items) {
            if (meal !== state.meal || searchInput.value.trim().length >= 2) { return; }
            usualBox.hidden = items.length === 0;
            renderList(usualList, items);
        };
        if (usualCache[meal]) { render(usualCache[meal]); return; }
        usualBox.hidden = true;
        app.call(endpoint, "Usual", { meal: meal }).then(function (result) {
            usualCache[meal] = result.items || [];
            render(usualCache[meal]);
        }).catch(function () { usualBox.hidden = true; });
    }

    function quickAdd(item, button) {
        if (state.busy) { return; }
        state.busy = true;
        button.disabled = true;
        var meal = state.meal;
        app.call(endpoint, "AddEntry", { day: day, meal: meal, key: item.key, grams: quickGrams(item) }).then(function (result) {
            state.busy = false;
            if (!result.ok) { button.disabled = false; app.toast(result.message); return; }
            closeDialog(addDialog);
            app.reloadWith(result.message, diaryUrl(), "meal-" + meal);
        }).catch(function (e) { state.busy = false; button.disabled = false; app.toast(e.message); });
    }

    // ------------------------------------------------------------------ Recientes

    function loadRecent() {
        if (state.recentLoaded) { return; }
        var status = $("[data-ft-recent-status]");
        var list = $("[data-ft-recent]");
        status.textContent = "Cargando…";
        app.call(endpoint, "Recent", {}).then(function (result) {
            state.recentLoaded = true;
            var items = result.items || [];
            renderList(list, items);
            status.textContent = items.length ? "Lo último que has apuntado." : "Aún no has apuntado nada. Lo que añadas aparecerá aquí.";
        }).catch(function (error) { status.textContent = error.message; });
    }

    // ------------------------------------------------------------------ Escanear

    var video = $("[data-ft-video]");
    var scanStatus = $("[data-ft-scan-status]");
    var scanner = null;

    function loadZxing() {
        if (window.ZXing) { return Promise.resolve(window.ZXing); }
        return new Promise(function (resolve, reject) {
            if (!zxingUrl) { reject(new Error("sin lector")); return; }
            var tag = document.createElement("script");
            tag.src = zxingUrl;
            tag.onload = function () { if (window.ZXing) { resolve(window.ZXing); } else { reject(new Error("sin lector")); } };
            tag.onerror = function () { reject(new Error("sin lector")); };
            document.head.appendChild(tag);
        });
    }

    function nativeFormats() {
        if (!("BarcodeDetector" in window) || typeof window.BarcodeDetector.getSupportedFormats !== "function") { return Promise.resolve([]); }
        return window.BarcodeDetector.getSupportedFormats().then(function (formats) {
            return ["ean_13", "ean_8", "upc_a", "upc_e"].filter(function (f) { return formats.indexOf(f) >= 0; });
        }).catch(function () { return []; });
    }

    function startScanner() {
        stopScanner();
        if (!navigator.mediaDevices || typeof navigator.mediaDevices.getUserMedia !== "function") {
            scanStatus.textContent = "Este navegador no deja usar la cámara aquí. Escribe el código de barras debajo.";
            return;
        }
        var session = { stopped: false, stream: null, timer: null, reader: null };
        scanner = session;
        scanStatus.textContent = "Abriendo la cámara…";
        nativeFormats().then(function (formats) {
            if (session.stopped) { return; }
            if (formats.length) { return startNative(session, formats); }
            return startZxing(session);
        }).catch(function (error) {
            if (session.stopped) { return; }
            var denied = error && (error.name === "NotAllowedError" || error.name === "SecurityError");
            scanStatus.textContent = denied
                ? "No hay permiso para usar la cámara. Actívalo en los ajustes del navegador o escribe el código."
                : "No se ha podido abrir la cámara. Escribe el código de barras debajo.";
        });
    }

    var CAMERA = { video: { facingMode: { ideal: "environment" }, width: { ideal: 1280 }, height: { ideal: 720 } }, audio: false };

    function startNative(session, formats) {
        var detector = new window.BarcodeDetector({ formats: formats });
        return navigator.mediaDevices.getUserMedia(CAMERA).then(function (stream) {
            if (session.stopped) { stream.getTracks().forEach(function (t) { t.stop(); }); return; }
            session.stream = stream;
            video.srcObject = stream;
            return video.play().then(function () {
                scanStatus.textContent = "Apunta la cámara al código de barras del envase.";
                var tick = function () {
                    if (session.stopped) { return; }
                    detector.detect(video).then(function (codes) {
                        if (session.stopped) { return; }
                        if (codes && codes.length) { onCode(codes[0].rawValue); return; }
                        session.timer = window.setTimeout(tick, 200);
                    }).catch(function () { session.timer = window.setTimeout(tick, 400); });
                };
                tick();
            });
        });
    }

    function startZxing(session) {
        return loadZxing().then(function (ZXing) {
            if (session.stopped) { return; }
            var hints = new Map();
            hints.set(ZXing.DecodeHintType.POSSIBLE_FORMATS, [ZXing.BarcodeFormat.EAN_13, ZXing.BarcodeFormat.EAN_8, ZXing.BarcodeFormat.UPC_A, ZXing.BarcodeFormat.UPC_E]);
            var reader = new ZXing.BrowserMultiFormatReader(hints, 250);
            session.reader = reader;
            scanStatus.textContent = "Apunta la cámara al código de barras del envase.";
            return reader.decodeFromConstraints(CAMERA, video, function (result) {
                if (result && !session.stopped) { onCode(result.getText()); }
            });
        });
    }

    function stopScanner() {
        var session = scanner;
        scanner = null;
        if (!session) { return; }
        session.stopped = true;
        window.clearTimeout(session.timer);
        if (session.reader) { try { session.reader.reset(); } catch (e) { /* ya parado */ } }
        if (session.stream) { session.stream.getTracks().forEach(function (t) { t.stop(); }); }
        if (video) {
            try { video.pause(); } catch (e) { /* nada */ }
            video.srcObject = null;
        }
    }

    function onCode(raw) {
        var code = String(raw || "").replace(/\D/g, "");
        if (!code) { return; }
        stopScanner();
        if (navigator.vibrate) { try { navigator.vibrate(60); } catch (e) { /* nada */ } }
        $("[data-ft-code]").value = code;
        lookup(code);
    }

    function lookup(code) {
        scanStatus.textContent = "Buscando el producto " + code + "…";
        removeCreateOffer();
        app.call(endpoint, "Lookup", { code: code }).then(function (result) {
            if (result.ok && result.item) { showAmount(result.item); return; }
            scanStatus.textContent = result.message || "No conocemos este producto.";
            if (result.code) { offerCreate(result.code); }
        }).catch(function (error) { scanStatus.textContent = error.message; });
    }

    function removeCreateOffer() {
        var old = $("[data-ft-create-offer]");
        if (old) { old.parentNode.removeChild(old); }
    }

    function offerCreate(code) {
        removeCreateOffer();
        var wrap = document.createElement("div");
        wrap.className = "ft-offer";
        wrap.setAttribute("data-ft-create-offer", "");
        var create = document.createElement("button");
        create.type = "button";
        create.className = "ft-btn ft-btn-primary";
        create.textContent = "Crear este producto";
        create.addEventListener("click", function () {
            resetCreate();
            $("[data-ft-new=barcode]").value = code;
            selectTab("create");
            $("[data-ft-new=name]").focus();
        });
        var again = document.createElement("button");
        again.type = "button";
        again.className = "ft-btn ft-btn-soft";
        again.textContent = "Escanear otro";
        again.addEventListener("click", function () { removeCreateOffer(); startScanner(); });
        wrap.appendChild(create);
        wrap.appendChild(again);
        scanStatus.parentNode.insertBefore(wrap, scanStatus.nextSibling);
    }

    $("[data-ft-code-go]").addEventListener("click", function () {
        var code = $("[data-ft-code]").value.replace(/\D/g, "");
        if (code.length < 6) { scanStatus.textContent = "El código de barras tiene que tener entre 6 y 14 cifras."; return; }
        stopScanner();
        lookup(code);
    });
    $("[data-ft-code]").addEventListener("ft-enter", function () { $("[data-ft-code-go]").click(); });

    // ------------------------------------------------------------------ Crear alimento propio

    function resetCreate() {
        $all("[data-ft-new]").forEach(function (input) { input.value = ""; });
        $("[data-ft-create-error]").textContent = "";
        endEdit();
    }

    // ------------------------------------------------------------------ Tus alimentos (0.124)
    // En «Crear» salen los alimentos propios: tocar uno lo carga en el formulario para cambiarlo o eliminarlo
    // (lo ya apuntado no cambia: cada entrada guarda su copia); el «+» lo apunta como en el buscador.

    var ownList = $("[data-ft-own-list]");
    var createButton = $("[data-ft-create]");

    function setField(name, value) {
        $("[data-ft-new=" + name + "]").value = value === null || value === undefined ? "" : String(value);
    }

    // Fibra, azúcares y sal son opcionales (0.125): vacío = sin dato (null).
    function optionalNumber(text) {
        var value = parseNumber(text);
        return isNaN(value) ? null : value;
    }

    function startEdit(item) {
        state.editId = item.id;
        setField("name", item.name);
        setField("brand", item.brand);
        setField("barcode", item.barcode);
        setField("kcal", item.kcal);
        setField("protein", item.protein);
        setField("carbs", item.carbs);
        setField("fat", item.fat);
        setField("serving", item.servingGrams);
        setField("fiber", item.fiber);
        setField("sugar", item.sugar);
        setField("salt", item.salt);
        $("[data-ft-create-error]").textContent = "";
        $("[data-ft-create-intro]").hidden = true;
        var note = $("[data-ft-edit-note]");
        note.textContent = "Cambiando «" + item.name + "». Lo que ya apuntaste no cambia.";
        note.hidden = false;
        $("[data-ft-own-actions]").hidden = false;
        createButton.textContent = "Guardar cambios";
        $("[data-ft-new=name]").focus();
        $("[data-ft-panel=create]").scrollIntoView({ block: "start", behavior: "smooth" });
    }

    function endEdit() {
        state.editId = 0;
        $("[data-ft-create-intro]").hidden = false;
        $("[data-ft-edit-note]").hidden = true;
        $("[data-ft-own-actions]").hidden = true;
        createButton.textContent = "Crear y elegir cantidad";
    }

    function loadOwn() {
        app.call(endpoint, "MyFoods", {}).then(function (result) {
            var items = result.items || [];
            $("[data-ft-own-title]").hidden = items.length === 0;
            renderList(ownList, items);
            // En esta lista, tocar el alimento lo edita (el «+» sigue apuntándolo).
            $all(".ft-result", ownList).forEach(function (button, i) {
                var clone = button.cloneNode(true);
                clone.addEventListener("click", function () { startEdit(items[i]); });
                clone.setAttribute("aria-label", "Editar " + items[i].name);
                button.parentNode.replaceChild(clone, button);
            });
        }).catch(function () { /* la lista es una ayuda */ });
    }

    $("[data-ft-own-cancel]").addEventListener("click", function () { resetCreate(); });

    $("[data-ft-own-delete]").addEventListener("click", function () {
        if (state.busy || !state.editId) { return; }
        var name = $("[data-ft-new=name]").value.trim();
        if (!window.confirm("¿Eliminar «" + name + "» de tus alimentos? Lo que ya apuntaste se queda en el diario.")) { return; }
        state.busy = true;
        app.call(endpoint, "DeleteFood", { id: state.editId }).then(function (result) {
            state.busy = false;
            if (!result.ok) { $("[data-ft-create-error]").textContent = result.message; return; }
            app.toast(result.message);
            resetCreate();
            loadOwn();
        }).catch(function (e) { state.busy = false; $("[data-ft-create-error]").textContent = e.message; });
    });

    $("[data-ft-amount-edit]").addEventListener("click", function () {
        var item = state.product;
        if (!item || !item.id) { return; }
        selectTab("create");
        startEdit(item);
    });

    $("[data-ft-create]").addEventListener("click", function () {
        if (state.busy) { return; }
        var error = $("[data-ft-create-error]");
        var field = function (name) { return $("[data-ft-new=" + name + "]").value; };
        var data = {
            name: field("name").trim(),
            brand: field("brand").trim(),
            barcode: field("barcode").replace(/\D/g, ""),
            kcal: parseNumber(field("kcal")),
            protein: parseNumber(field("protein")) || 0,
            carbs: parseNumber(field("carbs")) || 0,
            fat: parseNumber(field("fat")) || 0,
            fiber: optionalNumber(field("fiber")),
            sugar: optionalNumber(field("sugar")),
            salt: optionalNumber(field("salt")),
            servingGrams: parseNumber(field("serving"))
        };
        if (data.name.length < 2) { error.textContent = "Escribe el nombre del alimento."; return; }
        if (isNaN(data.kcal)) { error.textContent = "Escribe las calorías por 100 g."; return; }
        if (isNaN(data.servingGrams)) { data.servingGrams = null; }
        state.busy = true;
        error.textContent = "";
        var editing = state.editId;
        if (editing) { data.id = editing; }
        app.call(endpoint, editing ? "UpdateFood" : "CreateFood", data).then(function (result) {
            state.busy = false;
            if (!result.ok) { error.textContent = result.message; return; }
            resetCreate();
            if (editing) { app.toast(result.message); loadOwn(); return; }
            showAmount(result.item);
        }).catch(function (e) { state.busy = false; error.textContent = e.message; });
    });

    // ------------------------------------------------------------------ Cantidad

    var qty = $("[data-ft-amount-qty]");
    var unit = $("[data-ft-amount-unit]");
    var quick = $("[data-ft-quick]");

    function grams() {
        var value = parseNumber(qty.value);
        if (isNaN(value) || value <= 0) { return 0; }
        return unit.value === "serving" && state.product && state.product.servingGrams ? value * state.product.servingGrams : value;
    }

    function refreshAmount() {
        var p = state.product;
        if (!p) { return; }
        var factor = grams() / 100;
        $("[data-ft-amount-kcal]").textContent = app.number(p.kcal * factor);
        $("[data-ft-amount-protein]").textContent = app.number(p.protein * factor, 1) + " g";
        $("[data-ft-amount-carbs]").textContent = app.number(p.carbs * factor, 1) + " g";
        $("[data-ft-amount-fat]").textContent = app.number(p.fat * factor, 1) + " g";
        // Fibra, azúcares y sal (0.114), solo los que tiene el producto.
        var extras = [];
        if (p.fiber !== null && p.fiber !== undefined) { extras.push("Fibra " + app.number(p.fiber * factor, 1) + " g"); }
        if (p.sugar !== null && p.sugar !== undefined) { extras.push("Azúcares " + app.number(p.sugar * factor, 1) + " g"); }
        if (p.salt !== null && p.salt !== undefined) { extras.push("Sal " + app.number(p.salt * factor, 2) + " g"); }
        var extrasLine = $("[data-ft-amount-extras]");
        extrasLine.textContent = extras.join(" · ");
        extrasLine.hidden = extras.length === 0;
        $("[data-ft-amount-error]").textContent = "";
        renderQuick();
    }

    function renderQuick() {
        quick.innerHTML = "";
        var values = unit.value === "serving" ? [0.5, 1, 2, 3] : [30, 50, 100, 150, 200, 250];
        values.forEach(function (v) {
            var b = document.createElement("button");
            b.type = "button";
            b.className = "ft-chip" + (parseNumber(qty.value) === v ? " is-active" : "");
            b.textContent = unit.value === "serving" ? (v === 0.5 ? "½" : String(v)) : v + " g";
            b.addEventListener("click", function () { qty.value = String(v); refreshAmount(); });
            quick.appendChild(b);
        });
    }

    function showAmount(item) {
        stopScanner();
        state.product = item;
        $("[data-ft-amount-name]").textContent = item.name;
        $("[data-ft-amount-edit]").hidden = !(item.source === "custom" && item.id);
        $("[data-ft-amount-brand]").textContent = item.brand || (item.source === "generic" ? "Alimento básico (valores medios)" : "");
        var avatar = $("[data-ft-amount-avatar]");
        fillAvatar(avatar, item);
        unit.innerHTML = "";
        var g = document.createElement("option");
        g.value = "g";
        g.textContent = "gramos";
        unit.appendChild(g);
        if (item.servingGrams) {
            var s = document.createElement("option");
            s.value = "serving";
            s.textContent = (item.servingText || "ración") + " · " + app.number(item.servingGrams, 1) + " g";
            unit.appendChild(s);
            unit.value = "serving";
            qty.value = "1";
        } else {
            unit.value = "g";
            qty.value = "100";
        }
        // 0.89: la cantidad de la última vez que se apuntó (en raciones si es un número entero o medio de ellas).
        var last = $("[data-ft-amount-last]");
        last.hidden = !item.lastGrams;
        if (item.lastGrams) {
            var servings = item.servingGrams ? item.lastGrams / item.servingGrams : 0;
            if (servings >= 0.5 && servings <= 20 && Math.abs(servings * 2 - Math.round(servings * 2)) < 0.02) {
                unit.value = "serving";
                qty.value = String(Math.round(servings * 2) / 2);
            } else {
                unit.value = "g";
                qty.value = String(item.lastGrams);
            }
            last.textContent = "La última vez apuntaste " + app.number(item.lastGrams, 1) + " g.";
        }
        $("[data-ft-amount-per100]").textContent = "Por 100 g: " + app.number(item.kcal) + " kcal · P " + app.number(item.protein, 1) +
            " g · H " + app.number(item.carbs, 1) + " g · G " + app.number(item.fat, 1) + " g";
        setMeal(state.meal);
        showPanel("amount");
        refreshAmount();
    }

    qty.addEventListener("input", refreshAmount);
    qty.addEventListener("ft-enter", function () { $("[data-ft-amount-save]").click(); });
    unit.addEventListener("change", function () {
        qty.value = unit.value === "serving" ? "1" : "100";
        refreshAmount();
    });

    $("[data-ft-amount-save]").addEventListener("click", function () {
        if (state.busy || !state.product) { return; }
        var amount = Math.round(grams() * 10) / 10;
        var error = $("[data-ft-amount-error]");
        if (amount < 1 || amount > 5000) { error.textContent = "La cantidad tiene que estar entre 1 y 5.000 g."; return; }
        state.busy = true;
        app.call(endpoint, "AddEntry", { day: day, meal: state.meal, key: state.product.key, grams: amount }).then(function (result) {
            state.busy = false;
            if (!result.ok) { error.textContent = result.message; return; }
            closeDialog(addDialog);
            app.reloadWith(result.message, diaryUrl(), "meal-" + state.meal);
        }).catch(function (e) { state.busy = false; error.textContent = e.message; });
    });

    // ------------------------------------------------------------------ Editar lo apuntado

    var editing = null;
    var editGrams = $("[data-ft-edit-grams]", editDialog);
    var editMeal = $("[data-ft-edit-meal]", editDialog);
    var editError = $("[data-ft-edit-error]", editDialog);

    function refreshEdit() {
        if (!editing) { return; }
        var value = parseNumber(editGrams.value);
        var kcal = !isNaN(value) && editing.grams > 0 ? editing.kcal * value / editing.grams : 0;
        $("[data-ft-edit-kcal]", editDialog).textContent = app.number(kcal);
        editError.textContent = "";
    }

    Array.prototype.forEach.call(document.querySelectorAll("[data-ft-entry]"), function (button) {
        button.addEventListener("click", function () {
            if (swipeBlocksClick(button)) { return; }
            editing = {
                id: parseInt(button.getAttribute("data-ft-entry"), 10),
                grams: parseNumber(button.getAttribute("data-grams")),
                kcal: parseNumber(button.getAttribute("data-kcal")),
                meal: parseInt(button.getAttribute("data-meal"), 10)
            };
            $("[data-ft-edit-name]", editDialog).textContent = button.getAttribute("data-name");
            editGrams.value = String(editing.grams);
            editMeal.value = String(editing.meal);
            refreshEdit();
            openDialog(editDialog);
        });
    });
    editGrams.addEventListener("input", refreshEdit);
    editGrams.addEventListener("ft-enter", function () { $("[data-ft-edit-save]", editDialog).click(); });

    $("[data-ft-edit-save]", editDialog).addEventListener("click", function () {
        if (state.busy || !editing) { return; }
        var value = parseNumber(editGrams.value);
        if (isNaN(value) || value < 1 || value > 5000) { editError.textContent = "La cantidad tiene que estar entre 1 y 5.000 g."; return; }
        var meal = parseInt(editMeal.value, 10);
        state.busy = true;
        app.call(endpoint, "UpdateEntry", { entryId: editing.id, grams: Math.round(value * 10) / 10, meal: meal }).then(function (result) {
            state.busy = false;
            if (!result.ok) { editError.textContent = result.message; return; }
            closeDialog(editDialog);
            app.reloadWith(result.message, diaryUrl(), "meal-" + meal);
        }).catch(function (e) { state.busy = false; editError.textContent = e.message; });
    });

    $("[data-ft-edit-delete]", editDialog).addEventListener("click", function () {
        if (state.busy || !editing) { return; }
        if (!window.confirm("¿Quitar «" + $("[data-ft-edit-name]", editDialog).textContent + "» del diario?")) { return; }
        var meal = editing.meal;
        state.busy = true;
        app.call(endpoint, "DeleteEntry", { entryId: editing.id }).then(function (result) {
            state.busy = false;
            if (!result.ok) { editError.textContent = result.message; return; }
            closeDialog(editDialog);
            app.reloadWith(result.message, diaryUrl(), "meal-" + meal);
        }).catch(function (e) { state.busy = false; editError.textContent = e.message; });
    });

    // ------------------------------------------------------------------ Deslizar a la izquierda para eliminar (0.116)
    // Arrastrar un alimento a la izquierda deja ver «Eliminar»; si se suelta pasada la mitad, se elimina directamente.
    // El desplazamiento vertical sigue siendo del navegador (touch-action: pan-y).

    var SWIPE_REVEAL = 104;
    var openSwipe = null;
    var swipeClickUntil = 0;

    function swipeBlocksClick(button) {
        if (Date.now() < swipeClickUntil) { return true; }
        var row = button.closest("[data-ft-swipe]");
        if (row && row.classList.contains("is-open")) { closeSwipe(row); return true; }
        return false;
    }

    function setSwipeX(row, x) {
        row.querySelector("[data-ft-entry]").style.transform = x ? "translateX(" + x + "px)" : "";
    }

    function setSwipeDelete(row, visible) {
        var del = row.querySelector("[data-ft-swipe-delete]");
        del.tabIndex = visible ? 0 : -1;
        if (visible) { del.removeAttribute("aria-hidden"); } else { del.setAttribute("aria-hidden", "true"); }
    }

    function closeSwipe(row) {
        if (!row) { return; }
        row.classList.remove("is-open", "is-armed", "is-dragging");
        setSwipeX(row, 0);
        setSwipeDelete(row, false);
        if (openSwipe === row) { openSwipe = null; }
    }

    function openSwipeRow(row) {
        if (openSwipe && openSwipe !== row) { closeSwipe(openSwipe); }
        row.classList.remove("is-armed");
        row.classList.add("is-open");
        setSwipeX(row, -SWIPE_REVEAL);
        setSwipeDelete(row, true);
        openSwipe = row;
    }

    function swipeDelete(row) {
        if (state.busy) { closeSwipe(row); return; }
        var button = row.querySelector("[data-ft-entry]");
        var meal = button.getAttribute("data-meal");
        state.busy = true;
        row.style.maxHeight = row.offsetHeight + "px";
        row.classList.add("is-removing");
        setSwipeX(row, -row.offsetWidth);
        window.requestAnimationFrame(function () { row.style.maxHeight = "0px"; });
        function undo(message) {
            state.busy = false;
            row.classList.remove("is-removing");
            row.style.maxHeight = "";
            closeSwipe(row);
            app.toast(message);
        }
        app.call(endpoint, "DeleteEntry", { entryId: parseInt(button.getAttribute("data-ft-entry"), 10) }).then(function (result) {
            if (!result.ok) { undo(result.message); return; }
            app.reloadWith(result.message, diaryUrl(), "meal-" + meal);
        }).catch(function (e) { undo(e.message); });
    }

    Array.prototype.forEach.call(document.querySelectorAll("[data-ft-swipe]"), function (row) {
        var entry = row.querySelector("[data-ft-entry]");
        var del = row.querySelector("[data-ft-swipe-delete]");
        var pointer = null, startX = 0, startY = 0, base = 0, dx = 0, mode = null;

        entry.addEventListener("pointerdown", function (e) {
            if (state.busy || (e.pointerType === "mouse" && e.button !== 0)) { return; }
            if (openSwipe && openSwipe !== row) { closeSwipe(openSwipe); }
            pointer = e.pointerId;
            startX = e.clientX;
            startY = e.clientY;
            base = row.classList.contains("is-open") ? -SWIPE_REVEAL : 0;
            dx = base;
            mode = null;
        });

        entry.addEventListener("pointermove", function (e) {
            if (e.pointerId !== pointer || mode === "scroll") { return; }
            var mx = e.clientX - startX, my = e.clientY - startY;
            if (!mode) {
                if (Math.abs(mx) < 8 && Math.abs(my) < 8) { return; }
                if (Math.abs(my) >= Math.abs(mx)) { mode = "scroll"; return; }
                mode = "swipe";
                row.classList.add("is-dragging");
                try { entry.setPointerCapture(pointer); } catch (err) { }
            }
            dx = Math.min(0, base + mx);
            setSwipeX(row, dx);
            row.classList.toggle("is-armed", -dx > row.offsetWidth * 0.5);
        });

        function finish(e, cancelled) {
            if (e.pointerId !== pointer) { return; }
            pointer = null;
            if (mode !== "swipe") { mode = null; return; }
            mode = null;
            swipeClickUntil = Date.now() + 400;
            row.classList.remove("is-dragging");
            if (cancelled) { if (base) { openSwipeRow(row); } else { closeSwipe(row); } return; }
            if (-dx > row.offsetWidth * 0.5) { swipeDelete(row); }
            else if (-dx > SWIPE_REVEAL / 2) { openSwipeRow(row); }
            else { closeSwipe(row); }
        }
        entry.addEventListener("pointerup", function (e) { finish(e, false); });
        entry.addEventListener("pointercancel", function (e) { finish(e, true); });

        del.addEventListener("click", function () { swipeDelete(row); });
    });

    document.addEventListener("pointerdown", function (e) {
        if (openSwipe && !openSwipe.contains(e.target)) { closeSwipe(openSwipe); }
    });

    // ------------------------------------------------------------------ Repetir lo del día anterior

    Array.prototype.forEach.call(document.querySelectorAll("[data-ft-copy]"), function (button) {
        button.addEventListener("click", function () {
            if (state.busy) { return; }
            var meal = parseInt(button.getAttribute("data-ft-copy"), 10);
            state.busy = true;
            button.disabled = true;
            app.call(endpoint, "CopyMeal", { fromDay: button.getAttribute("data-from"), toDay: day, meal: meal }).then(function (result) {
                state.busy = false;
                if (!result.ok) { button.disabled = false; app.toast(result.message); return; }
                app.reloadWith(result.message, diaryUrl(), "meal-" + meal);
            }).catch(function (e) { state.busy = false; button.disabled = false; app.toast(e.message); });
        });
    });

    if (root.getAttribute("data-open-add") === "1") {
        openAdd(parseInt(root.getAttribute("data-default-meal"), 10) || 1);
    }
})();

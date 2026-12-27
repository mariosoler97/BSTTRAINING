/*
 * Prepara las animaciones 3D de los ejercicios (Content/ejercicios-3d y Scripts/exercise-3d-player.js).
 * Origen: https://github.com/cihataykas/talktofit-3d-exercises (MIT). Ver LEEME.md.
 *
 *   node Tools/ejercicios-3d/preparar.js <repositorio descargado> <carpeta con node_modules: three y esbuild>
 *
 * De cada ejercicio de mapa.json copia solo lo que se usa: el movimiento correcto (sin los de los errores)
 * y el cuerpo, la piel y el material que necesita.
 */
"use strict";
var fs = require("fs");
var path = require("path");

var source = path.resolve(process.argv[2] || "");
var modules = path.resolve(process.argv[3] || "");
var root = path.resolve(__dirname, "../..");
var data = path.join(source, "data");
var target = path.join(root, "Content", "ejercicios-3d");
var map = JSON.parse(fs.readFileSync(path.join(__dirname, "mapa.json"), "utf8"));
var catalog = JSON.parse(fs.readFileSync(path.join(data, "catalog.json"), "utf8"));
var ids = Array.from(new Set(Object.keys(map).map(function (name) { return map[name]; }))).sort();

// Deja en el clip solo «good» y añade shares (cuánto trabaja cada músculo, para colorearlo).
function strip(bytes, shares) {
    if (bytes.toString("latin1", 0, 4) !== "TTF1") { throw new Error("No es un clip TTF1"); }
    var start = bytes.readUInt32LE(4);
    var header = JSON.parse(bytes.toString("utf8", 8, start));
    var good = header.paths.good;
    var keep = ["depth", good, good + "Bar", good + "Parts", good + "Rigid", "faces"];
    var layout = {};
    var chunks = [];
    var size = 0;
    keep.forEach(function (key) {
        var span = header.layout[key];
        if (!span) { return; }
        layout[key] = [size, span[1]];
        chunks.push(bytes.subarray(start + span[0], start + span[0] + span[1]));
        size += span[1];
        var gap = (16 - size % 16) % 16;
        if (gap) { chunks.push(Buffer.alloc(gap)); size += gap; }
    });
    header.layout = layout;
    header.paths = { good: good };
    ["offsets", "timings", "overheadSwitch", "guides"].forEach(function (key) { delete header[key]; });
    header.shares = shares;
    var json = Buffer.from(JSON.stringify(header), "utf8");
    var begin = Math.ceil((8 + json.length) / 16) * 16;
    var head = Buffer.alloc(begin, 32);
    head.write("TTF1", 0, "latin1");
    head.writeUInt32LE(begin, 4);
    json.copy(head, 8);
    return { header: header, bytes: Buffer.concat([head].concat(chunks)) };
}

fs.rmSync(target, { recursive: true, force: true });
["clips", "rigs", "skins", "equipment"].forEach(function (dir) { fs.mkdirSync(path.join(target, dir), { recursive: true }); });

function copy(folder, name) {
    [".json", ".bin"].forEach(function (ext) {
        fs.copyFileSync(path.join(data, folder, name + ext), path.join(target, folder, name + ext));
    });
}

ids.forEach(function (id) {
    var item = catalog.find(function (entry) { return entry.id === id; });
    if (!item) { throw new Error("No existe: " + id); }
    ["male", "female"].forEach(function (sex) {
        var name = id + "-" + sex + ".bin";
        var clip = strip(fs.readFileSync(path.join(data, "clips", name)), item.muscles.map(function (m) { return m.share; }));
        fs.writeFileSync(path.join(target, "clips", name), clip.bytes);
        var h = clip.header;
        copy("rigs", h.rig);
        [h.prop, h.stationary].concat((h.pieces || []).map(function (p) { return p[0]; }), h.rigid || [])
            .filter(Boolean).forEach(function (gear) { copy("equipment", gear); });
    });
});
["male.jpg", "female.jpg"].forEach(function (name) { fs.copyFileSync(path.join(data, "skins", name), path.join(target, "skins", name)); });

// Las licencias MIT tienen que ir con los archivos.
fs.writeFileSync(path.join(target, "LICENCIAS.txt"), [
    "Animaciones 3D: https://github.com/cihataykas/talktofit-3d-exercises", "",
    fs.readFileSync(path.join(source, "LICENSE"), "utf8"),
    "----------------------------------------------------------------", "Maquinas y bancos (equipment/gym-*): https://github.com/devteamdrew/gym3d", "",
    fs.readFileSync(path.join(data, "equipment", "gym3d-LICENSE.txt"), "utf8"),
    "----------------------------------------------------------------", "three.js (Scripts/exercise-3d-player.js): https://threejs.org", "",
    fs.readFileSync(path.join(modules, "node_modules", "three", "LICENSE"), "utf8")
].join("\n"));
fs.writeFileSync(path.join(target, "mapa.json"), JSON.stringify(map));

require(path.join(modules, "node_modules", "esbuild")).buildSync({
    entryPoints: [path.join(__dirname, "player", "index.ts")],
    outfile: path.join(root, "Scripts", "exercise-3d-player.js"),
    bundle: true, minify: true, format: "iife", globalName: "bst3dPlayer", target: "es2020", charset: "utf8",
    nodePaths: [path.join(modules, "node_modules")],
    banner: { js: "/* three.js (MIT) + talktofit-3d-exercises (MIT). Licencias: Content/ejercicios-3d/LICENCIAS.txt. Se genera con Tools/ejercicios-3d/preparar.js */" }
});
console.log(ids.length + " movimientos para " + Object.keys(map).length + " ejercicios");

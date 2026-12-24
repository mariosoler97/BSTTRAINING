/*
 * Audios de voz de los ejercicios nuevos (se usa solo en el PC de desarrollo; no se publica).
 *   node Tools/voz/voz.js revisar [--local]   → ejercicios y material activos sin audio (producción, solo lectura)
 *   node Tools/voz/voz.js generar "Nombre"…   → crea Content/voz/<clave>.mp3 y rehace Scripts/voice-clips.js
 * Necesita Tools/voz/piper (Piper 2023.11.14-2 + es_ES-davefx-medium v1.0.0, CC0; fuera de Git) y ffmpeg.
 * Piper corre en local: los nombres no se envían a ningún servicio.
 */
"use strict";
const fs = require("fs"), path = require("path"), { execFileSync } = require("child_process");
const root = path.join(__dirname, "..", ".."), clips = path.join(root, "Content", "voz"), list = path.join(root, "Scripts", "voice-clips.js");
// La misma clave que clipKey de voice-coach.js
const key = t => t.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
// Cómo se escriben los nombres ingleses para que la voz española los diga bien
const say=[[/\bPop-up\b/gi,"popáp"],[/\bPress\b/gi,"pres"],[/\bPush\b/gi,"push"],[/\bpush-up\b/gi,"pusháp"],[/\bPike\b/gi,"paik"],[/\bHip thrust\b/gi,"jip zrast"],[/\bStep-up\b/gi,"stepáp"],[/\bStep-over\b/gi,"step óver"],[/\bShoulder taps\b/gi,"shóulder taps"],[/\bSkipping\b/gi,"eskípin"],[/\bgoblet\b/gi,"góblet"],[/\bThruster\b/gi,"zráster"],[/\bClean and\b/gi,"clin and"],[/\bClean\b/gi,"clin"],[/\bBurpees?\b/gi,m=>/s$/i.test(m)?"burpis":"burpi"],[/\bSwing\b/gi,"suín"],[/\bSnatch\b/gi,"esnach"],[/\bDevil\b/gi,"dévil"],[/\bMan maker\b/gi,"man méiker"],[/\bMountain climbers\b/gi,"máuntin cláimbers"],[/\bMountain climber\b/gi,"máuntin cláimber"],[/\bBox jump over\b/gi,"box yamp óver"],[/\bFarmer carry\b/gi,"fármer cárri"],[/\bFarmer march\b/gi,"fármer march"],[/\bover bar\b/gi,"óver bar"],[/\bJumping lunges\b/gi,"yámpin lánches"],[/\bHigh knees\b/gi,"jai nis"],[/\bPlank jacks\b/gi,"plank yaks"],[/\bSide plank dips\b/gi,"said plank dips"],[/\bHollow hold\b/gi,"jólou jould"],[/\bhold\b/gi,"jould"],[/\bDead bug\b/gi,"ded bag"],[/\bBird dog\b/gi,"berd dog"],[/\bRussian twist\b/gi,"rashan tuist"],[/\bSit-up\b/gi,"sitáp"],[/\bV-up\b/gi,"viáp"],[/\bCrunch\b/gi,"cranch"],[/\bShadow boxing\b/gi,"shádou bóxin"],[/\bjab-cross\b/gi,"yab cros"],[/\bJab\b/gi,"yab"],[/\bslip-roll\b/gi,"eslip rol"],[/\bFull body\b/gi,"ful bodi"],[/(\d)-(?=\d)/g,"$1, "],[/ · /g,", "],[/ \+ /g," y "]];

const has = name => fs.existsSync(path.join(clips, key(name) + ".mp3"));

function review(local) {
    const args = ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", path.join(__dirname, "ejercicios.ps1")];
    if (!local) { args.push("-Production"); }
    const names = execFileSync("powershell", args, { encoding: "utf8" }).split(/\r?\n/).filter(Boolean);
    const missing = names.filter(n => key(n) && !has(n));
    console.log(names.length + " nombres; sin audio: " + missing.length);
    missing.forEach(n => console.log("  " + n));
}

function generate(names) {
    const piper = path.join(__dirname, "piper"), tmp = path.join(__dirname, "tmp");
    fs.mkdirSync(tmp, { recursive: true });
    const items = names.map(n => ({ name: n, key: key(n) })).filter(i => i.key);
    const input = items.map(i => {
        let text = i.name;
        for (const [from, to] of say) { text = text.replace(from, to); }
        return JSON.stringify({ text: /[.!?]$/.test(text) ? text : text + ".", output_file: "../tmp/" + i.key + ".wav" });
    }).join("\n") + "\n";
    execFileSync(path.join(piper, "piper.exe"), ["-m", "davefx.onnx", "--json-input", "--noise_scale", "0.5", "--noise_w", "0.333"],
        { cwd: piper, input, stdio: ["pipe", "ignore", "ignore"] });
    const trim = "silenceremove=start_periods=1:start_threshold=-45dB:start_silence=";
    const filter = trim + "0.02,areverse," + trim + "0.05,areverse,dynaudnorm=f=150:g=5:p=0.9:m=8,alimiter=limit=0.9";
    for (const i of items) {
        const wav = path.join(tmp, i.key + ".wav");
        execFileSync("ffmpeg", ["-loglevel", "error", "-y", "-i", wav, "-af", filter, "-ac", "1", "-ar", "22050", "-b:a", "40k",
            "-map_metadata", "-1", path.join(clips, i.key + ".mp3")]);
        fs.unlinkSync(wav);
        console.log("creado " + i.key + ".mp3");
    }
    writeList();
}

function writeList() {
    const head = fs.readFileSync(list, "utf8").split("window.bstVoiceClips")[0];
    const lines = [];
    let line = "";
    for (const k of fs.readdirSync(clips).filter(f => f.endsWith(".mp3")).map(f => f.slice(0, -4)).sort()) {
        if ((line + " " + k).length > 140) { lines.push(line); line = k; } else { line = line ? line + " " + k : k; }
    }
    lines.push(line);
    fs.writeFileSync(list, head + "window.bstVoiceClips = (\n" +
        lines.map((l, i) => '    "' + l + (i < lines.length - 1 ? ' " +' : '"')).join("\n") + '\n).split(" ");\n');
}

const [mode, ...rest] = process.argv.slice(2);
if (mode === "revisar") { review(rest.includes("--local")); }
else if (mode === "generar" && rest.length) { generate(rest); }
else { console.log("Uso: node Tools/voz/voz.js revisar [--local] | generar \"Nombre\"…"); process.exit(1); }

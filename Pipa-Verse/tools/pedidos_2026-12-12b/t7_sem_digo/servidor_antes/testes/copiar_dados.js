// Monta build/dados: catálogo, frases, palavras, os capítulos da história e as pipas-modelo copiados do jogo (mesmos arquivos do MotorHistoria e do PipasModelos).
const fs = require("fs"), path = require("path");
const raiz = path.resolve(__dirname, "..");
const capitulos = path.resolve(raiz, "../../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/Historia/capitulos");
const destino = path.join(raiz, "build/dados");
fs.mkdirSync(path.join(destino, "historia"), { recursive: true });
for (const f of fs.readdirSync(path.join(raiz, "dados"))) if (f.endsWith(".json")) fs.copyFileSync(path.join(raiz, "dados", f), path.join(destino, f));
const caps = fs.readdirSync(capitulos).filter(f => /^cap\d+\.json$/.test(f)).sort();
for (const f of caps) fs.copyFileSync(path.join(capitulos, f), path.join(destino, "historia", f));
fs.writeFileSync(path.join(destino, "historia/indice.json"), JSON.stringify(caps));
// skins da Reelo Pipas: as pipas-modelo aprovadas, do mesmo arquivo que o jogo lê (PipasModelos.cs)
fs.copyFileSync(path.resolve(raiz, "../../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/catalogo.json"), path.join(destino, "pipas_modelos.json"));
console.log("dados copiados:", fs.readdirSync(destino).join(", "), "| capítulos:", caps.join(", "));

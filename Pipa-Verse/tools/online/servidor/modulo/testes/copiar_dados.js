// Monta build/dados: catálogo, frases, palavras e as pipas-modelo copiadas do jogo (mesmo arquivo do PipasModelos).
// 12/12/2026 (Eduardo: sem capítulos): os capítulos da história saíram do jogo e do servidor (historia.ts apagado).
const fs = require("fs"), path = require("path");
const raiz = path.resolve(__dirname, "..");
const destino = path.join(raiz, "build/dados");
fs.rmSync(path.join(destino, "historia"), { recursive: true, force: true });   // sobra de build antiga
fs.mkdirSync(destino, { recursive: true });
for (const f of fs.readdirSync(path.join(raiz, "dados"))) if (f.endsWith(".json")) fs.copyFileSync(path.join(raiz, "dados", f), path.join(destino, f));
// skins da Reelo Pipas: as pipas-modelo aprovadas, do mesmo arquivo que o jogo lê (PipasModelos.cs)
fs.copyFileSync(path.resolve(raiz, "../../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/catalogo.json"), path.join(destino, "pipas_modelos.json"));
console.log("dados copiados:", fs.readdirSync(destino).join(", "));

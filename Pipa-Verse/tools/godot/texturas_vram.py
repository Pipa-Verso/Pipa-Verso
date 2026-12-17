"""Ajusta os .import de PipaVerse-Godot/texturas/unity: compressão VRAM + mipmaps; mapas de relevo (usados como normal nos
materiais exportados) com normal_map=1. Sem isto as texturas entram sem compressão (16 MB cada a 2048²) e estouram a placa.
Rodar depois da 1ª importação e importar de novo (preparar_texturas.sh faz os dois)."""
import json, glob, os, re
R = r"D:\Pipa Verse\Pipa-Verse"
normais = set()
for f in glob.glob(os.path.join(R, "PipaVerse-Godot-Export", "materiais", "*.json")):
    d = json.load(open(f, encoding="utf-8"))
    for k, v in d["props"].items():
        if isinstance(v, dict) and v.get("tex") and (k in ("_BumpMap", "_MapaNormal", "normalTexture", "_Normal") or re.search(r"N(ormal)?$", k) and k.startswith(("_Grama", "_Trans", "_Terra", "_Areia", "_Cascalho"))):
            normais.add(v["tex"])
n = 0
for imp in glob.glob(os.path.join(R, "PipaVerse-Godot", "texturas", "unity", "*.import")):
    s = open(imp, encoding="utf-8").read()
    s2 = s.replace("compress/mode=0", "compress/mode=2").replace("mipmaps/generate=false", "mipmaps/generate=true").replace("detect_3d/compress_to=1", "detect_3d/compress_to=0")
    if os.path.basename(imp).split(".")[0] in normais:
        s2 = s2.replace("compress/normal_map=0", "compress/normal_map=1")
    if s2 != s:
        open(imp, "w", encoding="utf-8", newline="\n").write(s2)
        n += 1
print("texturas_vram: .import alterados:", n)

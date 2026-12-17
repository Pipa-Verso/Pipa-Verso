# 17/10/2026: prepara as texturas das lojas/pista para o URP (Python comum, PIL):
#  - copia cada imagem usada para unity_export/Textures com nome único (prefixo da pasta de origem), no máx. 1024 px;
#  - gera <mat>_ms.png = metal no R e suavidade (1 − rugosidade) no A, que é o _MetallicGlossMap do URP Lit;
#  - regrava o JSON com os nomes novos (campos tex_cor, tex_normal, tex_ms, tex_alfa).
import json, os, re
from PIL import Image, ImageOps

SAI = os.path.join(os.path.dirname(os.path.abspath(__file__)), "unity_export")
TEX = os.path.join(SAI, "Textures")
MAX = 1024

def nome_unico(caminho):
    pasta = os.path.basename(os.path.dirname(caminho))
    base = os.path.splitext(os.path.basename(caminho))[0]
    return re.sub(r"[^A-Za-z0-9_-]", "_", f"{pasta}_{base}")[:80]

def copiar(caminho, sufixo=".png"):
    n = nome_unico(caminho) + sufixo
    dst = os.path.join(TEX, n)
    if not os.path.exists(dst):
        im = Image.open(caminho)
        im.thumbnail((MAX, MAX))
        if im.mode not in ("RGB", "RGBA"): im = im.convert("RGBA" if "A" in im.mode else "RGB")
        im.save(dst)
    return n

for arq in os.listdir(SAI):
    if not arq.endswith(".json"): continue
    J = json.load(open(os.path.join(SAI, arq), encoding="utf-8"))
    for m in J["materiais"]:
        if m.get("img_cor"): m["tex_cor"] = copiar(m["img_cor"])
        if m.get("img_normal"): m["tex_normal"] = copiar(m["img_normal"])
        if m.get("img_alfa") and m.get("img_alfa") != m.get("img_cor"): m["tex_alfa"] = copiar(m["img_alfa"])
        if m.get("img_rug") or m.get("img_metal"):
            n = re.sub(r"[^A-Za-z0-9_-]", "_", m["nome"])[:70] + "_ms.png"
            dst = os.path.join(TEX, n)
            base = Image.open(m.get("img_rug") or m.get("img_metal")); base.thumbnail((MAX, MAX)); tam = base.size
            if m.get("img_rug"):
                r = Image.open(m["img_rug"]).convert("L").resize(tam)
                if m.get("img_rug_saida") == "Alpha": r = Image.open(m["img_rug"]).getchannel("A").resize(tam)
                suave = ImageOps.invert(r)
                if "Skate" in m["nome"]: suave = r            # skate: o pacote já guarda suavidade no alfa (Unity)
            else:
                suave = Image.new("L", tam, int(255 * (1 - float(m.get("rug", 0.5)))))
            metal = Image.open(m["img_metal"]).convert("L").resize(tam) if m.get("img_metal") and m.get("img_metal_saida") != "Alpha" else \
                (Image.open(m["img_metal"]).getchannel("R").resize(tam) if m.get("img_metal") else Image.new("L", tam, int(255 * float(m.get("metal", 0)))))
            Image.merge("RGBA", (metal, metal, metal, suave)).save(dst)
            m["tex_ms"] = n
    json.dump(J, open(os.path.join(SAI, arq), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(arq, "materiais", len(J["materiais"]))
print("texturas:", len(os.listdir(TEX)))

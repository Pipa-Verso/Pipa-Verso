# t23: varre todos os .mat de Assets/PipaVerse/Cenario e calcula metálico/lisura EFETIVOS
# (fator x média do mapa metallicRoughness: G = rugosidade, B = metálico; URP: R = metálico, A = lisura x _Smoothness)
# Só leitura do disco. Uso: python -I varrer.py [saida.tsv]
import os, re, sys, io, json
from PIL import Image
ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
RAIZ = os.path.join(ASSETS, r"PipaVerse\Cenario")
TEXD = os.path.join(ASSETS, r"PipaVerse\TexturasGlb")
CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cache_tex.json")
guid2png = {}
for f in os.listdir(TEXD):
    if f.endswith(".png.meta"):
        m = re.search(r"guid: ([0-9a-f]{32})", io.open(os.path.join(TEXD, f), encoding="utf-8").read())
        if m: guid2png[m.group(1)] = os.path.join(TEXD, f[:-5])
cache = json.load(open(CACHE)) if os.path.exists(CACHE) else {}
def media(png):
    if png in cache: return cache[png]
    im = Image.open(png).convert("RGBA"); im.thumbnail((128, 128))
    r = [sum(im.getchannel(i).getdata()) / (im.size[0] * im.size[1]) / 255.0 for i in range(4)]
    cache[png] = r; return r
def flt(t, n):
    m = re.search(r"^\s*- %s: ([-0-9.eE]+)\s*$" % re.escape(n), t, re.M); return float(m.group(1)) if m else None
def texg(t, n):
    m = re.search(r"- %s:\n\s*m_Texture: \{fileID: (\d+)(?:, guid: ([0-9a-f]+))?" % re.escape(n), t)
    if not m or m.group(1) == "0": return None
    return m.group(2) or "?"
linhas = []
for d, _, fs in os.walk(RAIZ):
    for f in fs:
        if not f.endswith(".mat"): continue
        p = os.path.join(d, f); t = io.open(p, encoding="utf-8", errors="replace").read()
        rel = os.path.relpath(p, ASSETS).replace("\\", "/")
        mf, rf = flt(t, "metallicFactor"), flt(t, "roughnessFactor")
        surf = flt(t, "_Surface") or 0
        if mf is not None or rf is not None:
            kind = "gltf"; mf = 1.0 if mf is None else mf; rf = 1.0 if rf is None else rf
            g = texg(t, "metallicRoughnessTexture"); mapa = "-"
            M, R = mf, rf
            if g:
                png = guid2png.get(g)
                if png: c = media(png); M, R = mf * c[2], rf * c[1]; mapa = os.path.basename(png)[:8]
                else: mapa = "??"
            S = 1 - R
        else:
            kind = "urp"; M = flt(t, "_Metallic") or 0.0; S = flt(t, "_Smoothness"); S = flt(t, "_Glossiness") or 0.0 if S is None else S
            g = texg(t, "_MetallicGlossMap"); mapa = "-"
            if g:
                png = guid2png.get(g)
                if png: c = media(png); M, S = c[0], c[3] * S; mapa = os.path.basename(png)[:8]
                else: mapa = "??"
        linhas.append((rel, kind, round(M, 3), round(S, 3), mapa, int(surf)))
json.dump(cache, open(CACHE, "w"))
saida = sys.argv[1] if len(sys.argv) > 1 else None
susp = [l for l in linhas if l[2] > 0.3 or l[3] > 0.6]
txt = ["total %d suspeitos(met>0.3 ou liso>0.6) %d" % (len(linhas), len(susp))]
for l in sorted(susp): txt.append("%s\tmet=%.2f\tliso=%.2f\tmapa=%s\ttransp=%d\t%s" % (l[1], l[2], l[3], l[4], l[5], l[0]))
out = "\n".join(txt)
if saida: io.open(saida, "w", encoding="utf-8").write(out + "\n")
print(txt[0])

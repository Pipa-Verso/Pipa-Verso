# 19/10/2026: planta vista de cima das ruas com a sinalização horizontal (tinta branca/amarela) e vertical
# (semáforos, PARE R-1, Dê a preferência R-2, velocidade R-19), da malha viária que está no Unity (tools/malha/unity).
import json, struct, os, math, numpy as np
from PIL import Image, ImageDraw, ImageFont
R = r"D:\Pipa Verse\Pipa-Verse"; U = os.path.join(R, "tools", "malha", "unity")
J = json.load(open(os.path.join(U, "malha_viaria.json"), encoding="utf-8")); B = open(os.path.join(U, "malha_viaria.bin"), "rb").read()
OUT = os.path.join(R, "tools", "mapeamento", "ruas", "corrigido")
def tris(nome):
    m = J["malhas"][nome]; nv, nt, npar = struct.unpack_from("<iii", B, m["pos"])
    P = np.frombuffer(B, np.float32, nv * 3, m["pos"] + 12).reshape(-1, 3, 3)
    return P[:nt][:, :, [0, 2]]          # (x, z) só o topo
CORES = [("Quadras_novas_lotes", (214, 205, 180)), ("Lotes_predios_removidos", (214, 205, 180)), ("Pracas_novas", (190, 190, 185)),
         ("Calcadas", (175, 175, 170)), ("Canteiros_centrais", (96, 140, 70)), ("Ilhas_rotatorias", (96, 140, 70)),
         ("Asfalto", (58, 58, 62)), ("Sinalizacao_branca", (250, 250, 250)), ("Sinalizacao_amarela", (245, 200, 30))]
for n in J["malhas"]:
    if n not in dict(CORES): CORES.insert(-2, (n, (58, 58, 62) if J["malhas"][n]["mat"] == "asfalto" else (175, 175, 170) if J["malhas"][n]["mat"] == "calcada" else (150, 120, 100)))
todos = np.concatenate([tris(n).reshape(-1, 2) for n, _ in CORES])
x0, z0 = todos.min(0) - 15; x1, z1 = todos.max(0) + 15
F = "C:/Windows/Fonts/arialbd.ttf"
def desenhar(px_m, recorte=None, nome="planta"):
    a0, b0, a1, b1 = recorte or (x0, z0, x1, z1)
    W, H = int((a1 - a0) * px_m), int((b1 - b0) * px_m)
    img = Image.new("RGB", (W, H), (120, 150, 95)); d = ImageDraw.Draw(img)
    P = lambda x, z: ((x - a0) * px_m, (b1 - z) * px_m)   # norte para cima
    for n, cor in CORES:
        T = tris(n); m = (T[:, :, 0].max(1) >= a0) & (T[:, :, 0].min(1) <= a1) & (T[:, :, 1].max(1) >= b0) & (T[:, :, 1].min(1) <= b1)
        for t in T[m]: d.polygon([P(*v) for v in t], fill=cor)
    s = max(5, px_m * 1.6); fnt = ImageFont.truetype(F, int(max(8, s * 0.9)))
    cont = {}
    for si in J["_sinais"]:
        x, z = si["pos"]
        if not (a0 <= x <= a1 and b0 <= z <= b1): continue
        cx, cy = P(x, z); ox, oz = si["olha"]; t = si["tipo"]; cont[t] = cont.get(t, 0) + 1
        d.line([cx, cy, cx + ox * s * 1.8, cy - oz * s * 1.8], fill=(0, 0, 0), width=max(1, int(s / 5)))
        if t == "semaforo":
            d.rounded_rectangle([cx - s * .45, cy - s, cx + s * .45, cy + s], radius=s * .2, fill=(20, 20, 20))
            for k, c in enumerate([(230, 40, 40), (240, 200, 30), (40, 200, 70)]): d.ellipse([cx - s * .3, cy - s * .9 + k * s * .62, cx + s * .3, cy - s * .3 + k * s * .62], fill=c)
        elif t == "R-1":
            oc = [(cx + s * math.cos(math.radians(22.5 + 45 * k)), cy + s * math.sin(math.radians(22.5 + 45 * k))) for k in range(8)]
            d.polygon(oc, fill=(200, 20, 20), outline=(255, 255, 255)); d.text((cx, cy), "PARE", fill="white", anchor="mm", font=ImageFont.truetype(F, int(max(6, s * .55))))
        elif t == "R-2":
            d.polygon([(cx - s, cy - s * .8), (cx + s, cy - s * .8), (cx, cy + s * .9)], fill=(255, 255, 255), outline=(200, 20, 20), width=max(1, int(s / 4)))
        elif t == "R-19":
            d.ellipse([cx - s, cy - s, cx + s, cy + s], fill="white", outline=(200, 20, 20), width=max(1, int(s / 4)))
            d.text((cx, cy), str(si.get("valor", "")), fill="black", anchor="mm", font=ImageFont.truetype(F, int(max(6, s * .8))))
    # nomes das vias
    vistos = set(); fv = ImageFont.truetype(F, int(max(10, px_m * 4)))
    for e in J["_eixos"]:
        if e["nome"] in vistos or e.get("classe") not in ("avenida", "coletora", "arterial"): continue
        pts = e["pts"]; x, z = pts[len(pts) // 2]
        if a0 <= x <= a1 and b0 <= z <= b1: vistos.add(e["nome"]); d.text(P(x, z), e["nome"], fill=(255, 255, 255), anchor="mm", font=fv, stroke_width=3, stroke_fill=(0, 0, 0))
    # bairros
    fb = ImageFont.truetype(F, int(max(14, px_m * 9)))
    for nb, (bx0, bx1, bz0, bz1) in J["_bairros_novos"].items():
        cx, cz = (bx0 + bx1) / 2, (bz0 + bz1) / 2
        if a0 <= cx <= a1 and b0 <= cz <= b1: d.text(P(cx, cz), nb.upper(), fill=(255, 240, 120), anchor="mm", font=fb, stroke_width=4, stroke_fill=(0, 0, 0))
    # escala
    L = 50 if px_m < 6 else 20; ex, ey = 30, H - 40
    d.rectangle([ex, ey, ex + L * px_m, ey + 8], fill="white", outline="black"); d.text((ex, ey - 6), f"{L} m", fill="white", anchor="ls", font=fv, stroke_width=2, stroke_fill="black")
    d.text((W - 40, 40), "N ↑", fill="white", anchor="rt", font=fb, stroke_width=3, stroke_fill="black")
    img.save(os.path.join(OUT, nome + ".png")); print(nome, W, H, cont)
    return img
desenhar(3.0, nome="00_mapa_ruas_geral")
# recortes por bairro (8 px/m) para enxergar faixas e placas
for nb, (bx0, bx1, bz0, bz1) in J["_bairros_novos"].items():
    m = 25; nome = "01_" + nb.replace(" ", "_").replace("ç", "c")
    desenhar(7.0, (bx0 - m, bz0 - m, bx1 + m, bz1 + m), nome)
print("sinais por tipo", {t: sum(1 for s in J["_sinais"] if s["tipo"] == t) for t in set(s["tipo"] for s in J["_sinais"])})

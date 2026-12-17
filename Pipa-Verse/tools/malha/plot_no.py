import json, sys, math, numpy as np
from PIL import Image, ImageDraw
M = json.load(open("malha.json")); T = json.load(open("../../PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
cx, cy, R = float(sys.argv[1]), float(sys.argv[2]), float(sys.argv[3]); S = 800 / (2 * R)
img = Image.new("RGB", (800, 800), (60, 110, 60)); d = ImageDraw.Draw(img)
def px(x, y): return ((x - cx + R) * S, (R - (y - cy)) * S)
for nome, cor in (("Calcadas", (190, 170, 140)), ("Asfalto", (50, 50, 55)), ("Canteiros_centrais", (40, 140, 40)), ("Ilhas_rotatorias", (40, 140, 40))):
    m = M[nome]; V = np.array(m["v"]); Tt = np.array(m["t"])
    for t in V[Tt]:
        if abs(t[:, 0].mean() - cx) > R + 5 or abs(t[:, 1].mean() - cy) > R + 5: continue
        d.polygon([px(x, y) for x, y, z in t], fill=cor)
for f in T["faixas"]:
    pts = [px(*q) for q in f["pts"]]
    if all(abs(q[0] - cx) > R or abs(q[1] - cy) > R for q in f["pts"]): continue
    d.line(pts, fill=(255, 255, 0), width=2); d.ellipse([pts[-1][0] - 4, pts[-1][1] - 4, pts[-1][0] + 4, pts[-1][1] + 4], fill=(255, 0, 0))
for c in T["conexoes"]:
    if all(abs(q[0] - cx) > R or abs(q[1] - cy) > R for q in c["pts"]): continue
    d.line([px(*q) for q in c["pts"]], fill={"reto": (0, 200, 255), "dir": (0, 255, 0), "esq": (255, 0, 255), "rot": (255, 160, 0), "retorno": (255, 0, 0)}[c["tipo"]], width=1)
for pz in T.get("postes", []):
    x, y = px(*pz["p"])
    if 0 <= x < 800 and 0 <= y < 800:
        d.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(255, 255, 255) if pz["tipo"] == "principal" else (255, 140, 0))
        d.line([x, y, x + pz["olha"][0] * 18, y - pz["olha"][1] * 18], fill=(255, 255, 255), width=3)
img.save(sys.argv[4])

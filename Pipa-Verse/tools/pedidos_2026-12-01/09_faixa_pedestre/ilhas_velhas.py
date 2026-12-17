# Item 9 (01/12) — SÓ LEITURA. Lista cada ilha das malhas velhas de faixa (Bairro_Arena/Praça/Parque) com centro de
# mundo, tamanho, direção, rua atual mais perto (eixo de trafego_rede.json) e ângulo com ela.
import json, math, os, sys
sys.argv = sys.argv[:1]
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
import numpy as np
from shapely.geometry import Point
src = open(os.path.join(AQUI, "medir_faixas.py"), encoding="utf-8").read().split("res = {}; R1 = []")[0]
exec(src)
out = open(os.path.join(AQUI, "ilhas_velhas.txt"), "w", encoding="utf-8")
for ob in objs:
    if ob["malha"].startswith("R1") or "Centro" in ob["malha"]: continue
    ls = listras(ob["malha"], ob)
    print("\n==", ob["malha"], ob["caminho"], "pos", ob["pos"], "ilhas", len(ls), file=out)
    for l in sorted(ls, key=lambda l: (round(l["c"][0]), round(l["c"][1]))):
        best = min(((ln.distance(Point(l["c"])), nm, w, ln) for nm, cl, w, ln in VIAS), key=lambda t: t[0])
        d, nm, w, ln = best; t = ln.project(Point(l["c"])); a = ln.interpolate(max(0, t-2)); b = ln.interpolate(min(ln.length, t+2))
        tx, ty = b.x-a.x, b.y-a.y; T = math.hypot(tx, ty) or 1
        ang = math.degrees(math.acos(min(1, abs(l["dir"][0]*tx/T + l["dir"][1]*ty/T))))
        print("  c=(%.1f, %.1f) y=%.3f  %.2f x %.2f m  dir=(%.2f,%.2f) | rua %s (%.0f m) eixo a %.1f m, ang %.0f°" % (l["c"][0], l["c"][1], l["y"], l["comp"], l["larg"], l["dir"][0], l["dir"][1], nm, w, d, ang), file=out)
out.close()

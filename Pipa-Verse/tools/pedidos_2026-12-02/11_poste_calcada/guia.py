import sys, json, math
sys.path.insert(0,"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios")
import t12_regra as RG
from shapely.geometry import Point
B="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/"
P=json.load(open(B+"postes.json",encoding="utf-8"))
for p in P:
    if 780<p["x"]<960 and 90<p["z"]<150:
        q=Point(p["x"],p["z"]); d=RG.ASF.exterior.distance(q) if False else RG.ASF.boundary.distance(q)
        print(f"{p['nome']:18s} {p['classe']:5s} ({p['x']:.2f},{p['z']:.2f}) dentro_asf={RG.ASF.contains(q)} d_guia={d:.2f}")

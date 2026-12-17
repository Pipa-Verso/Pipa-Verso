import json, math
B="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/"
P={p["nome"]:p for p in json.load(open(B+"postes.json",encoding="utf-8"))}
V=json.load(open(B+"vaos_hoje.json"))
deg={}
for a,b,r in V: deg[a]=deg.get(a,0)+1; deg[b]=deg.get(b,0)+1
cx,cz=881,98
for n,p in sorted(P.items(), key=lambda kv: math.hypot(kv[1]["x"]-cx,kv[1]["z"]-cz)):
    d=math.hypot(p["x"]-cx,p["z"]-cz)
    if d>110: break
    print(f"{n:28s} {p['classe']:9s} x={p['x']:8.2f} z={p['z']:8.2f} y={p['y']:6.2f} d={d:5.1f} vaos={deg.get(n,0)}  {p['caminho'][:70]}")

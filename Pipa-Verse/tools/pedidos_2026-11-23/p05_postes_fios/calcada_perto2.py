# P05: para cada poste de luz em cima do asfalto, procura o ponto de calçada (Calcadas) livre mais perto (sem asfalto embaixo)
import json, numpy as np, pickle
exec(open("sob_poste.py", encoding="utf-8").read().split("LIBS = {}; OBJS = {}")[0])
LIBS = {}; OBJS = {}
def superf(x, z, f):
    if f not in OBJS:
        try: OBJS[f] = list(objs(f))
        except FileNotFoundError: OBJS[f] = []
    out = set()
    for nome, tp, Wm, fid, guid in OBJS[f]:
        if tp != "64" or not nome.startswith(("Asfalto", "Calcadas")): continue
        p = mp.get(guid)
        if p is None: continue
        if p not in LIBS:
            try: LIBS[p] = biblioteca_tri(p)
            except Exception: LIBS[p] = {}
        ent = LIBS[p].get(fid) or (list(LIBS[p].values())[0] if len(LIBS[p]) == 1 else None)
        if not ent: continue
        _, P, T = ent; Pw = P @ Wm[:3, :3].T + Wm[:3, 3]
        if not (Pw[:, 0].min() < x < Pw[:, 0].max() and Pw[:, 2].min() < z < Pw[:, 2].max()): continue
        A, B, C = Pw[T[:, 0]], Pw[T[:, 1]], Pw[T[:, 2]]
        def s(P1, P2): return (P2[:, 0] - P1[:, 0]) * (z - P1[:, 2]) - (P2[:, 2] - P1[:, 2]) * (x - P1[:, 0])
        d1, d2, d3 = s(A, B), s(B, C), s(C, A)
        if (((d1 >= 0) & (d2 >= 0) & (d3 >= 0)) | ((d1 <= 0) & (d2 <= 0) & (d3 <= 0))).any(): out.add(nome.split("_c_")[0])
    return out
res = []
for r in json.load(open("luz_perto_faixa_sob.json")):
    if any(e[0].startswith("Calcadas") for e in r["embaixo"]): continue
    x, z = r["pos"][0], r["pos"][2]; achado = None
    for d in np.arange(0.25, 8.01, 0.25):
        for dx, dz in ((0, d), (0, -d), (d, 0), (-d, 0)):
            f = SET + f"Perto_{int(np.floor((x+dx)/50))}_{int(np.floor((z+dz)/50))}.unity"
            s = superf(x + dx, z + dz, f) | superf(x + dx, z + dz, SET + "../ReeloCity.unity")
            if not any(n.startswith("Asfalto") for n in s):
                achado = (dx, dz, round(float(d), 2), sorted(s)); break
        if achado: break
    print(r["poste"], r["pos"], "-> calçada a", achado)
    res.append(dict(poste=r["poste"], pos=r["pos"], calcada=achado))
json.dump(res, open("luz_fora_do_asfalto.json", "w"), indent=1)

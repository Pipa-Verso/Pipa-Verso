# Passo 1: objetos da cena cujas malhas estão em .asset -> faces de cima sobrepostas (mesma malha e entre objetos).
import numpy as np, os, json, pickle, re, sys
from collections import defaultdict, Counter
import mundo, malha_asset, duplicadas
ASSETS = mundo.ASSETS
itens, _ = mundo.montar()
FORA = re.compile(r"(?i)chao|rua|calcad|terreno|agua|lago|fita|grama|asfalto|faixa|lod_t|longe|colis|arvore|palmeira|pedra_fundo|seixo|elodea|folha")
T = []; D = []; S = []; info = []
for it in itens:
    if not it["arquivo"].endswith(".asset"): continue
    if FORA.search(it["caminho"]): continue
    m = malha_asset.ler(os.path.join(ASSETS, it["arquivo"]), it["mesh_fid"])
    if m is None: continue
    M = it["M"]
    p = np.c_[m["pos"], np.ones(len(m["pos"]))] @ M.T
    p = p[:, :3]
    det = np.linalg.det(M[:3, :3])
    for si, tri in enumerate(m["subs"]):
        if not len(tri): continue
        t = p[tri]
        if det < 0: t = t[:, ::-1]
        # normal da frente no Unity = cross(b-a, c-a) (mesmo número que RecalculateNormals) -> sem inverter
        T.append(t); D.append(np.full(len(t), len(info))); S.append(np.full(len(t), si))
    info.append(dict(caminho=it["caminho"], arquivo=it["arquivo"], mesh=m["nome"], fid=it["mesh_fid"], go=it["go"]))
T = np.concatenate(T); D = np.concatenate(D); S = np.concatenate(S)
print("triângulos:", len(T), "objetos:", len(info))
pares, nn, ar = duplicadas.achar(T, D)
print("pares:", len(pares))
pickle.dump(dict(info=info, D=D, S=S, pares=pares, T=T), open("res_asset.pkl", "wb"))
mesma = defaultdict(lambda: [0, 0.0, set()]); entre = defaultdict(lambda: [0, 0.0])
for i, j, a in pares:
    if D[i] == D[j]:
        r = mesma[D[i]]; r[0] += 1; r[1] += a
    else:
        k = tuple(sorted((D[i], D[j]))); r = entre[k]; r[0] += 1; r[1] += a
print("== MESMA MALHA ==")
for k, (n, a, _) in sorted(mesma.items(), key=lambda x: -x[1][1])[:60]:
    print(f"{n:5d} pares {a:8.2f} m2  {info[k]['caminho']}  [{info[k]['mesh']}]")
print("== ENTRE OBJETOS ==")
for (x, y), (n, a) in sorted(entre.items(), key=lambda x: -x[1][1])[:80]:
    print(f"{n:5d} pares {a:8.2f} m2  {info[x]['caminho']} [{info[x]['mesh']}]  X  {info[y]['caminho']} [{info[y]['mesh']}]")

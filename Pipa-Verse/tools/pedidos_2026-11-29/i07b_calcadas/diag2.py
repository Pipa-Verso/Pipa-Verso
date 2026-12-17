# I07b — o que há (depois) em pontos dados: altura de cada malha de chão que cobre o ponto
import sys, os, json, re, glob, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(AQUI, "..", "i07_calcada")); sys.path.insert(0, AQUI)
import conferir_b as C
import gerar_b as G
from mundo import MF, mundo
from analisar import tris_sub
ORIG = "--antes" in sys.argv
pts = [tuple(map(float, a.split(","))) for a in sys.argv[1:] if a != "--antes"]
rel = json.load(open(os.path.join(AQUI, "novos", "relatorio.json"), encoding="utf-8")); arqs = rel["arquivos"]
def novo(rp): return os.path.join(AQUI, "novos", arqs[rp]["novo"]) if (rp in arqs and not ORIG) else os.path.join(G.UNITY, rp)
gmap = {}
for g, (fid, guid) in MF.items(): gmap.setdefault(guid, []).append((g, fid))
import shapely
from shapely.geometry import Point
res = {p: [] for p in pts}
LISTA = set(rp for rp, fid in json.load(open(os.path.join(AQUI, "novos", "outros_pisos.json"), encoding="utf-8"))) | set(arqs) | set(
    os.path.relpath(p, G.UNITY).replace("\\", "/") for p in glob.glob(os.path.join(G.UNITY, "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_*.asset")))
for meta in [os.path.join(G.UNITY, rp) + ".meta" for rp in LISTA]:
    if not os.path.exists(meta): continue
    guid = re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read(300))
    if not guid or guid.group(1) not in gmap: continue
    rp = os.path.relpath(meta[:-5], G.UNITY).replace("\\", "/")
    for g, fid in gmap[guid.group(1)]:
        if g not in G.go_tr or G.GO.get(g, {}).get("ativo") == "0": continue
        P0, R, S0 = mundo(G.go_tr[g])
        try: m, _ = G.ler_doc(novo(rp), fid)
        except Exception: continue
        if m["nv"] == 0 or not m["subs"]: continue
        P = m["pos"].astype(np.float64) * np.array(S0) + np.array(P0)
        bb = (P[:, 0].min(), P[:, 0].max(), P[:, 2].min(), P[:, 2].max())
        for (x, z) in pts:
            if not (bb[0] - 1 < x < bb[1] + 1 and bb[2] - 1 < z < bb[3] + 1): continue
            for k in range(len(m["subs"])):
                T = tris_sub(m, k)
                if not len(T): continue
                a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; v0 = b - a; v1 = c - a; d = v0[:, 0] * v1[:, 2] - v0[:, 2] * v1[:, 0]
                with np.errstate(all="ignore"):
                    u = ((x - a[:, 0]) * v1[:, 2] - (z - a[:, 2]) * v1[:, 0]) / d; v = (v0[:, 0] * (z - a[:, 2]) - v0[:, 2] * (x - a[:, 0])) / d
                ok = (np.abs(d) > 1e-12) & (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6)
                for i in np.where(ok)[0]:
                    n = np.cross(v0[i], v1[i]); ny = n[1] / (np.linalg.norm(n) + 1e-15)
                    res[(x, z)].append((round(float(a[i, 1] + u[i] * v0[i, 1] + v[i] * v1[i, 1]), 4), os.path.basename(rp)[:45], G.caminho(G.go_tr[g])[-45:], k, round(float(ny), 2)))
for p, r in res.items():
    print(p); [print("   ", x) for x in sorted(set(r), reverse=True)]

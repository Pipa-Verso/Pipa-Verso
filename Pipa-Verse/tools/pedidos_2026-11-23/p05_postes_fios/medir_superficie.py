# P05: pontas das redes antigas (Vila e Laje Nova) x SUPERFÍCIE (triângulos) do poste mais perto — cruzeta/isolador/fuste.
import pickle, json, numpy as np, collections, sys
from asset_mesh import biblioteca_tri, posicoes, dist_ponto_tri
mp = pickle.load(open("guid_map.pkl", "rb")); t = pickle.load(open("setores_rede.pkl", "rb"))
L = json.load(open("censo_geral.json"))
perto = [o for o in t if o["cena"].startswith(("Perto", "ReeloCity"))]
cache = {}
def tri(ref):
    fid, guid = ref; p = mp[guid]
    if p not in cache:
        try: cache[p] = biblioteca_tri(p)
        except Exception as e: cache[p] = {}
    lib = cache[p]
    if fid in lib: return lib[fid][1], lib[fid][2]
    if len(lib) == 1: v = list(lib.values())[0]; return v[1], v[2]
    return None, None
pe = collections.defaultdict(list)
for o in perto:
    if o["raiz_poste"] and o["malha"] and not o["raiz_fio"]: pe[o["raiz_poste"] + "@" + o["cena"]].append(o)
base = {k: v[0]["W"][:3, 3] for k, v in pe.items()}
for k, v in pe.items():
    r = [o for o in v if o["nome"] == o["raiz_poste"]]
    if r: base[k] = r[0]["W"][:3, 3]
chaves = list(base); B = np.array([base[k] for k in chaves])
out = []
for l in L:
    if l["fam"] == "RE": continue
    e = np.array(l["ponta"]); dh = np.linalg.norm(B[:, [0, 2]] - e[[0, 2]], axis=1); idx = np.argsort(dh)[:3]
    best = (9e9, None, None)
    for i in idx:
        for o in pe[chaves[i]]:
            P, T = tri(o["malha"])
            if P is None or len(T) == 0: continue
            W = P @ o["W"][:3, :3].T + o["W"][:3, 3]
            d = dist_ponto_tri(e, W[T[:, 0]], W[T[:, 1]], W[T[:, 2]]); j = int(d.argmin())
            if d[j] < best[0]: best = (float(d[j]), chaves[i], float(e[1] - base[chaves[i]][1]))
    out.append(dict(l, sup=round(best[0], 3), poste_sup=best[1], altura_no_poste=round(best[2], 2) if best[2] is not None else None))
json.dump(out, open("superficie_vila_ln.json", "w"), indent=0)
for fam in ("Vila/outros", "LajeNova"):
    d = np.array([x["sup"] for x in out if x["fam"] == fam])
    print(fam, "pontas", len(d), "superfície p50 %.3f p95 %.3f max %.3f" % (np.median(d), np.percentile(d, 95), d.max()), ">5cm", (d > 0.05).sum(), ">15cm", (d > 0.15).sum(), ">0.5m", (d > 0.5).sum())
for x in sorted(out, key=lambda x: -x["sup"])[:25]: print(x["sup"], x["raiz"], x["ponta"], x["poste_sup"], x["altura_no_poste"])

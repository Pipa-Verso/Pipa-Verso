# P05: censo de TODAS as redes (Vila antiga, Laje Nova antiga, RE) nas cenas de setor: cada ponta de cabo x malha do poste mais perto.
# Vão (Fios_*): as 2 pontas têm de estar num poste. Ramal (Ramal_*): a ponta mais alta tem de estar num poste (a outra vai à casa).
import pickle, json, re, sys, numpy as np, collections
from scipy.spatial import cKDTree
from asset_mesh import posicoes, biblioteca
from base_glb import pontas
t = pickle.load(open(sys.argv[1] if len(sys.argv) > 1 else "setores_rede.pkl", "rb")); mp = pickle.load(open("guid_map.pkl", "rb"))
perto = [o for o in t if o["cena"].startswith(("Perto", "ReeloCity"))]
libs = {}; um = {}
def malha(ref):
    fid, guid = ref; p = mp.get(guid)
    if p is None: return None
    if p not in libs:
        tx = open(p, encoding="utf-8").read(200000)
        libs[p] = biblioteca(p) if tx.count("--- !u!43 ") > 1 or not tx.split("\n")[2].startswith("--- !u!43 &4300000") else None
    if libs[p] is not None: return libs[p].get(fid, (None, None))[1]
    if p not in um: um[p] = posicoes(p)
    return um[p]
def familia(n):
    if n.startswith(("Fios_RE", "Ramal_RE", "Poste_RE", "PosteRE")): return "RE"
    if "LN" in n or n.startswith("PosteEnergia_LN"): return "LajeNova"
    return "Vila/outros"
# postes: vértices no mundo acima de 3 m do pé
pv, pdono = [], []
base_y = {o['nome'] + '@' + o['cena']: o['W'][1, 3] for o in perto if o['raiz_poste'] == o['nome']}
for o in perto:
    if not o["raiz_poste"] or o["raiz_fio"] or not o["malha"]: continue
    P = malha(o["malha"])
    if P is None or len(P) == 0: continue
    W = P @ o["W"][:3, :3].T + o["W"][:3, 3]
    W = W[W[:, 1] > base_y.get(o["raiz_poste"] + "@" + o["cena"], W[:, 1].min()) + 3.0]
    if len(W) == 0: continue
    if len(W) > 4000: W = W[:: len(W) // 4000 + 1]
    pv.append(W); pdono += [o["raiz_poste"] + "@" + o["cena"]] * len(W)
pv = np.vstack(pv); kd = cKDTree(pv); pdono = np.array(pdono)
linhas = []; semm = 0
for o in perto:
    rf = o["raiz_fio"]
    if not rf or not o["malha"]: continue
    P = malha(o["malha"])
    if P is None: semm += 1; continue
    W = P @ o["W"][:3, :3].T + o["W"][:3, 3]
    if np.ptp(W[:, [0, 2]], 0).max() < 1.0 and np.ptp(W[:, 1]) < 1.0: continue  # peça pequena
    a, b, L = pontas(W)
    if L < 1.5: continue
    ram = rf.startswith("Ramal")
    if ram and max(a[1], b[1]) < 5.0: continue  # peça do ramal junto à casa
    ends = [a if a[1] > b[1] else b] if ram else [a, b]
    for e in ends:
        d, i = kd.query(e)
        linhas.append(dict(fam=familia(rf), raiz=rf, cabo=o["nome"], cena=o["cena"], ponta=[round(float(x), 2) for x in e], d=round(float(d), 3), poste=pdono[i], L=round(float(L), 1), ativo=o["ativo"],
                           malha=mp[o["malha"][1]].replace("\\", "/").split("/Assets/PipaVerse/")[-1] + ("#" + o["malha"][0] if o["malha"][0] != "4300000" else "")))
json.dump(linhas, open(sys.argv[2] if len(sys.argv) > 2 else "censo_geral.json", "w"), indent=0)
print("vértices de poste:", len(pv), "| sem malha:", semm)
for fam in sorted(set(l["fam"] for l in linhas)):
    d = np.array([l["d"] for l in linhas if l["fam"] == fam])
    print(f"{fam}: pontas {len(d)}  p50 {np.median(d):.3f}  p95 {np.percentile(d,95):.3f}  max {d.max():.2f}  >0.15m {(d>0.15).sum()}  >0.5m {(d>0.5).sum()}  >2m {(d>2).sum()}")

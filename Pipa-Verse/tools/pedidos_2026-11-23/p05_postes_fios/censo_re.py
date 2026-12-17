# P05: censo da rede RE (postes Poste_RE_* + vãos Fios_RE_* + ramais Ramal_RE_*) no que o jogo carrega (cenas de setor).
# Ponto de fixação real = onde o projeto de 19/10 (RE_*.glb) prende cada cabo no poste (isolador/cruzeta/braçadeira),
# em coordenadas do poste; segue o poste se ele foi movido. Desvio = ponta do cabo x fixação mais perto (m).
import pickle, json, re, sys, numpy as np, collections
from scipy.spatial import cKDTree
from glb import *
from asset_mesh import posicoes
from base_glb import gp, postes, pontas, tr, R
t = pickle.load(open(sys.argv[1] if len(sys.argv) > 1 else "setores_rede.pkl", "rb")); mp = pickle.load(open("guid_map.pkl", "rb"))
perto = [o for o in t if o["cena"].startswith("Perto")]
# 1) fixações do projeto, no referencial local do poste (glTF)
pos_g = np.array([tp for *_, tp in postes]); kdp = cKDTree(pos_g[:, [0, 2]])
fix_local = collections.defaultdict(list)
for f in ["RE_Fiacao.glb", "RE_Ramais.glb"]:
    g = Glb(R + f)
    for n in g.J["nodes"]:
        if "mesh" not in n: continue
        M, tt = tr(n)
        for mat, P in g.prims(n["mesh"]):
            if mat.startswith("EN_"): continue
            a, b, L = pontas(P @ M.T + tt)
            for e in (a, b):
                d, i = kdp.query(e[[0, 2]])
                if d < 4.0:
                    nm, mi, Mp, tp = postes[i]; fix_local[nm].append(Mp.T @ (e - tp))
# dedup
for k in fix_local: fix_local[k] = np.unique(np.round(np.array(fix_local[k]), 3), axis=0)
# 2) postes como estão nos setores
P_now = {}
for o in perto:
    if re.fullmatch(r"Poste_RE_\d{4}", o["nome"]): P_now[o["nome"]] = (o["W"], o["ativo"], o["cena"])
G2U = np.diag([-1, 1, 1])  # glTF -> local Unity (glTFast espelha x)
fx, fdono = [], []
for nm, (W, at, cena) in P_now.items():
    for v in fix_local.get(nm, []):
        fx.append(W[:3, :3] @ (G2U @ v) + W[:3, 3]); fdono.append(nm)
fx = np.array(fx); kdf = cKDTree(fx)
# posição original do poste (glb) levada ao mundo Unity: ajusta pelos postes
orig = {nm: tp for nm, mi, Mp, tp in postes}
A = np.array([orig[n] for n in P_now]); B = np.array([P_now[n][0][:3, 3] for n in P_now])
# mundo = S*glb + c com S=diag(sx,1,sz) — conferir
sx = np.median(B[:, 0] / np.where(abs(A[:, 0]) > 1, A[:, 0], np.nan)); c = np.median(B - A * [np.sign(sx), 1, -np.sign(sx)], 0)
def g2w(p): return p * [np.sign(sx), 1, -np.sign(sx)] + c
mov = {n: float(np.linalg.norm(P_now[n][0][:3, 3] - g2w(orig[n]))) for n in P_now}
faltam_postes = sorted(set(orig) - set(P_now))
# 3) cabos
cache = {}
def malha(guid):
    if guid not in cache: cache[guid] = posicoes(mp[guid] + "") if guid in mp else None
    return cache[guid]
linhas = []; semmalha = 0
for o in perto:
    rf = o["raiz_fio"]
    if not rf or not re.match(r"(Fios_RE_\d|Ramal_RE_)", rf) or not o["malha"]: continue
    P = malha(o["malha"][1])
    if P is None: semmalha += 1; continue
    Wd = P @ o["W"][:3, :3].T + o["W"][:3, 3]
    if np.ptp(Wd[:, [0, 2]], 0).max() < 0.5: continue  # peça pequena (bucha, descida) — não é cabo
    a, b, L = pontas(Wd)
    ends = [a, b]
    if rf.startswith("Ramal"): ends = [a if a[1] > b[1] else b]  # ponta do poste = a mais alta
    for e in ends:
        d, i = kdf.query(e)
        linhas.append(dict(cabo=o["nome"], raiz=rf, cena=o["cena"], ponta=[round(x, 2) for x in e], desvio=round(float(d), 3), poste=fdono[i], ativo=o["ativo"], malha=mp.get(o["malha"][1], o["malha"][1]).split("/")[-1][:90]))
json.dump(dict(linhas=linhas, postes_movidos={k: round(v, 2) for k, v in mov.items() if v > 0.05}, postes_faltando=faltam_postes, semmalha=semmalha, transf=[float(sx), c.tolist()]), open(sys.argv[2] if len(sys.argv) > 2 else "censo_re.json", "w"), indent=0)
d = np.array([l["desvio"] for l in linhas])
print("postes RE nos setores:", len(P_now), "| faltando:", len(faltam_postes), "| movidos >5cm:", sum(v > 0.05 for v in mov.values()), "| transf", sx, c.round(2))
print("pontas de cabo:", len(d), "| sem malha:", semmalha, "| desvio p50/p95/max", np.percentile(d, [50, 95]).round(3), d.max().round(2))
for lim in (0.05, 0.3, 1.0, 3.0): print(f"  > {lim} m: {(d > lim).sum()}  (cabos distintos {len(set(l['raiz'] for l in linhas if l['desvio'] > lim))})")

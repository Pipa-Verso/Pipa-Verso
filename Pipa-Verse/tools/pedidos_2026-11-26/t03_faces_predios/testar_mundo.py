# Teste de BURACO e de SOBREPOSIÇÃO lendo as malhas da CÓPIA gerada por aplicar.py --copia PASTA.
# (1) Mundo: todos os objetos que tinham par sobreposto (res_mundo.json), por componente conexa (objetos que se tocam):
#     buraco = área das faces voltadas para cima de ANTES que não fica coberta pela união das faces de DEPOIS no mesmo plano;
#     sobra  = sobreposição entre faces de DEPOIS (pares coplanares, detecção >= 1 cm²), separada em escopo (>= 2,39 m da base) e fora.
# (2) Arquivo: o mesmo para cada .glb editado (todas as peças desenhadas juntas).
# Uso: python testar_mundo.py PASTA
import sys, os, json, numpy as np
from collections import defaultdict
from shapely.geometry import Polygon
from shapely.ops import unary_union
import mundo, malha_asset, glb, duplicadas, corte
PASTA = sys.argv[1]
ASSETS0 = mundo.ASSETS; ASSETS1 = os.path.join(PASTA, "Assets")
r = json.load(open("res_mundo.json", encoding="utf-8")); info = r["info"]
it_by = {i["go"]: i for i in mundo.montar()[0]}
ALTURA = 2.39
def caminho(raiz, rel):
    p = os.path.join(raiz, rel)
    return p if os.path.exists(p) else os.path.join(ASSETS0, rel)
glbc = {}
def faces(k, raiz):
    i = info[k]; M = it_by[i["go"]]["M"]; det = np.linalg.det(M[:3, :3]); out = []
    if i["arquivo"].endswith(".asset"):
        m = malha_asset.ler(caminho(raiz, i["arquivo"]), i["fid"])
        subs = [m["pos"][t] for t in m["subs"] if len(t)]
    else:
        ch = caminho(raiz, i["arquivo"])
        if ch not in glbc: glbc[ch] = {(p["malha_i"], p["prim"]): p["local"] for p in glb.triangulos(ch)}
        subs = [glbc[ch][(mi, pr)] for mi, pr in i["prims"]]
    for t in subs:
        w = (np.c_[t.reshape(-1, 3), np.ones(t.size // 3)] @ M.T)[:, :3].reshape(-1, 3, 3)
        if det < 0: w = w[:, ::-1]
        out.append(w)
    W = np.concatenate(out) if out else np.zeros((0, 3, 3))
    n = np.cross(W[:, 1] - W[:, 0], W[:, 2] - W[:, 0]); a = np.linalg.norm(n, axis=1)
    return W[(a > 2e-4) & (n[:, 1] > 0.9 * np.maximum(a, 1e-12))], (W[:, :, 1].min() if len(W) else 0.0)

def medir(A, B, base_de, donoA, donoB):
    """A, B: faces antes/depois (N,3,3) com dono; devolve buraco (por dono), sobra no escopo, sobra fora."""
    nB = np.cross(B[:, 1] - B[:, 0], B[:, 2] - B[:, 0]); nB /= np.linalg.norm(nB, axis=1)[:, None]
    loB = B[:, :, [0, 2]].min(1); hiB = B[:, :, [0, 2]].max(1)
    bur = defaultdict(float)
    for f, d in zip(A, donoA):
        n = np.cross(f[1] - f[0], f[2] - f[0]); n /= np.linalg.norm(n)
        lo, hi = f[:, [0, 2]].min(0), f[:, [0, 2]].max(0)
        sel = (loB <= hi + 1e-3).all(1) & (hiB >= lo - 1e-3).all(1) & ((nB @ n) > corte.COS) & (np.abs((B - f[0]) @ n).max(1) < corte.TOL_D)
        u, v = corte.base(n); PF = Polygon(np.stack([f @ u, f @ v], -1))
        if not sel.any(): bur[d] += PF.area; continue
        U = unary_union([Polygon(np.stack([g @ u, g @ v], -1)).buffer(0) for g in B[sel]])
        bur[d] += PF.difference(U).area
    pares, nn, ar = duplicadas.achar(B, donoB, area_min=1e-4)
    se = sf = 0.0; ne = 0
    for i, j, a in pares:
        if B[i][:, 1].mean() >= base_de(donoB[i]) + ALTURA: se += a; ne += 1
        else: sf += a
    return bur, se, sf, ne

# ---- (1) mundo, por componente conexa
pai = {}
def acha(x):
    while pai.setdefault(x, x) != x: x = pai[x]
    return x
parceiros = defaultdict(set)
for p in r["pares"]:
    parceiros[p["a"]].add(p["b"]); parceiros[p["b"]].add(p["a"]); pai[acha(p["a"])] = acha(p["b"])
comps = defaultdict(list)
for k in parceiros: comps[acha(k)].append(k)
BUR = 0.0; SE = SF = 0.0; NE = 0; piores = []
for c in comps.values():
    antes = {k: faces(k, ASSETS0) for k in c}; malha_asset._txt.clear(); malha_asset._indice.clear()
    depois = {k: faces(k, ASSETS1) for k in c}; malha_asset._txt.clear(); malha_asset._indice.clear()
    bas = {k: min(antes[j][1] for j in ({k} | parceiros[k])) for k in c}
    A = np.concatenate([antes[k][0] for k in c]); dA = np.concatenate([np.full(len(antes[k][0]), k) for k in c])
    B = np.concatenate([depois[k][0] for k in c]); dB = np.concatenate([np.full(len(depois[k][0]), k) for k in c])
    # buraco só precisa olhar faces que mudaram: compara por objeto (as que não mudaram estão em B também)
    mud = [k for k in c if len(antes[k][0]) != len(depois[k][0]) or not np.allclose(antes[k][0], depois[k][0])]
    selA = np.isin(dA, mud)
    bur, se, sf, ne = medir(A[selA], B, lambda k: bas[k], dA[selA], dB)
    for k, b in bur.items():
        BUR += b
        if b > 1e-4: piores.append((round(b, 5), info[k]["caminho"]))
    SE += se; SF += sf; NE += ne
print(f"MUNDO: {len(comps)} grupos de objetos com sobreposição")
print(f"  BURACO (área de antes descoberta depois): {BUR:.6f} m2")
for b in sorted(piores, reverse=True)[:15]: print("    ", b)
print(f"  SOBREPOSIÇÃO restante no escopo (>= {ALTURA} m da base): {SE:.6f} m2 em {NE} pares")
print(f"  sobreposição restante abaixo de {ALTURA} m (não é laje/telhado; fora do pedido): {SF:.4f} m2")

# ---- (2) .glb editados, no espaço do arquivo
pg = json.load(open("plano_glb.json", encoding="utf-8"))["plano"]
REND = json.load(open("glb_renderizados.json", encoding="utf-8"))
for rel in pg:
    def todas(path):
        F = []; D = []
        for pi, p in enumerate(glb.triangulos(path)):
            if f"{p['malha_i']},{p['prim']}" not in REND.get(rel, []): continue
            M = p["M"]; P = (np.c_[p["pos"], np.ones(len(p["pos"]))] @ M.T)[:, :3]
            idx = p["idx"] if np.linalg.det(M[:3, :3]) > 0 else p["idx"][:, ::-1]
            w = P[idx]; n = np.cross(w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]); a = np.linalg.norm(n, axis=1)
            w = w[(a > 1e-8) & (n[:, 1] > 0.9 * np.maximum(a, 1e-12))]
            F.append(w); D.append(np.full(len(w), pi))
        return np.concatenate(F), np.concatenate(D)
    A, dA = todas(os.path.join(ASSETS0, rel)); B, dB = todas(os.path.join(ASSETS1, rel))
    base = A[:, :, 1].min()
    bur, se, sf, ne = medir(A, B, lambda k: base, dA, dB)
    print(f"GLB {os.path.basename(rel)}: buraco {sum(bur.values()):.6f}; sobra no escopo {se:.6f} m2 ({ne} pares); abaixo de {ALTURA} m {sf:.4f} m2")

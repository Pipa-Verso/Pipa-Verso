# Mapeamento de bugs graficos do mapa exportado (tools/mapa_blender/mapa.bin+json, coordenadas Unity x,y(cima),z). 03/10/2026.
# Roda com o python do Blender (tem numpy): "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" tools/analise_bugs_mapa.py
# Detecta: (A) faces coplanares sobrepostas entre objetos/materiais (z-fighting); (D) morro/grama acima do asfalto/calcada;
# (E) janelas/portas/vidros virados para o bloco de outro predio; (F) vasos/postes/caixas flutuando ou enterrados; (B) postes/vasos dentro de bloco.
import json, struct, os, math, collections, time
import numpy as np

T0 = time.time()
RAIZ = r"D:\Pipa Verse\Pipa-Verse"; PASTA = os.path.join(RAIZ, "tools", "mapa_blender")
S = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\1209818a-bfbb-45d1-b649-fc9ab537aba9\scratchpad"
E = json.load(open(os.path.join(PASTA, "mapa.json"), encoding="utf-8")); fh = open(os.path.join(PASTA, "mapa.bin"), "rb")
U = json.load(open(os.path.join(S, "unity_dump.json"), encoding="utf-8"))
OBJS = [o for o in E["objetos"] if o["modo"] == "mesh"]; BYN = {o["n"]: o for o in E["objetos"]}
cache = {}


def ler(me):
    if me in cache: return cache[me]
    info = E["malhas"][me]; fh.seek(info["pos"]); nv, nt, nmat, uv = struct.unpack("<iiii", fh.read(16))
    V = np.frombuffer(fh.read(nv * 32), np.float32).reshape(-1, 8)[:, :3].copy(); T = np.frombuffer(fh.read(nt * 12), np.int32).reshape(-1, 3)
    cont = np.frombuffer(fh.read(nmat * 4), np.int32); mi = np.repeat(np.arange(nmat), cont)
    cache[me] = (V, T, mi, info["mats"]); return cache[me]


def mundo(o, V):
    M = np.array(o["mw"], np.float64); return V @ M[:3, :3].T + M[:3, 3]


def casa_de(o):
    p = o["p"]
    while p and not p.startswith("Casa_G"): p = BYN[p]["p"] if p in BYN else None
    return p


# ---------- blocos (cuboides) : das casas via blocos_json; demais do dump do Unity
blocos = {}
for o in E["objetos"]:
    bj = o["props"].get("blocos_json")
    if bj:
        for b in json.loads(bj): blocos[b["n"]] = dict(b, casa=o["n"])
for c in U["colisao"]:
    if c["t"] == "box" and c["n"] not in blocos and c["n"] != "Cuboid_0" and c["ativo"]:
        blocos[c["n"]] = dict(n=c["n"], x=c["x"], y=c["y"], z=c["z"], sx=c["sx"], sy=c["sy"], sz=c["sz"], yaw=c["yaw"], casa=None)
for o in E["objetos"]:
    bl = o["props"].get("blocos")
    if bl and not o["props"].get("blocos_json"):
        for n in bl.split(","):
            if n in blocos: blocos[n]["casa"] = o["n"]
BL = list(blocos.values()); BX = np.array([[b["x"], b["y"], b["z"], b["sx"], b["sy"], b["sz"], math.radians(b["yaw"])] for b in BL])


def dentro(p, margem=0.0, dy=0.0):
    """indices dos blocos que contem o ponto (x,y,z)"""
    dx = p[0] - BX[:, 0]; dz = p[2] - BX[:, 2]; a = BX[:, 6]
    lx = dx * np.cos(a) - dz * np.sin(a); lz = dx * np.sin(a) + dz * np.cos(a)
    ok = (np.abs(lx) <= BX[:, 3] / 2 + margem) & (np.abs(lz) <= BX[:, 5] / 2 + margem) & (p[1] >= BX[:, 1] - BX[:, 4] / 2 - dy) & (p[1] <= BX[:, 1] + BX[:, 4] / 2 + dy)
    return np.nonzero(ok)[0]


def topos_em(x, z):
    dx = x - BX[:, 0]; dz = z - BX[:, 2]; a = BX[:, 6]
    lx = dx * np.cos(a) - dz * np.sin(a); lz = dx * np.sin(a) + dz * np.cos(a)
    ok = (np.abs(lx) <= BX[:, 3] / 2) & (np.abs(lz) <= BX[:, 5] / 2)
    return BX[ok, 1] + BX[ok, 4] / 2


# ---------- morro: grade de altura 0,5 m
morro = {}
for n in ("Morro_miolo", "Morro_anel"):
    o = BYN[n]; V, T, mi, mats = ler(o["me"]); W = mundo(o, V)
    kx = np.round(W[:, 0] * 2).astype(int); kz = np.round(W[:, 2] * 2).astype(int)
    for a, b, y in zip(kx, kz, W[:, 1]):
        k = (a, b)
        if y > morro.get(k, -1e9): morro[k] = float(y)


def altura_morro(x, z):
    best = None
    for dx in (0, 1, -1):
        for dz in (0, 1, -1):
            y = morro.get((int(round(x * 2)) + dx, int(round(z * 2)) + dz))
            if y is not None and (best is None or y > best): best = y
    return best if best is not None else -1e9


rel = {"coplanar": [], "grama_asfalto": [], "aberturas_vizinho": [], "flutuando": [], "enterrado": [], "dentro_bloco": []}
# ---------- (D) morro acima do chao da rua
flag = collections.defaultdict(lambda: [0, 0.0, 0.0, 0.0])
for o in OBJS:
    if o["col"] != "Mapa_ChaoIrregular" and not o["n"].startswith(("obj15", "obj18")): continue
    V, T, mi, mats = ler(o["me"]); W = mundo(o, V)
    for p in W[::1]:
        m = altura_morro(p[0], p[2])
        if m > p[1] + 0.02:
            k = (int(p[0] // 4), int(p[2] // 4)); f = flag[k]; f[0] += 1; f[1] += p[0]; f[2] += p[2]; f[3] = max(f[3], m - p[1])
for k, f in flag.items():
    if f[0] >= 2: rel["grama_asfalto"].append({"x": round(f[1] / f[0], 1), "z": round(f[2] / f[0], 1), "vertices": f[0], "altura_max": round(f[3], 2)})
rel["grama_asfalto"].sort(key=lambda r: -r["altura_max"])
print("D grama/morro acima da rua: celulas", len(rel["grama_asfalto"]), f"({time.time()-T0:.0f}s)")

# ---------- (E) aberturas viradas para outro bloco
for o in OBJS:
    me = o["me"]
    if not me.startswith("AbGLB_"): continue
    c = [(o["bmin"][i] + o["bmax"][i]) / 2 for i in range(3)]; tam = [o["bmax"][i] - o["bmin"][i] for i in range(3)]
    eixo = 0 if tam[0] < tam[2] else 2; casa = casa_de(o); c[1] = o["bmin"][1] + 0.5
    prob = []
    for s in (-1, 1):
        p = list(c); p[eixo] += s * 0.45
        ids = [i for i in dentro(p) if BL[i]["casa"] != casa]
        if ids: prob.append((s, BL[ids[0]]["casa"] or BL[ids[0]]["n"]))
    if len(prob) == 2 or (prob and not [i for i in dentro([c[0] - (0.45 if eixo == 0 else 0) * prob[0][0], c[1], c[2] - (0.45 if eixo == 2 else 0) * prob[0][0]]) if BL[i]["casa"] == casa]):
        rel["aberturas_vizinho"].append({"obj": o["n"], "casa": casa, "x": round(c[0], 1), "y": round(c[1], 1), "z": round(c[2], 1), "bate_em": [p[1] for p in prob]})
print("E aberturas viradas para bloco de outro predio:", len(rel["aberturas_vizinho"]), f"({time.time()-T0:.0f}s)")

# ---------- (F)(B) vasos, postes, caixas
def base_e_centro(ns):
    bm = [BYN[n]["bmin"] for n in ns]; bx = [BYN[n]["bmax"] for n in ns]
    return min(b[1] for b in bm), ((min(b[0] for b in bm) + max(b[0] for b in bx)) / 2, (min(b[2] for b in bm) + max(b[2] for b in bx)) / 2), max(b[1] for b in bx)


filhos = collections.defaultdict(list)
for o in OBJS: filhos[o["p"]].append(o["n"])
for o in E["objetos"]:
    tipo = None
    if o["n"].startswith("Vaso_") and o["modo"] == "empty" and filhos[o["n"]]: tipo = "vaso"; ns = filhos[o["n"]]
    elif o["modo"] == "mesh" and o["me"].startswith("PosteGLB"): tipo = "poste"; ns = [o["n"]]
    elif o["modo"] == "mesh" and o["me"].startswith("CaixaGLB"): tipo = "caixa"; ns = [o["n"]]
    if not tipo: continue
    base, (cx, cz), topo = base_e_centro(ns); casa = casa_de(o)
    cand = [altura_morro(cx, cz)] + [float(t) for t in topos_em(cx, cz) if t <= base + 0.35]
    chao = max(cand)
    if base - chao > 0.12: rel["flutuando"].append({"obj": o["n"], "tipo": tipo, "casa": casa, "x": round(cx, 1), "y": round(base, 2), "z": round(cz, 1), "folga": round(base - chao, 2)})
    if chao - base > 0.25 and tipo != "poste": rel["enterrado"].append({"obj": o["n"], "tipo": tipo, "casa": casa, "x": round(cx, 1), "y": round(base, 2), "z": round(cz, 1), "profundidade": round(chao - base, 2)})
    if tipo in ("vaso", "poste"):
        pm = [cx, base + 0.4, cz]; ids = [i for i in dentro(pm) if BL[i]["y"] + BL[i]["sy"] / 2 > base + 0.45]
        if ids: rel["dentro_bloco"].append({"obj": o["n"], "tipo": tipo, "x": round(cx, 1), "y": round(base, 2), "z": round(cz, 1), "bloco": BL[ids[0]]["n"], "casa_bloco": BL[ids[0]]["casa"]})
print("F flutuando:", len(rel["flutuando"]), "enterrados:", len(rel["enterrado"]), "B dentro de bloco:", len(rel["dentro_bloco"]), f"({time.time()-T0:.0f}s)")

# ---------- (A) coplanares sobrepostas
EXCL_ME = ("Mata", "PlantaGLB", "AbGLB", "CaixaGLB", "PosteGLB", "Morro"); EXCL_N = ("Fios_", "Ramal_", "Vaso_")
grupos = collections.defaultdict(list)   # (eixo, coord_cm) -> lista de (obj_idx, mat, u0,v0,u1,v1,u2,v2)
ntri = 0
for oi, o in enumerate(OBJS):
    if o["me"].startswith(EXCL_ME) or o["n"].startswith(EXCL_N): continue
    V, T, mi, mats = ler(o["me"]); W = mundo(o, V).astype(np.float64)
    A = W[T[:, 0]]; B = W[T[:, 1]]; C = W[T[:, 2]]; N = np.cross(B - A, C - A); ar = np.linalg.norm(N, axis=1) / 2
    ok = ar > 1e-5; N = N[ok] / (2 * ar[ok])[:, None]; A = A[ok]; B = B[ok]; C = C[ok]; mi2 = mi[ok]; ntri += ok.sum()
    eixo = np.argmax(np.abs(N), axis=1); al = np.abs(N[np.arange(len(N)), eixo]) > 0.999
    for e in (0, 1, 2):
        sel = np.nonzero(al & (eixo == e))[0]
        if not len(sel): continue
        u, v = [i for i in (0, 1, 2) if i != e]
        coord = np.round(A[sel, e] * 100).astype(int)
        for j, k in zip(sel, coord):
            grupos[(e, int(k))].append((oi, mats[mi2[j]] if mi2[j] < len(mats) else "?", A[j, u], A[j, v], B[j, u], B[j, v], C[j, u], C[j, v]))
print("A triangulos:", ntri, "planos:", len(grupos), f"({time.time()-T0:.0f}s)")


def clip(poly, a, b):
    """recorta poligono convexo pelo semiplano a esquerda da aresta a->b"""
    out = []; n = len(poly)
    def lado(p): return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
    for i in range(n):
        P = poly[i]; Q = poly[(i + 1) % n]; lp = lado(P); lq = lado(Q)
        if lp >= 0: out.append(P)
        if (lp >= 0) != (lq >= 0):
            t = lp / (lp - lq); out.append((P[0] + t * (Q[0] - P[0]), P[1] + t * (Q[1] - P[1])))
    return out


def area_inter(t1, t2):
    def ccw(t):
        a = (t[1][0] - t[0][0]) * (t[2][1] - t[0][1]) - (t[1][1] - t[0][1]) * (t[2][0] - t[0][0]); return list(t) if a > 0 else [t[0], t[2], t[1]]
    poly = ccw(t1); t2 = ccw(t2)
    for i in range(3):
        poly = clip(poly, t2[i], t2[(i + 1) % 3])
        if len(poly) < 3: return 0.0
    return abs(sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))) / 2


pares = collections.defaultdict(lambda: [0.0, None]); ncand = 0
for key, lst in grupos.items():
    if len(lst) < 2: continue
    ids = np.array([x[0] for x in lst]); ms = [x[1] for x in lst]
    if len(set(zip(ids.tolist(), ms))) < 2: continue
    P = np.array([x[2:] for x in lst]); us = P[:, 0::2]; vs = P[:, 1::2]
    u0 = us.min(1); u1 = us.max(1); v0 = vs.min(1); v1 = vs.max(1)
    ordem = np.argsort(u0); u0s = u0[ordem]
    for ii in range(len(lst)):
        i = ordem[ii]
        jj = ii + 1
        while jj < len(lst) and u0s[jj] < u1[i] - 0.005:
            j = ordem[jj]; jj += 1
            if ids[i] == ids[j] and ms[i] == ms[j]: continue
            if v0[j] >= v1[i] - 0.005 or v1[j] <= v0[i] + 0.005: continue
            ncand += 1
            t1 = [(us[i, k], vs[i, k]) for k in range(3)]; t2 = [(us[j, k], vs[j, k]) for k in range(3)]
            a = area_inter(t1, t2)
            if a > 1e-4:
                pk = tuple(sorted([(OBJS[ids[i]]["n"], ms[i]), (OBJS[ids[j]]["n"], ms[j])]))
                pr = pares[pk]; pr[0] += a
                if pr[1] is None:
                    e, c = key; cu = (us[i].mean() + us[j].mean()) / 2; cv = (vs[i].mean() + vs[j].mean()) / 2; p3 = [0, 0, 0]; p3[e] = c / 100.0
                    uv = [k for k in (0, 1, 2) if k != e]; p3[uv[0]] = cu; p3[uv[1]] = cv; pr[1] = [round(x, 2) for x in p3]
for (a, b), (ar, p) in pares.items():
    if ar >= 0.01: rel["coplanar"].append({"a": a[0], "mat_a": a[1], "b": b[0], "mat_b": b[1], "area": round(ar, 3), "ponto": p, "casa_a": casa_de(BYN[a[0]]), "casa_b": casa_de(BYN[b[0]])})
rel["coplanar"].sort(key=lambda r: -r["area"])
print("A candidatos:", ncand, "pares sobrepostos (>= 0,01 m2):", len(rel["coplanar"]), f"({time.time()-T0:.0f}s)")
json.dump(rel, open(os.path.join(S, "bugs.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("RESUMO:", {k: len(v) for k, v in rel.items()})
for k in ("coplanar", "grama_asfalto", "aberturas_vizinho", "flutuando", "enterrado", "dentro_bloco"):
    print("==", k)
    for r in rel[k][:25]: print("  ", r)

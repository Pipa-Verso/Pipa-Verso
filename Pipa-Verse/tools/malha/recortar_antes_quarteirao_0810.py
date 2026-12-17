# Recorte das superfícies antigas sob a malha viária nova (07/10/2026) — passo 2 (Python).
# Entrada: tools/malha/unity/recorte.bin (do recorte_exportar.cs: malhas em coordenadas de mundo do Unity, x/y=altura/z).
# Só objetos "de superfície" (≥ 70 % da área em faces deitadas; nada de árvore/poste/escada): cada triângulo deitado que cai sob a
# rede nova NA MESMA ALTURA (±0,7 m) perde exatamente a parte coberta (shapely: triângulo − faces novas próximas); faces em pé
# (meio-fio velho) sob a rede somem. UV por baricêntrica. Saída: recorte_saida.bin (caminho, nv, nsub, verts, uvs, índices).
import json, os, struct, re, math, numpy as np
import mapbox_earcut as earcut
from shapely.geometry import Polygon
from shapely import STRtree
from shapely.ops import unary_union
PASTA = os.path.dirname(os.path.abspath(__file__)); U = os.path.join(PASTA, "unity")
J = json.load(open(os.path.join(PASTA, "malha.json")))
# faces de topo da rede nova (Blender x, y, z) com altura
novos, zs = [], []
for nome, m in J.items():
    if nome.startswith("_") or nome in ("Predios_novos", "Quadras_novas_lotes", "Parques_novos", "Parques_trilhas") or not m["t"]: continue
    if nome.startswith("Sinalizacao"): continue
    V = np.array(m["v"]); T = np.array(m["t"]); P = V[T]
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); topo = np.abs(n[:, 2]) > 0.5 * (np.linalg.norm(n, axis=1) + 1e-12)
    for tri in P[topo]:
        pol = Polygon(tri[:, :2])
        if pol.area > 1e-4: novos.append(pol.buffer(0.02, join_style="mitre")); zs.append(tri[:, 2].mean())
zs = np.array(zs); TREE = STRtree(novos)
print("faces novas:", len(novos))
# raster (rejeição rápida)
with open(os.path.join(U, "rede_raster.bin"), "rb") as f:
    X0, Z0, PASSO, NX, NZ = struct.unpack("<fffii", f.read(20)); tipo = np.frombuffer(f.read(NX * NZ), np.uint8).reshape(NZ, NX)
    alt = np.frombuffer(f.read(NX * NZ * 4), np.float32).reshape(NZ, NX)
NAO = re.compile(r"arvore|palmeira|poste|escada|corrim|banco|guarda|grade|cerca|arbusto|planta|vaso|lixeira|placa|toldo|barraca|mesa|luminar|estatua|parede|muro|janela|porta", re.I)
SIM = re.compile(r"asfalt|^rua|_rua|calcad|calçad|faixa|sinaliz|piso|ch[aã]o|patamar|base|canteiro|tracej|linhas|passeio|meio.?fio|guia|bueiro|ligacao|quadra|laje_principal|praca_faixas|mobiliario", re.I)
def le(f):
    out = []
    while True:
        b = f.read(1)
        if not b: break
        n = b[0]; shift = 7; L = n & 0x7F
        while n & 0x80: n = f.read(1)[0]; L |= (n & 0x7F) << shift; shift += 7
        cam = f.read(L).decode("utf-8"); nv, ns = struct.unpack("<ii", f.read(8))
        V = np.frombuffer(f.read(nv * 12), np.float32).reshape(nv, 3).astype(np.float64); UV = np.frombuffer(f.read(nv * 8), np.float32).reshape(nv, 2).astype(np.float64)
        subs = []
        for _ in range(ns): k, = struct.unpack("<i", f.read(4)); subs.append(np.frombuffer(f.read(k * 4), np.int32).reshape(-1, 3))
        out.append((cam, V, UV, subs))
    return out
objs = le(open(os.path.join(U, "recorte.bin"), "rb")); print("objetos lidos:", len(objs))
def cel(x, z):
    i = ((x - X0) / PASSO).astype(int); j = ((z - Z0) / PASSO).astype(int); ok = (i >= 0) & (j >= 0) & (i < NX) & (j < NZ)
    i = np.clip(i, 0, NX - 1); j = np.clip(j, 0, NZ - 1); return np.where(ok, tipo[j, i], 0), np.where(ok, alt[j, i], -999)
saida = open(os.path.join(U, "recorte_saida.bin"), "wb"); n_mud = n_pul = 0; area_tirada = 0.0
for cam, V, UV, subs in objs:
    nome = cam.split("/")[-1]
    todos = np.vstack(subs) if subs else np.zeros((0, 3), int)
    P = V[todos]; nrm = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); ar = np.linalg.norm(nrm, axis=1) / 2
    deit = np.abs(nrm[:, 1]) > 0.5 * (np.linalg.norm(nrm, axis=1) + 1e-12)
    # só superfícies de chão/rua pelo NOME (07/10: corpo de prédio passava no teste de área e perdia o piso)
    if not SIM.search(nome) or NAO.search(nome) or ar.sum() < 1e-6 or ar[deit].sum() / ar.sum() < 0.3: n_pul += 1; continue   # 0,3: calçada da LN tem muita parede de patamar
    NV, NUV, NSUB, mudou = [], [], [], False
    for T in subs:
        idx = []
        P = V[T]; c = P.mean(axis=1)
        t0, a0 = cel(c[:, 0], c[:, 2]); hits = [cel(P[:, k, 0], P[:, k, 2]) for k in range(3)]
        perto = ((t0 > 0) & (np.abs(c[:, 1] - a0) < 0.7)) | np.any([(h[0] > 0) & (np.abs(P[:, k, 1] - h[1]) < 0.7) for k, h in enumerate(hits)], axis=0)
        nr = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); dt = np.abs(nr[:, 1]) > 0.5 * (np.linalg.norm(nr, axis=1) + 1e-12)
        for k in range(len(T)):
            tri = T[k]
            if not perto[k]:
                b = len(NV); NV += [V[tri[0]], V[tri[1]], V[tri[2]]]; NUV += [UV[tri[0]], UV[tri[1]], UV[tri[2]]]; idx += [b, b + 1, b + 2]; continue
            mudou = True
            if not dt[k]: continue                                              # meio-fio/face em pé sob a rede: sai
            p = P[k]; pol = Polygon(p[:, [0, 2]])
            if not pol.is_valid or pol.area < 1e-6: continue
            ids = TREE.query(pol); ids = [i for i in ids if abs(zs[i] - p[:, 1].mean()) < 0.7]
            resto = pol.difference(unary_union([novos[i] for i in ids])) if ids else pol
            area_tirada += pol.area - resto.area
            if resto.is_empty: continue
            # baricêntricas no plano xz do triângulo original
            (x1, z1), (x2, z2), (x3, z3) = p[:, [0, 2]]; den = (z2 - z3) * (x1 - x3) + (x3 - x2) * (z1 - z3)
            for g in (resto.geoms if hasattr(resto, "geoms") else [resto]):
                if g.geom_type != "Polygon" or g.area < 1e-4: continue
                aneis = [np.array(g.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in g.interiors]
                pts = np.vstack(aneis); fins = np.cumsum([len(a) for a in aneis]).astype(np.uint32)
                tt = earcut.triangulate_float64(pts, fins).reshape(-1, 3)
                l1 = ((z2 - z3) * (pts[:, 0] - x3) + (x3 - x2) * (pts[:, 1] - z3)) / den; l2 = ((z3 - z1) * (pts[:, 0] - x3) + (x1 - x3) * (pts[:, 1] - z3)) / den; l3 = 1 - l1 - l2
                Y = l1 * p[0, 1] + l2 * p[1, 1] + l3 * p[2, 1]; uvv = l1[:, None] * UV[tri[0]] + l2[:, None] * UV[tri[1]] + l3[:, None] * UV[tri[2]]
                b = len(NV); NV += [np.array([pts[i, 0], Y[i], pts[i, 1]]) for i in range(len(pts))]; NUV += list(uvv)
                # mesma orientação do original (normal para cima se o original era para cima)
                up = nr[k, 1] > 0
                for a_, b_, c_ in tt:
                    q = np.cross(np.array([pts[b_, 0] - pts[a_, 0], 0, pts[b_, 1] - pts[a_, 1]]), np.array([pts[c_, 0] - pts[a_, 0], 0, pts[c_, 1] - pts[a_, 1]]))
                    if (q[1] > 0) == up: idx += [b + a_, b + b_, b + c_]
                    else: idx += [b + a_, b + c_, b + b_]
        NSUB.append(idx)
    if not mudou: continue
    n_mud += 1
    cb = cam.encode("utf-8"); saida.write(struct.pack("<i", len(cb))); saida.write(cb); saida.write(struct.pack("<ii", len(NV), len(NSUB)))
    saida.write(np.array(NV, np.float32).reshape(-1, 3).tobytes() if NV else b""); saida.write(np.array(NUV, np.float32).reshape(-1, 2).tobytes() if NUV else b"")
    for idx in NSUB: saida.write(struct.pack("<i", len(idx))); saida.write(np.array(idx, np.int32).tobytes())
saida.close()
print(f"recortados: {n_mud} objetos | pulados (não-superfície): {n_pul} | área tirada {area_tirada:.0f} m²")

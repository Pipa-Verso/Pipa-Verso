# Item 5 (06/12/2026) — tampa os buracos-degrau das calçadas da Arena e tira as paredinhas viradas para dentro deles.
# Lê a malha do Assets (só leitura), grava a corrigida em d_calcada/Assets/... e o original em d_calcada/antes/...
# Não cria vértice: cada buraco é triangulado (earcut) com os vértices de TOPO que já existem na borda dele (mesma posição,
# normal, tangente e UV) → sem fresta, sem degrau, textura contínua. Paredes cujo topo está na borda do buraco saem.
# O contorno externo (tamanho da calçada) não muda. A malha é a mesma do MeshCollider (mesmo guid), então a colisão vem junto.
import os, sys, shutil, json, pickle, numpy as np
import mapbox_earcut as earcut
from shapely.geometry import Polygon, Point, LineString
from shapely.ops import unary_union
from shapely import STRtree
AQUI = os.path.dirname(os.path.abspath(__file__)); PASTA = os.path.dirname(AQUI)
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler, regravar_indices
from analisar import tris_sub
UNITY = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/"
OFF = np.array([371.0, 0.0, 49.0])           # pai Bairro_Arena (sem rotação/escala; conferido em a1_ler.py)
ALVOS = ["Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Calcada_externa_T1.asset",
         "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Arena_Calcada_interna_001.asset"]
AREA_MAX = 5.0          # buraco maior que isso não é degrau (é vão de projeto: praça, canteiro) — não mexe
TOL = 2e-3              # m: vértice na borda do buraco
viz = pickle.load(open(os.path.join(AQUI, "vizinhos_arena.pkl"), "rb"))
def classes(W, T):
    p = W[T]; n = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]); L = np.linalg.norm(n, axis=1) + 1e-15; ny = n[:, 1] / L
    return ny > 0.9, np.abs(ny) < 0.2
# Centro (c1_centro.py → centro_buracos.json): só os buracos com veredito "corrigir" (abertos sobre o asfalto, com parede)
CENTRO = json.load(open(os.path.join(PASTA, "centro_buracos.json"), encoding="utf-8"))
SO_ESTES = {}
for q, d in CENTRO.items():
    alvo = [b["c"] for b in d["buracos"] if b["veredito"].endswith("corrigir")]
    if alvo:
        ra = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_%s.asset" % q
        ALVOS.append(ra); SO_ESTES[ra] = (np.array(d["offset"]), alvo)
rel = {}
for rel_arq in ALVOS:
    arq = UNITY + rel_arq; m = ler(arq); OFF_ = SO_ESTES.get(rel_arq, (OFF, None))[0]; W = m["pos"].astype(np.float64) + OFF_
    nome = os.path.basename(arq)
    outros = [Polygon(t[:, [0, 2]]).buffer(0) for k, p in viz.items() if nome[:-6].split("Bairro_Arena_")[-1].replace("_001", ".001") not in k
              and "Calcada_externa.001" not in k or False for t in p if t[:, 1].max() >= 0.10]
    # (outros pisos na altura de calçada; a própria malha fica fora)
    outros = [Polygon(t[:, [0, 2]]).buffer(0) for k, p in viz.items() if not (("Calcada_externa.001" in k and "externa" in nome) or ("Calcada_interna.001" in k and "interna" in nome)) for t in p if t[:, 1].max() >= 0.10]
    arv = STRtree(outros)
    subs = [tris_sub(m, k) for k in range(len(m["subs"]))]
    novos_subs, info = [], dict(buracos=0, tampados=0, area_tampada=0.0, ignorados=[], paredes_tiradas=0, tri_novos=0)
    for k, T in enumerate(subs):
        top, wal = classes(W, T)
        F = unary_union([Polygon(W[t][:, [0, 2]]) for t in T[top]]).buffer(0)
        info["area_topo_antes"] = round(F.area, 3); info["contorno_antes"] = round(sum(Polygon(g.exterior).area for g in getattr(F, "geoms", [F])), 3)
        info["perimetro_externo_antes"] = round(sum(g.exterior.length for g in getattr(F, "geoms", [F])), 3)
        # vértices de topo (para reaproveitar)
        vt = np.unique(T[top].ravel()); arv_v = {}
        chave = lambda x, z: (int(round(x * 1000)), int(round(z * 1000)))
        for v in vt: arv_v.setdefault(chave(W[v, 0], W[v, 2]), []).append(v)
        def vert(x, z):
            for dx in (0, -1, 1):
                for dz in (0, -1, 1):
                    c = chave(x, z); l = arv_v.get((c[0] + dx, c[1] + dz))
                    if l: return max(l, key=lambda v: W[v, 1])
            return None
        novos_t = []; aneis = []
        for g in getattr(F, "geoms", [F]):
            for h in g.interiors:
                hp = Polygon(h); info["buracos"] += 1
                if rel_arq in SO_ESTES and not any(abs(hp.centroid.x - c[0]) < 0.02 and abs(hp.centroid.y - c[1]) < 0.02 for c in SO_ESTES[rel_arq][1]): continue
                if hp.area > AREA_MAX or hp.area < 1e-9: info["ignorados"].append([round(hp.centroid.x, 2), round(hp.centroid.y, 2), round(hp.area, 3), "grande/zero"]); continue
                cob = sum(outros[j].intersection(hp).area for j in arv.query(hp))
                if cob > 0.5 * hp.area: info["ignorados"].append([round(hp.centroid.x, 2), round(hp.centroid.y, 2), round(hp.area, 3), "outro piso em cima"]); continue
                pts = np.array(h.coords[:-1]); idx = [vert(x, z) for x, z in pts]
                # vértice da borda sem vértice de topo próprio (cruzamento de arestas no meio de um lado reto): se está alinhado
                # com os vizinhos (≤ 1 mm), sai do anel — o contorno do buraco não muda
                if any(i is None for i in idx):
                    keep = []
                    for j in range(len(pts)):
                        if idx[j] is not None: keep.append(j); continue
                        a, b, c = pts[j - 1], pts[j], pts[(j + 1) % len(pts)]
                        d = abs((c[0] - a[0]) * (b[1] - a[1]) - (c[1] - a[1]) * (b[0] - a[0])) / (np.hypot(*(c - a)) + 1e-12)
                        if d > 1e-3: keep = None; break
                    if keep is not None: pts = pts[keep]; idx = [idx[j] for j in keep]
                if any(i is None for i in idx): info["ignorados"].append([round(hp.centroid.x, 2), round(hp.centroid.y, 2), round(hp.area, 3), "sem vértice"]); continue
                tri = earcut.triangulate_float64(pts, np.array([len(pts)], np.uint32)).reshape(-1, 3)
                for t in tri:
                    a, b, c = W[idx[t[0]]], W[idx[t[1]]], W[idx[t[2]]]
                    n = np.cross(b - a, c - a)
                    if np.linalg.norm(n) < 1e-9: continue
                    novos_t.append((idx[t[0]], idx[t[1]], idx[t[2]]) if n[1] > 0 else (idx[t[0]], idx[t[2]], idx[t[1]]))
                aneis.append(LineString(h.coords)); info["tampados"] += 1; info["area_tampada"] += hp.area
        # paredes com o topo na borda de um buraco tampado: saem
        borda = unary_union(aneis) if aneis else None
        fica = np.ones(len(T), bool)
        if borda is not None:
            from shapely import prepared
            bp = prepared.prep(borda.buffer(TOL))
            for i in np.where(wal)[0]:
                p = W[T[i]]
                if all(bp.contains(Point(q[0], q[2])) for q in p): fica[i] = False
        # parede interna que sobrou (topo com calçada dos DOIS lados a 5 cm, depois de tampar): também sai — fica escondida
        # debaixo do piso ou aparece como risco; a borda real (calçada de um lado só) fica
        from shapely import prepared as _pp
        Fn = _pp.prep(unary_union([F] + [Polygon(a) for a in aneis]).buffer(0))
        for i in np.where(wal & fica)[0]:
            q = W[T[i]]; alto = q[q[:, 1] > q[:, 1].min() + 0.03]
            if len(alto) < 2: continue
            a2, b2 = alto[0][[0, 2]], alto[1][[0, 2]]; d = b2 - a2; Ld = np.hypot(*d)
            if Ld < 1e-4: continue
            mid = (a2 + b2) / 2; nr = np.array([d[1], -d[0]]) / Ld
            if Fn.contains(Point(*(mid + 0.05 * nr))) and Fn.contains(Point(*(mid - 0.05 * nr))): fica[i] = False
        info["paredes_tiradas"] += int((~fica).sum()); info["tri_novos"] += len(novos_t)
        Tn = np.vstack([T[fica]] + ([np.array(novos_t)] if novos_t else []))
        novos_subs.append((Tn - m["subs"][k]["baseVertex"]).reshape(-1))
    txt = regravar_indices(m, novos_subs)
    info["area_tampada"] = round(info["area_tampada"], 3)
    dst = os.path.join(PASTA, rel_arq); os.makedirs(os.path.dirname(dst), exist_ok=True)
    bk = os.path.join(PASTA, "antes", rel_arq); os.makedirs(os.path.dirname(bk), exist_ok=True)
    if not os.path.exists(bk): shutil.copy2(arq, bk)
    open(dst, "w", encoding="utf-8", newline="\n").write(txt)
    rel[rel_arq] = info; print(nome, {k: v for k, v in info.items() if k != "ignorados"}, "ignorados:", len(info["ignorados"]))
json.dump(rel, open(os.path.join(PASTA, "corrigir_relatorio.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

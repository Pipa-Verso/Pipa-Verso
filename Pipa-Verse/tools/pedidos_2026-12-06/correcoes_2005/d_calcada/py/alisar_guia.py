# Item 5 (06/12/2026, decisão do coordenador): alisa a GUIA SERRILHADA (borda em escada de 0,25 m contra o asfalto) da quadra_8 do
# Centro e da Calcadas_Parque_beirarua. Lê do Assets só para leitura; grava em d_calcada/Assets/... (original em d_calcada/antes/).
# Método (local, sem refazer a peça):
#  1. contorno externo do topo; "escada" = sequência de >= 4 arestas axiais alternadas (x/z) de comprimento múltiplo de 0,25 m;
#  2. só alisa a escada cujo lado de fora (5 cm) NÃO tem piso na mesma altura (±2 cm): é guia contra o asfalto. Escada encostada em
#     calçada vizinha na mesma altura fica (mexer abriria fresta ou camada dupla);
#  3. troca os vértices da escada pela reta de mínimos quadrados (total) que passa por eles: a borda nova fica DENTRO da faixa da
#     escada antiga (entre os cantos de dentro e de fora), distância máx. ~0,125 m, área quase igual (o que entra = o que sai);
#  4. refaz só os triângulos de topo que encostam na escada (earcut da região), altura = a do topo antigo no ponto; tira as paredes
#     da escada e põe parede nova (até o fundo antigo) na borda reta, virada para fora; nada muda no resto da malha.
import os, sys, re, json, shutil, pickle, numpy as np
import mapbox_earcut as earcut
from shapely.geometry import Polygon, Point, LineString, box, MultiPolygon
from shapely.geometry.polygon import orient
from shapely.ops import unary_union
from shapely import STRtree, prepared
AQUI = os.path.dirname(os.path.abspath(__file__)); PASTA = os.path.dirname(AQUI)
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from mundo import GO, TR, MF, mundo, caminho
UNITY = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/"
src = open(os.path.join(PASTA, "antes", "gerador", "gerar_b.py"), encoding="utf-8").read()
exec(src[src.index("def escrever("):src.index("def uv_por_metro(")])          # mesmo gravador de malha do i07b
mapa = pickle.load(open(os.path.join(I07, "guids.pkl"), "rb")); go_tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
ALVOS = [("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Centro_Calcada_quadra_8.asset", "436309947", None),
         ("Assets/PipaVerse/Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_beirarua.asset", "776982400", "689085105")]   # beirarua: pai Bairro_Parque
def ler_doc(arq, fid):
    txt = open(arq, encoding="utf-8").read(); partes = re.split(r"(\n--- !u!43 &-?\d+\n)", txt)
    if len(partes) == 1: return ler(arq)
    for i in range(1, len(partes), 2):
        if partes[i].strip().endswith("&" + fid):
            tmp = os.path.join(AQUI, "_tmp3.asset"); open(tmp, "w", encoding="utf-8", newline="\n").write("%YAML 1.1" + partes[i] + partes[i + 1])
            m = ler(tmp); os.remove(tmp); return m
def pisos_perto(bx, eu_go):
    pis = []
    for g, (fid, gu) in MF.items():
        if g not in go_tr or g == eu_go or GO.get(g, {}).get("ativo") == "0": continue
        a2 = mapa.get(gu)
        if not a2 or not a2.endswith(".asset") or not os.path.exists(a2) or os.path.getsize(a2) > 80e6: continue
        Pg, Rg, Sg = mundo(go_tr[g])
        if tuple(np.round(Rg, 5)) != (0, 0, 0, 1): continue
        try:
            with open(a2, "rb") as f: f.seek(max(0, os.path.getsize(a2) - 4000)); tail = f.read().decode("utf-8", "ignore")
            mm = re.search(r"m_LocalAABB:\n    m_Center: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}\n    m_Extent: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", tail)
            if mm:
                c = np.array([float(v) for v in mm.groups()[:3]]) * np.array(Sg) + np.array(Pg); e = np.array([float(v) for v in mm.groups()[3:]]) * np.abs(np.array(Sg))
                if not box(c[0]-e[0], c[2]-e[2], c[0]+e[0], c[2]+e[2]).intersects(bx) or c[1]-e[1] > 0.6: continue
            mg = ler_doc(a2, fid)
        except Exception: continue
        if mg is None or mg["nv"] == 0: continue
        Wg = mg["pos"].astype(np.float64) * np.array(Sg) + np.array(Pg); nomeg = caminho(go_tr[g])
        for k in range(len(mg["subs"])):
            Tg = tris_sub(mg, k)
            if not len(Tg): continue
            q = Wg[Tg]; nn = np.cross(q[:,1]-q[:,0], q[:,2]-q[:,0]); LL = np.linalg.norm(nn,axis=1)+1e-15
            q = q[(abs(nn[:,1]/LL) > 0.9) & (q[:,:,1].max(1) < 0.6)]
            for t in q:
                pp = Polygon(t[:,[0,2]]).buffer(0)
                if pp.intersects(bx): pis.append((pp, float(t[:,1].max()), nomeg))
    return pis
def canais(m):
    ch = [tuple(int(v) for v in c) for c in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", m["txt"])]
    f = np.frombuffer(m["raw"].tobytes(), np.float32).reshape(m["nv"], m["stride"] // 4).astype(np.float64)
    get = lambda i: f[:, ch[i][1] // 4: ch[i][1] // 4 + ch[i][3]] if ch[i][3] else None
    return get(1), get(2), get(4)
rel = {}
for rel_arq, go, pai_tr in ALVOS:
    arq = UNITY + rel_arq; m = ler(arq); nome = os.path.basename(arq)[:-6]
    P = np.array(mundo(pai_tr)[0]) if pai_tr else np.array(mundo(go_tr[go])[0])
    W = m["pos"].astype(np.float64) + P
    N0, TG0, UV0 = canais(m)
    subs = [tris_sub(m, k) for k in range(len(m["subs"]))]
    allT = np.vstack([s for s in subs if len(s)]); sub_of = np.concatenate([np.full(len(s), k) for k, s in enumerate(subs)])
    p = W[allT]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15; ny = n[:,1]/L
    top, wal = ny > 0.9, np.abs(ny) < 0.2
    sub_topo = int(np.bincount(sub_of[top]).argmax()); sub_par = int(np.bincount(sub_of[wal]).argmax()) if wal.any() else sub_topo
    y_fundo = float(p[wal][:, :, 1].min()) if wal.any() else -0.08
    F = unary_union([Polygon(q[:,[0,2]]) for q in p[top]]).buffer(0)
    G = [g for g in getattr(F, "geoms", [F]) if g.geom_type == "Polygon"]
    ytop = float(np.median(p[top][:,:,1]))
    pis = pisos_perto(box(*F.buffer(1).bounds), GO and [k for k in MF if go_tr.get(k) and k == go] and go)
    arv = STRtree([x[0] for x in pis])
    # UV do topo: mapa linear do mundo (mínimos quadrados nos vértices de topo antigos)
    vt = np.unique(allT[top].ravel()); Muv, *_ = np.linalg.lstsq(np.c_[W[vt][:, [0, 2]], np.ones(len(vt))], UV0[vt], rcond=None)
    uv_res = float(np.abs(np.c_[W[vt][:, [0, 2]], np.ones(len(vt))] @ Muv - UV0[vt]).max())
    def alt(x, z):   # altura do topo antigo no ponto (face mais alta); fora: vértice de topo mais perto
        best = None
        for i in np.where(top)[0][[j for j in range(0)]] if False else []: pass
        for j in arv_top.query(Point(x, z)):
            a, b, c = ptop[j]; v0 = b - a; v1 = c - a; d = v0[0]*v1[2] - v0[2]*v1[0]
            if abs(d) < 1e-14: continue
            u = ((x-a[0])*v1[2] - (z-a[2])*v1[0]) / d; v = (v0[0]*(z-a[2]) - v0[2]*(x-a[0])) / d
            if u >= -1e-6 and v >= -1e-6 and u + v <= 1 + 1e-6:
                y = a[1] + u*v0[1] + v*v1[1]; best = y if best is None or y > best else best
        if best is not None: return best
        d2 = (W[vt, 0]-x)**2 + (W[vt, 2]-z)**2; return float(W[vt[np.argmin(d2)], 1])
    ptop = p[top]; arv_top = STRtree([Polygon(q[:,[0,2]]) for q in ptop])
    novo_aneis = []; runs_info = []; n_esc_antes = 0
    for g in G:
        g = orient(Polygon(g.exterior, g.interiors).simplify(0), 1.0); c = np.array(g.exterior.coords[:-1]); nV = len(c)   # sem vértice colinear
        d = np.roll(c, -1, axis=0) - c; Ls = np.linalg.norm(d, axis=1)
        axis = np.where(abs(d[:,0]) < 1e-4, 1, np.where(abs(d[:,1]) < 1e-4, 0, -1))   # 0 = aresta em x, 1 = em z
        stair = (axis >= 0) & (Ls < 2.6) & np.isclose(np.round(Ls/0.25)*0.25, Ls, atol=2e-3) & (Ls > 0.2)
        n_esc_antes += int(stair.sum())
        # sequências de arestas-escada alternando o eixo (aresta i vai do vértice i ao i+1)
        runs = []; i0 = None
        order = list(range(nV)); start = next((i for i in order if not stair[i]), None)
        if start is None: novo_aneis.append((c, [])); continue
        seq = order[start:] + order[:start]; cur = []
        for i in seq:
            if stair[i] and (not cur or axis[i] != axis[cur[-1]]): cur.append(i)
            elif stair[i]: 
                if len(cur) >= 4: runs.append(cur)
                cur = [i]
            else:
                if len(cur) >= 4: runs.append(cur)
                cur = []
        if len(cur) >= 4: runs.append(cur)
        trocas = {}
        print('  anel', nV, 'vértices; arestas-escada', int(stair.sum()), 'sequências >=4:', len(runs), [len(r) for r in runs][:12])
        for r in runs:
            vidx = [r[0]] + [(i + 1) % nV for i in r]           # vértices da escada (primeiro ao último)
            pts = c[vidx]
            # lado de fora: ponto 5 cm para fora no meio de cada aresta (anel anti-horário: fora = (dz, −dx))
            mesmo = 0
            for i in r:
                mid = (c[i] + c[(i+1) % nV]) / 2; nr = np.array([d[i,1], -d[i,0]]) / Ls[i]; q = Point(*(mid + 0.05*nr))
                hs = [pis[j][1] for j in arv.query(q) if pis[j][0].contains(q)]
                if hs and max(hs) >= ytop - 0.02: mesmo += 1
            if mesmo > len(r) / 2: runs_info.append(dict(c=[round(float(v), 2) for v in pts.mean(0)], arestas=len(r), acao="fica (vizinho na mesma altura)")); continue
            ctr = pts.mean(0); u, s_, vt_ = np.linalg.svd(pts - ctr); dirv = vt_[0]
            proj = lambda q: ctr + np.dot(q - ctr, dirv) * dirv
            trocas[vidx[0]] = proj(pts[0]); trocas[vidx[-1]] = proj(pts[-1])
            for v in vidx[1:-1]: trocas[v] = None
            runs_info.append(dict(c=[round(float(v), 2) for v in ctr], arestas=len(r), acao="alisada", desvio_max_m=round(float(np.abs((pts - ctr) @ np.array([-dirv[1], dirv[0]])).max()), 3)))
        novo = [trocas.get(i, c[i]) if trocas.get(i, 0) is not None else None for i in range(nV)]
        novo_aneis.append((np.array([q for q in novo if q is not None]), [h for h in g.interiors], trocas, c))
    # polígono novo
    Fn = unary_union([Polygon(a[0], a[1]) for a in novo_aneis]).buffer(0)
    mud = F.symmetric_difference(Fn)
    if mud.is_empty: print(nome, "nada a alisar"); continue
    # região a refazer: triângulos de topo antigos que encostam na mudança + o que entra
    toca = [j for j in arv_top.query(mud.buffer(0.01)) if Polygon(ptop[j][:, [0, 2]]).intersects(mud.buffer(0.01))]
    reg = unary_union([Polygon(ptop[j][:, [0, 2]]) for j in toca] + [Fn.difference(F)]).buffer(0).intersection(Fn).buffer(0)
    reg = unary_union([q for q in getattr(reg, "geoms", [reg]) if q.geom_type == "Polygon" and q.area > 1e-6])
    top_idx = np.where(top)[0]; tira = set(top_idx[j] for j in toca)
    # paredes da escada antiga saem (topo sobre a borda antiga que mudou)
    borda_velha = prepared.prep(F.exterior.buffer(0.003) if isinstance(F, Polygon) else unary_union([g.exterior for g in G]).buffer(0.003))
    borda_nova = unary_union([LineString(np.vstack([a[0], a[0][:1]])) for a in novo_aneis]).buffer(0.003); bn = prepared.prep(borda_nova)
    mudp = prepared.prep(mud.buffer(0.02))
    for i in np.where(wal)[0]:
        q = p[i]; alto = q[q[:,1] > q[:,1].min() + 0.03]
        if len(alto) >= 2 and all(borda_velha.contains(Point(v[0], v[2])) for v in q) and mudp.contains(Point(*alto[:, [0, 2]].mean(0))) \
           and not all(bn.contains(Point(v[0], v[2])) for v in q): tira.add(i)
    # vértices novos
    V = list(W); Nn = list(N0); Tn = list(TG0); UVn = list(UV0); novos_topo = []; novas_par = []
    for r_ in getattr(reg, "geoms", [reg]):
        r_ = orient(r_, 1.0); an = [np.array(r_.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in r_.interiors]
        pts = np.vstack(an); fins = np.cumsum([len(x) for x in an]).astype(np.uint32)
        tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3); b0 = len(V)
        for x, z in pts:
            V.append(np.array([x, alt(x, z), z])); Nn.append(np.array([0., 1., 0.])); Tn.append(np.array([1., 0., 0., -1.])); UVn.append(np.array([x, z, 1.]) @ Muv)
        for t in tri:
            a_, b_, c_ = V[b0+t[0]], V[b0+t[1]], V[b0+t[2]]; nn = np.cross(b_ - a_, c_ - a_)
            if np.linalg.norm(nn) < 1e-9: continue
            novos_topo.append((b0+t[0], b0+t[1], b0+t[2]) if nn[1] > 0 else (b0+t[0], b0+t[2], b0+t[1]))
    # paredes novas: cada aresta do contorno novo que não existia no antigo, do topo até o fundo antigo, normal para fora
    velhas = prepared.prep(unary_union([g.exterior for g in G]).buffer(0.003))
    for a in novo_aneis:
        ring = a[0]; R = Polygon(ring)
        if not R.exterior.is_ccw: ring = ring[::-1]
        for i in range(len(ring)):
            p0, p1 = ring[i], ring[(i+1) % len(ring)]; dd = p1 - p0; Ld = np.hypot(*dd)
            if Ld < 1e-3: continue
            mid = (p0 + p1) / 2
            if velhas.contains(Point(*mid)) and velhas.contains(Point(*p0)) and velhas.contains(Point(*p1)): continue
            nr = np.array([dd[1], -dd[0]]) / Ld; y0, y1 = alt(*p0), alt(*p1); b0 = len(V)
            for (x, z), y, u in (((p0[0], p0[1]), y0, 0), ((p1[0], p1[1]), y1, Ld), ((p1[0], p1[1]), y_fundo, Ld), ((p0[0], p0[1]), y_fundo, 0)):
                V.append(np.array([x, y, z])); Nn.append(np.array([nr[0], 0, nr[1]])); Tn.append(np.array([dd[0]/Ld, 0, dd[1]/Ld, -1])); UVn.append(np.array([0.5*u, 0.5*y]))
            a3, b3, c3 = V[b0], V[b0+1], V[b0+2]; nn = np.cross(b3 - a3, c3 - a3)
            novas_par += [(b0, b0+1, b0+2), (b0, b0+2, b0+3)] if nn[0]*nr[0] + nn[2]*nr[1] > 0 else [(b0, b0+2, b0+1), (b0, b0+3, b0+2)]
    out_subs = [[tuple(allT[i]) for i in range(len(allT)) if sub_of[i] == k and i not in tira] for k in range(len(subs))]
    out_subs[sub_topo] += novos_topo; out_subs[sub_par] += novas_par
    V = np.array(V); VL = V - P
    txt = escrever(m["txt"], VL, np.array(Nn), np.array(Tn), np.array(UVn), out_subs)
    dst = os.path.join(PASTA, rel_arq); os.makedirs(os.path.dirname(dst), exist_ok=True)
    bk = os.path.join(PASTA, "antes", rel_arq); os.makedirs(os.path.dirname(bk), exist_ok=True)
    if not os.path.exists(bk): shutil.copy2(arq, bk)
    open(dst, "w", encoding="utf-8", newline="\n").write(txt)
    # medidas
    ad = Fn.difference(F); invade = sum(pis[j][0].intersection(ad).area for j in arv.query(ad) if pis[j][1] >= 0.02)  # piso/faixa acima do asfalto
    dmax = max([F.exterior.hausdorff_distance(Fn.exterior)] if isinstance(F, Polygon) and isinstance(Fn, Polygon) else [0])
    dist = max((max(Point(q).distance(unary_union([g.exterior for g in G])) for q in a[0]) for a in novo_aneis), default=0)
    rel[rel_arq] = dict(offset=P.tolist(), sub_topo=sub_topo, sub_parede=sub_par, uv_residuo=round(uv_res, 6), area_antes=round(F.area, 3), area_depois=round(Fn.area, 3),
        area_var_pct=round(100*(Fn.area-F.area)/F.area, 4), entra_m2=round(ad.area, 3), sai_m2=round(F.difference(Fn).area, 3),
        dist_max_contorno_m=round(float(max(dmax, dist)), 3), sobre_outro_piso_m2=round(invade, 4), escadas=runs_info,
        tri_topo_tirados=len([i for i in tira if top[i]]), paredes_tiradas=len([i for i in tira if wal[i]]), tri_topo_novos=len(novos_topo), paredes_novas=len(novas_par))
    print(nome, {k: v for k, v in rel[rel_arq].items() if k != "escadas"}, "| escadas:", sum(1 for e in runs_info if e["acao"] == "alisada"), "alisadas,", sum(1 for e in runs_info if e["acao"] != "alisada"), "ficam")
json.dump(rel, open(os.path.join(PASTA, "alisar_relatorio.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)

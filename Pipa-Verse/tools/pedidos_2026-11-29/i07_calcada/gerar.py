# I07 (29-30/11/2026) — GERADOR da calçada externa do anel do Parque como UMA peça contínua.
#
# Hoje (medido, ver PROVA.txt) a calçada de fora do anel do Parque (rua com faixa amarela dupla, palmeiras e postes na beira)
# é feita de DOIS pisos lado a lado + remendo:
#   - ReeloCityBairros/MalhaViaria/Calcadas (Calcadas_t18.asset), faixa de 4 m junto à guia, y 0,160, ladrilho 2,0 m;
#   - ReeloCityBairros/Bairro_Parque/Calcada_externa (Bairro_Parque_Calcada_externa.asset), faixa de 2,5 m, y 0,150 (1 cm
#     abaixo), ladrilho 2,4 m;
#   - fresta aberta de ~2 cm entre os dois (o gramado está 24 cm abaixo: pontinhos escuros em fileira) e pedaços do
#     Preenchimento_frestas_t18 embaixo da emenda.
# Este gerador junta as duas faixas numa malha só (a da Calcada_externa, mesmo guid/objeto/materiais):
#   - contorno = união exata dos triângulos de cima das duas faixas, com a fresta fechada (fecho de 8 cm);
#   - face de cima plana em y 0,160 (a altura da guia que já existe), UV do mundo (0,5 x, 0,5 z) = o mesmo da Calcadas: textura
#     Rua_Calcada contínua com o resto da cidade, sem emenda de ladrilho;
#   - paredes (meio-fio) só onde não há guia da Calcadas mantida, de 0,160 até -0,08 (como o cidade_viaria.py);
#   - da Calcadas_t18 saem os triângulos de cima da faixa e as paredes que ficam DENTRO da peça nova (a guia da rua fica);
#   - do Preenchimento_frestas_t18 saem os triângulos inteiros que ficam embaixo/coplanares da peça nova.
# Saída: novos/ (3 .asset prontos + colisão) e novos/relatorio.json. Não grava nada em Assets (quem grava é o aplicar.py).
import os, re, json, sys, hashlib
import numpy as np
import mapbox_earcut as earcut
from shapely.geometry import Polygon, MultiPolygon, LineString, Point
from shapely.ops import unary_union
from shapely import STRtree
from malha_unity import ler, ilhas
from analisar import tris_sub

AQUI = os.path.dirname(os.path.abspath(__file__))
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
ARQ = {
    "calcadas": A + "Environment/Shops/Shared/MalhasCortadas/Calcadas_t18.asset",
    "preench": A + "Environment/Shops/Shared/MalhasCortadas/Preenchimento_frestas_t18.asset",
    "externa": A + "Cenario/ReeloCity/Recortes/Bairro_Parque_Calcada_externa.asset",
    "colisao": A + "Cenario/Colisao_T14/Calcada_externa_colisao.asset",
}
OFF = np.array([778.0, 0.0, 354.0])      # Transform de ReeloCityBairros/Bairro_Parque (Calcada_externa: local 0, rotação 0, escala 1)
Y_TOPO = 0.160                            # altura da calçada da MalhaViaria no anel (medida: 0,160 em todos os vértices da faixa)
Y_BASE = -0.08                            # pé da parede, como no cidade_viaria.py (min(z - guia, Z_ASF - 0,10))
FECHO = 0.08                              # fecha frestas e entalhes de até 16 cm entre as duas faixas (medido: 2 cm; um entalhe de 13 cm em x 696)
LARG_CALCADAS = 4.3                       # faixa da Calcadas que entra: a até 4,3 m da Calcada_externa (a faixa tem 4,0 m)
UV_M = 0.5                                # UV por metro da Calcadas (u = 0,5 x, v = 0,5 z; medido)

def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()

def normal_y(P, T):
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]
    n = np.cross(b - a, c - a); L = np.linalg.norm(n, axis=1) + 1e-12
    return n[:, 1] / L, L / 2

def pol_tri(p):  # triângulo -> polígono 2D (x, z)
    return Polygon([(p[0][0], p[0][2]), (p[1][0], p[1][2]), (p[2][0], p[2][2])])

def main():
    md5s = {k: md5(v) for k, v in ARQ.items()}
    cal = ler(ARQ["calcadas"]); pre = ler(ARQ["preench"]); ext = ler(ARQ["externa"])
    Pc = cal["pos"].astype(np.float64); Pp = pre["pos"].astype(np.float64); Pe = ext["pos"].astype(np.float64) + OFF
    Tc = [tris_sub(cal, k) for k in range(len(cal["subs"]))]
    Tp = [tris_sub(pre, k) for k in range(len(pre["subs"]))]
    Te = [tris_sub(ext, k) for k in range(len(ext["subs"]))]

    # 1) faixa da Calcada_externa (todas as faces de cima da submalha 0)
    ny, ar = normal_y(Pe, Te[0]); topo_e = Te[0][(np.abs(ny) > 0.9) & (ar > 1e-7)]
    pe_pols = [pol_tri(Pe[t]) for t in topo_e]
    E = unary_union(pe_pols)
    # 2) faixa da Calcadas junto dela (submalha 0 = Rua_Calcada, faces de cima)
    ny, ar = normal_y(Pc, Tc[0]); cand = np.where((np.abs(ny) > 0.9) & (ar > 1e-7))[0]
    c2 = Pc[Tc[0][cand]].mean(1)
    perto = np.array([E.distance(Point(x, z)) <= LARG_CALCADAS for x, z in c2[:, [0, 2]]])
    # + qualquer triângulo de cima da Calcadas que fique por baixo/por cima da Calcada_externa (sobreposição medida até 2,5 m)
    from shapely import prepared
    Ep = prepared.prep(E.buffer(-0.01))
    sobre = np.array([Ep.intersects(pol_tri(Pc[Tc[0][i]])) for i in cand])
    sel_c = cand[perto | sobre]
    # altura: a da própria Calcadas (0,157…0,160 no anel; 0,150 em 12 triângulos de esquina) por média 1/d² dos 6 vértices mais
    # perto; no vértice dela mesma devolve a altura exata (a guia da rua que fica casa sem degrau)
    VC = Pc[np.unique(Tc[0][sel_c])]
    def altura(x, z):
        d2 = (VC[:, 0] - x) ** 2 + (VC[:, 2] - z) ** 2; k = np.argsort(d2)[:6]
        if d2[k[0]] < 1e-6: return float(VC[k[0], 1])
        w = 1.0 / d2[k]; return float((VC[k, 1] * w).sum() / w.sum())
    pc_pols = [pol_tri(Pc[t]) for t in Tc[0][sel_c]]
    F = unary_union(pe_pols + pc_pols)
    F = F.buffer(FECHO, join_style="mitre").buffer(-FECHO, join_style="mitre")
    F = unary_union([g for g in (F.geoms if hasattr(F, "geoms") else [F]) if g.area > 1.0])
    # o fecho só pode tapar FRESTA: onde ele avança sobre triângulo da Calcadas que fica, recua (senão vira camada dupla)
    resto = np.setdiff1d(cand, sel_c)
    rc = [pol_tri(Pc[Tc[0][i]]) for i in resto]
    tree = STRtree(rc); viz = [rc[j] for j in tree.query(F.buffer(0.1))]
    if viz: F = F.difference(unary_union(viz))
    F = unary_union([g for g in (F.geoms if hasattr(F, "geoms") else [F]) if g.area > 1.0]).simplify(0.0005)
    pols = list(F.geoms) if hasattr(F, "geoms") else [F]

    # 3) paredes da Calcadas (submalha 4 = Meio_fio.002): as de DENTRO da peça nova saem; as da borda (guia da rua) ficam
    ny, ar = normal_y(Pc, Tc[4]); vert = np.where(np.abs(ny) < 0.2)[0]
    sai_p, fica_bordas = [], []
    Fb = F.boundary
    for i in vert:
        t = Tc[4][i]; p = Pc[t]; topo = p[p[:, 1] > 0.12]
        if len(topo) < 2: continue
        m = topo[:, [0, 2]].mean(0)
        if not F.buffer(0.01).contains(Point(m)): continue
        if Fb.distance(Point(m)) > 0.02: sai_p.append(int(i))
        else: fica_bordas.append(LineString([(topo[0][0], topo[0][2]), (topo[1][0], topo[1][2])]))
    guia = unary_union(fica_bordas).buffer(0.02) if fica_bordas else Polygon()

    # 4) Preenchimento: saem os triângulos INTEIROS debaixo da peça nova (os 3 vértices dentro dela, y <= topo). Pedaço que só
    #    encosta fica: fora da peça ele ainda tapa chão (medido: tirar a ilha inteira abria 8,7 m² de buraco na saída S1).
    from shapely import prepared
    # pedaço que atravessa a borda (rampinha de 0,03-0,05 m² do remendo): a peça nova cobre a área dele inteira e ele sai
    atravessa = []
    for k, T in enumerate(Tp):
        if not len(T): continue
        p = Pp[T]; c = p.mean(1)
        for i in np.where(np.array([F.distance(Point(x, z)) < 0.6 for x, z in c[:, [0, 2]]]))[0]:
            q = p[i]; pol = pol_tri(q)
            if q[:, 1].max() <= 0.1605 and pol.area > 1e-6 and pol.intersection(F).area > 1e-4 and not F.buffer(0.001).contains(pol):
                atravessa.append(pol)
    if atravessa:
        F = unary_union([F] + atravessa)
        if viz: F = F.difference(unary_union(viz))
        F = unary_union([g for g in (F.geoms if hasattr(F, "geoms") else [F]) if g.area > 1.0]).simplify(0.0005)
        pols = list(F.geoms) if hasattr(F, "geoms") else [F]
    Fp = prepared.prep(F.buffer(0.001))
    sai_pre = {}
    for k, T in enumerate(Tp):
        if not len(T): continue
        p = Pp[T]; c = p.mean(1)
        s = np.array([F.distance(Point(x, z)) < 0.6 for x, z in c[:, [0, 2]]])
        for i in np.where(s)[0]:
            q = p[i]
            if q[:, 1].max() <= 0.1605 and Fp.contains(pol_tri(q)):
                sai_pre.setdefault(k, []).append(int(i))

    # 5) malha nova: face de cima (earcut por polígono) + paredes fora da guia mantida
    V, N, TG, UV, T0, T1 = [], [], [], [], [], []
    from shapely.geometry.polygon import orient
    CEL = 4.0   # face de cima em células de 4 m (como o em_celulas do cidade_viaria.py): sem triângulo-lasca de 70 m
    import shapely as _sh
    for p in pols:
        p = orient(p, sign=1.0)          # contorno anti-horário, furos horário (x, z): dentro sempre à ESQUERDA da aresta
        x0, z0, x1, z1 = p.bounds
        xs = np.arange(np.floor(x0 / CEL) * CEL, x1 + CEL, CEL); zs = np.arange(np.floor(z0 / CEL) * CEL, z1 + CEL, CEL)
        cel = _sh.box(*np.meshgrid(xs[:-1], zs[:-1]), *np.meshgrid(xs[1:], zs[1:])).ravel()
        cel = cel[_sh.intersects(cel, p)]
        partes = []
        for q in _sh.intersection(cel, p):
            partes += [r for r in (q.geoms if hasattr(q, "geoms") else [q]) if r.geom_type == "Polygon" and r.area > 1e-6]
        for q in partes:
            an = [np.array(q.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in q.interiors]
            pts = np.vstack(an); fins = np.cumsum([len(a) for a in an]).astype(np.uint32)
            tri = earcut.triangulate_float64(pts, fins).reshape(-1, 3)
            b = len(V)
            for x, z in pts:
                V.append((x, altura(x, z), z)); N.append((0, 1, 0)); TG.append((1, 0, 0, -1)); UV.append((UV_M * x, UV_M * z))
            for t in tri:   # Unity: cross(b-a, c-a) com y > 0 = frente para cima
                a_, b_, c_ = pts[t[0]], pts[t[1]], pts[t[2]]
                cr = (b_[0] - a_[0]) * (c_[1] - a_[1]) - (b_[1] - a_[1]) * (c_[0] - a_[0])
                if abs(cr) < 1e-6: continue          # lasca de área < 0,5 mm² (o earcut devolve colinear)
                T0.append((b + t[0], b + t[2], b + t[1]) if cr > 0 else (b + t[0], b + t[1], b + t[2]))
        aneis = [np.array(p.exterior.coords[:-1])] + [np.array(h.coords[:-1]) for h in p.interiors]
        for anel in aneis:
            n = len(anel)
            for i in range(n):
                p0, p1 = anel[i], anel[(i + 1) % n]
                mid = Point((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2)
                if guia.contains(mid): continue       # guia da rua da Calcadas já está ali
                d = np.array([p1[0] - p0[0], p1[1] - p0[1]]); L = np.linalg.norm(d)
                if L < 1e-3: continue
                nrm = np.array([d[1], -d[0]]) / L      # direita da aresta = fora (orient: dentro à esquerda)
                b = len(V); u0 = 0.0
                y0, y1 = altura(p0[0], p0[1]), altura(p1[0], p1[1])
                for (x, z), y, u in (((p0[0], p0[1]), y0, 0), ((p1[0], p1[1]), y1, L), ((p1[0], p1[1]), Y_BASE, L), ((p0[0], p0[1]), Y_BASE, 0)):
                    V.append((x, y, z)); N.append((nrm[0], 0, nrm[1])); TG.append((d[0] / L, 0, d[1] / L, -1)); UV.append((UV_M * u, UV_M * y))
                # frente para fora (Unity, mão esquerda)
                q = [b, b + 1, b + 2, b + 3]
                a3 = np.array(V[q[0]]); b3 = np.array(V[q[1]]); c3 = np.array(V[q[2]])
                nn = np.cross(b3 - a3, c3 - a3)
                if nn[0] * nrm[0] + nn[2] * nrm[1] > 0: T1 += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]   # cross(b-a,c-a) para fora = frente
                else: T1 += [(q[0], q[2], q[1]), (q[0], q[3], q[2])]
    # triângulo de cima que vira área 0 em float32 (vértice repetido do recorte em células) sai
    V32 = np.array(V, dtype=np.float32).astype(np.float64)
    T0 = [t for t in T0 if np.linalg.norm(np.cross(V32[t[1]] - V32[t[0]], V32[t[2]] - V32[t[0]])) > 2e-7]
    V = np.array(V); rel = {
        "md5_partida": md5s, "poligonos": len(pols), "area_m2": round(F.area, 2),
        "faixa_externa_m2": round(E.area, 2), "faixa_calcadas_m2": round(unary_union(pc_pols).area, 2),
        "calcadas_topo_sai": len(sel_c), "calcadas_parede_sai": len(sai_p),
        "preench_sai": {str(k): len(v) for k, v in sai_pre.items()},
        "novo_vertices": len(V), "novo_tri_topo": len(T0), "novo_tri_parede": len(T1), "y_topo_min": float(V[np.array(T0).reshape(-1), 1].min()), "y_topo_max": float(V[np.array(T0).reshape(-1), 1].max()),
    }
    os.makedirs(os.path.join(AQUI, "novos"), exist_ok=True)
    np.savez(os.path.join(AQUI, "novos", "malha_nova.npz"), V=V, N=np.array(N), TG=np.array(TG), UV=np.array(UV),
             T0=np.array(T0, dtype=np.int64), T1=np.array(T1, dtype=np.int64), sel_c=np.array(sel_c), sai_p=np.array(sai_p, dtype=np.int64),
             **{"pre_%d" % k: np.array(v, dtype=np.int64) for k, v in sai_pre.items()})
    open(os.path.join(AQUI, "novos", "poligono.wkt"), "w").write(F.wkt)

    # 6) textos novos dos .asset (vértices em coordenada LOCAL da Calcada_externa)
    VL = V - OFF
    txt_ext = escrever_malha(ext["txt"], VL, np.array(N), np.array(TG), np.array(UV), [np.array(T0), np.array(T1)])
    txt_col = escrever_malha(open(ARQ["colisao"], encoding="utf-8").read(), VL, np.array(N), np.array(TG), np.array(UV), [np.array(T0), np.array(T1)], forcar_layout=ext["txt"])
    open(os.path.join(AQUI, "novos", "Bairro_Parque_Calcada_externa.asset"), "w", encoding="utf-8", newline="\n").write(txt_ext)
    open(os.path.join(AQUI, "novos", "Calcada_externa_colisao.asset"), "w", encoding="utf-8", newline="\n").write(txt_col)
    # Calcadas_t18 e Preenchimento: só índices (vértices, materiais, guid intactos)
    from malha_unity import regravar_indices
    novos_c = []
    for k, T in enumerate(Tc):
        tira = set(sel_c.tolist()) if k == 0 else (set(sai_p) if k == 4 else set())
        novos_c.append(np.array([t for i, t in enumerate(T) if i not in tira]).reshape(-1) - cal["subs"][k]["baseVertex"])
    open(os.path.join(AQUI, "novos", "Calcadas_t18.asset"), "w", encoding="utf-8", newline="\n").write(regravar_indices(cal, novos_c))
    novos_p = []
    for k, T in enumerate(Tp):
        tira = set(sai_pre.get(k, []))
        novos_p.append(np.array([t for i, t in enumerate(T) if i not in tira]).reshape(-1) - pre["subs"][k]["baseVertex"] if len(T) else np.zeros(0, np.int64))
    open(os.path.join(AQUI, "novos", "Preenchimento_frestas_t18.asset"), "w", encoding="utf-8", newline="\n").write(regravar_indices(pre, novos_p))
    for n in ("Bairro_Parque_Calcada_externa", "Calcada_externa_colisao", "Calcadas_t18", "Preenchimento_frestas_t18"):
        rel["md5_novo_" + n] = md5(os.path.join(AQUI, "novos", n + ".asset"))
    json.dump(rel, open(os.path.join(AQUI, "novos", "relatorio.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print(json.dumps(rel, indent=1, ensure_ascii=False))

def escrever_malha(txt, V, N, TG, UV, subs, forcar_layout=None):
    """Regrava um Mesh .asset (YAML) com vértices pos/normal/tangente/uv0 (stride 48, layout da Calcada_externa) e submalhas."""
    nv = len(V); fmt = 1 if nv > 65535 else 0; dt = np.uint32 if fmt else np.uint16; tam = 4 if fmt else 2
    dados = np.hstack([V, N, TG, UV]).astype(np.float32)
    assert dados.shape[1] == 12
    sm_txt = ""; fb = 0; ib = b""
    for T in subs:
        T = np.asarray(T, dtype=np.int64).reshape(-1, 3)
        if len(T) == 0:
            used = np.zeros(0, np.int64); c = np.zeros(3); e = np.zeros(3); fv = 0; vc = 0
        else:
            used = np.unique(T); c = (V[used].min(0) + V[used].max(0)) / 2; e = (V[used].max(0) - V[used].min(0)) / 2; fv = int(used.min()); vc = int(used.max() - used.min() + 1)
        sm_txt += ("  - serializedVersion: 2\n    firstByte: %d\n    indexCount: %d\n    topology: 0\n    baseVertex: 0\n    firstVertex: %d\n"
                   "    vertexCount: %d\n    localAABB:\n      m_Center: {x: %.9g, y: %.9g, z: %.9g}\n      m_Extent: {x: %.9g, y: %.9g, z: %.9g}\n") % (
                   fb, T.size, fv, vc, c[0], c[1], c[2], e[0], e[1], e[2])
        ib += T.astype(dt).tobytes(); fb += T.size * tam
    c = (V.min(0) + V.max(0)) / 2; e = (V.max(0) - V.min(0)) / 2
    lay = forcar_layout if forcar_layout is not None else txt
    canais = re.search(r"(    m_Channels:\n(?:    - stream: .*\n      offset: .*\n      format: .*\n      dimension: .*\n)+)", lay).group(1)
    txt = re.sub(r"  m_SubMeshes:\n(?:  - serializedVersion: 2\n(?:    .*\n)+?      m_Extent: \{[^}]*\}\n)+", lambda _: "  m_SubMeshes:\n" + sm_txt, txt, count=1)
    txt = re.sub(r"^  m_IndexFormat: \d+$", "  m_IndexFormat: %d" % fmt, txt, count=1, flags=re.M)
    txt = re.sub(r"^  m_IndexBuffer: [0-9a-f]*$", lambda _: "  m_IndexBuffer: " + ib.hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"^    m_VertexCount: \d+$", "    m_VertexCount: %d" % nv, txt, count=1, flags=re.M)
    txt = re.sub(r"    m_Channels:\n(?:    - stream: .*\n      offset: .*\n      format: .*\n      dimension: .*\n)+", lambda _: canais, txt, count=1)
    txt = re.sub(r"^    m_DataSize: \d+$", "    m_DataSize: %d" % dados.nbytes, txt, count=1, flags=re.M)
    txt = re.sub(r"^    _typelessdata: [0-9a-f]*$", lambda _: "    _typelessdata: " + dados.tobytes().hex(), txt, count=1, flags=re.M)
    txt = re.sub(r"(  m_LocalAABB:\n    m_Center: )\{[^}]*\}(\n    m_Extent: )\{[^}]*\}",
                 lambda m: m.group(1) + "{x: %.9g, y: %.9g, z: %.9g}" % tuple(c) + m.group(2) + "{x: %.9g, y: %.9g, z: %.9g}" % tuple(e), txt, count=1)
    return txt

if __name__ == "__main__":
    main()

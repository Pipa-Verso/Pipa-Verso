# 30/10/2026 — boné do catálogo (feito na cabeça Genies) encaixado na cabeça do Digo (cabeça do Meshy, maior, com
# cabelo dos lados): mede o crânio das duas (fatia 4 cm abaixo do topo: centro, meia-largura, meia-profundidade; topo)
# e leva o boné de uma para a outra; depois nenhum ponto do boné fica dentro da cabeça/cabelo (3 mm, raio a partir do
# centro do crânio, espalhado com queda suave).
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
import vestir_digo as V


def _cranio(P):
    zt = P[:, 2].max(); f = P[np.abs(P[:, 2] - (zt - 0.04)) < 0.006]
    return np.array([(f[:, 0].min() + f[:, 0].max()) / 2, (f[:, 1].min() + f[:, 1].max()) / 2, zt]), \
        np.array([(f[:, 0].max() - f[:, 0].min()) / 2, (f[:, 1].max() - f[:, 1].min()) / 2])


def encaixar(o, folga=0.003):
    g = bpy.data.objects['Digo_genies_3_pele']
    G = np.array([v.co[:] for v in g.data.shape_keys.key_blocks['Digo'].data])
    cab = bpy.data.objects['Digo_cabeca']; dg = bpy.context.evaluated_depsgraph_get(); ce = cab.evaluated_get(dg); me = ce.to_mesh()
    H = np.array([cab.matrix_world @ v.co for v in me.vertices]); me.calc_loop_triangles()
    TH = np.array([tuple(t.vertices) for t in me.loop_triangles])
    bvh = BVHTree.FromPolygons([Vector(p) for p in H], [tuple(t) for t in TH]); ce.to_mesh_clear()
    # pontos de conferência da cabeça: vértices + centro e meio das arestas de cada triângulo (no topo careca os
    # triângulos são grandes e o boné passava por dentro deles entre os vértices)
    Hs = np.vstack([H, H[TH].mean(1), (H[TH[:, 0]] + H[TH[:, 1]]) / 2, (H[TH[:, 1]] + H[TH[:, 2]]) / 2, (H[TH[:, 2]] + H[TH[:, 0]]) / 2])
    cg, eg = _cranio(G); cd, ed = _cranio(H)
    k = np.r_[ed / eg, (ed / eg).mean()]
    C0 = np.array([v.co[:] for v in o.data.shape_keys.key_blocks['Digo'].data])
    C = cd + (C0 - cg) * k
    # nada da cabeça/cabelo por fora do boné: raio do centro do crânio até o ponto; última batida na cabeça antes dele
    centro = Vector((cd[0], cd[1], cd[2] - 0.09))
    falta = np.zeros(len(C)); dirs = np.zeros_like(C)
    for i, p in enumerate(C):
        d = Vector(p) - centro; L = d.length; d.normalize(); dirs[i] = d[:]
        q = centro; r = 0.0
        for _ in range(12):
            loc = bvh.ray_cast(q, d, 0.4)[0]
            if loc is None: break
            rr = (loc - centro).length
            if rr > L + 0.03: break
            r = rr; q = loc + d * 1e-4
        if r > 0 and L < r + folga: falta[i] = r + folga - L
    kd = KDTree(len(C))
    for i, p in enumerate(C): kd.insert(Vector(p), i)
    kd.balance()
    D = np.zeros_like(C); peso = np.zeros(len(C))
    for i in np.where(falta > 0)[0]:
        for (_c, j, dist) in kd.find_range(Vector(C[i]), 0.02):
            w = (1 - dist / 0.02) ** 2
            if w * falta[i] > peso[j]: D[j] = dirs[j] * falta[i] * w; peso[j] = w * falta[i]
    C = C + D
    # conferência pelo lado da cabeça: cada ponto da cabeça/cabelo debaixo do boné lança um raio para fora (do centro
    # do crânio); boné a menos de 4 mm (triângulo por cima do ponto) sai, com os vizinhos — só a COPA; a aba (peça 13)
    # acompanha a copa como peça rígida
    me2 = o.data; me2.calc_loop_triangles(); TC = np.array([t.vertices[:] for t in me2.loop_triangles])
    vals = np.array([x.value for x in me2.attributes['peca'].data])
    aba = np.zeros(len(C), bool)
    for p in me2.polygons:
        if vals[p.index] == 13: aba[list(p.vertices)] = True
    zmin_bone = float(np.percentile(C[:, 2], 2))
    sob = np.where((Hs[:, 2] > zmin_bone - 0.01) & (np.hypot(Hs[:, 0] - cd[0], Hs[:, 1] - cd[1]) < 0.16))[0]

    def confere(C, raio=0.025, voltas=6, com_aba=False):
        n_tot = 0
        for _ in range(voltas):
            bvc = BVHTree.FromPolygons([Vector(p) for p in C], [tuple(t) for t in TC])
            kd = KDTree(len(C))
            for i, p in enumerate(C):
                if com_aba or not aba[i]: kd.insert(Vector(p), i)
            kd.balance()
            D = np.zeros_like(C); peso = np.zeros(len(C)); n_ = 0
            for i in sob:
                p = Vector(Hs[i]); d = (p - centro).normalized()
                hit = bvc.ray_cast(p - d * 0.006, d, 0.05)
                if hit[0] is None: continue
                dist = (hit[0] - p).dot(d)
                if dist >= 0.004: continue
                falta_ = 0.004 - dist; n_ += 1
                nf = Vector(hit[1]); nf = nf if nf.dot(d) >= 0 else -nf     # normal da face atingida, para fora
                passo_ = falta_ / max(nf.dot(d), 0.3)                         # empurra pela normal (não escorrega)
                for j in TC[hit[2]]:                          # os 3 vértices do triângulo atingido (triângulo grande)
                    if (com_aba or not aba[j]) and passo_ > peso[j]:
                        D[j] = np.array(nf[:]) * passo_; peso[j] = passo_
                for (_c, j, dd) in kd.find_range(hit[0], raio):
                    w = (1 - dd / raio) ** 2
                    if w * passo_ > peso[j]:
                        D[j] = np.array(nf[:]) * passo_ * w; peso[j] = w * passo_
            if not n_: break
            C = C + D; n_tot += n_
        return C, n_tot
    C, total = confere(C)
    # alisa o deslocamento da copa (sem dentes na costura da frente) e leva a aba junto, rígida
    C1 = cd + (C0 - cg) * k
    Dt = C - C1; Dt[aba] = 0
    Ed = np.array([e.vertices[:] for e in me2.edges]); grau = np.bincount(Ed.ravel(), minlength=len(C)).astype(float); grau[grau == 0] = 1
    livre = (~aba).astype(float)
    for _ in range(15):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(Dt); np.add.at(Sm, Ed[:, 0], Dt[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], Dt[Ed[:, 0]])
            Dt = Dt + (f_ * livre)[:, None] * (Sm / grau[:, None] - Dt)
    raiz = (~aba) & (np.min(np.linalg.norm(C1[:, None, :2] - C1[aba][None, ::7, :2], axis=2), axis=1) < 0.02) if aba.any() else ~aba
    Dt[aba] = Dt[raiz].mean(0) if raiz.any() else 0
    C = C1 + Dt
    C, total2 = confere(C, raio=0.015, voltas=8)              # o que voltou a furar depois de alisar
    total += total2
    # aba costurada na copa: cada ponto da aba anda como o ponto da copa mais perto da raiz da aba (sem fresta)
    Df = C - C1
    kr = KDTree(int(raiz.sum()))
    idx_r = np.where(raiz)[0]
    for n_, i in enumerate(idx_r): kr.insert(Vector(C1[i]), n_)
    kr.balance()
    for i in np.where(aba)[0]:
        viz = kr.find_n(Vector(C1[i]), 3)
        ws = np.array([1 / max(d_, 1e-4) for (_c, _j, d_) in viz]); js = [idx_r[j] for (_c, j, _d) in viz]
        Df[i] = (ws[:, None] * Df[js]).sum(0) / ws.sum()
    C = C1 + Df
    # costura copa-aba fechada: a copa a até 2 cm da aba acompanha o deslocamento da aba mais perto (abria fresta)
    ka = KDTree(int(aba.sum())); ia_ = np.where(aba)[0]
    for n_, i in enumerate(ia_): ka.insert(Vector(C1[i]), n_)
    ka.balance()
    Dn = C - C1
    for i in np.where(~aba)[0]:
        _c, j, d_ = ka.find(Vector(C1[i]))
        if d_ < 0.02:
            w = (1 - d_ / 0.02) ** 2; Dn[i] = Dn[i] * (1 - w) + Dn[ia_[j]] * w
    C = C1 + Dn
    # última conferência pela cabeça incluindo a raiz da aba (a testa furava os cantos da aba)
    C, total3 = confere(C, raio=0.010, voltas=8, com_aba=True)
    total += total3
    # empurrões pela normal de cada lado da costura da frente deixavam degrau no logo: alisa e confere de novo
    for _rep in range(2):
        Dz = C - C1
        for _ in range(4):
            for f_ in (0.5, -0.53):
                Sm = np.zeros_like(Dz); np.add.at(Sm, Ed[:, 0], Dz[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], Dz[Ed[:, 0]])
                Dz = Dz + (f_ * livre)[:, None] * (Sm / grau[:, None] - Dz)
        C = C1 + Dz
        C, t4 = confere(C, raio=0.012, voltas=8, com_aba=True); total += t4
    # alisar só a copa (aba fixa) abria fresta na costura da frente (via-se a testa entre copa e aba). Puxar a copa até
    # a aba entortava o logo do N1 (triângulos grandes, o de baixo do logo chega na costura); então é a ABA que vem até
    # a copa: cada ponto da aba anda como os 3 pontos da copa mais perto na costura (a até 4 mm da aba)
    costura_c = np.array([i for i in np.where(~aba)[0] if ka.find(Vector(C1[i]))[2] < 0.004])
    kc = KDTree(len(costura_c))
    for n_, i in enumerate(costura_c): kc.insert(Vector(C1[i]), n_)
    kc.balance()

    def costura(C):
        Dn = C - C1
        for i in ia_:
            viz = kc.find_n(Vector(C1[i]), 3)
            ws = np.array([1 / max(d_, 1e-4) for (_c, _j, d_) in viz]); js = [costura_c[j] for (_c, j, _d) in viz]
            Dn[i] = (ws[:, None] * Dn[js]).sum(0) / ws.sum()
        return C1 + Dn

    def fresta(C):           # quanto a costura copa-aba se afastou do desenho do catálogo (mm)
        m = 0.0
        for i in np.where(~aba)[0]:
            _c, j, d_ = ka.find(Vector(C1[i]))
            if d_ < 0.01: m = max(m, float(np.linalg.norm((C[i] - C[ia_[j]]) - (C1[i] - C1[ia_[j]]))))
        return round(m * 1000, 1)
    fresta_antes = fresta(C)
    C = costura(C)
    # a testa não pode furar a aba: só a aba sai (a copa fica como está, logo intacto)
    Cc, t5 = confere(C, raio=0.008, voltas=6, com_aba=True); total += t5
    C[aba] = Cc[aba]
    _C, resto = confere(C, raio=0.008, voltas=1, com_aba=True)          # só mede: quantos pontos da cabeça ainda furam
    erro = V.levar_para_base(o, C)
    return dict(fresta_antes_mm=fresta_antes, fresta_mm=fresta(C), cabeca_furando=resto,
                escala=np.round(k, 3).tolist(), empurrados=int((falta > 0).sum()), cabeca_por_baixo=total, maior_mm=round(float(falta.max()) * 1000, 1), erro_base_mm=erro)

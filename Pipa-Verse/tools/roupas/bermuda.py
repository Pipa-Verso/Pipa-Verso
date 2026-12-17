# 29/10/2026 — bermudas (Quebrada Store): mesma base aprovada das calças (calca.py + frente da virilha lisa, regra do
# jogo infantil), perna reta e larga cortada acima do joelho. 'jeans' = cós com passantes e bolsos de trás (jeans.py);
# 'elastico' = cós de elástico franzido com cordão aparente (woven, moletom, dry fit, linho).
import bmesh, numpy as np
from mathutils import Vector
import camisa, calca, jeans
from camisa import lacos_borda

BASE = dict(z_cos=0.835, folga=0.005, z_coxa=0.62, z_barra=0.082, r_coxa=0.074, r_barra=0.074, vao_entre_pernas=0.004)
JEANS = dict(BASE, z_corte=0.430, r_coxa=0.070, r_barra=0.070)
ELASTICO = dict(BASE, z_corte=0.450, r_coxa=0.078, r_barra=0.080)


def _cortar(bm, z):
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, z), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0015)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0008)


def _bordas(bm, P, lay):
    for l in lacos_borda(bm):
        z = sum(v.co.z for v in l) / len(l); zz = P['z_cos'] if z > 0.6 else P['z_corte']
        for _ in range(8):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        for v in l: v.co.z = zz
        if z < 0.6:
            camisa.barra_horizontal(bm, l, esp=0.0030, fundo=0.025)
        else:                                            # cós: dobra para baixo, por dentro
            n = len(l); novos = []
            for v in l:
                d = Vector((v.co.x, v.co.y - 0.03, 0)).normalized()
                novos.append(bm.verts.new(v.co - Vector((0, 0, 0.010)) - d * 0.0025))
            for i in range(n):
                j = (i + 1) % n
                try:
                    f = bm.faces.new((l[j], l[i], novos[i], novos[j])); f[lay] = 10
                except ValueError:
                    pass


def cordao(bm, P, cor_tag=8, comp=0.20):
    """Cordão do cós: sai de dois ilhoses na frente e cai encostado no tecido, laço solto."""
    import detalhes as dt
    from mathutils.bvhtree import BVHTree
    sup = BVHTree.FromBMesh(bm)
    def encosta(p, folga=0.0030):
        h = sup.ray_cast(Vector((p.x, -0.5, p.z)), Vector((0, 1, 0)), 1.0)
        return Vector((p.x, h[0].y - folga, p.z)) if h[0] is not None else p
    z0 = P['z_cos'] - 0.020
    for lado in (1, -1):
        pts = [encosta(Vector((lado * (0.014 + 0.010 * np.sin(k / 6 * 1.4)), 0, z0 - comp * k / 6))) for k in range(7)]
        dt.tubo(bm, pts, 0.0030, seg=8, tag=cor_tag)
        dt.tubo(bm, [pts[-1], pts[-1] + Vector((0, -0.0004, -0.018))], 0.0035, seg=8, tag=7)


def separar_pernas(bm, folga=0.006, z_sep=0.64):
    """A perna larga (raio 7-8 cm) passava do meio e entrava na outra (aba na barra). Cada perna (componente abaixo de
    z_sep) fica do seu lado: x*lado >= folga, com o lado de dentro achatado e entrada suave perto da virilha."""
    vs = [v for v in bm.verts if v.co.z < z_sep]; feito = set()
    for s in vs:
        if s in feito: continue
        comp, pilha = [s], [s]; feito.add(s)
        while pilha:
            v = pilha.pop()
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in feito and w.co.z < z_sep: feito.add(w); comp.append(w); pilha.append(w)
        lado = 1 if sum(v.co.x for v in comp) > 0 else -1
        for v in comp:
            w = min(1.0, (z_sep - v.co.z) / 0.06); w = w * w * (3 - 2 * w)
            lim = folga + 0.004 * (1 - w)
            if v.co.x * lado < lim + 0.010:          # zona de transição: achata o lado de dentro sem quina
                alvo = lim + 0.010 * max(0.0, (v.co.x * lado - lim) / 0.010) ** 2 if v.co.x * lado > lim else lim
                v.co.x = v.co.x + (alvo * lado - v.co.x) * w


def montar(P, tipo='elastico', bolsos_lado=True):
    import detalhes as dt
    bm = calca.base(P)
    separar_pernas(bm)
    jeans.achatar_virilha(bm)
    _cortar(bm, P['z_corte'])
    lay = bm.faces.layers.int.new('peca')
    _bordas(bm, P, lay)
    if tipo == 'jeans':
        alvo = dt.bvh(bm)
        dt.faixa_corte(bm, (0, 0, 0), (0, 0, 1), P['z_cos'] - 0.040, P['z_cos'] + 0.001, eleva=0.0016, tag=3)
        alvo = dt.bvh(bm)
        for a in (-62, -118, 90, 125, 55):
            dt.passante(bm, alvo, a, P['z_cos'] - 0.044, P['z_cos'] - 0.005, larg=0.010)
        so0 = jeans._so_tags(bm, {0})
        for x0, x1 in ((0.022, 0.118), (-0.118, -0.022)):
            O, D = dt.frente(x0, x1, P['z_cos'] - 0.180, P['z_cos'] - 0.055, 14, 16, y0=0.4)
            D = [[Vector((0, -1, 0))] * len(col) for col in O]
            for i, col in enumerate(O):
                bico = 1 - abs(2 * i / (len(O) - 1) - 1); col[0].z = P['z_cos'] - 0.180 - 0.012 * bico
            dt.grade(bm, so0, O, D, eleva=0.0012, tag=5)
        dt.botao(bm, jeans._so_tags(bm, {3}), Vector((0.004, -0.5, P['z_cos'] - 0.020)), Vector((0, 1, 0)), raio=0.0075, alto=0.0030, tag=7)
    else:
        dt.faixa_corte(bm, (0, 0, 0), (0, 0, 1), P['z_cos'] - 0.042, P['z_cos'] + 0.001, eleva=0.0022, tag=3)   # cós de elástico
        cordao(bm, P)
    return bm

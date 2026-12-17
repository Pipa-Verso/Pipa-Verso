# 30/10/2026 — short dolphin feminino dos conjuntos Jotaz: justo no quadril, entreperna curtíssima, abertura da perna subindo
# em arco arredondado na lateral, debrum de contraste na abertura (pintado pela distância exata à borda + dobra para dentro,
# como a gola da blusa) e cós de elástico de contraste. Base: calça aprovada (calca.base) + frente da virilha lisa (jogo infantil).
import bmesh, numpy as np
from mathutils import Vector
import camisa, calca, jeans, bermuda
from camisa import lacos_borda, corpo_bvh
from calca import PERNA

DOLPHIN = dict(z_cos=0.830, folga=0.004, z_coxa=0.50, z_barra=0.082, r_coxa=0.060, r_barra=0.056, vao_entre_pernas=0.004,
               z_entre=0.640,          # barra na entreperna
               arco=0.062,             # quanto a abertura sobe na lateral
               arco_ang=58.0,          # meia largura do arco (graus em volta da perna, a partir do lado de fora)
               folga_coxa=0.012, cos=0.026, debrum=0.006)


def _phi(co, lado):
    """Ângulo (graus) em volta da perna: 0 = lado de fora, ±180 = entreperna."""
    c = PERNA[lado]
    return np.degrees(np.arctan2(co.y - c[1], (co.x - c[0]) * lado))


def h_barra(co, P):
    lado = 1 if co.x > 0 else -1; a = abs(_phi(co, lado))
    if a >= P['arco_ang']: return P['z_entre']
    t = a / P['arco_ang']
    return P['z_entre'] + P['arco'] * (np.cos(t * np.pi / 2) ** 2) ** 0.8       # arco arredondado no alto


def cortar_pernas(bm, P):
    # malha mais fina na faixa do corte (a borda em arco sai lisa)
    for _ in range(2):
        ed = [e for e in bm.edges if all(P['z_entre'] - 0.03 < v.co.z < P['z_entre'] + P['arco'] + 0.03 for v in e.verts)
              and e.calc_length() > 0.006]
        bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    fora = [f for f in bm.faces if f.calc_center_median().z < h_barra(f.calc_center_median(), P)]
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) > 0.78: continue
        for _ in range(10):                                  # borda lisa: alisa no plano e assenta na altura do arco
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
            for v in l: v.co.z = h_barra(v.co, P)


def alisar_faixa(bm, z0, z1, voltas=10, min_pele=0.004):
    """Laplaciano leve na faixa z0..z1 (sem as bordas), nunca a menos de min_pele da pele."""
    corpo = corpo_bvh()
    vs = [v for v in bm.verts if z0 < v.co.z < z1 and not v.is_boundary]
    for _ in range(voltas):
        novos = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5) for v in vs}
        for v, c in novos.items():
            h = corpo.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < min_pele: c = h[0] + h[1] * min_pele
            v.co = c


def cos_elastico(bm, P, lay):
    """Cós de elástico de contraste (tag 3): corte reto no próprio tecido (costura limpa), 1,5 mm mais grosso que o pano, e a
    borda de cima nivelada com a dobra para dentro. (A faixa copiada deixava a beirada de cima ondulada com rosa por baixo.)"""
    zc = P['z_cos'] - P['cos']
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary and v.co.z > 0.78], dist=0.002)
    l = max((l for l in lacos_borda(bm) if sum(v.co.z for v in l) / len(l) > 0.78), key=len)
    for _ in range(8):
        cs = [v.co.copy() for v in l]; n = len(l)
        for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
    for v in l: v.co.z = P['z_cos']
    alisar_faixa(bm, P['z_cos'] - 0.05, P['z_cos'] + 0.02)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, zc), plane_no=(0, 0, 1))
    bm.normal_update()
    for f in bm.faces:
        if f.calc_center_median().z > zc: f[lay] = 3
    for v in bm.verts:
        if v.co.z > zc + 0.0005:
            d = Vector((v.co.x, v.co.y - 0.03, 0)).normalized(); v.co += d * 0.0015
    for e in bm.edges:                                       # costura do cós: aresta dura
        if all(abs(v.co.z - zc) < 0.0005 for v in e.verts): e.smooth = False
    n = len(l); novos = []
    for v in l:
        d = Vector((v.co.x, v.co.y - 0.03, 0)).normalized()
        novos.append(bm.verts.new(v.co - Vector((0, 0, 0.014)) - d * 0.0030))
    for i in range(n):
        j = (i + 1) % n
        try: f = bm.faces.new((l[j], l[i], novos[i], novos[j])); f[lay] = 3
        except ValueError: pass
    for i in range(n):
        e = bm.edges.get((l[i], l[(i + 1) % n]))
        if e: e.smooth = False


def debrum_pernas(bm, P, lay):
    """Dobra da abertura da perna para dentro (espessura, tag 9) e atributo 'debrum' = distância exata à borda (pintura)."""
    lacos = [l for l in lacos_borda(bm) if sum(v.co.z for v in l) / len(l) < 0.78]
    pol = []
    for l in lacos:
        bm.normal_update(); n = len(l); novos = []
        for v in l:
            nn = Vector()
            for f in v.link_faces: nn += f.normal
            nn.normalize()
            lado = 1 if v.co.x > 0 else -1; c = Vector((PERNA[lado][0], PERNA[lado][1], v.co.z))
            if nn.dot(v.co - c) < 0: nn = -nn
            up = Vector((0, 0, 1)); d = (up - nn * up.dot(nn)).normalized()       # para cima, no tecido
            novos.append(bm.verts.new(v.co + d * 0.008 - nn * 0.0022))
        for i in range(n):
            j = (i + 1) % n
            try: f = bm.faces.new((l[j], l[i], novos[i], novos[j])); f[lay] = 9
            except ValueError: pass
        for i in range(n):
            e = bm.edges.get((l[i], l[(i + 1) % n]))
            if e: e.smooth = False
        pol.append([v.co.copy() for v in l])
    from mathutils.geometry import intersect_point_line
    ld = bm.verts.layers.float.get('debrum') or bm.verts.layers.float.new('debrum')
    for v in bm.verts:
        best = 1.0
        if v.co.z < P['z_entre'] + P['arco'] + 0.03:
            for pts in pol:
                for a, b in zip(pts, pts[1:] + pts[:1]):
                    if (a - v.co).length > 0.03: continue
                    q, t = intersect_point_line(v.co, a, b); t = min(1.0, max(0.0, t)); best = min(best, (a.lerp(b, t) - v.co).length)
        v[ld] = best


def montar(P=DOLPHIN):
    bm = calca.base(P)
    jeans.apertar(bm, folga_coxa=P['folga_coxa'], folga_joelho=0.02, folga_barra=0.06, z_ini=0.72)
    bermuda.separar_pernas(bm)
    jeans.achatar_virilha(bm)
    print('  volume da virilha', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    cortar_pernas(bm, P)
    jeans.achatar_virilha(bm)
    alisar_faixa(bm, P['z_entre'] - 0.01, P['z_entre'] + P['arco'] + 0.04)     # sem mossas do corte/virilha
    print('  volume da virilha depois do corte', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    lay = bm.faces.layers.int.new('peca')
    cos_elastico(bm, P, lay)
    debrum_pernas(bm, P, lay)
    return bm

# 29/10/2026 — calça jeans skinny de 5 bolsos (Quebrada Store / Jogador City Denim) pelo método das fardas: base da calça
# aprovada (calca.py: LT1 + calça social do Genies no quadril), apertada até 7–10 mm da perna em toda a altura, barra no
# tornozelo; cós de 4 cm, 5 passantes, botão de metal, bolsos de trás aplicados. Costuras, braguilha, bolsos da frente,
# rebites e lavagens vão na textura (texturas.py, cfg 'jeans').
import bmesh, numpy as np
from mathutils import Vector
import camisa, calca
from camisa import corpo_bvh, lacos_borda

# 29/10 (Eduardo: 'muito coladas, barras mais abertas, são calças para homens'): slim reto — perna cai reta do joelho,
# barra aberta (r mín. 5,2 cm), folga 1,6 cm na coxa
SKINNY = dict(z_cos=0.835, folga=0.004, z_coxa=0.50, z_barra=0.082, r_coxa=0.058, r_barra=0.052, vao_entre_pernas=0.004)
PERNA = calca.PERNA


def apertar(bm, folga_coxa=0.016, folga_joelho=0.020, folga_barra=0.060, z_ini=0.68):
    """Skinny: cada ponto abaixo de z_ini vai até a pele + folga (pelo raio horizontal a partir do eixo da perna)."""
    corpo = corpo_bvh()
    for v in bm.verts:
        z = v.co.z
        if z > z_ini: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], z))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r
        h = corpo.ray_cast(c + d * 0.25, -d, 0.3)
        if h[0] is None: continue
        r_pele = (h[0] - c).dot(d)
        f = folga_joelho + (folga_coxa - folga_joelho) * min(1, max(0, (z - 0.40) / 0.20)) if z > 0.40 else \
            folga_joelho + (folga_barra - folga_joelho) * min(1, max(0, (0.40 - z) / 0.28))
        w = min(1.0, (z_ini - z) / 0.06); w = w * w * (3 - 2 * w)
        alvo = r_pele + f
        if r > alvo: v.co = Vector((c.x, c.y, z)) + d * (r + (alvo - r) * w)
    for _ in range(4):                                   # alisa sem mexer nas bordas
        novos = {}
        for v in bm.verts:
            if v.is_boundary or v.co.z > z_ini: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items(): v.co = c


def volume_virilha(bm):
    """Quanto a frente do meio (x≈0) passa à frente das coxas (x≈±0,05), na altura da virilha (m). Bom = ≤ 0."""
    vs = [v.co for v in bm.verts if 0.64 < v.co.z < 0.74 and v.co.y < 0.03]
    meio = min((v.y for v in vs if abs(v.x) < 0.012), default=0)
    coxa = np.mean([min((v.y for v in vs if abs(abs(v.x) - 0.05) < 0.008 and abs(v.z - z) < 0.006), default=0) for z in np.arange(0.65, 0.73, 0.01)])
    return coxa - meio


def achatar_virilha(bm, voltas=60, min_pele=0.006):
    """Jogo infantil (29/10, Eduardo): frente da virilha LISA, sem volume. Alisa forte só ali (peso suave pelas bordas) e
    nunca deixa o meio da frente passar à frente da linha das coxas; sempre a min_pele do corpo."""
    corpo = corpo_bvh()
    def peso(c):
        if c.y > 0.03: return 0.0
        wx = max(0.0, 1 - abs(c.x) / 0.075); wz = max(0.0, 1 - abs(c.z - 0.690) / 0.085)
        return (wx * wx * (3 - 2 * wx)) * (wz * wz * (3 - 2 * wz))
    vs = [v for v in bm.verts if not v.is_boundary and peso(v.co) > 0]
    for _ in range(voltas):
        novos = {}
        for v in vs:
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co.lerp(sum(viz, Vector()) / len(viz), 0.6 * peso(v.co))
        for v, c in novos.items(): v.co = c
    # o meio não fica à frente da reta entre as coxas na mesma altura
    for v in vs:
        if abs(v.co.x) > 0.045: continue
        zs = [u.co for u in bm.verts if abs(u.co.z - v.co.z) < 0.004 and abs(abs(u.co.x) - 0.05) < 0.006 and u.co.y < 0.03]
        if not zs: continue
        lim = min(u.y for u in zs) + 0.002
        if v.co.y < lim: v.co.y = v.co.y + (lim - v.co.y) * peso(v.co)
    for v in vs:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < min_pele: v.co = h[0] + h[1] * min_pele


def montar(P=SKINNY):
    import detalhes as dt
    bm = calca.base(P)
    apertar(bm)
    print('  volume da virilha antes', round(volume_virilha(bm) * 1000, 1), 'mm')
    achatar_virilha(bm)
    print('  volume da virilha depois', round(volume_virilha(bm) * 1000, 1), 'mm')
    lay = bm.faces.layers.int.new('peca')
    for l in lacos_borda(bm):                            # bordas planas e lisas (29/10: cós com dentes, barra com abas)
        z = sum(v.co.z for v in l) / len(l); zz = P['z_cos'] if z > 0.5 else P['z_barra']
        for _ in range(8):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        for v in l: v.co.z = zz
        if z < 0.5:
            camisa.bainha(bm, l, comp=0.012)
        else:                                            # cós: dobra SEMPRE para baixo, por dentro (bainha subia 1 cm)
            bm.normal_update(); n = len(l); novos = []
            for v in l:
                d = Vector((v.co.x - 0.0, v.co.y - 0.03, 0)).normalized()
                novos.append(bm.verts.new(v.co - Vector((0, 0, 0.010)) - d * 0.0025))
            for i in range(n):
                j = (i + 1) % n
                try:
                    f = bm.faces.new((l[j], l[i], novos[i], novos[j])); f[lay] = 10
                except ValueError:
                    pass
                e = bm.edges.get((l[i], l[j]))
                if e: e.smooth = False
    alvo = dt.bvh(bm)
    dt.faixa_corte(bm, (0, 0, 0), (0, 0, 1), P['z_cos'] - 0.040, P['z_cos'] + 0.001, eleva=0.0016, tag=3)   # cós
    alvo = dt.bvh(bm)
    for a in (-62, -118, 0, 125, 55):                    # passantes: 2 na frente, 2 nos lados de trás, 1 atrás no meio
        dt.passante(bm, alvo, a if a != 0 else 90, P['z_cos'] - 0.044, P['z_cos'] - 0.005, larg=0.010)
    so0 = _so_tags(bm, {0})
    for x0, x1 in ((0.022, 0.118), (-0.118, -0.022)):   # bolsos de trás aplicados (9,6 x 13 cm), base em V
        O, D = dt.frente(x0, x1, P['z_cos'] - 0.180, P['z_cos'] - 0.055, 14, 16, y0=0.4)
        D = [[Vector((0, -1, 0))] * len(col) for col in O]
        for i, col in enumerate(O):
            u = i / (len(O) - 1); bico = 1 - abs(2 * u - 1)
            col[0].z = P['z_cos'] - 0.180 - 0.012 * bico
        dt.grade(bm, so0, O, D, eleva=0.0012, tag=5)
    cos = _so_tags(bm, {3})
    dt.botao(bm, cos, Vector((0.004, -0.5, P['z_cos'] - 0.020)), Vector((0, 1, 0)), raio=0.0075, alto=0.0030, tag=7)
    return bm


def _so_tags(bm, tags):
    import detalhes as dt
    lay = bm.faces.layers.int.get('peca'); t = bmesh.new(); m = {}
    for f in bm.faces:
        if f[lay] not in tags: continue
        vv = []
        for v in f.verts:
            if v not in m: m[v] = t.verts.new(v.co)
            vv.append(m[v])
        try:
            t.faces.new(vv)
        except ValueError:
            pass
    r = dt.bvh(t); t.free(); return r

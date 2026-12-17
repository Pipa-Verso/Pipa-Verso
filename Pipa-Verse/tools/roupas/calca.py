# 29/10/2026 — calça de uniforme (gari e policial) pelo método do Genies: parte da guia LT1 (malha do manequim + folga),
# fica POR CIMA da LT1 e com o cós POR BAIXO da LB1 (a camisa por fora cobre o cós). Perna reta (calça social/de trabalho
# cai reta da coxa até a barra), barra no tornozelo sem cobrir o pé (o Genies pede espaço para o sapato).
import bpy, bmesh, numpy as np
from mathutils import Vector
import camisa

PERNA = {1: (0.061, 0.030), -1: (-0.061, 0.030)}   # centro da perna visto de cima (UpLeg/Foot Bind)


def base(P):
    me = camisa.malha_suave('LT1_guide', 1)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    # só da cintura para baixo, sem braços/mãos
    fora = [f for f in bm.faces if f.calc_center_median().z > P['z_cos'] + 0.012 or any(abs(v.co.x) > 0.24 for v in f.verts)]
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    soltos = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=soltos, context='VERTS')
    for v in bm.verts:
        if v.is_boundary and v.co.z > 0.6: v.co.z = P['z_cos']
    lt1 = camisa.bvh_de('LT1_guide'); lb1 = camisa.bvh_de('LB1_guide')
    bm.normal_update()
    # folga sobre a LT1
    for v in bm.verts:
        h = lt1.find_nearest(v.co)
        if h[0] is not None: v.co = h[0] + h[1] * P['folga']
    # perna reta: raio (visto de cima, do centro da perna) nunca menor que o da coxa → barra
    for v in bm.verts:
        z = v.co.z
        if z > P['z_coxa']: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], 0))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        t = (P['z_coxa'] - z) / (P['z_coxa'] - P['z_barra'])
        alvo = P['r_coxa'] + (P['r_barra'] - P['r_coxa']) * min(1, max(0, t))
        entra = min(1.0, (P['z_coxa'] - z) / 0.08)
        if r < alvo:
            nr = r + (alvo - r) * entra; q = c + d / r * nr
            v.co.x, v.co.y = q.x, q.y
    # quadril, virilha e coxa assentam na calça social do Genies (feita para este avatar), 1,5 mm por fora dela;
    # do joelho para baixo fica a perna reta acima (29/10: a virilha feita na LT1 + trava do vão dobrava numa aba solta)
    ref = camisa.bvh_de(P.get('ref', 'Ref_calca_social_F_0_roupa'))
    for v in bm.verts:
        z = v.co.z
        if z < 0.40: continue
        w = min(1.0, (z - 0.40) / 0.08)
        h = ref.find_nearest(v.co)
        if h[0] is None: continue
        lado = 1 if h[0].x > 0 else -1
        fora = Vector((h[0].x, h[0].y - 0.03, 0)) if z > 0.66 else Vector((h[0].x - PERNA[lado][0], h[0].y - PERNA[lado][1], 0))
        nn = h[1] if h[1].dot(fora) > 0 else -h[1]
        v.co = v.co.lerp(h[0] + nn * 0.0015, w)
    # vinco passado (frente e costas de cada perna, como na foto): a fileira mais à frente/atrás sai 'vinco'
    if P.get('vinco'):
        for v in bm.verts:
            if v.co.z > 0.60 or v.co.z < 0.09: continue
            lado = 1 if v.co.x > 0 else -1; c = Vector((*PERNA[lado], 0))
            d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
            if r < 1e-6: continue
            a = abs(np.degrees(np.arctan2(d.x, -d.y)))            # 0 = frente, 180 = costas
            for alvo_a in (0, 180):
                da = abs(a - alvo_a)
                if da < 10:
                    w2 = (1 - da / 10) ** 2 * min(1.0, (0.60 - v.co.z) / 0.06)
                    v.co.x += d.x / r * P['vinco'] * w2; v.co.y += d.y / r * P['vinco'] * w2
    # barra reta
    for v in bm.verts:
        if v.is_boundary and v.co.z < 0.3: v.co.z = P['z_barra']
    # cós por baixo da LB1 (mín. 3 mm por dentro dela)
    bm.normal_update()
    for v in bm.verts:
        if v.co.z < 0.62: continue
        h = lb1.find_nearest(v.co)
        if h[0] is None: continue
        d = (v.co - h[0]).dot(h[1])
        if d > -0.003: v.co = h[0] - h[1] * 0.003
        h1 = lt1.find_nearest(v.co)
        if h1[0] is not None and (v.co - h1[0]).dot(h1[1]) < 0.003: v.co = h1[0] + h1[1] * 0.003
    for _ in range(6):
        novos = {}
        for v in bm.verts:
            if v.is_boundary: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items(): v.co = c
    return bm


GARI = dict(z_cos=0.840, folga=0.006, z_coxa=0.56, z_barra=0.078, r_coxa=0.064, r_barra=0.056, vao_entre_pernas=0.004)
POLICIAL = dict(z_cos=0.840, folga=0.005, z_coxa=0.56, z_barra=0.078, r_coxa=0.062, r_barra=0.053, vao_entre_pernas=0.004)

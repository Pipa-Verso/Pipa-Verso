# 29/10/2026 — calçados a partir das malhas do CATÁLOGO (lei: nada de tênis do zero — o feito por seções foi reprovado).
# Tênis: 'white stripe sneakers' (Ref_tenis_F) inteiro, sombreamento suave, alisado leve só no corpo; cadarços (pedaços
# pequenos no alto) viram tag 8, sola tag 1. Slide: palmilha/sola da sandália do catálogo (Ref_slide_F) + uma tira
# larga única (tenis.tira). Os pesos de osso do catálogo vêm junto (já calçam certo no avatar).
import bpy, bmesh, numpy as np
from mathutils import Vector

Z_SOLA = 0.010


def _bm_de(ref):
    src = bpy.data.objects[ref]
    bm = bmesh.new(); bm.from_mesh(src.data)
    bmesh.ops.transform(bm, matrix=src.matrix_world, verts=bm.verts[:])
    return bm


def _pedacos(bm):
    out = []; feito = set()
    for s in bm.verts:
        if s in feito: continue
        comp, pilha = [s], [s]; feito.add(s)
        while pilha:
            v = pilha.pop()
            for e in v.link_edges:
                w = e.other_vert(v)
                if w not in feito: feito.add(w); comp.append(w); pilha.append(w)
        out.append(comp)
    return sorted(out, key=len, reverse=True)


def tenis(ref='Ref_tenis_F_0_roupa', alisar=2):
    """Tags pelas PEÇAS da malha do catálogo: 1 sola (pedaço baixo), 4 calcanhar (pedaço de trás), 3 língua (pedaço alto
    do meio), 2 colarinho/aba de trás, 8 cadarços (tiras estreitas atravessadas), 7 ilhoses (pedacinhos), 0 cabedal."""
    bm = _bm_de(ref); lay = bm.faces.layers.int.new('peca')
    tag_v = {}
    for c in _pedacos(bm):
        a = np.array([v.co[:] for v in c]); x0, y0, z0 = a.min(0); x1, y1, z1 = a.max(0)
        if len(c) < 12: tg = 7
        elif z1 < 0.02: tg = 1
        elif (y1 - y0) < 0.035 and z0 > 0.02: tg = 8
        elif y0 > 0.005 and z0 < 0.01: tg = 4
        elif y0 > 0.005: tg = 2
        elif z1 > 0.10: tg = 3
        else: tg = 0
        for v in c: tag_v[v] = tg
    for f in bm.faces:
        f[lay] = tag_v[f.verts[0]]; f.smooth = True
    # 29/10 (Eduardo: sola pontuda / acabamento): o cabedal do catálogo é cortado a Z_C com a borda reta e lisa, e a sola
    # é construída a partir do CONTORNO dessa borda (anel que abraça o cabedal, lateral reta, quinas arredondadas, fundo
    # fechado) — o formato é o do catálogo, sem as cascas sobrepostas
    Z_C = 0.012                                                 # 30/10: lateral da sola mais baixa (era 0,020)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] == 1 or max(v.co.z for v in f.verts) < Z_C], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    for v in bm.verts:                                          # o que cruza Z_C fica reto em Z_C
        if v.co.z < Z_C: v.co.z = Z_C
    for lado in (1, -1):
        # contorno = fatia do cabedal logo acima do corte (raio máximo por ângulo em volta do centro do pé, alisado)
        fat = [v.co for v in bm.verts if v.co.x * lado > 0 and Z_C - 0.0005 <= v.co.z < Z_C + 0.008]
        if len(fat) < 20: continue
        cx = sum(c.x for c in fat) / len(fat); cy = sum(c.y for c in fat) / len(fat); M_ = 96; R = np.zeros(M_)
        for c in fat:
            k = int(((np.arctan2(c.y - cy, c.x - cx) + np.pi) / (2 * np.pi)) * M_) % M_
            R[k] = max(R[k], ((c.x - cx) ** 2 + (c.y - cy) ** 2) ** 0.5)
        for k in range(M_):                                      # ângulo sem ponto: interpola dos vizinhos
            if R[k] == 0:
                a_, b_ = k, k
                while R[a_ % M_] == 0: a_ -= 1
                while R[b_ % M_] == 0: b_ += 1
                R[k] = (R[a_ % M_] + R[b_ % M_]) / 2
        R = np.maximum.reduce([np.roll(R, s) for s in (-2, -1, 0, 1, 2)])     # dilata (o alisamento não encolhe cantos)
        for _ in range(5): R = (np.roll(R, 1) + 2 * R + np.roll(R, -1)) / 4
        # nada do cabedal perto do chão fica para fora do anel da sola (borda em degraus no calcanhar, lasca na ponta)
        for v in bm.verts:
            if v.co.x * lado <= 0 or v.co.z > Z_C + 0.007 or tag_v.get(v) == 1: continue
            a = ((np.arctan2(v.co.y - cy, v.co.x - cx) + np.pi) / (2 * np.pi)) * M_ - 0.5
            k = int(np.floor(a)) % M_; f_ = a - np.floor(a); rr = R[k] * (1 - f_) + R[(k + 1) % M_] * f_
            r = ((v.co.x - cx) ** 2 + (v.co.y - cy) ** 2) ** 0.5
            if r > rr - 0.0008 and r > 1e-6:
                s = (rr - 0.0008) / r; v.co.x = cx + (v.co.x - cx) * s; v.co.y = cy + (v.co.y - cy) * s
        C2 = []
        for k in range(M_):
            a = (k + 0.5) / M_ * 2 * np.pi - np.pi
            C2.append(Vector((cx + R[k] * np.cos(a), cy + R[k] * np.sin(a), Z_C)))
        cen = sum(C2, Vector()) / M_
        N2 = []
        for k in range(M_):
            tg = C2[(k + 1) % M_] - C2[k - 1]; nn = Vector((tg.y, -tg.x, 0)).normalized()
            if nn.dot(Vector((C2[k].x - cen.x, C2[k].y - cen.y, 0))) < 0: nn = -nn
            N2.append(nn)
        # perfil da sola: (z, afastamento do contorno)
        perf = [(0.002, -0.006), (Z_C + 0.0012, -0.0025), (Z_C + 0.0020, 0.0006), (Z_C + 0.0012, 0.0026), (Z_C - 0.0005, 0.0036),
                (-0.010, 0.0046), (-0.0155, 0.0042), (-0.0190, 0.0028), (-0.0205, 0.0008), (-0.0210, -0.0030)]
        aneis = [[bm.verts.new(Vector((C2[k].x, C2[k].y, 0)) + N2[k] * off + Vector((0, 0, z))) for k in range(M_)] for z, off in perf]
        for a_, b_ in zip(aneis[:-1], aneis[1:]):
            for k in range(M_):
                q = (a_[k], a_[(k + 1) % M_], b_[(k + 1) % M_], b_[k])
                f = bm.faces.new(q); f[lay] = 1; f.smooth = True
        for anel, cima in ((aneis[0], True), (aneis[-1], False)):   # tampas (palmilha e fundo)
            c = sum((v.co for v in anel), Vector()) / M_; cv = bm.verts.new(c)
            for k in range(M_):
                q = (anel[(k + 1) % M_], anel[k], cv) if cima else (anel[k], anel[(k + 1) % M_], cv)
                f = bm.faces.new(q); f[lay] = 1; f.smooth = True
        for anel in aneis:
            for v in anel: tag_v[v] = 1
        for v in bm.verts:
            if v not in tag_v: tag_v[v] = 1
    bm.normal_update()
    # normais para fora (as faces das tampas/anéis podem ter vindo invertidas)
    bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f[lay] == 1])
    corpo = [v for v in bm.verts if tag_v[v] in (0, 2, 3, 4)]
    for _ in range(alisar):                                                         # tira o facetado, sem mudar a forma
        novos = {}
        for v in corpo:
            if v.is_boundary: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.7 + sum(viz, Vector()) / len(viz) * 0.3
        for v, c in novos.items(): v.co = c
    return bm


def slide(ref='Ref_slide_F_0_roupa'):
    import tenis as T
    bm = _bm_de(ref); lay = bm.faces.layers.int.new('peca')
    # fica só a palmilha/sola: os 2 maiores pedaços que descem até o chão (as tiras e fivelas saem)
    ped = _pedacos(bm)
    # palmilha + entressola + sola: pedaços baixos (até 2,5 cm) e compridos (o pé todo); tiras e fivelas saem
    sola = [c for c in ped if max(v.co.z for v in c) < 0.025 and (max(v.co.y for v in c) - min(v.co.y for v in c)) > 0.2]
    manter = set(v for c in sola for v in c)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in manter], context='VERTS')
    # 29/10 (Eduardo: 'aumenta a sola e fecha isso'): as camadas do catálogo deixavam vão — a sola vira UMA peça fechada
    # (voxel 2 mm sobre a união das camadas) e 50% mais grossa para baixo; a tira entra 6 mm dentro dela
    me = bpy.data.meshes.new('tmp_sola'); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('tmp_sola', me); bpy.context.scene.collection.objects.link(ob)
    m = ob.modifiers.new('rm', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = 0.0018; m.use_smooth_shade = True
    dm = ob.modifiers.new('dec', 'DECIMATE'); dm.ratio = 0.12                    # ~4,5k tri por par de solas
    dg = bpy.context.evaluated_depsgraph_get(); me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    bm = bmesh.new(); bm.from_mesh(me2); bpy.data.meshes.remove(me2); lay = bm.faces.layers.int.new('peca')
    zt = max(v.co.z for v in bm.verts if v.co.x > 0)
    for v in bm.verts:
        if v.co.z < zt - 0.004: v.co.z = zt - 0.004 - (zt - 0.004 - v.co.z) * 1.5
    for _ in range(3):
        novos = {v: v.co * 0.6 + sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) * 0.4 for v in bm.verts if v.link_edges}
        for v, c in novos.items(): v.co = c
    for f in bm.faces: f[lay] = 1; f.smooth = True
    zt = max(v.co.z for v in bm.verts if v.co.x > 0)
    T.Z_SOLA_TOPO = zt - 0.006
    sola_vs = [v.co.copy() for v in bm.verts if v.co.x > 0]
    T.tira(bm, lay, tag=0)                                                          # tira larga (pé esquerdo)
    # a tira nunca passa da borda da sola (29/10: as pontas abriam como asas na vista de frente)
    S = np.array([tuple(c) for c in sola_vs])
    for f in [f for f in bm.faces if f[lay] == 0]:
        for v in f.verts:
            if v.co.x <= 0: continue
            fat = S[np.abs(S[:, 1] - v.co.y) < 0.006]
            if not len(fat): continue
            x0, x1 = fat[:, 0].min() + 0.003, fat[:, 0].max() - 0.003
            v.co.x = min(max(v.co.x, x0), x1)
    # espelha só a tira: as faces novas (tag 0) do lado x>0 viram também do outro pé
    novas = [f for f in bm.faces if f[lay] == 0]
    r = bmesh.ops.duplicate(bm, geom=novas)
    vs = [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]
    for v in vs: v.co.x = -v.co.x
    bmesh.ops.reverse_faces(bm, faces=[g for g in r['geom'] if isinstance(g, bmesh.types.BMFace)])
    T.Z_SOLA_TOPO = 0.012
    return bm

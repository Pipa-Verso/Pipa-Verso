# 29/10/2026 — cabelo do Digo novo, feito do zero (nada do Meshy): careca em cima, cachos escuros em ferradura nas laterais
# e atrás, uns poucos cachos soltos no alto da testa. Base de couro cabeludo (casca colada na pele, cor do cabelo) + cachos
# em hélice. Tudo preso ao osso da cabeça (FaceBind), como as peças de cabelo/boné do catálogo.
import bpy, bmesh, numpy as np, math
from mathutils import Vector

CAB = 'Digo_genies_3_pele'
SEMENTE = 29
CENTRO = np.array([0.0, 0.035, 1.36])


def regiao(p):
    """Peso da área com cabelo: ferradura dos lados e atrás, abaixo da careca, acima/atrás da orelha."""
    d = p - CENTRO
    az = np.degrees(np.arctan2(d[:, 0], -d[:, 1]))          # 0 = frente, ±180 = nuca
    a = np.abs(az)
    z = p[:, 2]
    lado = np.clip((a - 58) / 30, 0, 1)                        # começa na têmpora e engrossa aos poucos para trás
    teto = 1.452 + 0.045 * np.clip((a - 105) / 60, 0, 1)   # atrás o cabelo sobe até o cocuruto         # careca: o cabelo sobe um pouco mais atrás
    alto = np.clip((teto - z) / 0.022, 0, 1)
    # limite de baixo: em cima da orelha (frente/lado) e descendo pela nuca atrás dela
    lim = 1.265 + 0.11 * np.clip((132 - a) / 27, 0, 1)
    baixo = np.clip((z - lim) / 0.018, 0, 1)
    return lado * alto * baixo


def cabeca():
    o = bpy.data.objects[CAB]
    dg = bpy.context.evaluated_depsgraph_get()
    me = o.evaluated_get(dg).to_mesh()
    bm = bmesh.new(); bm.from_mesh(me); bm.normal_update(); bm.verts.ensure_lookup_table()
    o.evaluated_get(dg).to_mesh_clear()
    return o, bm


ESPESSURA = 0.020   # volume do cabelo (m), afina até 0,5 mm na borda


def casca(o, bm, cor):
    """Volume do cabelo: cópia fina (subdividida) da pele da área com cabelo, empurrada pela normal da cabeça — grossa no
    meio e afundando 0,8 mm na pele na borda, então o contorno do cabelo é uma curva lisa, sem degrau nem canto de face."""
    from mathutils.bvhtree import BVHTree
    P = np.array([v.co[:] for v in bm.verts]); w = regiao(P)
    faces = [f for f in bm.faces if max(w[v.index] for v in f.verts) > 0.0 or
             any(w[e.other_vert(v).index] > 0 for v in f.verts for e in v.link_edges)]
    sub = bmesh.new()
    mp = {}
    for f in faces:
        vs = []
        for v in f.verts:
            if v.index not in mp: mp[v.index] = sub.verts.new(v.co)
            vs.append(mp[v.index])
        try: sub.faces.new(vs)
        except ValueError: pass
    bmesh.ops.subdivide_edges(sub, edges=sub.edges[:], cuts=2, use_grid_fill=True)
    bmesh.ops.triangulate(sub, faces=sub.faces[:])
    arv = BVHTree.FromBMesh(bm)
    for v in sub.verts:
        loc, nrm, _, _ = arv.find_nearest(v.co)
        v.co = loc; v.normal = nrm
    Q = np.array([v.co[:] for v in sub.verts]); ww = regiao(Q); ww = ww * ww * (3 - 2 * ww)
    for v, k in zip(sub.verts, ww):
        v.co = v.co + v.normal * (-0.0008 + (ESPESSURA + 0.0008) * k)
    fora = [f for f in sub.faces if max(ww[v.index] for v in f.verts) < 0.01]
    bmesh.ops.delete(sub, geom=fora, context='FACES')
    me = bpy.data.meshes.new('Digo_cabelo_base'); sub.to_mesh(me); sub.free(); me.update(); me.shade_smooth()
    return bpy.data.objects.new('Digo_cabelo_base', me)


def cachos(bm, base, n_alvo=420):
    rng = np.random.default_rng(SEMENTE)
    # nascem na superfície do volume (malha densa), um pouco para dentro
    base.data.update()
    P = np.array([v.co[:] for v in base.data.vertices]); N = np.array([v.normal[:] for v in base.data.vertices])
    from mathutils.bvhtree import BVHTree
    arv = BVHTree.FromBMesh(bm)
    w = np.array([regiao(np.array([arv.find_nearest(Vector(p))[0][:]]))[0] for p in P])
    P = P - N * 0.002
    cand = np.where(w > 0.3)[0]
    # amostra espalhada (disco de Poisson simples, raio 9 mm)
    rng.shuffle(cand); pts = []
    for i in cand:
        if all(np.linalg.norm(P[i] - P[j]) > 0.0060 for j in pts[-800:]): pts.append(i)
        if len(pts) >= n_alvo: break
    # cachos soltos no alto da testa (o Digo tem uns fios ali)
    P0 = np.array([v.co[:] for v in bm.verts]); N0 = np.array([v.normal[:] for v in bm.verts])
    topo = np.where((P0[:, 2] > 1.47) & (np.abs(P0[:, 0]) < 0.05) & (P0[:, 1] < 0.0) & (P0[:, 1] > -0.07))[0]
    rng.shuffle(topo); extras = list(topo[:9])
    P = np.vstack([P, P0[extras]]); N = np.vstack([N, N0[extras]]); w = np.concatenate([w, np.ones(len(extras))])
    extras = list(range(len(P) - len(extras), len(P)))
    verts, faces = [], []
    LADOS, SEG = 6, 12
    for k, i in enumerate(pts + extras):
        solto = k >= len(pts)
        n = Vector(N[i]); base = Vector(P[i]) - n * 0.001
        # mecha do Digo: cai para trás/baixo rente à cabeça, levanta um pouco, ondula e enrola na ponta
        desce = Vector((0.0, 0.45, -1.0))
        t = (desce - n * desce.dot(n)).normalized() if not solto else (Vector((0, -0.3, 1.0)) - n * 0.5).normalized()
        t = (t * 0.90 + n * (0.14 if not solto else 0.6) + Vector(rng.normal(0, 0.12, 3))).normalized()
        lat = n.cross(t).normalized()
        atras = max(0.0, (P[i][1] - 0.03) / 0.12)
        comp = (rng.uniform(0.024, 0.036) + 0.012 * atras) * (0.6 + 0.4 * w[i]) if not solto else rng.uniform(0.022, 0.032)
        amp = rng.uniform(0.003, 0.006); ondas = rng.uniform(0.9, 1.5); fase = rng.uniform(0, 2 * math.pi)
        r_fio = rng.uniform(0.0042, 0.0058) * (0.65 if solto else 1.0)
        enrola = -rng.uniform(0.003, 0.006)   # ponta enrola para dentro (para a cabeça)
        anel0 = len(verts); centros = []
        for s_ in range(SEG + 1):
            u = s_ / SEG
            c = base + t * (comp * u) + lat * (amp * math.sin(fase + ondas * 2 * math.pi * u))
            # ponta enrola (últimos 35 %)
            if u > 0.65:
                q = (u - 0.65) / 0.35; ang = q * math.pi * 1.3
                c += n * (enrola * (1 - math.cos(ang))) + t * (-enrola * 0.6 * math.sin(ang))
            centros.append(c)
        for s_, c in enumerate(centros):
            tg = (centros[min(s_ + 1, SEG)] - centros[max(s_ - 1, 0)]).normalized()
            a_ = tg.orthogonal().normalized(); b_ = tg.cross(a_).normalized()
            rr = r_fio * (1 - 0.7 * (s_ / SEG) ** 1.6)
            for j in range(LADOS):
                th = 2 * math.pi * j / LADOS
                # mecha achatada (1,0 x 0,65): parece tufo de cabelo, não macarrão
                verts.append(list(c + (a_ * math.cos(th) + b_ * math.sin(th) * 0.65) * rr))
        for s_ in range(SEG):
            for j in range(LADOS):
                a0 = anel0 + s_ * LADOS + j; a1 = anel0 + s_ * LADOS + (j + 1) % LADOS
                faces.append([a0, a1, a1 + LADOS, a0 + LADOS])
        ponta = len(verts); verts.append(list(centros[-1] + (centros[-1] - centros[-2]).normalized() * 0.001))
        for j in range(LADOS):
            faces.append([anel0 + SEG * LADOS + j, anel0 + SEG * LADOS + (j + 1) % LADOS, ponta])
    me = bpy.data.meshes.new('Digo_cabelo_cachos'); me.from_pydata(verts, [], faces); me.update(); me.shade_smooth()
    return bpy.data.objects.new('Digo_cabelo_cachos', me), len(pts), len(extras)


def material(nome, cor, rug):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = cor; b.inputs['Roughness'].default_value = rug
    try: b.inputs['Sheen Weight'].default_value = 0.3
    except Exception: pass
    return m


def fazer():
    col = bpy.data.collections.get('Digo_cabelo') or bpy.data.collections.new('Digo_cabelo')
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    for ob in list(col.objects): bpy.data.objects.remove(ob, do_unlink=True)
    o, bm = cabeca()
    cor = (0.045, 0.028, 0.018, 1)
    base = casca(o, bm, cor); cach, n1, n2 = cachos(bm, base)
    bm.free()
    arm = bpy.data.objects['Esq_Digo_genies']
    for ob, mt in ((base, material('Digo_cabelo_base', (0.04, 0.025, 0.017, 1), 0.6)), (cach, material('Digo_cabelo', cor, 0.48))):
        col.objects.link(ob); ob.data.materials.append(mt)
        g = ob.vertex_groups.new(name='FaceBind'); g.add(list(range(len(ob.data.vertices))), 1.0, 'REPLACE')
        ob.parent = arm; md = ob.modifiers.new('Esqueleto', 'ARMATURE'); md.object = arm
    tris = sum(len(p.vertices) - 2 for p in base.data.polygons) + sum(len(p.vertices) - 2 for p in cach.data.polygons)
    return dict(cachos=n1, soltos=n2, triangulos=tris, base_verts=len(base.data.vertices))

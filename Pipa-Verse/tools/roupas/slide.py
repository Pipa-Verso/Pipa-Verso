# 29/10/2026 — chinelo slide refeito (Eduardo: tira entrando no pé e não fechando na sola).
# Sola: a do catálogo (Ref_slide_F) fundida numa peça fechada (voxel + decimate), alargada dos dois lados onde a tira
# desce, topo encostado na planta do pé, mais grossa para baixo. Tira: contorna o pé a FOLGA da pele (raios a partir do
# eixo do pé, empurrada para fora pelo BVH), desce reta dos dois lados e entra ENTRA dentro da sola. Conferência numérica.
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FOLGA = 0.004; ESP = 0.0065; ENTRA = 0.007; Y0, Y1 = -0.122, -0.040; MARGEM = 0.006


def pe():
    o = bpy.data.objects['Corpo_F_6_pele']; me = o.data
    vs = [o.matrix_world @ v.co for v in me.vertices]
    # SÓ o pé esquerdo (x>0, abaixo do joelho): o raio de fora batia no outro pé e puxava tira e sola até o meio
    fs = [tuple(p.vertices) for p in me.polygons if all(vs[i].x > 0.002 and vs[i].z < 0.30 for i in p.vertices)]
    return BVHTree.FromPolygons(vs, fs), np.array([tuple(v) for v in vs])


def largura_pe(P, y):
    s = P[(P[:, 0] > 0) & (np.abs(P[:, 1] - y) < 0.012) & (P[:, 2] < 0.08)]
    return s[:, 0].min(), s[:, 0].max(), s[:, 2].max()


def sola(ref='Ref_slide_F_0_roupa'):
    import tenis_ref as R
    bm = R._bm_de(ref); ped = R._pedacos(bm)
    manter = set(v for c in ped if max(v.co.z for v in c) < 0.025 and (max(v.co.y for v in c) - min(v.co.y for v in c)) > 0.2 for v in c)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in manter], context='VERTS')
    me = bpy.data.meshes.new('tmp_sola'); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('tmp_sola', me); bpy.context.scene.collection.objects.link(ob)
    m = ob.modifiers.new('rm', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = 0.0018
    d = ob.modifiers.new('dec', 'DECIMATE'); d.ratio = 0.12
    dg = bpy.context.evaluated_depsgraph_get(); me2 = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    bm = bmesh.new(); bm.from_mesh(me2); bpy.data.meshes.remove(me2)
    return bm


def montar():
    bvh, P = pe()
    bm = sola(); lay = bm.faces.layers.int.new('peca')
    for f in bm.faces: f[lay] = 1; f.smooth = True
    # 1) sola em placa: cada vertical (célula de 4 mm) vai do fundo -0,028 ao topo +0,0005 (planta do pé), mantendo a
    #    posição relativa — o miolo fundo da fusão (1,2 cm abaixo da borda) some e o pé pisa na sola
    esq = [v for v in bm.verts if v.co.x < 0]; bmesh.ops.delete(bm, geom=esq, context='VERTS')
    from collections import defaultdict
    col = defaultdict(list)
    for v in bm.verts: col[(round(v.co.x / 0.004), round(v.co.y / 0.004))].append(v)
    for vs in col.values():
        z0 = min(v.co.z for v in vs); z1 = max(v.co.z for v in vs)
        for v in vs:
            s = (v.co.z - z0) / (z1 - z0) if z1 - z0 > 0.004 else (1.0 if v.normal.z > 0 else 0.0)
            v.co.z = -0.028 + s * 0.0285
    for _ in range(6):                                                # junta as colunas sem degrau
        novos = {v: v.co * 0.5 + sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) * 0.5 for v in bm.verts if v.link_edges}
        for v, c in novos.items(): v.co.z = c.z
    zt = 0.0005
    # 3) tira (pé esquerdo, x>0): arcos por fatia; paredes com largura alisada ao longo do pé (sem vinco no dedão)
    N, M = 15, 31; Ys = np.linspace(Y0, Y1, N); arcos, XI, XO, XC = [], [], [], []
    for y in Ys:
        x0, x1, _ = largura_pe(P, y); xc = (x0 + x1) / 2; C = Vector((xc, y, zt))
        prof = []
        for a in np.linspace(0, np.pi, M):
            d = Vector((np.cos(a), 0, np.sin(a)))
            h = bvh.ray_cast(C + d * 0.09, -d, 0.1)
            prof.append((h[0] + d * FOLGA) if h[0] is not None else (C + d * 0.03))
        for _ in range(4):
            prof = [prof[0]] + [(prof[k - 1] + prof[k] * 2 + prof[k + 1]) / 4 for k in range(1, M - 1)] + [prof[-1]]
        fat = P[(P[:, 0] > 0) & (np.abs(P[:, 1] - y) < 0.009) & (P[:, 2] < 0.045)]
        XI.append(min([p.x for p in prof if p.z < zt + 0.03 and p.x < xc] + [fat[:, 0].min() - FOLGA]))
        XO.append(max([p.x for p in prof if p.z < zt + 0.03 and p.x > xc] + [fat[:, 0].max() + FOLGA]))
        arcos.append(prof); XC.append(xc)
    XI = np.array(XI); XO = np.array(XO)
    XI = np.minimum.accumulate(XI) * 0 + np.array([XI[max(0, k - 2):k + 3].min() for k in range(N)])      # nunca menor que o vizinho
    XO = np.array([XO[max(0, k - 2):k + 3].max() for k in range(N)])
    for _ in range(3):
        XI = np.convolve(np.pad(XI, 1, mode='edge'), [0.25, 0.5, 0.25], 'valid'); XO = np.convolve(np.pad(XO, 1, mode='edge'), [0.25, 0.5, 0.25], 'valid')
    fora, dentro = [], []
    for j_, y in enumerate(Ys):
        prof = arcos[j_]; xc = XC[j_]
        for k, p in enumerate(prof):                          # transição suave arco → parede (z de 2 a 4 cm)
            w = min(1.0, max(0.0, (zt + 0.040 - p.z) / 0.020)); w = w * w * (3 - 2 * w)
            xw = XI[j_] if p.x < xc else XO[j_]
            prof[k] = Vector((p.x + (xw - p.x) * w if (p.x < xc and xw < p.x) or (p.x >= xc and xw > p.x) else p.x, y, p.z))
        for k, p in enumerate(prof):
            for _ in range(3):
                h = bvh.find_nearest(p)
                if h[0] is not None and (p - h[0]).dot(h[1]) < FOLGA and (p - h[0]).length < 0.03: p = h[0] + h[1] * FOLGA
            prof[k] = p
        ini = Vector((prof[0].x, y, zt - ENTRA)); fim = Vector((prof[-1].x, y, zt - ENTRA))
        prof = [ini] + prof + [fim]
        C = Vector((xc, y, zt)); nrm = []
        for k in range(len(prof)):
            t_ = prof[min(k + 1, len(prof) - 1)] - prof[max(k - 1, 0)]
            n = Vector((t_.z, 0, -t_.x)).normalized()
            if n.dot(prof[k] - C) < 0: n = -n
            nrm.append(n)
        dentro.append([bm.verts.new(p) for p in prof]); fora.append([bm.verts.new(p + n * ESP) for p, n in zip(prof, nrm)])
    K = len(dentro[0])
    for i in range(N - 1):
        for k in range(K - 1):
            bm.faces.new((fora[i][k], fora[i + 1][k], fora[i + 1][k + 1], fora[i][k + 1]))[lay] = 0
            bm.faces.new((dentro[i][k], dentro[i][k + 1], dentro[i + 1][k + 1], dentro[i + 1][k]))[lay] = 0
    for i in (0, N - 1):
        for k in range(K - 1):
            a, b = (fora, dentro) if i == 0 else (dentro, fora)
            bm.faces.new((a[i][k], a[i][k + 1], b[i][k + 1], b[i][k]))[lay] = 0
    for k in (0, K - 1):                                              # fundo das paredes (escondido na sola)
        for i in range(N - 1):
            a, b = (dentro, fora) if k == 0 else (fora, dentro)
            bm.faces.new((a[i][k], a[i + 1][k], b[i + 1][k], b[i][k]))[lay] = 0
    # alisa a sola sem encolher (Taubin: passo + e passo −), só nas faces da sola
    sv_ = [v for v in bm.verts if v.link_faces and all(f[lay] == 1 for f in v.link_faces)]
    for _ in range(8):
        for fator in (0.5, -0.53):
            novos = {v: v.co + (sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges) - v.co) * fator for v in sv_}
            for v, c in novos.items(): v.co = c
    # segurança: nenhum ponto da tira a menos de 2 mm da pele
    for v in bm.verts:
        if not any(f[lay] == 0 for f in v.link_faces): continue
        for _ in range(3):
            h = bvh.find_nearest(v.co)
            if h[0] is not None and (v.co - h[0]).length < 0.03 and (v.co - h[0]).dot(h[1]) < 0.002: v.co = h[0] + h[1] * 0.002
    # alarga a sola até MARGEM além da parede de fora da tira, fatia a fatia (entrada suave fora da tira)
    tv = [v for v in bm.verts if any(f[lay] == 0 for f in v.link_faces)]
    T_ = np.array([tuple(v.co) for v in tv])
    sola_v = [v for v in bm.verts if v not in set(tv)]
    S0 = np.array([tuple(v.co) for v in sola_v])
    for v in sola_v:
        y = v.co.y; yy = max(Y0, min(Y1, y)); tt = T_[np.abs(T_[:, 1] - yy) < 0.004]
        fat = S0[np.abs(S0[:, 1] - y) < 0.004]
        if not len(tt) or not len(fat): continue
        s0, s1 = fat[:, 0].min(), fat[:, 0].max(); c = (s0 + s1) / 2
        w = max(0.0, 1 - max(0.0, max(Y0 - y, y - Y1)) / 0.05); w = w * w * (3 - 2 * w)
        d0 = max(0.0, s0 - (tt[:, 0].min() - MARGEM)) * w; d1 = max(0.0, (tt[:, 0].max() + MARGEM) - s1) * w
        tq = (v.co.x - c) / max(1e-6, (s1 - s0) / 2)
        v.co.x += -d0 * max(0.0, -tq) ** 0.5 + d1 * max(0.0, tq) ** 0.5
    for f in bm.faces: f.smooth = True
    # 4) espelho para o pé direito
    r = bmesh.ops.duplicate(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:])
    for g in r['geom']:
        if isinstance(g, bmesh.types.BMVert): g.co.x = -g.co.x
    bmesh.ops.reverse_faces(bm, faces=[g for g in r['geom'] if isinstance(g, bmesh.types.BMFace)])
    return bm


def conferir(o):
    """Números: tira dentro do pé (mm), ponta da tira fora da sola, vão pé–sola."""
    bvh, P = pe(); me = o.data; lay = me.attributes['peca']
    tira = set(); sola = []
    for p in me.polygons:
        (tira.update(p.vertices) if lay.data[p.index].value == 0 else sola.append(p))
    V = [o.matrix_world @ v.co for v in me.vertices]
    sv = sorted({i for p in sola for i in p.vertices}); idx = {i: k for k, i in enumerate(sv)}
    sb = BVHTree.FromPolygons([V[i] for i in sv], [tuple(idx[i] for i in p.vertices) for p in sola])
    pior_pe = 0.0
    for i in tira:
        h = bvh.find_nearest(V[i])
        if h[0] is not None and (V[i] - h[0]).length < 0.03: pior_pe = min(pior_pe, (V[i] - h[0]).dot(h[1]))
    zt = max(V[i].z for i in sv); baixos = [i for i in tira if V[i].z < zt - 0.004]
    fora_sola = 0
    for i in baixos:                                  # dentro = tem sola acima E abaixo do ponto (paridade de raio)
        up = sb.ray_cast(V[i], Vector((0, 0, 1)), 0.1); dn = sb.ray_cast(V[i], Vector((0, 0, -1)), 0.1)
        if up[0] is None or dn[0] is None: fora_sola += 1
    vao = []
    for x in np.linspace(0.04, 0.09, 6):
        for y in np.linspace(-0.15, 0.04, 10):
            a = bvh.ray_cast(Vector((x, y, 0.2)), Vector((0, 0, -1)), 0.5); b = sb.ray_cast(Vector((x, y, 0.2)), Vector((0, 0, -1)), 0.5)
            if a[0] is not None and b[0] is not None and a[0].z < 0.02: vao.append(a[0].z - b[0].z)
    return dict(tira_no_pe_mm=round(-pior_pe * 1000, 1), pontas_fora_da_sola=fora_sola, de=len(baixos),
                vao_pe_sola_mm=(round(min(vao) * 1000, 1), round(max(vao) * 1000, 1)) if vao else None)

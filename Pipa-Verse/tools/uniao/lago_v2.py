# Lago v2 (05/10/2026, pedido do Eduardo: "bordas serrilhadas, pedras muito pequenas, não parece lago de verdade").
# Roda na fila do Blender da cidade DEPOIS de exec(terreno_ruas.py) e exec(lago_floresta.py) (usa altura_lago, lago_dn, LAGO_*, AGUA_Z, mat_textura, col...).
# 1) Margem: malha POLAR (anéis seguindo o contorno do lago, dn constante) de dn 0 a 1,5 -> a linha d'água e a troca de material ficam curvas lisas.
#    A grade de 1 m (Chao_lago) perde as faces dentro de dn < 1,42; o anel externo da malha polar fica 3 cm abaixo (sem fresta nem z-fighting).
#    Materiais: lodo (submerso), areia molhada (faixa da linha d'água), grama.
# 2) Água: disco polar denso (anéis a ~1,5 m, segmentos a ~1,5 m) para as ondas do shader no Unity.
# 3) Pedras: matacões de 1,5 a 6 m em grupos na margem (meio enterrados / meio submersos) + pedras médias em volta; 10 formas.
# NÃO salva o .blend (só depois da aprovação).
import bpy, bmesh, math, random
import numpy as np
from mathutils import Vector, Matrix, noise

def P(th, r):
    k = 1 + 0.13 * math.sin(3 * th + 0.8) + 0.08 * math.sin(5 * th + 2.3) + 0.05 * math.sin(8 * th + 1.1)
    lx, ly = LAGO_R[0] * r * k * math.cos(th), LAGO_R[1] * r * k * math.sin(th)
    c_, s_ = math.cos(LAGO_ROT), math.sin(LAGO_ROT)
    return LAGO_C[0] + lx * c_ - ly * s_, LAGO_C[1] + lx * s_ + ly * c_

def malha_polar(nome, rings, nseg, zfun, mats=None, matfun=None, matanel=None):
    V = [(LAGO_C[0], LAGO_C[1], zfun(LAGO_C[0], LAGO_C[1], 0.0))]; F = []; MI = []
    for ri, r in enumerate(rings[1:]):
        for s in range(nseg):
            th = 2 * math.pi * s / nseg; x, y = P(th, r); V.append((x, y, zfun(x, y, r)))
    def idx(ri, s): return 1 + ri * nseg + (s % nseg)
    for s in range(nseg): F.append((0, idx(0, s), idx(0, s + 1)))
    for ri in range(len(rings) - 2):
        for s in range(nseg): F.append((idx(ri, s), idx(ri + 1, s), idx(ri + 1, s + 1), idx(ri, s + 1)))
    me = bpy.data.meshes.new(nome); me.from_pydata(V, [], F)
    if mats:
        for m in mats: me.materials.append(m)
        mi = [matanel(rings[1])] * nseg
        for ri in range(len(rings) - 2): mi += [matanel(0.5 * (rings[ri + 1] + rings[ri + 2]))] * nseg
        me.polygons.foreach_set("material_index", mi)
    me.validate(); me.update()
    co = np.array([v.co[:2] for v in me.vertices]) / 4.0; li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li)
    me.uv_layers.new(name="UVMap").data.foreach_set("uv", co[li].astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    return me

def lago_v2():
    ter = bpy.data.collections["Terreno_cidade"]; lago = bpy.data.collections["Lago"]
    grama = bpy.data.materials["Grama_campo"]; lodo = bpy.data.materials["Lodo_lago"]
    areia = mat_textura("Areia_margem", "terra", 2.0); areia.diffuse_color = (0.62, 0.52, 0.40, 1)
    bs = areia.node_tree.nodes.get("Principled BSDF")
    if bs and not any(x.bl_idname == "ShaderNodeMix" for x in areia.node_tree.nodes):
        tex = [x for x in areia.node_tree.nodes if x.bl_idname == "ShaderNodeTexImage" and x.image and "_cor" in x.image.name][0]
        mix = areia.node_tree.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1.0
        areia.node_tree.links.new(tex.outputs[0], mix.inputs[6]); mix.inputs[7].default_value = (1.0, 0.9, 0.72, 1); areia.node_tree.links.new(mix.outputs[2], bs.inputs["Base Color"])
        bs.inputs["Roughness"].default_value = 0.55
    for x in areia.node_tree.nodes:
        if x.bl_idname == "ShaderNodeMix": x.inputs[7].default_value = (1.0, 0.9, 0.72, 1)
    # 1a) grade de 1 m sem o miolo do lago
    ob = bpy.data.objects["Chao_lago"]; me = ob.data
    bm = bmesh.new(); bm.from_mesh(me)
    tira = [f for f in bm.faces if all(lago_dn(v.co.x, v.co.y) < 1.42 for v in f.verts)]
    bmesh.ops.delete(bm, geom=tira, context='FACES')
    for f in bm.faces: f.material_index = 0
    bm.to_mesh(me); bm.free(); me.update()
    # 1a') grade grossa (4 m) da cidade: sem lodo em degraus no canal do riacho
    mg = bpy.data.objects["Chao_grama_cidade"].data; mg.polygons.foreach_set("material_index", [0] * len(mg.polygons)); mg.update()
    # 1b) margem polar
    rings = [0.0] + [0.1 * i for i in range(1, 9)] + list(np.round(np.arange(0.85, 1.501, 0.01), 3)) + [1.135, 1.25]
    rings = sorted(set(round(x, 3) for x in rings))
    def zt(x, y, r):
        z = altura_lago(x, y)
        return z - 0.03 if r >= 1.45 else z
    def ma_(r):                                 # a linha d'agua fica em dn 1,14-1,15 (medido em altura_lago); faixas por anel = bordas lisas
        if r < 1.135: return 1                  # lodo (submerso)
        if r < 1.25: return 2                   # areia molhada / cascalho
        return 0                                # grama
    velho = bpy.data.objects.get("Chao_lago_margem")
    if velho: bpy.data.objects.remove(velho, do_unlink=True)
    m2 = malha_polar("Chao_lago_margem", rings, 1000, zt, [grama, lodo, areia], matanel=ma_)
    ter.objects.link(bpy.data.objects.new("Chao_lago_margem", m2))
    # 2) água densa
    agua_mat = bpy.data.materials["Agua_lago_real"]
    ob_a = bpy.data.objects["Lago_agua"]; old = ob_a.data
    ra = [0.0] + list(np.round(np.arange(0.02, 1.3201, 0.02), 3))
    ma = malha_polar("Lago_agua", ra, 360, lambda x, y, r: AGUA_Z); ma.materials.append(agua_mat)
    ob_a.data = ma; bpy.data.meshes.remove(old)
    # 3) pedras
    rnd = random.Random(21); pedra = mat_textura("Pedra_rocha", "rocha", 3.0)
    variantes = []
    for v in range(10):
        b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=4, radius=1.0)
        sem = Vector((v * 3.7, v * 1.3, v * 2.9)); ax, ay, az = rnd.uniform(1.0, 1.5), rnd.uniform(0.8, 1.15), rnd.uniform(0.5, 0.85)
        for vert in b.verts:
            p = vert.co.copy()
            d = 1 + 0.28 * noise.noise(p * 0.9 + sem) + 0.14 * noise.noise(p * 2.4 + sem) + 0.06 * abs(noise.noise(p * 5.0 + sem)) + 0.025 * noise.noise(p * 11.0 + sem)
            d = max(0.78, min(1.32, d))           # sem pontas finas (ponta num matacao na 1a versao)
            vert.co = Vector((p.x * d * ax, p.y * d * ay, p.z * d * az))
        # facetas planas (rocha quebrada): corta 3 planos aleatórios e achata o que passa deles
        for _ in range(7):
            n = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.4, 1))).normalized(); lim = rnd.uniform(0.42, 0.72)
            for vert in b.verts:
                h = vert.co.dot(n)
                if h > lim: vert.co -= n * (h - lim)
        variantes.append(b)
    todas = bmesh.new(); n_g = 0; n_m = 0
    def por(x, y, s, afunda):
        nonlocal todas
        z = hh(x, y)
        if z is None: return False
        base = min(z, AGUA_Z + 0.1) if lago_dn(x, y) < 1.14 else z
        t = variantes[rnd.randrange(10)].copy()
        rot = Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-0.25, 0.25), 4, 'X')
        bmesh.ops.transform(t, matrix=Matrix.Translation((x, y, base - afunda * s)) @ rot @ Matrix.Scale(s, 4), verts=t.verts)
        m_ = bpy.data.meshes.new("_p"); t.to_mesh(m_); t.free(); todas.from_mesh(m_); bpy.data.meshes.remove(m_)
        return True
    # grupos de matacões na margem
    for g in range(24):                         # matacoes na beira real (linha d'agua em dn ~1,15)
        th = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(1.10, 1.30); cx, cy = P(th, r)
        if riacho_dist(cx, cy) < 12: continue
        for k in range(rnd.randint(2, 5)):
            s = rnd.uniform(3.0, 5.0) if k else rnd.uniform(4.5, 7.0)
            if g % 6 == 0 and k == 0: s = rnd.uniform(8.0, 10.0)
            if por(cx + rnd.uniform(-7, 7), cy + rnd.uniform(-7, 7), s, rnd.uniform(0.3, 0.42)): n_g += 1
        for k in range(rnd.randint(4, 8)):       # pedras medias em volta do grupo
            if por(cx + rnd.uniform(-12, 12), cy + rnd.uniform(-12, 12), rnd.uniform(1.0, 2.5), 0.35): n_m += 1
    # algumas pedras dentro d'água, perto da margem (aparecem acima da superfície)
    for k in range(10):
        th = rnd.uniform(0, 2 * math.pi); x, y = P(th, rnd.uniform(1.0, 1.1))
        if por(x, y, rnd.uniform(2.5, 4.5), 0.25): n_g += 1
    ob_p = bpy.data.objects["Pedras_lago"]; oldp = ob_p.data
    mp = bpy.data.meshes.new("Pedras_lago"); todas.to_mesh(mp); todas.free(); mp.materials.append(pedra)
    mp.polygons.foreach_set("use_smooth", [True] * len(mp.polygons))
    # UV de caixa: cada face projeta no plano do eixo dominante da sua normal (sem listras nas faces em pe)
    co = np.empty(len(mp.vertices) * 3, np.float32); mp.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    li = np.empty(len(mp.loops), np.int32); mp.loops.foreach_get("vertex_index", li); p_ = co[li]
    pn = np.empty(len(mp.polygons) * 3, np.float32); mp.polygons.foreach_get("normal", pn); pn = pn.reshape(-1, 3)
    lt = np.empty(len(mp.polygons), np.int32); mp.polygons.foreach_get("loop_total", lt); ax = np.repeat(np.abs(pn).argmax(1), lt)
    u = np.where(ax == 0, p_[:, 1], p_[:, 0]); v = np.where(ax == 2, p_[:, 1], p_[:, 2])
    mp.uv_layers.new(name="UVMap").data.foreach_set("uv", (np.stack([u, v], 1) / 3.0).astype(np.float32).ravel())
    ob_p.data = mp; bpy.data.meshes.remove(oldp)
    for b in variantes: b.free()
    print("lago v2: margem", len(m2.polygons), "faces; água", len(ma.polygons), "faces; matacões", n_g, "pedras médias", n_m, "; tris pedras", sum(len(p.vertices) - 2 for p in mp.polygons))

lago_v2()

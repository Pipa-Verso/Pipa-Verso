# Lago realista atrás da Vila (sudoeste) + floresta densa em toda a área vazia de grama e no morro (blocos fundidos).
# Roda DEPOIS de terreno_ruas.py (usa altura, BAIRROS, RUAS, CIDADE, dist_*, ss, ruido, mat_textura, col, limpa).
import bpy, bmesh, math, random, os
import numpy as np
from mathutils import Vector, Matrix, noise
LAGO_C = (-112.0, -232.0); LAGO_R = (92.0, 58.0); LAGO_ROT = math.radians(-8)
AGUA_Z = -0.42
VILA_RET = (-152.0, 152.0, -125.0, 138.0)
RIACHO = [(-150, -478), (-162, -430), (-146, -385), (-128, -345), (-118, -312), (-116, -290)]   # desce do morro (sul) e entra no lago

def lago_dn(x, y):
    """Distância normalizada à margem (0 = centro, 1 = margem), com contorno irregular."""
    dx, dy = x - LAGO_C[0], y - LAGO_C[1]
    c, s = math.cos(-LAGO_ROT), math.sin(-LAGO_ROT); lx, ly = dx * c - dy * s, dx * s + dy * c
    th = math.atan2(ly / LAGO_R[1], lx / LAGO_R[0])
    k = 1 + 0.13 * math.sin(3 * th + 0.8) + 0.08 * math.sin(5 * th + 2.3) + 0.05 * math.sin(8 * th + 1.1)
    return math.hypot(lx / LAGO_R[0], ly / LAGO_R[1]) / k

def riacho_dist(x, y):
    best = 1e9
    for a, b in zip(RIACHO[:-1], RIACHO[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uy = (b[0] - a[0]) / L, (b[1] - a[1]) / L
        t = max(0, min(L, (x - a[0]) * ux + (y - a[1]) * uy)); best = min(best, math.hypot(x - a[0] - ux * t, y - a[1] - uy * t))
    return best

ZONA_LAGO = (-264.0, 40.0, -332.0, -124.0)   # campo aberto em volta do lago (alinhado à grade de 4 m)
def dist_cidade(x, y):
    return min(dist_ret(x, y, CIDADE), dist_ret(x, y, ZONA_LAGO))

def altura_lago(x, y):
    """Terreno com o lago: leito afundado, margem suave, campo em volta e morro recuado atrás do lago."""
    if dentro(x, y, LAJE_PISO, -2.0): return -0.9
    d = dist_cidade(x, y)
    h = CHAO_Z + 0.25 * ruido(x, y, 30, 2.2) * ss(0, 40, dist_ret(x, y, CIDADE)) * ss(0, 20, min(x - ZONA_LAGO[0], ZONA_LAGO[1] - x, y - ZONA_LAGO[2], ZONA_LAGO[3] - y)) if dentro(x, y, ZONA_LAGO) else CHAO_Z
    if d > 8: h = CHAO_Z + 58 * ss(8, 150, d) * (0.85 + 0.3 * ruido(x, y, 80, 3.1)) + 4 * ruido(x, y, 22, 5.7) * ss(8, 60, d)
    dn = lago_dn(x, y)
    if dn < 1.35:
        fundo = AGUA_Z - 0.25 - 3.6 * ss(0.0, 0.85, 1 - dn)                  # leito: raso na margem, ~4 m no meio
        borda = CHAO_Z + 0.1 * ruido(x, y, 9, 1.7)
        h = fundo if dn < 1.0 else fundo + (borda - fundo) * ss(1.0, 1.35, dn)
    rd = riacho_dist(x, y)
    if rd < 6 and dn > 0.95:
        h = min(h, h - 0.9 * (1 - ss(1.5, 6, rd)))                            # canal do riacho
    return h

def etapa_terreno_lago():
    global altura
    altura = altura_lago
    c = col("Terreno_cidade"); limpa(c)
    X0, Y0, CEL = -552.0, -480.0, 4.0; NXc, NYc = 413, 308
    xs = X0 + CEL * np.arange(NXc + 1); ys = Y0 + CEL * np.arange(NYc + 1)
    H = np.empty((NYc + 1, NXc + 1), np.float32)
    for i, y in enumerate(ys):
        for j, x in enumerate(xs): H[i, j] = altura_lago(float(x), float(y))
    np.save(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.npy"), H)
    V = [(float(xs[j]), float(ys[i]), float(H[i, j])) for i in range(NYc + 1) for j in range(NXc + 1)]
    F = []; MI = []
    for i in range(NYc):
        for j in range(NXc):
            cx, cy = xs[j] + 2, ys[i] + 2
            if ZONA_LAGO[0] < cx < ZONA_LAGO[1] and ZONA_LAGO[2] < cy < ZONA_LAGO[3]: continue     # vai na malha fina
            a = i * (NXc + 1) + j; F.append((a, a + 1, a + NXc + 2, a + NXc + 1))
            zmin = min(H[i, j], H[i, j + 1], H[i + 1, j], H[i + 1, j + 1])
            MI.append(1 if zmin < AGUA_Z + 0.05 else 0)                         # leito do lago = lodo
    me = bpy.data.meshes.new("Chao_grama_cidade"); me.from_pydata(V, [], F)
    me.materials.append(mat_textura("Grama_campo", "grama", 4.0))
    lodo = mat_textura("Lodo_lago", "terra", 3.0)
    lodo.diffuse_color = (0.30, 0.17, 0.13, 1); n = lodo.node_tree.nodes
    if not any(x.bl_idname == "ShaderNodeMix" for x in n):
        tex = [x for x in n if x.bl_idname == "ShaderNodeTexImage" and x.image and "_cor" in x.image.name][0]; bs = n["Principled BSDF"]
        mix = n.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1.0
        lodo.node_tree.links.new(tex.outputs[0], mix.inputs[6]); mix.inputs[7].default_value = (0.85, 0.55, 0.45, 1); lodo.node_tree.links.new(mix.outputs[2], bs.inputs["Base Color"])
    me.materials.append(lodo)
    me.polygons.foreach_set("material_index", MI); me.validate(); me.update()
    uv = me.uv_layers.new(name="UVMap"); co = np.array([v.co[:2] for v in me.vertices]) / 4.0
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); uv.data.foreach_set("uv", co[li].astype(np.float32).ravel())
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    c.objects.link(bpy.data.objects.new("Chao_grama_cidade", me))
    # malha fina (1 m) do lago e do campo em volta: margem curva
    x0, x1, y0, y1 = ZONA_LAGO; nx_ = int(x1 - x0); ny_ = int(y1 - y0)
    Vf = [(x0 + j, y0 + i, altura_lago(x0 + j, y0 + i)) for i in range(ny_ + 1) for j in range(nx_ + 1)]
    Ff = []; MIf = []
    for i in range(ny_):
        for j in range(nx_):
            a = i * (nx_ + 1) + j; Ff.append((a, a + 1, a + nx_ + 2, a + nx_ + 1))
            zm = (Vf[a][2] + Vf[a + 1][2] + Vf[a + nx_ + 1][2] + Vf[a + nx_ + 2][2]) / 4
            MIf.append(1 if zm < AGUA_Z + 0.12 else 0)
    mf = bpy.data.meshes.new("Chao_lago"); mf.from_pydata(Vf, [], Ff)
    for m in me.materials: mf.materials.append(m)
    mf.polygons.foreach_set("material_index", MIf); mf.validate(); mf.update()
    cof = np.array([v.co[:2] for v in mf.vertices]) / 4.0; lif = np.empty(len(mf.loops), np.int32); mf.loops.foreach_get("vertex_index", lif)
    mf.uv_layers.new(name="UVMap").data.foreach_set("uv", cof[lif].astype(np.float32).ravel())
    mf.polygons.foreach_set("use_smooth", [True] * len(mf.polygons))
    c.objects.link(bpy.data.objects.new("Chao_lago", mf))
    print("terreno com lago:", len(V), "vértices; altura", round(float(H.min()), 2), "a", round(float(H.max()), 2))

def hh(x, y):
    if dentro(x, y, ZONA_LAGO): return altura_lago(x, y)
    H = HGRID; X0, Y0, CEL = -552.0, -480.0, 4.0
    j = (x - X0) / CEL; i = (y - Y0) / CEL; i0 = int(i); j0 = int(j); ti = i - i0; tj = j - j0
    if i0 < 0 or j0 < 0 or i0 >= H.shape[0] - 1 or j0 >= H.shape[1] - 1: return None
    return float((H[i0, j0] * (1 - tj) + H[i0, j0 + 1] * tj) * (1 - ti) + (H[i0 + 1, j0] * (1 - tj) + H[i0 + 1, j0 + 1] * tj) * ti)

def mat_simples(nome, cor, rough, alpha=1.0, metal=0.0):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome); m.use_nodes = True; bs = m.node_tree.nodes["Principled BSDF"]
    bs.inputs["Base Color"].default_value = (*cor, 1); bs.inputs["Roughness"].default_value = rough; bs.inputs["Metallic"].default_value = metal
    bs.inputs["Alpha"].default_value = alpha; m.diffuse_color = (*cor, alpha); m.roughness = rough
    if "IOR" in bs.inputs: bs.inputs["IOR"].default_value = 1.33
    if alpha < 1: m.surface_render_method = 'BLENDED'; m.use_backface_culling = False
    return m

def etapa_lago():
    global HGRID
    HGRID = np.load(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.npy"))
    c = col("Lago"); limpa(c); rnd = random.Random(5)
    agua = mat_simples("Agua_lago_real", (0.04, 0.16, 0.26), 0.02, 0.86)
    # superfície da água: disco irregular um pouco maior que a margem (o terreno acima da água esconde o excesso)
    n = 96; V = [(LAGO_C[0], LAGO_C[1], AGUA_Z)]
    for i in range(n):
        th = 2 * math.pi * i / n; r = 1.32
        k = 1 + 0.13 * math.sin(3 * th + 0.8) + 0.08 * math.sin(5 * th + 2.3) + 0.05 * math.sin(8 * th + 1.1)
        lx, ly = LAGO_R[0] * r * k * math.cos(th), LAGO_R[1] * r * k * math.sin(th)
        c_, s_ = math.cos(LAGO_ROT), math.sin(LAGO_ROT); V.append((LAGO_C[0] + lx * c_ - ly * s_, LAGO_C[1] + lx * s_ + ly * c_, AGUA_Z))
    F = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)]
    me = bpy.data.meshes.new("Lago_agua"); me.from_pydata(V, [], F); me.materials.append(agua); me.update()
    c.objects.link(bpy.data.objects.new("Lago_agua", me))
    # riacho: fita de água no fundo do canal
    Vr = []; Fr = []
    pts = []
    for a, b in zip(RIACHO[:-1], RIACHO[1:]):
        for t in np.linspace(0, 1, 12, endpoint=False): pts.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    pts.append(RIACHO[-1])
    for k, (x, y) in enumerate(pts):
        a = pts[min(k + 1, len(pts) - 1)]; p = pts[max(k - 1, 0)]; dx, dy = a[0] - p[0], a[1] - p[1]; L = math.hypot(dx, dy) or 1
        nx, ny = -dy / L, dx / L; w = 1.2 + 0.6 * math.sin(k * 0.7)
        z = max(AGUA_Z, (hh(x, y) or 0) + 0.18)
        Vr += [(x + nx * w, y + ny * w, z), (x - nx * w, y - ny * w, z)]
        if k: Fr.append((2 * k - 2, 2 * k - 1, 2 * k + 1, 2 * k))
    me = bpy.data.meshes.new("Riacho_agua"); me.from_pydata(Vr, [], Fr); me.materials.append(agua); me.update()
    c.objects.link(bpy.data.objects.new("Riacho_agua", me))
    # pedras: variantes de rocha (icosfera deformada por ruído), meio enterradas na margem e no campo
    pedra = mat_textura("Pedra_margem", "pedra", 2.0)
    variantes = []
    for v in range(6):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
        sem = Vector((v * 3.1, v * 1.7, v * 2.3))
        for vert in bm.verts:
            d = 1 + 0.32 * noise.noise(vert.co * 1.3 + sem) + 0.12 * noise.noise(vert.co * 3.1 + sem)
            vert.co = Vector((vert.co.x * d * 1.25, vert.co.y * d, vert.co.z * d * 0.62))
        variantes.append(bm)
    todas = bmesh.new(); npd = 0; tent = 0
    while npd < 170 and tent < 6000:
        tent += 1
        x = rnd.uniform(LAGO_C[0] - 140, LAGO_C[0] + 120); y = rnd.uniform(LAGO_C[1] - 100, LAGO_C[1] + 95)
        dn = lago_dn(x, y)
        perto = 0.92 < dn < 1.45
        if not perto and rnd.random() > 0.12: continue
        if dentro(x, y, VILA_RET, 6): continue
        z = hh(x, y)
        if z is None: continue
        s = rnd.uniform(0.5, 1.4) if perto else rnd.uniform(0.6, 2.4)
        tmp = variantes[rnd.randrange(6)].copy()
        bmesh.ops.transform(tmp, matrix=Matrix.Translation((x, y, z - 0.35 * s)) @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Scale(s, 4), verts=tmp.verts)
        m2 = bpy.data.meshes.new("_p"); tmp.to_mesh(m2); tmp.free(); todas.from_mesh(m2); bpy.data.meshes.remove(m2); npd += 1
    me = bpy.data.meshes.new("Pedras_lago"); todas.to_mesh(me); todas.free(); me.materials.append(pedra)
    for p in me.polygons: p.use_smooth = True
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); p_ = co[li]
    me.uv_layers.new(name="UVMap").data.foreach_set("uv", (np.stack([p_[:, 0] + p_[:, 2] * 0.5, p_[:, 1] + p_[:, 2] * 0.5], 1) / 2.0).astype(np.float32).ravel())
    c.objects.link(bpy.data.objects.new("Pedras_lago", me))
    for b in variantes: b.free()
    print("lago: água, riacho e", npd, "pedras")

def etapa_floresta():
    """Floresta densa: toda a grama vazia dentro da cidade + morro. Fora de bairros, ruas (+6 m), Vila, lago e seu campo aberto."""
    global HGRID
    HGRID = np.load(os.path.join(RAIZ, "tools", "uniao", "terreno_altura.npy"))
    c = col("Arvores_morro"); limpa(c); rnd = random.Random(9)
    leves = []
    for base, alvo in (("ArvGLB_copa", 700), ("ArvGLB_folhas", 900)):
        nome = base + "_floresta"
        if bpy.data.meshes.get(nome): leves.append(bpy.data.meshes[nome]); continue
        src = next((m for m in bpy.data.meshes if m.name.split(".")[0] == base), None)
        if src is None: continue
        tmp = bpy.data.objects.new("tmp_dec", src.copy()); bpy.context.scene.collection.objects.link(tmp)
        md = tmp.modifiers.new("d", 'DECIMATE'); md.ratio = min(1.0, alvo / max(1, len(src.polygons)))
        bpy.context.view_layer.update(); ev = tmp.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = bpy.data.meshes.new_from_object(ev); me.name = nome; dados = tmp.data
        bpy.data.objects.remove(tmp, do_unlink=True); bpy.data.meshes.remove(dados); leves.append(me)
    bms = []
    for me in leves:
        b = bmesh.new(); b.from_mesh(me); bms.append(b)
    off = [0, len(leves[0].materials)]
    # grade com espaçamento ~7 m e jitter: floresta fechada
    pts = []
    passo = 7.0
    y = -475.0
    while y < 755:
        x = -547.0 + (rnd.random() * passo)
        while x < 1095:
            px, py = x + rnd.uniform(-2.5, 2.5), y + rnd.uniform(-2.5, 2.5)
            x += passo
            if any(dentro(px, py, r[:4], 6) for r in BAIRROS.values()): continue
            if dentro(px, py, VILA_RET, 8): continue
            if any(dist_polilinha(px, py, p)[0] < PISTA + CALC + 6 for p, a, b in RUAS.values()): continue
            dn = lago_dn(px, py)
            if dn < 1.6: continue                                          # margem e campo aberto do lago
            if riacho_dist(px, py) < 7: continue
            z = hh(px, py)
            if z is None: continue
            pts.append((px, py, z))
        y += passo * 0.866
    blocos = {}
    for (x, y, z) in pts:
        k = (int((x + 552) // 120), int((y + 480) // 120)); blocos.setdefault(k, []).append((x, y, z))
    nb = 0
    for k, arvs in blocos.items():
        bm = bmesh.new()
        for (x, y, z) in arvs:
            q = rnd.randrange(len(bms)); s = rnd.uniform(0.85, 1.45)
            tb = bms[q].copy()
            if off[q]:
                for f in tb.faces: f.material_index += off[q]
            bmesh.ops.transform(tb, matrix=Matrix.Translation((x, y, z - 0.15)) @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z') @ Matrix.Scale(s, 4), verts=tb.verts)
            m2 = bpy.data.meshes.new("_t"); tb.to_mesh(m2); tb.free(); bm.from_mesh(m2); bpy.data.meshes.remove(m2)
        me = bpy.data.meshes.new(f"Floresta_{k[0]}_{k[1]}"); bm.to_mesh(me); bm.free()
        for L_ in leves:
            for m in L_.materials: me.materials.append(m)
        c.objects.link(bpy.data.objects.new(me.name, me)); nb += 1
    for b in bms: b.free()
    print("floresta:", len(pts), "árvores em", nb, "blocos; faces ≈", sum(len(o.data.polygons) for o in c.objects))

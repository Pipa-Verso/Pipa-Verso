# 18/10/2026 — Missão 2.5, resenha na laje do Digo (Bíblia: "os três comem, consertam o papel rasgado"): os objetos do lanche,
# medidas reais e PBR (LEI: proibido low poly; objetos sólidos — nada entra em nada).
#   Engradado de plástico (47 × 33 × 30 cm) virado de boca para baixo = mesinha
#   Garrafa PET de 2 L de um guaraná fictício (Ø 10,5 cm × 33 cm), 60% cheia, tampa com serrilha, rótulo rotulo_guarana.png
#   3 copos plásticos de 200 ml (Ø 7,3 cm em cima, 4,6 cm embaixo, 8,4 cm, estrias), 2 com guaraná
#   Saco de pão de papel kraft (18 × 11 × 26 cm, boca dobrada) com 2 pães franceses aparecendo + 1 pão em cima do engradado
# Gera cenarios/vila/Resenha_Laje.blend (Blender visível pela fila tools/historia/cap2/resenha/fila).
import bpy, bmesh, math, os, random
from mathutils import Vector, noise

AQUI = r"D:\Pipa Verse\Pipa-Verse\tools\historia\cap2\resenha"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\vila\Resenha_Laje.blend"
random.seed(18)

# ---------------------------------------------------------------- limpar
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
for m in list(bpy.data.materials): bpy.data.materials.remove(m)
col = bpy.data.collections.new("Resenha_Laje"); bpy.context.scene.collection.children.link(col)


def objeto(nome, bm, mat=None, pai=None, suave=True):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); col.objects.link(o)
    if suave:
        for p in me.polygons: p.use_smooth = True
    if mat: me.materials.append(mat)
    if pai: o.parent = pai
    return o


def mod(o, tipo, **kw):
    m = o.modifiers.new(tipo.lower(), tipo)
    for k, v in kw.items(): setattr(m, k, v)
    return m


# ---------------------------------------------------------------- materiais (Principled BSDF)
def mat_base(nome, cor, rough=0.5, metal=0.0, trans=0.0, ior=1.45, alpha=1.0):
    m = bpy.data.materials.new(nome); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal; b.inputs["IOR"].default_value = ior
    b.inputs["Transmission Weight"].default_value = trans; b.inputs["Alpha"].default_value = alpha
    if alpha < 1:
        m.surface_render_method = "BLENDED"   # transparência por alfa: é o que o glTF/Unity leem (transmissão sai branca no EEVEE)
    return m, b


def bump(m, b, escala, forca, distancia=0.002, cor2=None, mistura=None):
    nt = m.node_tree; tc = nt.nodes.new("ShaderNodeTexCoord"); nz = nt.nodes.new("ShaderNodeTexNoise")
    nz.inputs["Scale"].default_value = escala; nz.inputs["Detail"].default_value = 8.0
    nt.links.new(tc.outputs["Object"], nz.inputs["Vector"])
    bp = nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = forca; bp.inputs["Distance"].default_value = distancia
    nt.links.new(nz.outputs["Fac"], bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"], b.inputs["Normal"])
    if cor2 is not None:
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"
        cr = nt.nodes.new("ShaderNodeValToRGB"); nt.links.new(nz.outputs["Fac"], cr.inputs["Fac"])
        cr.color_ramp.elements[0].position, cr.color_ramp.elements[1].position = mistura or (0.35, 0.65)
        cr.color_ramp.elements[0].color = (*b.inputs["Base Color"].default_value[:3], 1); cr.color_ramp.elements[1].color = (*cor2, 1)
        nt.links.new(cr.outputs["Color"], b.inputs["Base Color"])


M_PLAST_CRATE, b = mat_base("Engradado_Plastico", (0.62, 0.05, 0.04), rough=0.42); bump(M_PLAST_CRATE, b, 900, 0.08, 0.0005, (0.55, 0.04, 0.035))
M_PET, b = mat_base("PET_Transparente", (0.85, 0.93, 0.90), rough=0.05, ior=1.57, alpha=0.18)
M_GUARANA, b = mat_base("Guarana_Liquido", (0.42, 0.16, 0.02), rough=0.03, ior=1.34, alpha=0.82)
M_TAMPA, b = mat_base("Tampa_Plastico_Verde", (0.03, 0.30, 0.10), rough=0.35); bump(M_TAMPA, b, 1500, 0.05, 0.0002)
M_COPO, b = mat_base("Copo_Descartavel", (0.93, 0.95, 0.96), rough=0.15, ior=1.49, alpha=0.30)
M_KRAFT, b = mat_base("Papel_Kraft", (0.40, 0.24, 0.11), rough=0.85); bump(M_KRAFT, b, 260, 0.25, 0.0008, (0.34, 0.20, 0.09), (0.3, 0.7))
M_PAO, b = mat_base("Pao_Frances_Casca", (0.55, 0.29, 0.08), rough=0.55); bump(M_PAO, b, 110, 0.35, 0.0015, (0.42, 0.20, 0.05), (0.25, 0.75))
M_PESTANA, b = mat_base("Pao_Frances_Pestana", (0.80, 0.58, 0.30), rough=0.7); bump(M_PESTANA, b, 180, 0.4, 0.001, (0.70, 0.46, 0.20))
M_ROT = bpy.data.materials.new("Rotulo_Guarana_Do_Alto"); M_ROT.use_nodes = True
_b = M_ROT.node_tree.nodes["Principled BSDF"]; _b.inputs["Roughness"].default_value = 0.28
_tx = M_ROT.node_tree.nodes.new("ShaderNodeTexImage"); _tx.image = bpy.data.images.load(os.path.join(AQUI, "rotulo_guarana.png"))
M_ROT.node_tree.links.new(_tx.outputs["Color"], _b.inputs["Base Color"])


# ---------------------------------------------------------------- sólido de revolução (perfil r(z), N fatias), com raio modulado
def revolucao(nome, perfil, N=96, mod_r=None, tampa_baixo=True, tampa_cima=False, uv_faixa=None):
    bm = bmesh.new(); aneis = []
    for i, (r, z) in enumerate(perfil):
        anel = []
        for k in range(N):
            a = 2 * math.pi * k / N; rr = r * (mod_r(a, z) if mod_r else 1.0)
            anel.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), z)))
        aneis.append(anel)
    faces = []
    for i in range(len(aneis) - 1):
        for k in range(N):
            f = bm.faces.new((aneis[i][k], aneis[i][(k + 1) % N], aneis[i + 1][(k + 1) % N], aneis[i + 1][k])); faces.append((f, i, k))
    if tampa_baixo: bm.faces.new(list(reversed(aneis[0])))
    if tampa_cima: bm.faces.new(aneis[-1])
    if uv_faixa:
        uv = bm.loops.layers.uv.new()
        z0, z1 = uv_faixa
        for f, i, k in faces:
            for l in f.loops:
                a = math.atan2(l.vert.co.y, l.vert.co.x) % (2 * math.pi); u = a / (2 * math.pi)
                if k == N - 1 and u < 0.5: u += 1.0   # costura
                l[uv].uv = (u, (l.vert.co.z - z0) / (z1 - z0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


# ---------------------------------------------------------------- engradado (boca para baixo: o fundo vira o tampo)
def engradado():
    L, P, A, e = 0.47, 0.33, 0.30, 0.004
    bm = bmesh.new()
    # caixa oca: 4 paredes + tampo (o fundo), aberta embaixo; parede com espessura pelo solidify
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector((v.co.x * L, v.co.y * P, (v.co.z + 0.5) * A))
    baixo = [f for f in bm.faces if f.normal.z < -0.9]; bmesh.ops.delete(bm, geom=baixo, context="FACES")
    o = objeto("Engradado_Tampo_Paredes", bm, M_PLAST_CRATE, suave=False)
    mod(o, "SOLIDIFY", thickness=e, offset=-1.0)
    mod(o, "BEVEL", width=0.0025, segments=2, limit_method="ANGLE")
    # janelas das paredes (o engradado real é vazado em grade): booleana com uma grade de barras
    furos = bmesh.new()
    for lado, (cx, cy, nx, ny, comp) in enumerate(((0, P / 2, 7, 0, L), (0, -P / 2, 7, 0, L), (L / 2, 0, 0, 5, P), (-L / 2, 0, 0, 5, P))):
        n = nx or ny
        for i in range(n):
            for j in range(3):
                t = (i + 0.5) / n - 0.5
                c = Vector((cx + (t * comp * 0.86 if nx else 0), cy + (t * comp * 0.86 if ny else 0), 0.06 + j * 0.075))
                g = bmesh.ops.create_cube(furos, size=1.0)["verts"]
                for v in g: v.co = Vector((v.co.x * (comp * 0.86 / n - 0.012 if nx else 0.03), v.co.y * (comp * 0.86 / n - 0.012 if ny else 0.03), v.co.z * 0.055)) + c
    fo = objeto("_furos", furos, suave=False); fo.display_type = "WIRE"; fo.hide_render = True
    bo = mod(o, "BOOLEAN", operation="DIFFERENCE", object=fo); bo.solver = "EXACT"
    # alças vazadas nas laterais curtas
    alca = bmesh.new()
    for s in (1, -1):
        g = bmesh.ops.create_cube(alca, size=1.0)["verts"]
        for v in g: v.co = Vector((v.co.x * 0.03 + s * L / 2, v.co.y * 0.12, v.co.z * 0.035 + A - 0.055))
    ao = objeto("_alcas", alca, suave=False); ao.display_type = "WIRE"; ao.hide_render = True
    bo2 = mod(o, "BOOLEAN", operation="DIFFERENCE", object=ao); bo2.solver = "EXACT"
    # nervuras do tampo (o fundo real tem grelha de apoio): ripas 4 mm em cruz em cima do tampo
    rip = bmesh.new()
    for i in range(1, 6):
        x = -L / 2 + L * i / 6
        g = bmesh.ops.create_cube(rip, size=1.0)["verts"]
        for v in g: v.co = Vector((v.co.x * 0.006 + x, v.co.y * (P - 0.03), v.co.z * 0.004 + A + 0.002))
    for j in range(1, 4):
        y = -P / 2 + P * j / 4
        g = bmesh.ops.create_cube(rip, size=1.0)["verts"]
        for v in g: v.co = Vector((v.co.x * (L - 0.03), v.co.y * 0.006 + y, v.co.z * 0.004 + A + 0.002))
    ro = objeto("Engradado_Nervuras", rip, M_PLAST_CRATE, pai=o, suave=False); mod(ro, "BEVEL", width=0.001, segments=1)
    for f in (fo, ao): f.parent = o
    return o, A + 0.004   # altura de apoio (topo das nervuras)


# ---------------------------------------------------------------- garrafa PET 2 L
def garrafa():
    R = 0.0525
    perfil = [(0.0, 0.0), (0.030, 0.0005), (0.046, 0.006), (0.0515, 0.022), (R, 0.040), (R, 0.110), (0.0505, 0.118), (R, 0.126), (R, 0.232),
              (0.0505, 0.240), (R, 0.248), (R, 0.255), (0.046, 0.275), (0.034, 0.295), (0.020, 0.310), (0.0145, 0.316), (0.0145, 0.322), (0.0165, 0.323), (0.0165, 0.3255), (0.0140, 0.326)]
    # base petaloide: 5 pés
    def lobos(a, z):
        if z > 0.04: return 1.0
        k = (1 - z / 0.04) ** 1.5
        return 1.0 - 0.16 * k * (0.5 - 0.5 * math.cos(5 * a))
    g = objeto("Garrafa_PET_2L", revolucao("g", perfil, 96, lobos), M_PET)
    mod(g, "SOLIDIFY", thickness=0.0004, offset=-1.0); mod(g, "SUBSURF", levels=1, render_levels=2)
    # guaraná: 60% (até 19 cm), 0,6 mm para dentro da parede
    nivel = 0.19
    pl = [(max(0.0, r - 0.0006), z + 0.0006) for r, z in perfil if z + 0.0006 < nivel] + [(R - 0.0006, nivel)]
    liq = objeto("Garrafa_Guarana", revolucao("l", pl, 96, lambda a, z: lobos(a, z - 0.0006), tampa_cima=True), M_GUARANA, pai=g)
    mod(liq, "SUBSURF", levels=1, render_levels=2)
    # rótulo: faixa 10 cm (13–23 cm), 0,3 mm por fora
    faixa = [(R + 0.0003, 0.130), (R + 0.0003, 0.230)]
    rot = objeto("Garrafa_Rotulo", revolucao("r", faixa, 128, tampa_baixo=False, uv_faixa=(0.130, 0.230)), M_ROT, pai=g)
    # tampa 3 cm com serrilha (120 estrias de 0,4 mm)
    tp = [(0.0, 0.3205), (0.0158, 0.3205), (0.0158, 0.3385), (0.0150, 0.3400), (0.0, 0.3400)]
    serr = lambda a, z: 1.0 + (0.026 if math.sin(120 * a) > 0 else 0.0) * (1.0 if 0.322 < z < 0.337 else 0.0)
    t = objeto("Garrafa_Tampa", revolucao("t", tp, 240, serr), M_TAMPA, pai=g); mod(t, "BEVEL", width=0.0004, segments=1)
    return g


# ---------------------------------------------------------------- copo plástico 200 ml
def copo(nome, cheio):
    perfil = [(0.0, 0.0), (0.0225, 0.0), (0.0230, 0.001), (0.0365, 0.083), (0.0372, 0.0838), (0.0378, 0.0842)]
    estrias = lambda a, z: 1.0 + (0.012 * (0.5 + 0.5 * math.cos(24 * a)) if 0.004 < z < 0.060 else 0.0)
    c = objeto(nome, revolucao(nome, perfil, 144, estrias), M_COPO)
    mod(c, "SOLIDIFY", thickness=0.00025, offset=-1.0); mod(c, "SUBSURF", levels=1, render_levels=2)
    # borda enrolada
    b2 = bmesh.new(); bmesh.ops.create_cone(b2, cap_ends=False, segments=144, radius1=0.0377, radius2=0.0377, depth=0.0012)
    rb = objeto(nome + "_Borda", b2, M_COPO, pai=c); rb.location.z = 0.0836; mod(rb, "SOLIDIFY", thickness=0.0006); mod(rb, "SUBSURF", levels=1)
    if cheio:
        nivel = 0.055
        pl = [(0.0, 0.0006), (0.0222, 0.0006), (0.0222 + (0.0365 - 0.0225) * (nivel - 0.001) / 0.082, nivel)]
        objeto(nome + "_Guarana", revolucao("cl", pl, 144, tampa_cima=True), M_GUARANA, pai=c)
    return c


# ---------------------------------------------------------------- pão francês (15 × 6,5 × 5,5 cm) com pestana
def pao(nome):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=24, radius=1.0)
    pest = []
    for v in bm.verts:
        x, y, z = v.co
        # forma: alongado, base achatada, pontas afinando
        v.co = Vector((x * 0.075, y * 0.0325 * (1 - 0.25 * abs(x) ** 3), max(z, -0.55) * 0.0275 + 0.0151))
        # pestana: corte em diagonal leve ao longo do comprimento, por cima — sulco com as bordas levantadas
        if z > 0.2:
            d = y - 0.25 * x
            q = math.exp(-(d / 0.18) ** 2) * (1 - abs(x) ** 4)
            v.co.z += 0.006 * q * (1 if abs(d) > 0.09 else -1.4)
            if abs(d) < 0.12 and abs(x) < 0.85: pest.append(v.index)
        n = noise.noise(Vector((x, y, z)) * 3.0); v.co += v.normal * 0.0012 * n
    bm.verts.ensure_lookup_table()
    o = objeto(nome, bm, M_PAO); o.data.materials.append(M_PESTANA)
    ps = set(pest)
    for p in o.data.polygons:
        if sum(1 for i in p.vertices if i in ps) >= 3: p.material_index = 1
    mod(o, "SUBSURF", levels=1, render_levels=2)
    return o


# ---------------------------------------------------------------- saco de pão kraft (18 × 11 × 26 cm, boca aberta e amassada)
def saco():
    Lx, Ly, Az = 0.18, 0.11, 0.26
    bm = bmesh.new()
    nx, ny, nz = 36, 22, 52
    def p(t, z):   # t = 0..1 ao redor do retângulo
        per = 2 * (Lx + Ly); s = t * per
        if s < Lx: return Vector((-Lx / 2 + s, -Ly / 2, z))
        s -= Lx
        if s < Ly: return Vector((Lx / 2, -Ly / 2 + s, z))
        s -= Ly
        if s < Lx: return Vector((Lx / 2 - s, Ly / 2, z))
        s -= Lx; return Vector((-Lx / 2, Ly / 2 - s, z))
    N = 2 * (nx + ny); aneis = []
    for j in range(nz + 1):
        z = Az * j / nz; anel = []
        for i in range(N):
            v = p(i / N, z)
            # papel amassado: ondulação mais forte perto da boca, sanfona lateral (dobra do saco) nos lados curtos
            amas = 0.004 * noise.noise(Vector((v.x * 30, v.y * 30, z * 18))) * (0.3 + 0.7 * (z / Az) ** 2)
            nrm = Vector((v.x, v.y, 0)).normalized()
            if abs(abs(v.x) - Lx / 2) < 1e-6: nrm = Vector((math.copysign(1, v.x), 0, 0)); amas -= 0.012 * math.exp(-(v.y / 0.02) ** 2)   # sanfona
            elif abs(abs(v.y) - Ly / 2) < 1e-6: nrm = Vector((0, math.copysign(1, v.y), 0))
            # boca: abre um pouco e cai para fora
            if z > Az - 0.03: amas += 0.01 * ((z - (Az - 0.03)) / 0.03) ** 2
            anel.append(bm.verts.new(v + nrm * amas))
        aneis.append(anel)
    for j in range(nz):
        for i in range(N):
            bm.faces.new((aneis[j][i], aneis[j][(i + 1) % N], aneis[j + 1][(i + 1) % N], aneis[j + 1][i]))
    bm.faces.new(list(reversed(aneis[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    s = objeto("Saco_Pao_Kraft", bm, M_KRAFT)
    mod(s, "SOLIDIFY", thickness=0.0003, offset=-1.0); mod(s, "SUBSURF", levels=1, render_levels=2)
    # 2 pães dentro, de pé inclinados, saindo pela boca (sem encostar no papel: folga medida depois)
    for k, (x, ang) in enumerate(((-0.035, 12), (0.04, -9))):
        pp = pao(f"Saco_Pao_{k + 1}"); pp.parent = s
        pp.rotation_euler = (0, math.radians(-90 + ang), math.radians(90))
        pp.location = (x, 0.0, 0.22)
    return s


# ---------------------------------------------------------------- montar em cima do engradado
eng, topo = engradado()
g = garrafa(); g.location = (-0.16, 0.08, topo)
c1 = copo("Copo_1", True); c1.location = (-0.04, 0.10, topo)
c2 = copo("Copo_2", True); c2.location = (0.04, 0.11, topo)
c3 = copo("Copo_3", False); c3.location = (-0.04, 0.02, topo)
s = saco(); s.location = (0.12, -0.04, topo); s.rotation_euler.z = math.radians(-18)
p3 = pao("Pao_Solto"); p3.location = (-0.15, -0.10, topo); p3.rotation_euler.z = math.radians(28)
bpy.context.view_layer.update()
# cada item apoiado exatamente no tampo (a malha final, com modificadores)
_dg = bpy.context.evaluated_depsgraph_get()
for _o in (g, c1, c2, c3, s, p3):
    _oe = _o.evaluated_get(_dg); _me = _oe.to_mesh(); _z = min((_o.matrix_world @ v.co).z for v in _me.vertices); _oe.to_mesh_clear()
    _o.location.z += topo - _z
bpy.context.view_layer.update()

# ---------------------------------------------------------------- conferência: apoios e folgas (malha avaliada, com modificadores)
dg = bpy.context.evaluated_depsgraph_get()
def caixa(o):
    oe = o.evaluated_get(dg); me = oe.to_mesh(); mw = o.matrix_world
    pts = [mw @ v.co for v in me.vertices]; oe.to_mesh_clear()
    return Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))), Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
rel = []
for o in (g, c1, c2, c3, s, p3):
    mn, mx = caixa(o); rel.append(f"{o.name}: base {1000 * (mn.z - topo):+.1f} mm do tampo")
itens = [g, c1, c2, c3, s, p3]
for i in range(len(itens)):
    for j in range(i + 1, len(itens)):
        a0, a1 = caixa(itens[i]); b0, b1 = caixa(itens[j])
        sob = min(a1.x, b1.x) - max(a0.x, b0.x), min(a1.y, b1.y) - max(a0.y, b0.y)
        if sob[0] > 0 and sob[1] > 0: rel.append(f"SOBREPOSTOS (caixa) {itens[i].name} × {itens[j].name}")
mn, mx = caixa(eng)
for o in itens:
    a0, a1 = caixa(o)
    if a0.x < mn.x or a1.x > mx.x or a0.y < mn.y or a1.y > mx.y: rel.append(f"FORA DO TAMPO {o.name}")
print("\n".join(rel))

# ---------------------------------------------------------------- luz e câmera para mostrar
bpy.ops.object.light_add(type="SUN", location=(1, -1, 2)); sol = bpy.context.object; sol.data.energy = 4.0; sol.rotation_euler = (math.radians(40), 0, math.radians(35))
for c in list(sol.users_collection): c.objects.unlink(sol)
col.objects.link(sol)
bpy.context.scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
os.makedirs(os.path.dirname(SAIDA), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("salvo", SAIDA)

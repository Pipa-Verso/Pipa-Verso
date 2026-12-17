# Física e simulação da água do lago do Parque Solto, SÓ NO BLENDER (05/10/2026; Unity só com autorização do Eduardo).
# 1) Lago_agua em malha densa (anéis de 0,25 m) para a ondulação aparecer.
# 2) Ondas de vento: modificador Ocean em modo DISPLACE (espectro de Phillips, vento fraco, poucos cm), animado pelo tempo.
# 3) Ondulação simulada: Dynamic Paint em modo WAVE (equação da onda na malha): paredes refletem, a ilha e as pedras
#    são obstáculos (REFLECT), os corpos que entram/se mexem empurram a água (DEPTH).
# 4) Corpos de teste com movimento calculado por física real (Arquimedes + arrasto quadrático + massa adicional),
#    integrada a 240 Hz e gravada em keyframes: caixa de madeira 600 kg/m³, bola 60 kg/m³, pedra 2600 kg/m³,
#    e um boneco (cápsula do jogador, 1,84 m) atravessando a pé, mais lento conforme a água sobe na perna.
# 5) Respingos: partículas balísticas (gravidade real) emitidas no quadro do impacto, quantidade pela energia.
# Tudo de teste fica na coleção "Lago_teste_fisica" (pode ser excluída da view layer).
import bpy, bmesh, math, random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import gerar_parque as G, lago_agua as L

FPS = 24
QUADROS = 300               # 12,5 s
RHO, GRAV = 1000.0, 9.81
SUB = 10                    # subpassos por quadro (240 Hz)
COL = "Lago_teste_fisica"

def cena():
    sc = bpy.context.scene
    sc.render.fps = FPS; sc.frame_start = 1; sc.frame_end = QUADROS
    return sc

# ------------------------------------------------------------------ 1) água densa
def agua_densa():
    P = G.pl(); lago = P["lago"]; col = bpy.data.collections["Lago"]; pai = bpy.data.objects["Lago"]
    velho = bpy.data.objects.get("Lago_agua")
    me = L.malha_aneis(lago, lambda d, p, r: L.NIVEL, "Lago_agua_densa", passo=0.25, aresta=0.32)
    me.materials.append(G.M("agua"))
    if velho:
        velho.modifiers.clear(); antigo = velho.data; velho.data = me
        if antigo.users == 0: bpy.data.meshes.remove(antigo)
        oa = velho
    else:
        oa = bpy.data.objects.new("Lago_agua", me); col.objects.link(oa); oa.parent = pai; oa.matrix_world = Matrix.Identity(4)
    me.uv_layers.new(name="UVCaixa")
    print("água densa:", len(me.vertices), "vértices,", len(me.polygons), "faces")
    return oa

# ------------------------------------------------------------------ 2) ondas de vento
def ondas_vento(oa):
    m = oa.modifiers.new("Ondas_vento", 'OCEAN')
    m.geometry_mode = 'DISPLACE'
    m.resolution = 10
    m.spatial_size = 24           # metros do quadro do espectro (repete)
    m.wind_velocity = 3.5         # m/s: brisa leve -> ondinhas de poucos cm
    m.wave_scale = 0.9
    m.wave_scale_min = 0.02
    m.choppiness = 0.6
    m.wave_alignment = 0.4; m.wave_direction = math.radians(35)
    m.damping = 0.6
    m.depth = 0.8                 # lago raso
    m.random_seed = 7
    m.use_normals = False
    fc = m.driver_add("time"); fc.driver.expression = f"frame/{FPS}"
    m.show_in_editmode = False

# ------------------------------------------------------------------ fundo / obstáculos
def bvh_fundo():
    obs = [bpy.data.objects[n] for n in ("Lago_fundo", "Lago_ilha") if n in bpy.data.objects]
    obs += [o for o in bpy.data.objects if o.name.startswith("Lago_rocha_")]
    dg = bpy.context.evaluated_depsgraph_get(); vs, fs = [], []
    for o in obs:
        me = o.evaluated_get(dg).to_mesh(); b = len(vs)
        vs += [o.matrix_world @ v.co for v in me.vertices]; fs += [[b + i for i in p.vertices] for p in me.polygons]
        o.evaluated_get(dg).to_mesh_clear()
    return BVHTree.FromPolygons(vs, fs)

def z_fundo(bvh, x, y):
    hit = bvh.ray_cast(Vector((x, y, 5.0)), Vector((0, 0, -1)), 20)
    return hit[0].z if hit[0] else L.FUNDO_MIOLO

# ------------------------------------------------------------------ 4) física dos corpos (vertical + inclinação amortecida)
def simular_corpo(tipo, dim, dens, z0, xy, bvh, v0=0.0, n=QUADROS):
    """integra z(t) do centro: peso, empuxo pelo volume submerso, arrasto quadrático, massa adicional, contato com o fundo."""
    x, y = xy; nivel = L.NIVEL; fundo = z_fundo(bvh, x, y)
    if tipo == "caixa":
        a, b, c = dim; V = a * b * c; A = a * b; meia = c / 2
        def vsub(z): return A * min(max(nivel - (z - meia), 0.0), c)
        Cd = 1.05
    else:  # esfera
        r = dim[0] / 2; V = 4 / 3 * math.pi * r ** 3; A = math.pi * r * r; meia = r
        def vsub(z):
            h = min(max(nivel - (z - r), 0.0), 2 * r); return math.pi * h * h * (3 * r - h) / 3
        Cd = 0.47
    m = dens * V
    z, v = z0, v0; dt = 1.0 / (FPS * SUB)
    zs, impacto, v_imp = [], None, 0.0
    for q in range(n):
        for _ in range(SUB):
            Vs = vsub(z); frac = Vs / V
            madd = 0.5 * RHO * Vs                                   # massa adicional (água acelerada junto)
            F = -m * GRAV + RHO * GRAV * Vs - 0.5 * RHO * Cd * A * frac * v * abs(v) - 0.5 * 1.225 * Cd * A * (1 - frac) * v * abs(v)
            F -= 2.0 * frac * math.sqrt(max(RHO * GRAV * A * m, 1e-6)) * 0.3 * v     # radiação de ondas (amortecimento linear)
            acc = F / (m + madd)
            v += acc * dt; z += v * dt
            if impacto is None and Vs > 0: impacto = q + 1; v_imp = v
            if z - meia < fundo:                                      # fundo: para e quica pouco
                z = fundo + meia; v = -v * 0.15 if v < 0 else v
        zs.append(z)
    return dict(m=m, V=V, zs=zs, impacto=impacto, v_imp=v_imp, fundo=fundo, meia=meia)

def keyar(ob, zs, x, y, inclin=None):
    ob.animation_data_clear()
    for q, z in enumerate(zs):
        ob.location = (x, y, z); ob.keyframe_insert("location", frame=q + 1)
        if inclin:
            ob.rotation_euler = inclin(q); ob.keyframe_insert("rotation_euler", frame=q + 1)
    if ob.animation_data and ob.animation_data.action:
        try:
            for fc in ob.animation_data.action.fcurves:
                for k in fc.keyframe_points: k.interpolation = 'LINEAR'
        except AttributeError:
            pass

def mat_cor(nome, cor):
    m = bpy.data.materials.get(nome) or bpy.data.materials.new(nome)
    m.use_nodes = True; bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (*cor, 1); bs.inputs["Roughness"].default_value = 0.7
    m.diffuse_color = (*cor, 1); return m

def objeto_malha(nome, bm, col, mat):
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free(); me.materials.append(mat)
    ob = bpy.data.objects.new(nome, me); col.objects.link(ob); return ob

# ------------------------------------------------------------------ 5) respingo
def respingo(nome, p, quadro, energia, col, gota):
    em = bpy.data.objects.new(nome, bpy.data.meshes.new(nome))
    bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, radius=0.25, segments=12); bm.to_mesh(em.data); bm.free()
    em.location = p; col.objects.link(em)
    ps = em.modifiers.new("Respingo", 'PARTICLE_SYSTEM').particle_system
    st = ps.settings; st.name = nome
    st.count = int(30 + 260 * min(energia, 1.5)); st.frame_start = quadro; st.frame_end = quadro + 2
    st.lifetime = int(FPS * 0.75); st.lifetime_random = 0.45
    st.emit_from = 'FACE'; st.normal_factor = 2.2 + 2.5 * min(energia, 1.0); st.factor_random = 1.6
    st.object_align_factor = (0, 0, 0)
    st.physics_type = 'NEWTON'; st.mass = 0.001; st.effector_weights.gravity = 1.0
    st.render_type = 'OBJECT'; st.instance_object = gota; st.particle_size = 1.0; st.size_random = 0.6
    st.display_method = 'RENDER'
    em.show_instancer_for_viewport = False; em.show_instancer_for_render = False
    return em

def gota_modelo(col):
    g = bpy.data.objects.get("Gota_modelo")
    if g: return g
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.025)
    g = objeto_malha("Gota_modelo", bm, col, bpy.data.materials["Agua_lago"]); g.hide_render = False
    g.location = (0, 0, -50); g.hide_viewport = True
    return g

# ------------------------------------------------------------------ 3) Dynamic Paint (ondas simuladas)
def dynamic_paint(oa, brushes, obstaculos):
    sc = cena()
    for o in [oa] + brushes + obstaculos:
        for md in [md for md in o.modifiers if md.type == 'DYNAMIC_PAINT']: o.modifiers.remove(md)
    # canvas antes do Ocean (a onda simulada se soma às ondas de vento)
    dp = oa.modifiers.new("Ondas_simuladas", 'DYNAMIC_PAINT'); dp.ui_type = 'CANVAS'
    w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
    with bpy.context.temp_override(window=w, area=a, object=oa, active_object=oa):
        bpy.ops.dpaint.type_toggle(type='CANVAS')
    while oa.modifiers[0].name != "Ondas_simuladas":
        with bpy.context.temp_override(window=w, area=a, object=oa, active_object=oa):
            bpy.ops.object.modifier_move_up(modifier="Ondas_simuladas")
    srf = dp.canvas_settings.canvas_surfaces[0]
    srf.surface_type = 'WAVE'; srf.frame_start = 1; srf.frame_end = QUADROS; srf.frame_substeps = 2
    srf.wave_timescale = 1.0
    srf.wave_speed = 1.6           # calibrado pela medição do anel (ver medir_onda)
    srf.wave_damping = 0.04
    srf.wave_spring = 0.02
    srf.wave_smoothness = 1.0
    srf.use_wave_open_border = False
    srf.point_cache.name = "ondas_lago"
    for b in brushes:
        md = b.modifiers.new("Empurra_agua", 'DYNAMIC_PAINT'); md.ui_type = 'BRUSH'
        with bpy.context.temp_override(window=w, area=a, object=b, active_object=b):
            bpy.ops.dpaint.type_toggle(type='BRUSH')
        bs = md.brush_settings; bs.wave_type = 'DEPTH'; bs.wave_factor = 0.6; bs.wave_clamp = 0.25
        bs.paint_source = 'VOLUME_DISTANCE'; bs.paint_distance = 0.05
    for o in obstaculos:
        md = o.modifiers.new("Obstaculo_onda", 'DYNAMIC_PAINT'); md.ui_type = 'BRUSH'
        with bpy.context.temp_override(window=w, area=a, object=o, active_object=o):
            bpy.ops.dpaint.type_toggle(type='BRUSH')
        bs = md.brush_settings; bs.wave_type = 'REFLECT'; bs.paint_source = 'VOLUME'
    return srf

def assar(oa):
    """assa o cache da onda: limpa e percorre os quadros em ordem (o Dynamic Paint simula quadro a quadro) e grava."""
    sc = bpy.context.scene
    srf = oa.modifiers["Ondas_simuladas"].canvas_settings.canvas_surfaces[0]
    w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
    try:
        with bpy.context.temp_override(window=w, area=a, point_cache=srf.point_cache):
            bpy.ops.ptcache.free_bake()
    except Exception:
        pass
    for f in range(sc.frame_start, sc.frame_end + 1):
        sc.frame_set(f)
    try:
        with bpy.context.temp_override(window=w, area=a, point_cache=srf.point_cache):
            r = bpy.ops.ptcache.bake_from_cache()
    except Exception as ex:
        r = str(ex)
    sc.frame_set(1)
    return r, srf.point_cache.is_baked, srf.point_cache.info

# ------------------------------------------------------------------ montagem
def construir():
    sc = cena()
    c = bpy.data.collections.get(COL)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    else:
        c = bpy.data.collections.new(COL); sc.collection.children.link(c)
    for ps in [p for p in bpy.data.particles if p.users == 0]: bpy.data.particles.remove(ps)
    oa = agua_densa()
    bvh = bvh_fundo()
    gota = gota_modelo(c)
    rel = []
    # --- caixa de madeira 0,6 m, 600 kg/m³, solta de 1,5 m acima da água
    cx, cy = 86.0, -74.0
    sim = simular_corpo("caixa", (0.6, 0.6, 0.6), 600, L.NIVEL + 1.5 + 0.3, (cx, cy), bvh)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=0.6)
    caixa = objeto_malha("Teste_caixa_madeira", bm, c, bpy.data.materials.get("Madeira_deck") or mat_cor("Madeira_teste", (0.5, 0.33, 0.18)))
    imp = sim["impacto"] or 1; wr = 2 * math.pi / 1.6
    keyar(caixa, sim["zs"], cx, cy, lambda q: (0.18 * math.exp(-max(q - imp, 0) / (FPS * 1.8)) * math.sin(wr * max(q - imp, 0) / FPS) if q >= imp else 0.0,
                                               0.11 * math.exp(-max(q - imp, 0) / (FPS * 2.2)) * math.sin(0.8 * wr * max(q - imp, 0) / FPS) if q >= imp else 0.0, 0.4))
    calado = (L.NIVEL - (sim["zs"][-1] - 0.3)) / 0.6
    rel.append(f"caixa 600 kg/m³: massa {sim['m']:.1f} kg, impacto q{imp} a {sim['v_imp']:.2f} m/s, calado final {calado:.3f} (teoria 0,600)")
    respingo("Respingo_caixa", (cx, cy, L.NIVEL + 0.02), imp, abs(sim["v_imp"]) / 5.0, c, gota)
    brushes = [caixa]
    # --- bola 0,6 m, 60 kg/m³, solta de 2,5 m
    bx, by = 91.0, -84.0
    sim = simular_corpo("esfera", (0.6,), 60, L.NIVEL + 2.5 + 0.3, (bx, by), bvh)
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=12, radius=0.3)
    bola = objeto_malha("Teste_bola", bm, c, mat_cor("Bola_teste", (0.85, 0.12, 0.08)))
    imp = sim["impacto"] or 1
    keyar(bola, sim["zs"], bx, by, lambda q: (0, 0, 0.6 * math.exp(-max(q - imp, 0) / (FPS * 2)) * max(q - imp, 0) / FPS))
    h = L.NIVEL - (sim["zs"][-1] - 0.3); r = 0.3; frac = math.pi * h * h * (3 * r - h) / 3 / sim["V"]
    rel.append(f"bola 60 kg/m³: massa {sim['m']:.2f} kg, impacto q{imp} a {sim['v_imp']:.2f} m/s, fração submersa final {frac:.3f} (teoria 0,060)")
    respingo("Respingo_bola", (bx, by, L.NIVEL + 0.02), imp, abs(sim["v_imp"]) / 9.0, c, gota)
    brushes.append(bola)
    # --- pedra 0,45 m, 2600 kg/m³, solta de 1 m: afunda e para no fundo
    px, py = 84.0, -82.0
    sim = simular_corpo("esfera", (0.45,), 2600, L.NIVEL + 1.0 + 0.225, (px, py), bvh)
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.225)
    for v in bm.verts: v.co.z *= 0.75; v.co.x *= 1.15
    pedra = objeto_malha("Teste_pedra", bm, c, bpy.data.materials.get("Rocha") or mat_cor("Rocha_teste", (0.5, 0.5, 0.48)))
    imp = sim["impacto"] or 1
    keyar(pedra, sim["zs"], px, py)
    rel.append(f"pedra 2600 kg/m³: massa {sim['m']:.1f} kg, impacto q{imp} a {sim['v_imp']:.2f} m/s, parou em z {sim['zs'][-1]:.2f} (fundo {sim['fundo']:.2f} + raio)")
    respingo("Respingo_pedra", (px, py, L.NIVEL + 0.02), imp, abs(sim["v_imp"]) / 4.0, c, gota)
    brushes.append(pedra)
    # --- boneco (cápsula do jogador r 0,32, h 1,84) atravessa a pé de oeste para leste ao sul da ilha
    a0, a1 = Vector((79.0, -88.0)), Vector((117.0, -86.0))
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.32)
    for v in bm.verts: v.co.z = v.co.z + (0.6 if v.co.z > 0 else -0.6) + 0.92
    boneco = objeto_malha("Teste_boneco", bm, c, mat_cor("Boneco_teste", (0.15, 0.35, 0.85)))
    p = a0.copy(); dirv = (a1 - a0).normalized(); zs = []; xs = []; prof_max = 0; v_med = []
    q_ini = 30
    for q in range(QUADROS):
        zb = z_fundo(bvh, p.x, p.y); prof = max(0.0, L.NIVEL - zb)
        t = min(1.0, prof / (0.55 * 1.84)); fator = 1.0 + (0.45 - 1.0) * math.sqrt(t)
        if q >= q_ini and (a1 - p).dot(dirv) > 0.3:
            p = p + dirv * (2.0 * fator / FPS); v_med.append(2.0 * fator)
        zs.append(zb); xs.append(p.copy()); prof_max = max(prof_max, prof)
    boneco.animation_data_clear()
    for q in range(QUADROS):
        boneco.location = (xs[q].x, xs[q].y, zs[q]); boneco.keyframe_insert("location", frame=q + 1)
    rel.append(f"boneco: lâmina máx {prof_max:.2f} m, velocidade média na água {sum(v_med) / max(len(v_med), 1):.2f} m/s (2,00 fora)")
    brushes.append(boneco)
    obst = [bpy.data.objects["Lago_ilha"]] + [o for o in bpy.data.objects if o.name.startswith("Lago_rocha_")]
    dynamic_paint(oa, brushes, obst)
    ondas_vento(oa)
    oa["fisica_relatorio"] = "\n".join(rel)
    print("\n".join(rel))
    return oa, rel

def medir(oa, quadros=(20, 40, 60, 90, 120, 180, 240)):
    """amplitude da superfície (sem as ondas de vento) em alguns quadros, depois do bake."""
    oc = oa.modifiers.get("Ondas_vento"); vis = oc.show_viewport if oc else None
    if oc: oc.show_viewport = False
    sc = bpy.context.scene; out = []
    for f in quadros:
        sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get()
        me = oa.evaluated_get(dg).to_mesh(); zs = [v.co.z for v in me.vertices]
        out.append(f"q{f}: z {min(zs) - L.NIVEL:+.3f}..{max(zs) - L.NIVEL:+.3f}")
        oa.evaluated_get(dg).to_mesh_clear()
    if oc: oc.show_viewport = vis
    sc.frame_set(1)
    return out

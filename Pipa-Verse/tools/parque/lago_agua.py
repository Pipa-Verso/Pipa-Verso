# Lago do Parque Solto: fundo em rampa (raso na margem, fundo no meio), superfície da água em malha densa
# (para as ondas do shader do Unity deformarem) e material de água realista para o Blender (EEVEE).
# Medidas: borda da mureta z 0,35; água z NIVEL; fundo na margem z FUNDO_MARGEM, no miolo FUNDO_MIOLO.
# Roda dentro do Blender aberto (fila tools/parque/fila), depois da etapa "lago" do gerar_parque.py.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix
import gerar_parque as G

NIVEL = -0.12            # superfície da água (borda da parede em z 0, mureta até 0,35)
FUNDO_MARGEM = -0.45     # 33 cm de lâmina junto à parede (seguro, colisão rasa)
FUNDO_MIOLO = -1.05      # 93 cm no meio
RAMPA = 7.0              # metros da margem até atingir o fundo do miolo
PASSO = 0.5              # espaçamento dos anéis (m)
ARESTA_MAX = 0.9         # aresta máxima no miolo (m)

def aneis(lago, passo=None):
    """anéis concêntricos para dentro (deslocamento incremental); para quando o anel começa a se dobrar."""
    passo = passo or PASSO
    L = [G.anti_horario([Vector(p) for p in lago])]
    d = 0.0
    while d < RAMPA:
        novo = G.offset_poly(L[-1], -passo)
        if G.area(novo) <= 0 or G.area(novo) < 0.6 * G.area(L[-1]) or not all(G.dentro(p, L[0]) for p in novo):
            break
        L.append(novo); d += passo
    return L

def z_fundo(d, p, rnd):
    t = min(1.0, d / RAMPA); s = t * t * (3 - 2 * t)
    ond = 0.04 * math.sin(p.x * 0.7) * math.cos(p.y * 0.55) + rnd.uniform(-0.015, 0.015)
    return FUNDO_MARGEM + (FUNDO_MIOLO - FUNDO_MARGEM) * s + ond * t

def malha_aneis(lago, zfun, nome, passo=None, aresta=None):
    """faixas entre anéis + miolo preenchido e subdividido até ARESTA_MAX; z por função(distância, ponto)."""
    A = aneis(lago, passo); rnd = random.Random(11); ARESTA_MAX = aresta or globals()["ARESTA_MAX"]
    bm = bmesh.new(); vz = []
    for i, anel in enumerate(A):
        vz.append([bm.verts.new((p.x, p.y, 0.0)) for p in anel])
    for i in range(len(A) - 1):
        a, b = vz[i], vz[i + 1]; k = len(a)
        for j in range(k):
            bm.faces.new((a[j], a[(j + 1) % k], b[(j + 1) % k], b[j]))
    ult = vz[-1]
    es = [bm.edges.get((ult[j], ult[(j + 1) % len(ult)])) or bm.edges.new((ult[j], ult[(j + 1) % len(ult)])) for j in range(len(ult))]
    ret = bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=es, normal=(0, 0, 1))
    miolo = set(f for f in ret["geom"] if isinstance(f, bmesh.types.BMFace))
    for _ in range(9):
        longas = [e for e in bm.edges if e.calc_length() > ARESTA_MAX and any(f in miolo for f in e.link_faces)]
        if not longas: break
        r = bmesh.ops.subdivide_edges(bm, edges=longas, cuts=1, use_grid_fill=False)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        miolo = set(f for f in bm.faces if all(G.dentro(Vector((v.co.x, v.co.y)), A[-1]) or G.dist_poly(Vector((v.co.x, v.co.y)), A[-1]) < 0.01 for v in f.verts))
    bmesh.ops.beautify_fill(bm, faces=list(miolo), edges=[e for e in bm.edges if all(f in miolo for f in e.link_faces)])
    borda = A[0]
    for v in bm.verts:
        p = Vector((v.co.x, v.co.y))
        d = G.dist_poly(p, borda)
        v.co.z = zfun(d, p, rnd)
    for f in bm.faces:
        if f.normal.z < 0: f.normal_flip()
    bm.normal_update()
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    return me

def mat_agua_blender():
    """água para EEVEE: transmissão com refração por raytrace, IOR 1,333, ondulação animada (ruído + ondas) ligada ao quadro."""
    m = bpy.data.materials.get("Agua_lago")
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); out.location = (900, 0)
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled"); bs.location = (600, 0)
    nt.links.new(bs.outputs[0], out.inputs[0])
    bs.inputs["Base Color"].default_value = (0.05, 0.16, 0.14, 1)
    bs.inputs["Roughness"].default_value = 0.02
    bs.inputs["IOR"].default_value = 1.333
    bs.inputs["Transmission Weight"].default_value = 0.0
    # transparência pelo ângulo (Fresnel): olhando de cima vê o fundo, rasante vira espelho
    lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.location = (300, 300); lw.inputs["Blend"].default_value = 0.35
    mr = nt.nodes.new("ShaderNodeMapRange"); mr.location = (450, 300)
    mr.inputs["To Min"].default_value = 0.22; mr.inputs["To Max"].default_value = 0.97
    nt.links.new(lw.outputs["Facing"], mr.inputs["Value"]); nt.links.new(mr.outputs["Result"], bs.inputs["Alpha"])
    co = nt.nodes.new("ShaderNodeTexCoord"); co.location = (-900, 0)
    # duas camadas de ondulação andando em direções diferentes (vento) + ruído fino
    def camada(esc, vel, ang, y):
        mp = nt.nodes.new("ShaderNodeMapping"); mp.location = (-650, y)
        mp.inputs["Scale"].default_value = (esc, esc, esc)
        mp.inputs["Rotation"].default_value = (0, 0, math.radians(ang))
        dv = mp.inputs["Location"].driver_add("default_value", 0).driver; dv.expression = f"frame*{vel}"
        nz = nt.nodes.new("ShaderNodeTexNoise"); nz.location = (-400, y)
        nz.inputs["Scale"].default_value = 1.0; nz.inputs["Detail"].default_value = 4.0; nz.inputs["Roughness"].default_value = 0.55
        nt.links.new(co.outputs["Object"], mp.inputs["Vector"]); nt.links.new(mp.outputs[0], nz.inputs["Vector"])
        return nz
    n1 = camada(0.9, 0.012, 25, 200); n2 = camada(2.6, -0.02, -60, -100)
    wv = nt.nodes.new("ShaderNodeTexWave"); wv.location = (-400, -400)
    wv.inputs["Scale"].default_value = 0.35; wv.inputs["Distortion"].default_value = 6.0; wv.inputs["Detail"].default_value = 3.0
    dv = wv.inputs["Phase Offset"].driver_add("default_value").driver; dv.expression = "frame*0.06"
    nt.links.new(co.outputs["Object"], wv.inputs["Vector"])
    s1 = nt.nodes.new("ShaderNodeMath"); s1.operation = 'ADD'; s1.location = (-150, 100)
    nt.links.new(n1.outputs[0], s1.inputs[0]); nt.links.new(n2.outputs[0], s1.inputs[1])
    s2 = nt.nodes.new("ShaderNodeMath"); s2.operation = 'MULTIPLY_ADD'; s2.location = (50, 0)
    nt.links.new(wv.outputs[1], s2.inputs[0]); s2.inputs[1].default_value = 0.35; nt.links.new(s1.outputs[0], s2.inputs[2])
    bp = nt.nodes.new("ShaderNodeBump"); bp.location = (300, -200)
    bp.inputs["Strength"].default_value = 0.3; bp.inputs["Distance"].default_value = 0.06
    nt.links.new(s2.outputs[0], bp.inputs["Height"]); nt.links.new(bp.outputs[0], bs.inputs["Normal"])
    if hasattr(m, "surface_render_method"): m.surface_render_method = 'BLENDED'
    if hasattr(m, "use_raytrace_refraction"): m.use_raytrace_refraction = False
    if hasattr(m, "use_transparency_overlap"): m.use_transparency_overlap = False
    if hasattr(m, "thickness_mode"): m.thickness_mode = 'SLAB'
    m.diffuse_color = (0.12, 0.32, 0.33, 0.8); m.roughness = 0.03
    m["metros"] = 4.0; m["agua"] = True
    sc = bpy.context.scene
    if hasattr(sc.eevee, "use_raytracing"): sc.eevee.use_raytracing = True
    return m

def mat_fundo():
    """fundo: terra/pedra do padrão com escurecimento pela profundidade (atributo de cor 'prof')."""
    m = bpy.data.materials.get("Fundo_lago")
    nt = m.node_tree
    bs = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    if not any(n.type == 'ATTRIBUTE' for n in nt.nodes):
        at = nt.nodes.new("ShaderNodeAttribute"); at.attribute_name = "prof"; at.location = (-400, 450)
        src = bs.inputs["Base Color"].links[0].from_socket if bs.inputs["Base Color"].is_linked else None
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.location = (100, 400)
        nt.links.new(at.outputs["Color"], mx.inputs[7]); mx.inputs[0].default_value = 1.0
        if src: nt.links.new(src, mx.inputs[6])
        nt.links.new(mx.outputs[2], bs.inputs["Base Color"])
    return m

def construir():
    P = G.pl(); lago = P["lago"]; col = bpy.data.collections["Lago"]; pai = bpy.data.objects["Lago"]
    for n in ("Lago_fundo", "Lago_agua"):
        o = bpy.data.objects.get(n)
        if o: bpy.data.objects.remove(o, do_unlink=True)
    # fundo em rampa
    me = malha_aneis(lago, lambda d, p, r: z_fundo(d, p, r), "Lago_fundo")
    me.materials.append(G.M("fundo"))
    ca = me.color_attributes.new("prof", 'FLOAT_COLOR', 'POINT')
    for i, v in enumerate(me.vertices):
        t = (v.co.z - FUNDO_MARGEM) / (FUNDO_MIOLO - FUNDO_MARGEM); t = max(0.0, min(1.0, t))
        c = (1.25 - 0.6 * t, 1.25 - 0.5 * t, 1.1 - 0.45 * t, 1.0)        # margem clara/arenosa, miolo escuro esverdeado
        ca.data[i].color = c
    of = bpy.data.objects.new("Lago_fundo", me); col.objects.link(of)
    of.parent = pai; of.matrix_world = Matrix.Identity(4)
    # superfície da água (malha densa, plana em NIVEL)
    me = malha_aneis(lago, lambda d, p, r: NIVEL, "Lago_agua")
    me.materials.append(G.M("agua"))
    oa = bpy.data.objects.new("Lago_agua", me); col.objects.link(oa)
    oa.parent = pai; oa.matrix_world = Matrix.Identity(4)
    oa["agua_nivel"] = NIVEL; oa["agua_fundo_margem"] = FUNDO_MARGEM; oa["agua_fundo_miolo"] = FUNDO_MIOLO
    mat_agua_blender(); mat_fundo()
    # parede de pedra da borda: do fundo da margem até z 0
    pw = bpy.data.objects.get("Lago_parede")
    if pw:
        for v in pw.data.vertices:
            if v.co.z + pw.matrix_world.translation.z < -0.5: v.co.z = FUNDO_MARGEM - 0.05 - pw.matrix_world.translation.z
    # ilha: base no fundo
    il = bpy.data.objects.get("Lago_ilha")
    print("fundo", len(of.data.vertices), "vértices,", len(of.data.polygons), "faces | água", len(oa.data.vertices), "vértices,", len(oa.data.polygons), "faces")
    zs = [v.co.z for v in of.data.vertices]
    print("fundo z", round(min(zs), 3), "..", round(max(zs), 3), "| lâmina na margem", round(NIVEL - FUNDO_MARGEM, 2), "m, no miolo", round(NIVEL - min(zs), 2), "m")
    return of, oa

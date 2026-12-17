# Fundo do lago (18/10/2026, Eduardo: "coloca plantas e pedras no fundo do lago").
# Roda no Blender do lago (Lago_Reelo.blend, fila tools/lago). Cria a coleção "Fundo_lago" (cada pedra/touceira é um objeto):
#  - Pedras_fundo: matacões e pedras (8 formas, icosfera nível 4 deformada por ruído em 3 escalas, base achatada, meio enterradas)
#    e grupos de seixos; material Pedra_submersa (= Pedra_rocha com lodo esverdeado).
#  - Plantas_fundo: fita-d'água (Vallisneria: touceiras de 12-28 folhas em fita, 20 segmentos, afinando na ponta, curvadas pela corrente)
#    e elódea (Egeria densa: hastes com verticilos de 4 folhinhas a cada 3 cm), em manchas pelo ruído; material Folha_aquatica.
#    Cor do vértice: R = altura ao longo da folha (0 base, 1 ponta) para o balanço no Unity; G = fase aleatória por folha.
# Tudo só embaixo d'água (fundo ≥ 0,35 m abaixo da superfície). NÃO salva (só depois da aprovação).
import bpy, bmesh, math, random
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

rnd = random.Random(1810)
AGUA = bpy.data.objects["Lago_agua"].data.vertices[0].co.z
CORRENTE = Vector((0.8, 0.6, 0)).normalized()          # deriva leve das folhas (sentido do riacho para o lago)

# ---------------- chão (BVH em mundo)
def bvh_de(nomes):
    bm = bmesh.new()
    for n in nomes:
        o = bpy.data.objects.get(n)
        if o is None: continue
        t = bmesh.new(); t.from_mesh(o.data); t.transform(o.matrix_world)
        m = bpy.data.meshes.new("_t"); t.to_mesh(m); t.free(); bm.from_mesh(m); bpy.data.meshes.remove(m)
    return BVHTree.FromBMesh(bm), bm
CHAO, _bm_chao = bvh_de(["Chao_lago", "Chao_lago_margem", "Chao_riacho"])
_bm_chao.free()

def fundo(x, y):
    h = CHAO.ray_cast(Vector((x, y, 20)), Vector((0, 0, -1)), 60)
    return (h[0], h[1]) if h[0] is not None else (None, None)

xs = [v.co.x for v in bpy.data.objects["Lago_agua"].data.vertices]; ys = [v.co.y for v in bpy.data.objects["Lago_agua"].data.vertices]
X0, X1, Y0, Y1 = min(xs), max(xs), min(ys), max(ys)

def ponto(prof_min, prof_max, tent=400, mancha=None, limiar=0.0):
    for _ in range(tent):
        x, y = rnd.uniform(X0, X1), rnd.uniform(Y0, Y1)
        if mancha is not None and noise.noise(Vector((x * mancha, y * mancha, 7.7))) < limiar: continue
        p, n = fundo(x, y)
        if p is None: continue
        d = AGUA - p.z
        if prof_min <= d <= prof_max: return p, n, d
    return None, None, None

# ---------------- coleções
def col(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if c is None:
        c = bpy.data.collections.new(nome); (pai or bpy.context.scene.collection).children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    return c
raiz = col("Fundo_lago"); cPed = col("Pedras_fundo", raiz); cPla = col("Plantas_fundo", raiz)
for m in list(bpy.data.meshes):
    if m.users == 0: bpy.data.meshes.remove(m)

# ---------------- materiais
def mat_pedra_submersa():
    base = bpy.data.materials["Pedra_rocha"]
    m = bpy.data.materials.get("Pedra_submersa") or base.copy(); m.name = "Pedra_submersa"
    nt = m.node_tree; bs = nt.nodes.get("Principled BSDF")
    if bs and not any(x.label == "lodo" for x in nt.nodes):
        lig = bs.inputs["Base Color"].links
        if lig:
            src = lig[0].from_socket
            mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.label = "lodo"
            mix.inputs[0].default_value = 1.0; mix.inputs[7].default_value = (0.62, 0.74, 0.52, 1)
            nt.links.new(src, mix.inputs[6]); nt.links.new(mix.outputs[2], bs.inputs["Base Color"])
        bs.inputs["Roughness"].default_value = 0.7
    m.diffuse_color = (0.30, 0.34, 0.26, 1)
    return m

def mat_folha():
    m = bpy.data.materials.get("Folha_aquatica") or bpy.data.materials.new("Folha_aquatica")
    m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    uv = nt.nodes.new("ShaderNodeTexCoord"); sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(uv.outputs["UV"], sep.inputs[0])
    # nervuras: listras finas ao longo da folha (u) + ponta mais clara
    onda = nt.nodes.new("ShaderNodeTexWave"); onda.wave_type = 'BANDS'; onda.bands_direction = 'X'; onda.inputs["Scale"].default_value = 3.0
    onda.inputs["Distortion"].default_value = 1.5
    nt.links.new(uv.outputs["UV"], onda.inputs["Vector"])
    rampa = nt.nodes.new("ShaderNodeValToRGB"); rampa.color_ramp.elements[0].color = (0.05, 0.13, 0.03, 1); rampa.color_ramp.elements[1].color = (0.17, 0.30, 0.07, 1)
    nt.links.new(onda.outputs["Fac"], rampa.inputs[0])
    ponta = nt.nodes.new("ShaderNodeMix"); ponta.data_type = 'RGBA'; ponta.blend_type = 'MIX'
    nt.links.new(sep.outputs["Y"], ponta.inputs[0]); nt.links.new(rampa.outputs["Color"], ponta.inputs[6]); ponta.inputs[7].default_value = (0.30, 0.38, 0.10, 1)
    nt.links.new(ponta.outputs[2], bs.inputs["Base Color"])
    bs.inputs["Roughness"].default_value = 0.45
    if "Subsurface Weight" in bs.inputs: bs.inputs["Subsurface Weight"].default_value = 0.25
    if "Transmission Weight" in bs.inputs: bs.inputs["Transmission Weight"].default_value = 0.15
    nt.links.new(bs.outputs[0], out.inputs[0])
    m.use_backface_culling = False; m.diffuse_color = (0.14, 0.26, 0.07, 1)
    return m
PEDRA = mat_pedra_submersa(); FOLHA = mat_folha()

# UV por projeção de caixa (eixo dominante da normal de cada face): a textura não estica nas laterais das pedras
def uv_caixa(me, escala):
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li)
    nf = np.empty(len(me.polygons) * 3, np.float32); me.polygons.foreach_get("normal", nf); nf = np.abs(nf.reshape(-1, 3))
    ls = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_start", ls); lt = np.empty(len(me.polygons), np.int32); me.polygons.foreach_get("loop_total", lt)
    face_do_loop = np.repeat(np.arange(len(me.polygons)), lt); eixo = np.argmax(nf, 1)[face_do_loop]; p_ = co[li]
    u = np.where(eixo == 0, p_[:, 1], p_[:, 0]); v = np.where(eixo == 2, p_[:, 1], p_[:, 2])
    me.uv_layers.new(name="UVMap").data.foreach_set("uv", (np.stack([u, v], 1) / escala).astype(np.float32).ravel())

# ---------------- pedras: 8 formas
def forma_pedra(k, nivel=4):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=nivel, radius=1.0)
    sem = Vector((k * 4.3, k * 2.9, k * 1.7)); achata = 0.5 + 0.25 * ((k * 37) % 7) / 6.0; alonga = 1.0 + 0.45 * ((k * 53) % 5) / 4.0
    for v in bm.verts:
        c = v.co.copy()
        d = 1 + 0.30 * noise.noise(c * 1.1 + sem) + 0.12 * noise.noise(c * 2.7 + sem) + 0.04 * noise.noise(c * 7.5 + sem)
        # faces quebradas (planos de fratura) em duas direções
        for pl in (Vector((0.6, 0.2, 0.77)), Vector((-0.5, 0.7, 0.3))):
            pl = (pl + sem * 0.01).normalized(); e = c.dot(pl)
            if e > 0.62: d -= (e - 0.62) * 0.9
        p = c * d; p.x *= alonga; p.z *= achata
        if p.z < -0.25: p.z = -0.25 + (p.z + 0.25) * 0.25                 # base achatada (assenta no fundo)
        v.co = p
    me = bpy.data.meshes.new(f"Pedra_fundo_forma{k}_n{nivel}"); bm.to_mesh(me); bm.free()
    me.materials.append(PEDRA)
    for p in me.polygons: p.use_smooth = True
    uv_caixa(me, 1.2)
    return me
FORMAS = {nv: [forma_pedra(k, nv) for k in range(8)] for nv in (3, 4, 5)}   # seixos 320 tri, pedras 1280, matacões 5120

def assentar(o, p, n, afunda):
    up = Vector((0, 0, 1)).lerp(n, 0.6).normalized()
    rot = Vector((0, 0, 1)).rotation_difference(up).to_matrix().to_4x4() @ Matrix.Rotation(rnd.uniform(0, 6.283), 4, 'Z')
    o.matrix_world = Matrix.Translation(p - up * afunda) @ rot @ Matrix.Diagonal((o.scale.x, o.scale.y, o.scale.z, 1))

npd = 0
for i in range(220):
    p, n, d = ponto(0.35, 6.0)
    if p is None: continue
    s = rnd.choice([rnd.uniform(0.12, 0.35), rnd.uniform(0.25, 0.6), rnd.uniform(0.5, 1.2)])
    o = bpy.data.objects.new(f"Pedra_fundo_{npd:03d}", FORMAS[5 if s > 0.7 else 4][rnd.randrange(8)]); cPed.objects.link(o)
    o.scale = (s, s * rnd.uniform(0.75, 1.0), s)
    assentar(o, p, n, s * rnd.uniform(0.1, 0.3)); npd += 1
# seixos: grupos de 6-14 pedrinhas (3-12 cm) num só objeto por grupo
nseixo = 0
for g in range(90):
    p, n, d = ponto(0.35, 5.0)
    if p is None: continue
    bm = bmesh.new()
    for k in range(rnd.randint(6, 14)):
        a = rnd.uniform(0, 6.283); r = rnd.uniform(0, 0.45)
        q, nq = fundo(p.x + math.cos(a) * r, p.y + math.sin(a) * r)
        if q is None: continue
        s = rnd.uniform(0.03, 0.12)
        t = bmesh.new(); t.from_mesh(FORMAS[3][rnd.randrange(8)])
        t.transform(Matrix.Translation(q - p - Vector((0, 0, s * 0.25))) @ Matrix.Rotation(rnd.uniform(0, 6.283), 4, 'Z') @ Matrix.Diagonal((s, s * rnd.uniform(0.6, 1), s * 0.7, 1)))
        m2 = bpy.data.meshes.new("_s"); t.to_mesh(m2); t.free(); bm.from_mesh(m2); bpy.data.meshes.remove(m2)
    me = bpy.data.meshes.new(f"Seixos_fundo_{nseixo:02d}"); bm.to_mesh(me); bm.free(); me.materials.append(PEDRA)
    for f in me.polygons: f.use_smooth = True
    uv_caixa(me, 0.4)
    o = bpy.data.objects.new(f"Seixos_fundo_{nseixo:02d}", me); cPed.objects.link(o); o.location = p; nseixo += 1

# ---------------- plantas
class Malha:
    def __init__(s): s.V = []; s.F = []; s.UV = []; s.C = []
    def vert(s, p, uv, c): s.V.append(tuple(p)); s.UV.append(uv); s.C.append(c); return len(s.V) - 1
    def pronta(s, nome):
        me = bpy.data.meshes.new(nome); me.from_pydata(s.V, [], s.F); me.validate(); me.update()
        li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li)
        uv = np.array(s.UV, np.float32)[li]; me.uv_layers.new(name="UVMap").data.foreach_set("uv", uv.ravel())
        ca = me.color_attributes.new("Balanco", 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set("color", np.array(s.C, np.float32).ravel())
        for f in me.polygons: f.use_smooth = True
        me.materials.append(FOLHA); return me

def folha_fita(M, base, comp, larg, dirc, fase):
    """Fita de Vallisneria: sobe, curva para 'dirc' cada vez mais, gira devagar, afina no último trecho."""
    N = 14; ang0 = rnd.uniform(0, 6.283); giro = rnd.uniform(-2.5, 2.5); curva = rnd.uniform(0.6, 1.25)
    p = base.copy(); prev = None; t_ = Vector((0, 0, 1))
    for i in range(N + 1):
        t = i / N
        alvo = (Vector((0, 0, 1)) * (1 - t * curva * 0.85) + dirc * t * curva + Vector((math.sin(t * 5 + fase), math.cos(t * 4 + fase), 0)) * 0.08).normalized()
        if i: p = p + alvo * (comp / N)
        a = ang0 + giro * t
        lado = alvo.cross(Vector((math.cos(a), math.sin(a), 0))).normalized()
        if lado.length < 0.1: lado = Vector((1, 0, 0))
        w = larg * (1.0 if t < 0.8 else max(0.08, (1 - t) / 0.2)) * (0.75 + 0.25 * min(1, t * 6))
        a0 = M.vert(p - lado * w * 0.5, (0.0, t), (t, fase / 6.283, 0, 1)); a1 = M.vert(p + lado * w * 0.5, (1.0, t), (t, fase / 6.283, 0, 1))
        if prev: M.F.append((prev[0], prev[1], a1, a0))
        prev = (a0, a1)

def haste_elodea(M, base, comp, dirc, fase):
    """Elódea: haste fina (5 lados) com verticilos de 4 folhinhas lanceoladas a cada ~3 cm."""
    N = max(12, int(comp / 0.02)); lados = 3; r = 0.0026; aneis = []; p = base.copy()
    curva = rnd.uniform(0.2, 0.7); dx = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)) * 0.3
    for i in range(N + 1):
        t = i / N
        d = (Vector((0, 0, 1)) + (dirc + dx) * t * curva + Vector((math.sin(t * 6 + fase), 0, 0)) * 0.05).normalized()
        if i: p = p + d * (comp / N)
        e1 = d.cross(Vector((0, 1, 0))).normalized(); e2 = d.cross(e1).normalized()
        anel = [M.vert(p + (e1 * math.cos(2 * math.pi * k / lados) + e2 * math.sin(2 * math.pi * k / lados)) * r, (k / lados, t), (t, fase / 6.283, 0, 1)) for k in range(lados)]
        if aneis:
            a = aneis[-1]
            for k in range(lados): M.F.append((a[k], a[(k + 1) % lados], anel[(k + 1) % lados], anel[k]))
        aneis.append(anel)
        if i % 1 == 0 and 0 < i:
            tam = 0.016 + 0.012 * min(1, t * 3) * (1.1 - 0.3 * t)                  # folhas um pouco menores na ponta
            for k in range(4):
                a = 2 * math.pi * k / 4 + i * 0.785
                rad = (e1 * math.cos(a) + e2 * math.sin(a))
                ab = 1.05 - 0.45 * t                                                 # embaixo abertas, na ponta fechando (broto)
                eixo = (rad * math.cos(ab) + d * math.sin(ab)).normalized()
                lar = eixo.cross(d).normalized() * tam * 0.13
                b0 = p + rad * r; meio = b0 + eixo * tam * 0.45; pt = b0 + eixo * tam
                v0 = M.vert(b0, (0.5, 0), (t, fase / 6.283, 0, 1)); v1 = M.vert(meio - lar, (0, 0.5), (t, fase / 6.283, 0, 1))
                v2 = M.vert(pt, (0.5, 1), (t, fase / 6.283, 0, 1)); v3 = M.vert(meio + lar, (1, 0.5), (t, fase / 6.283, 0, 1))
                M.F.append((v0, v1, v2, v3))

npl = 0; nel = 0
for i in range(650):
    p, n, d = ponto(0.45, 3.4, mancha=0.045, limiar=-0.1)
    if p is None: continue
    M = Malha(); dirc = (CORRENTE + Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.4, 0.4), 0))).normalized()
    for k in range(rnd.randint(12, 28)):
        a = rnd.uniform(0, 6.283); r = rnd.uniform(0, 0.07)
        comp = min(rnd.uniform(0.45, 1.6), d * rnd.uniform(0.55, 0.95))
        folha_fita(M, Vector((math.cos(a) * r, math.sin(a) * r, -0.02)), comp, rnd.uniform(0.008, 0.014), dirc, rnd.uniform(0, 6.283))
    o = bpy.data.objects.new(f"FitaDagua_{npl:03d}", M.pronta(f"FitaDagua_{npl:03d}")); cPla.objects.link(o); o.location = p; npl += 1
for i in range(90):
    p, n, d = ponto(0.9, 3.8, mancha=0.05, limiar=0.05)
    if p is None: continue
    M = Malha(); dirc = (CORRENTE + Vector((rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), 0))).normalized()
    for k in range(rnd.randint(6, 12)):
        a = rnd.uniform(0, 6.283); r = rnd.uniform(0, 0.12)
        haste_elodea(M, Vector((math.cos(a) * r, math.sin(a) * r, -0.02)), min(rnd.uniform(0.35, 1.3), d * 0.8), dirc, rnd.uniform(0, 6.283))
    o = bpy.data.objects.new(f"Elodea_{nel:02d}", M.pronta(f"Elodea_{nel:02d}")); cPla.objects.link(o); o.location = p; nel += 1

tris = sum(sum(len(f.vertices) - 2 for f in o.data.polygons) for o in raiz.all_objects)
print(f"pedras {npd}, grupos de seixos {nseixo}, touceiras de fita-d'água {npl}, elódeas {nel}; triângulos {tris}; água z {AGUA:.2f}")

# GUARDA-CHUVA urbano comum (18/10/2026) — modelo realista (nada low poly) + PBR, objeto "GuardaChuva".
# Medidas reais de um guarda-chuva de 1 m de diâmetro (8 varetas): copa em domo de 0,22 m de altura com a borda recortada entre as
# varetas e o pano estufado; varetas de metal por baixo do pano com ponteiras; 8 hastes de abertura até o corredor; haste de metal
# Ø11 mm com ponteira em cima; cabo em J de plástico Ø24 mm.  Origem = centro da pegada (meio da parte reta do cabo), eixo Z = haste.
# Escala do objeto = altura do esqueleto / 1,70 (no jogo o morador vai a 1,70 m e o guarda-chuva fica com 1 m), como o celular.
# Tecido: texturas APROVADAS de tecido impermeável (cenarios/pipa_realista/tex_impermeavel_APROVADO_2026-10-18).
import bpy, bmesh, math, json, os
from mathutils import Vector, Matrix
TEX = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/tex_impermeavel_APROVADO_2026-10-18/"
ENC = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/celular_encaixe_APROVADO.json"))
ESC = ENC["altura_esqueleto_m"] / 1.70
R = 0.50; HD = 0.22; NV = 8
Z_TOPO = 0.065 + 0.62
def perfil(r):                                          # altura do pano (abaixo do topo) em função do raio
    return Z_TOPO - HD * (r / R) ** 1.8
def borda(theta):                                       # recorte da borda entre varetas (pano puxado p/ dentro)
    v = (theta / (2 * math.pi / NV)) % 1.0
    return 1.0 - 0.075 * math.sin(math.pi * v)
def estufa(theta, u):
    v = (theta / (2 * math.pi / NV)) % 1.0
    return 0.010 * math.sin(math.pi * v) * math.sin(math.pi * min(1.0, u * 1.05))

for n in ("GuardaChuva",):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o)
for m in ("GC_nailon", "GC_metal", "GC_plastico"):
    mm = bpy.data.materials.get(m)
    if mm: bpy.data.materials.remove(mm)

bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
SLOT = {"pano": 0, "metal": 1, "plastico": 2}
def face(vs, slot, uvs=None):
    f = bm.faces.new(vs); f.material_index = SLOT[slot]; f.smooth = True
    if uvs:
        for lp, uv in zip(f.loops, uvs): lp[uvl].uv = uv
    return f

# ---- copa (anel de 8×18 = 144 segmentos × 28 anéis), uma malha só sem costura aberta
NA = NV * 18; NR = 28
anel = []
top = bm.verts.new((0, 0, Z_TOPO + 0.004))
for j in range(1, NR + 1):
    u = j / NR; lin = []
    for i in range(NA):
        th = 2 * math.pi * i / NA; r = R * u * (1.0 if u < 0.5 else 1.0 - (1.0 - borda(th)) * ((u - 0.5) / 0.5) ** 2)
        z = perfil(r) + estufa(th, u)
        lin.append(bm.verts.new((r * math.cos(th), r * math.sin(th), z)))
    anel.append(lin)
def uvp(i, j):                                          # cada gomo é um retângulo de UV (trama acompanha o gomo)
    th = (i % NA) / NA * NV; return (th % 1.0 if (i % NA) % 18 else (0.0 if i % NA == 0 or True else 1.0), j / NR)
for i in range(NA):
    i2 = (i + 1) % NA; u0 = (i % 18) / 18; u1 = ((i % 18) + 1) / 18
    face([top, anel[0][i], anel[0][i2]], "pano", [(0.5 * (u0 + u1), 0.0), (u0, 1 / NR), (u1, 1 / NR)])
    for j in range(NR - 1):
        face([anel[j][i], anel[j + 1][i], anel[j + 1][i2], anel[j][i2]], "pano", [(u0, (j + 1) / NR), (u0, (j + 2) / NR), (u1, (j + 2) / NR), (u1, (j + 1) / NR)])

# ---- tubos (varetas, hastes, haste central) por varredura de círculos
def tubo(pts, raio, slot, lados=10, tampa=True):
    rings = []; n = len(pts)
    for k, p in enumerate(pts):
        t = (pts[min(k + 1, n - 1)] - pts[max(k - 1, 0)]).normalized()
        a = t.cross(Vector((0, 0, 1))); a = a.normalized() if a.length > 1e-4 else Vector((1, 0, 0)); b = t.cross(a).normalized()
        rr = raio(k / (n - 1)) if callable(raio) else raio
        rings.append([bm.verts.new(p + (a * math.cos(2 * math.pi * s / lados) + b * math.sin(2 * math.pi * s / lados)) * rr) for s in range(lados)])
    for k in range(n - 1):
        for s in range(lados):
            s2 = (s + 1) % lados; face([rings[k][s], rings[k][s2], rings[k + 1][s2], rings[k + 1][s]], slot)
    if tampa:
        face(list(reversed(rings[0])), slot); face(rings[-1], slot)
for i in range(NV):
    th = 2 * math.pi * i / NV; c, s_ = math.cos(th), math.sin(th)
    pts = []
    for k in range(30):
        r = 0.03 + (R * 1.005 - 0.03) * k / 29; pts.append(Vector((r * c, r * s_, perfil(r) - 0.0035)))
    tubo(pts, 0.0019, "metal", 8)
    pe = pts[-1]                                                    # ponteira da vareta
    tubo([pe + Vector((c, s_, 0)) * 0.002, pe + Vector((c, s_, -0.15)).normalized() * 0.022], lambda x: 0.0034 - 0.0014 * x, "plastico", 10)
    rr = 0.28; p_rib = Vector((rr * c, rr * s_, perfil(rr) - 0.006))   # haste de abertura: corredor -> meio da vareta
    p_run = Vector((0.012 * c, 0.012 * s_, Z_TOPO - 0.30))
    tubo([p_run.lerp(p_rib, t / 8) for t in range(9)], 0.0016, "metal", 8)
tubo([Vector((0, 0, 0.065 - 0.005)) + Vector((0, 0, (Z_TOPO + 0.006 - 0.06) * t / 40)) for t in range(41)], 0.0055, "metal", 16)
tubo([Vector((0, 0, Z_TOPO - 0.33 + 0.06 * t / 6)) for t in range(7)], 0.0115, "plastico", 20)          # corredor
tubo([Vector((0, 0, Z_TOPO - 0.012 + 0.02 * t / 4)) for t in range(5)], 0.012, "plastico", 20)           # cabeça (notch) no topo
tubo([Vector((0, 0, Z_TOPO + 0.008 + 0.045 * t / 10)) for t in range(11)], lambda x: 0.005 - 0.0025 * x, "metal", 12)   # ponteira de cima
# ---- cabo em J: parte reta (pegada, Ø26 mm) + curva de 180° (raio 45 mm) para trás (−X), com acabamento arredondado
reta = [Vector((0, 0, -0.065 + 0.135 * t / 20)) for t in range(21)]
tubo(reta, lambda x: 0.012 if x < 0.85 else 0.012 - 0.0035 * (x - 0.85) / 0.15, "plastico", 24)
cur = [Vector((-0.045 + 0.045 * math.cos(math.pi * t / 24), 0, -0.065 - 0.045 * math.sin(math.pi * t / 24))) for t in range(25)]
cur += [Vector((-0.09, 0, -0.065 + 0.03 * t / 6)) for t in range(1, 7)]
tubo(cur, lambda x: 0.011 if x < 0.9 else 0.011 - 0.003 * (x - 0.9) / 0.1, "plastico", 24)

me = bpy.data.meshes.new("GuardaChuva"); bm.to_mesh(me); bm.free()
ob = bpy.data.objects.new("GuardaChuva", me); bpy.context.scene.collection.objects.link(ob)
mod = ob.modifiers.new("espessura_pano", "SOLIDIFY"); mod.thickness = 0.0007; mod.offset = 0.0
ob.modifiers.new("suave", "SUBSURF").levels = 1; ob.modifiers["suave"].render_levels = 2
ob.scale = (ESC, ESC, ESC)

# ---- materiais PBR
def img(n):
    p = TEX + n
    return bpy.data.images.load(p, check_existing=True) if os.path.exists(p) else None
def mat_nailon():
    m = bpy.data.materials.new("GC_nailon"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 0.42; b.inputs["Base Color"].default_value = (0.020, 0.035, 0.085, 1)
    if "Sheen Weight" in b.inputs: b.inputs["Sheen Weight"].default_value = 0.25
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (6.0, 14.0, 1.0)
    nt.links.new(tc.outputs["UV"], mp.inputs["Vector"])
    ic = img("tecido_trama_cor.png"); inr = img("tecido_trama_normal.png")
    if ic:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = ic; nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs["Factor"].default_value = 0.55
        mx.inputs[6].default_value = (0.020, 0.035, 0.085, 1); nt.links.new(t.outputs["Color"], mx.inputs[7])
        nt.links.new(mx.outputs[2], b.inputs["Base Color"])
    if inr:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = inr; t.image.colorspace_settings.name = "Non-Color"; nt.links.new(mp.outputs["Vector"], t.inputs["Vector"])
        nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 0.6; nt.links.new(t.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return m
def mat_simples(nome, cor, metal, rough):
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = cor; b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough
    return m
ob.data.materials.append(mat_nailon())
ob.data.materials.append(mat_simples("GC_metal", (0.62, 0.63, 0.65, 1), 1.0, 0.32))
ob.data.materials.append(mat_simples("GC_plastico", (0.035, 0.030, 0.028, 1), 0.0, 0.45))
ob.hide_viewport = False
dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg)
print("GuardaChuva:", len(me.vertices), "vértices base,", len(ev.data.vertices), "avaliados | escala", round(ESC, 3),
      "| diâmetro no jogo 1,00 m | dims aqui", tuple(round(d, 3) for d in ob.dimensions))

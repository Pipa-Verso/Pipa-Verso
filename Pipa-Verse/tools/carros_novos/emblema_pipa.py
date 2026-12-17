# Emblema cromado da pipa (substitui o símbolo de marca dos carros). Medidas em metros.
import bpy, math
from mathutils import Vector

COL = "Emblema_Pipa"
for o in list(bpy.data.objects):
    if o.name.startswith("EP_") or o.name == "Emblema_Pipa":
        bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections.get(COL) or bpy.data.collections.new(COL)
if COL not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(col)

# cromo
mat = bpy.data.materials.get("Cromo_Pipa") or bpy.data.materials.new("Cromo_Pipa")
mat.use_nodes = True
b = mat.node_tree.nodes.get("Principled BSDF")
b.inputs["Base Color"].default_value = (0.92, 0.93, 0.95, 1)
b.inputs["Metallic"].default_value = 1.0
b.inputs["Roughness"].default_value = 0.06

ESP = 0.0025   # espessura (metade, extrude da curva)
BEV = 0.0012   # chanfro arredondado

def curva(nome, splines, ciclico=True, fill="BOTH", ext=ESP, bev=BEV, bevel_res=3):
    cu = bpy.data.curves.new(nome, "CURVE")
    cu.dimensions = "2D"
    cu.fill_mode = fill
    cu.extrude = ext
    cu.bevel_depth = bev
    cu.bevel_resolution = bevel_res
    for pts in splines:
        sp = cu.splines.new("POLY")
        sp.points.add(len(pts) - 1)
        for p, (x, y) in zip(sp.points, pts):
            p.co = (x, y, 0, 1)
        sp.use_cyclic_u = ciclico
    ob = bpy.data.objects.new(nome, cu)
    col.objects.link(ob)
    return ob

# pipa em losango: topo, direita, baixo, esquerda
T, R, B, L = (0, 0.050), (0.034, 0.014), (0, -0.040), (-0.034, 0.014)
def encolher(pts, d):
    c = Vector((0, 0.008))
    out = []
    for x, y in pts:
        v = Vector((x, y)) - c
        out.append(tuple(c + v * (1 - d / v.length)))
    return out
fora = [T, R, B, L]
dentro = encolher(fora, 0.0055)
aro = curva("EP_aro", [fora, dentro[::-1]])

# varetas: vertical (T-B) e horizontal (L-R), um pouco mais altas que o aro
def barra(a, b, larg):
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    n = Vector((-d.y, d.x)) * larg / 2
    return [tuple(a + n), tuple(b + n), tuple(b - n), tuple(a - n)]
vv = curva("EP_vareta_v", [barra(dentro[0], dentro[2], 0.0032)], ext=ESP * 1.15)
# vareta de lado envergada em arco (como a pipa de verdade), sobe até 9 mm acima da linha das pontas
def arco(a, b, flecha, larg, n=24):
    a, b = Vector(a), Vector(b)
    meio = []
    for k in range(n + 1):
        t = k / n
        p = a.lerp(b, t) + Vector((0, flecha * 4 * t * (1 - t)))
        meio.append(p)
    lado1, lado2 = [], []
    for i, p in enumerate(meio):
        d = (meio[min(i + 1, n)] - meio[max(i - 1, 0)]).normalized()
        nn = Vector((-d.y, d.x)) * larg / 2
        lado1.append(tuple(p + nn)); lado2.append(tuple(p - nn))
    return lado1 + lado2[::-1]
vh = curva("EP_vareta_h", [arco(dentro[3], dentro[1], 0.009, 0.0030)], ext=ESP * 1.15)

# papel: uma placa só, rebaixada, por baixo das varetas
paineis = [curva("EP_papel", [encolher(fora, 0.004)], ext=ESP * 0.55, bev=BEV * 0.5)]

# rabiola: linha em S saindo da ponta de baixo + 2 laços
pts = []
for k in range(25):
    t = k / 24
    pts.append((0.010 * math.sin(t * math.pi * 1.6), -0.040 - 0.032 * t))
lado_a = []; lado_b = []
for i, (x, y) in enumerate(pts):
    j = min(i + 1, len(pts) - 1); h = max(i - 1, 0)
    d = (Vector(pts[j]) - Vector(pts[h])).normalized()
    n = Vector((-d.y, d.x)) * 0.0011
    lado_a.append(tuple(Vector((x, y)) + n)); lado_b.append(tuple(Vector((x, y)) - n))
linha = curva("EP_rabiola", [lado_a + lado_b[::-1]], ext=ESP * 0.6, bev=BEV * 0.5)

def laco(cx, cy, ang, s=0.0055):
    ca, sa = math.cos(ang), math.sin(ang)
    def rot(x, y): return (cx + x * ca - y * sa, cy + x * sa + y * ca)
    asa = [(0, 0), (s, s * 0.6), (s * 1.05, -s * 0.6)]
    return [[rot(x, y) for x, y in asa], [rot(-x, y) for x, y in asa][::-1]]
lacos = []
for k, t in enumerate((0.38, 0.80)):
    i = int(t * 24)
    x, y = pts[i]
    for n2, tri in enumerate(laco(x, y, 0.15 * (1 if k else -1))):
        lacos.append(curva(f"EP_laco_{k}_{n2}", [tri], ext=ESP * 0.7, bev=BEV * 0.6))

# converte tudo em malha e junta num objeto só
objs = [aro, vv, vh, linha] + paineis + lacos
bpy.ops.object.select_all(action="DESELECT")
for o in objs:
    o.select_set(True)
bpy.context.view_layer.objects.active = aro
bpy.ops.object.convert(target="MESH")
bpy.ops.object.join()
em = bpy.context.view_layer.objects.active
em.name = "Emblema_Pipa"
em.data.name = "Emblema_Pipa"
em.data.materials.clear(); em.data.materials.append(mat)
bpy.ops.object.shade_auto_smooth(angle=math.radians(40))
# de pé, virado para -Y (frente de carro em Blender), base no z=0
em.rotation_euler = (math.radians(90), 0, 0)
bpy.ops.object.transform_apply(rotation=True)
bb = [em.matrix_world @ Vector(v) for v in em.bound_box]
print("medidas (m):", [round(max(v[i] for v in bb) - min(v[i] for v in bb), 4) for i in range(3)])
print("faces:", len(em.data.polygons))

# vista: material preview, foco no emblema
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == "VIEW_3D":
            sp = a.spaces.active
            sp.shading.type = "MATERIAL"
            sp.clip_start = 0.001
            r3 = sp.region_3d
            r3.view_location = Vector((0, 0, 0.005))
            r3.view_distance = 0.22
            from mathutils import Euler
            r3.view_rotation = Euler((math.radians(82), 0, math.radians(-18))).to_quaternion()
bpy.ops.wm.save_as_mainfile(filepath=r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_novos.blend")

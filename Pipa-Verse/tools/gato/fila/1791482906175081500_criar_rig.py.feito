# Esqueleto do gato com a estrutura do original (coluna, rabo de 6, patas), encaixado nas medidas de anatomia.py (frente -Y, esquerda +X).
# Pele: pesos automáticos ampliando 20x (o cálculo de calor falha em malha pequena). Olhos presos à cabeça (100%).
import bpy
from mathutils import Vector
col = bpy.data.collections["Gato"]; col.hide_viewport = False
if "Gato_variacoes" in bpy.data.collections:   # cópias de comparação: as cores ficam nos materiais Pelo_*/Olho_*
    for o in list(bpy.data.collections["Gato_variacoes"].objects): bpy.data.objects.remove(o, do_unlink=True)
if "Gato_rig" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Gato_rig"], do_unlink=True)
g = bpy.data.objects["Gato"]; g.scale = (1, 1, 1); olhos = [bpy.data.objects["Olho_E"], bpy.data.objects["Olho_D"]]
for o in [g] + olhos:
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.vertex_groups.clear(); o.parent = None
ad = bpy.data.armatures.new("Gato_rig"); arm = bpy.data.objects.new("Gato_rig", ad); col.objects.link(arm); ad.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
O = [
    ("raiz",    (0, 0.00, 0.20), (0, 0.00, 0.25), None, False),
    ("pelve",   (0, 0.17, 0.225), (0, 0.08, 0.245), "raiz", False),
    ("lombar",  (0, 0.08, 0.245), (0, -0.03, 0.25), "pelve", True),
    ("torax",   (0, -0.03, 0.25), (0, -0.15, 0.245), "lombar", True),
    ("pescoco", (0, -0.15, 0.245), (0, -0.215, 0.29), "torax", True),
    ("cabeca",  (0, -0.215, 0.29), (0, -0.305, 0.285), "pescoco", True),
]
RABO = [(0, 0.185, 0.248), (0, 0.215, 0.228), (0, 0.250, 0.205), (0, 0.285, 0.172), (0, 0.320, 0.140), (0, 0.355, 0.118), (0, 0.395, 0.098)]
for i in range(6): O.append((f"rabo{i+1}", RABO[i], RABO[i + 1], "pelve" if i == 0 else f"rabo{i}", i > 0))
for lado, xd, xt in (("E", 0.028, 0.030), ("D", -0.024, -0.017)):
    s = 1 if lado == "E" else -1
    O += [  # dianteira: escápula (topo do ombro) -> ombro -> cotovelo -> punho -> almofada -> ponta dos dedos
        (f"escapula.{lado}", (xd * 0.7, -0.10, 0.27), (xd + 0.012 * s, -0.16, 0.19), "torax", False),
        (f"braco.{lado}",    (xd + 0.012 * s, -0.16, 0.19), (xd + 0.008 * s, -0.122, 0.125), f"escapula.{lado}", True),
        (f"antebraco.{lado}",(xd + 0.008 * s, -0.122, 0.125), (xd, -0.134, 0.045), f"braco.{lado}", True),
        (f"mao.{lado}",      (xd, -0.134, 0.045), (xd, -0.152, 0.016), f"antebraco.{lado}", True),
        (f"dedosf.{lado}",   (xd, -0.152, 0.016), (xd, -0.182, 0.008), f"mao.{lado}", True),
        # traseira: quadril -> joelho (frente) -> jarrete (atrás, alto) -> almofada -> ponta
        (f"coxa.{lado}",     (xt + 0.008 * s, 0.13, 0.20), (xt + 0.006 * s, 0.085, 0.145), "pelve", False),
        (f"perna.{lado}",    (xt + 0.006 * s, 0.085, 0.145), (xt, 0.152, 0.072), f"coxa.{lado}", True),
        (f"canela.{lado}",   (xt, 0.152, 0.072), (xt, 0.140, 0.016), f"perna.{lado}", True),
        (f"dedost.{lado}",   (xt, 0.140, 0.016), (xt, 0.120, 0.008), f"canela.{lado}", True),
    ]
eb = ad.edit_bones
for nome, h, t, pai, con in O:
    b = eb.new(nome); b.head = Vector(h); b.tail = Vector(t)
    if pai: b.parent = eb[pai]; b.use_connect = con
for b in eb: b.align_roll(Vector((0, 0, 1)) if abs(b.vector.normalized().z) < 0.9 else Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT')
K = 20.0
for o in (g, arm): o.scale = (K, K, K)
bpy.ops.object.select_all(action='DESELECT')
for o in (g, arm): o.select_set(True)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
bpy.ops.object.select_all(action='DESELECT'); g.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
g.parent = None
for o in (g, arm): o.scale = (1 / K, 1 / K, 1 / K)
bpy.ops.object.select_all(action='DESELECT')
for o in (g, arm): o.select_set(True)
bpy.context.view_layer.objects.active = arm; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
g.parent = arm; g.matrix_parent_inverse.identity(); g.modifiers["Armature"].object = arm
sem = [v.index for v in g.data.vertices if sum(x.weight for x in v.groups) < 1e-4]
def dseg(p, a, b): ab = b - a; t = max(0, min(1, (p - a).dot(ab) / ab.length_squared)); return (a + ab * t - p).length
for i in sem:
    p = g.data.vertices[i].co; bn = min(ad.bones, key=lambda b: dseg(p, b.head_local, b.tail_local)); g.vertex_groups[bn.name].add([i], 1.0, 'REPLACE')
for o in olhos:   # olhos 100% na cabeça
    mw = o.matrix_world.copy(); o.vertex_groups.new(name="cabeca").add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    m = o.modifiers.new("Armature", 'ARMATURE'); m.object = arm; o.parent = arm; o.matrix_world = mw
print("ossos", len(ad.bones), "| sem peso corrigidos", len(sem), "de", len(g.data.vertices))
for vg in g.vertex_groups:
    n = sum(1 for v in g.data.vertices for x in v.groups if x.group == vg.index and x.weight > 0.5)
    print(f"  {vg.name:12s} {n}")
bpy.ops.wm.save_mainfile()

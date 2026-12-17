# Esqueleto da galinha com a mesma estrutura do "Rig referencia.glb" (raiz, corpo, pescoço, cabeça, rabo, 4 segmentos por perna),
# encaixado na anatomia medida da galinha (frente = -Y, esquerda = +X, metros, chão z=0). Pele por pesos automáticos.
import bpy
from mathutils import Vector
for n in ("Galinha_rig",):
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
col = bpy.data.collections["Galinha"]; g = bpy.data.objects["Galinha"]
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None
arm_d = bpy.data.armatures.new("Galinha_rig"); arm = bpy.data.objects.new("Galinha_rig", arm_d); col.objects.link(arm)
arm_d.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
OSSOS = [  # nome, cabeça, ponta, pai, conectado
    ("raiz",    (0, 0.010, 0.150), (0, 0.010, 0.200), None, False),
    ("corpo",   (0, 0.050, 0.170), (0, -0.090, 0.280), "raiz", False),
    ("pescoco", (0, -0.090, 0.280), (0, -0.165, 0.385), "corpo", True),
    ("cabeca",  (0, -0.165, 0.385), (0, -0.239, 0.399), "pescoco", True),
    ("rabo",    (0, 0.080, 0.250), (0, 0.200, 0.360), "corpo", False),
]
for lado, sx in (("E", 1), ("D", -1)):
    OSSOS += [
        (f"coxa.{lado}",   (0.040*sx, 0.012, 0.160), (0.045*sx, -0.028, 0.115), "corpo", False),
        (f"perna.{lado}",  (0.045*sx, -0.028, 0.115), (0.040*sx, -0.002, 0.075), f"coxa.{lado}", True),
        (f"canela.{lado}", (0.040*sx, -0.002, 0.075), (0.040*sx, -0.014, 0.016), f"perna.{lado}", True),
        (f"dedos.{lado}",  (0.040*sx, -0.014, 0.016), (0.042*sx, -0.100, 0.004), f"canela.{lado}", True),
    ]
eb = arm_d.edit_bones
for nome, h, t, pai, con in OSSOS:
    b = eb.new(nome); b.head = Vector(h); b.tail = Vector(t)
    if pai: b.parent = eb[pai]; b.use_connect = con
# rolo: eixo Z local de cada osso apontando para cima/frente de forma consistente
for b in eb: b.align_roll(Vector((0, 0, 1)) if abs(b.vector.normalized().z) < 0.9 else Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT')
# pele
# o cálculo de calor do Blender falha em malha pequena: amplia 20x só durante o cálculo
K = 20.0
for o in (g, arm): o.scale = (K, K, K)
bpy.ops.object.select_all(action='DESELECT')
for o in (g, arm): o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
bpy.ops.object.select_all(action='DESELECT'); g.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
g.parent = None
for o in (g, arm): o.scale = (1/K, 1/K, 1/K)
bpy.ops.object.select_all(action='DESELECT')
for o in (g, arm): o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
g.parent = arm; g.matrix_parent_inverse.identity()
g.modifiers["Armature"].object = arm
semPeso = sum(1 for v in g.data.vertices if not v.groups or sum(x.weight for x in v.groups) < 1e-4)
print("ossos", len(arm_d.bones), "grupos", [vg.name for vg in g.vertex_groups], "vertices sem peso", semPeso, "de", len(g.data.vertices))
bpy.ops.wm.save_mainfile()

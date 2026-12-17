# Esqueleto do tatu (medidas de anat_tatu*.py; frente −Y, esquerda +X). Pesos: rodar pesos_calor.py depois.
import bpy
from mathutils import Vector
g = bpy.data.objects["Onca"]; col = bpy.data.collections["Onca_jogo"]; g.location = (0, 0, 0)
for c in bpy.data.collections: c.hide_viewport = (c != col)
if "Onca_rig" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Onca_rig"], do_unlink=True)
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None
ad = bpy.data.armatures.new("Onca_rig"); arm = bpy.data.objects.new("Onca_rig", ad); col.objects.link(arm); ad.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
C = 0.0095   # linha central da malha
def X(m, s): return C + m * s
O = [("raiz", (C, 0.0, 0.40), (C, 0.0, 0.50), None, False),
     ("pelve", (C, 0.455, 0.632), (C, 0.210, 0.643), "raiz", False), ("lombar", (C, 0.210, 0.643), (C, -0.037, 0.624), "pelve", True),
     ("torax", (C, -0.037, 0.624), (C, -0.335, 0.650), "lombar", True), ("pescoco", (C, -0.335, 0.650), (C, -0.513, 0.675), "torax", True),
     ("cabeca", (C, -0.513, 0.675), (C, -0.800, 0.620), "pescoco", True)]
R = [(C, 0.485, 0.667), (C, 0.547, 0.514), (C, 0.594, 0.394), (C, 0.650, 0.330), (C, 0.706, 0.271), (C, 0.827, 0.278), (C, 0.926, 0.346)]
for i in range(6): O.append((f"rabo{i+1}", R[i], R[i + 1], "pelve" if i == 0 else f"rabo{i}", i > 0))
for l, s in (("E", 1), ("D", -1)):
    O += [(f"escapula.{l}", (X(0.0975, s), -0.300, 0.705), (X(0.149, s), -0.340, 0.551), "torax", False),
          (f"braco.{l}", (X(0.149, s), -0.340, 0.551), (X(0.1465, s), -0.342, 0.350), f"escapula.{l}", True),
          (f"antebraco.{l}", (X(0.1465, s), -0.342, 0.350), (X(0.1275, s), -0.347, 0.144), f"braco.{l}", True),
          (f"mao.{l}", (X(0.1275, s), -0.347, 0.144), (X(0.1250, s), -0.370, 0.035), f"antebraco.{l}", True),
          (f"dedosf.{l}", (X(0.1250, s), -0.370, 0.035), (X(0.1300, s), -0.470, 0.008), f"mao.{l}", True),
          (f"coxa.{l}", (X(0.1025, s), 0.361, 0.612), (X(0.1175, s), 0.296, 0.389), "pelve", False),
          (f"perna.{l}", (X(0.1175, s), 0.296, 0.389), (X(0.1310, s), 0.450, 0.180), f"coxa.{l}", True),
          (f"canela.{l}", (X(0.1310, s), 0.450, 0.180), (X(0.1400, s), 0.390, 0.030), f"perna.{l}", True),
          (f"dedost.{l}", (X(0.1400, s), 0.390, 0.030), (X(0.1420, s), 0.335, 0.008), f"canela.{l}", True)]
eb = ad.edit_bones
for n, h, t, p, c in O:
    b = eb.new(n); b.head = Vector(h); b.tail = Vector(t)
    if p: b.parent = eb[p]; b.use_connect = c
for b in eb: b.align_roll(Vector((0, 0, 1)) if abs(b.vector.normalized().z) < 0.9 else Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT'); print("ossos", len(ad.bones)); bpy.ops.wm.save_mainfile()

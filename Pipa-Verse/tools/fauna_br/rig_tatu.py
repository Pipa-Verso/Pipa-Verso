# Esqueleto do tatu (medidas de anat_tatu*.py; frente −Y, esquerda +X). Pesos: rodar pesos_calor.py depois.
import bpy
from mathutils import Vector
g = bpy.data.objects["Tatu"]; col = bpy.data.collections["Tatu_jogo"]; g.location = (0, 0, 0)
for c in bpy.data.collections: c.hide_viewport = (c != col)
if "Tatu_rig" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Tatu_rig"], do_unlink=True)
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None
ad = bpy.data.armatures.new("Tatu_rig"); arm = bpy.data.objects.new("Tatu_rig", ad); col.objects.link(arm); ad.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
O = [("raiz", (0, -0.15, 0.08), (0, -0.15, 0.11), None, False),
     ("pelve", (0, -0.02, 0.13), (0, -0.10, 0.15), "raiz", False), ("lombar", (0, -0.10, 0.15), (0, -0.18, 0.155), "pelve", True),
     ("torax", (0, -0.18, 0.155), (0, -0.26, 0.14), "lombar", True), ("pescoco", (0, -0.26, 0.14), (0, -0.31, 0.12), "torax", True),
     ("cabeca", (0, -0.31, 0.12), (0, -0.405, 0.05), "pescoco", True)]
R = [(0, 0.0, 0.10), (0, 0.05, 0.055), (0, 0.10, 0.03), (0, 0.15, 0.016), (0, 0.20, 0.010), (0, 0.26, 0.007), (0, 0.314, 0.005)]
for i in range(6): O.append((f"rabo{i+1}", R[i], R[i + 1], "pelve" if i == 0 else f"rabo{i}", i > 0))
for l, s in (("E", 1), ("D", -1)):
    O += [(f"escapula.{l}", (0.02 * s, -0.24, 0.15), (0.045 * s, -0.28, 0.10), "torax", False),
          (f"braco.{l}", (0.045 * s, -0.28, 0.10), (0.04 * s, -0.26, 0.06), f"escapula.{l}", True),
          (f"antebraco.{l}", (0.04 * s, -0.26, 0.06), (0.037 * s, -0.285, 0.025), f"braco.{l}", True),
          (f"mao.{l}", (0.037 * s, -0.285, 0.025), (0.037 * s, -0.295, 0.008), f"antebraco.{l}", True),
          (f"dedosf.{l}", (0.037 * s, -0.295, 0.008), (0.037 * s, -0.315, 0.003), f"mao.{l}", True),
          (f"coxa.{l}", (0.060 * s, -0.030, 0.105), (0.050 * s, -0.080, 0.068), "pelve", False),
          (f"perna.{l}", (0.050 * s, -0.080, 0.068), (0.040 * s, -0.076, 0.035), f"coxa.{l}", True),
          (f"canela.{l}", (0.040 * s, -0.076, 0.035), (0.037 * s, -0.082, 0.012), f"perna.{l}", True),
          (f"dedost.{l}", (0.037 * s, -0.082, 0.012), (0.037 * s, -0.110, 0.003), f"canela.{l}", True)]
eb = ad.edit_bones
for n, h, t, p, c in O:
    b = eb.new(n); b.head = Vector(h); b.tail = Vector(t)
    if p: b.parent = eb[p]; b.use_connect = c
for b in eb: b.align_roll(Vector((0, 0, 1)) if abs(b.vector.normalized().z) < 0.9 else Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT'); print("ossos", len(ad.bones)); bpy.ops.wm.save_mainfile()

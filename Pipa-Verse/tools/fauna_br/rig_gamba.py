# Esqueleto do tatu (medidas de anat_tatu*.py; frente −Y, esquerda +X). Pesos: rodar pesos_calor.py depois.
import bpy
from mathutils import Vector
g = bpy.data.objects["Gamba"]; col = bpy.data.collections["Gamba_jogo"]; g.location = (0, 0, 0)
for c in bpy.data.collections: c.hide_viewport = (c != col)
if "Gamba_rig" in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects["Gamba_rig"], do_unlink=True)
for m in list(g.modifiers): g.modifiers.remove(m)
g.vertex_groups.clear(); g.parent = None
ad = bpy.data.armatures.new("Gamba_rig"); arm = bpy.data.objects.new("Gamba_rig", ad); col.objects.link(arm); ad.display_type = 'STICK'; arm.show_in_front = True
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
O = [("raiz", (0, 0, 0.08), (0, 0, 0.11), None, False),
     ("pelve", (0, 0.12, 0.13), (0, 0.03, 0.15), "raiz", False), ("lombar", (0, 0.03, 0.15), (0, -0.05, 0.155), "pelve", True),
     ("torax", (0, -0.05, 0.155), (0, -0.11, 0.15), "lombar", True), ("pescoco", (0, -0.11, 0.15), (0, -0.15, 0.15), "torax", True),
     ("cabeca", (0, -0.15, 0.15), (0, -0.212, 0.115), "pescoco", True)]
R = [(0, 0.16, 0.12), (0, 0.21, 0.115), (0, 0.26, 0.113), (0, 0.31, 0.112), (0, 0.36, 0.111), (0, 0.41, 0.109), (0, 0.452, 0.106)]
for i in range(6): O.append((f"rabo{i+1}", R[i], R[i + 1], "pelve" if i == 0 else f"rabo{i}", i > 0))
for l, s in (("E", 1), ("D", -1)):
    O += [(f"escapula.{l}", (0.020 * s, -0.06, 0.16), (0.035 * s, -0.090, 0.100), "torax", False),
          (f"braco.{l}", (0.035 * s, -0.090, 0.100), (0.047 * s, -0.045, 0.068), f"escapula.{l}", True),
          (f"antebraco.{l}", (0.047 * s, -0.045, 0.068), (0.047 * s, -0.062, 0.022), f"braco.{l}", True),
          (f"mao.{l}", (0.047 * s, -0.062, 0.022), (0.045 * s, -0.088, 0.007), f"antebraco.{l}", True),
          (f"dedosf.{l}", (0.045 * s, -0.088, 0.007), (0.043 * s, -0.118, 0.003), f"mao.{l}", True),
          (f"coxa.{l}", (0.050 * s, 0.090, 0.120), (0.048 * s, 0.072, 0.075), "pelve", False),
          (f"perna.{l}", (0.048 * s, 0.072, 0.075), (0.048 * s, 0.110, 0.030), f"coxa.{l}", True),
          (f"canela.{l}", (0.048 * s, 0.110, 0.030), (0.046 * s, 0.088, 0.010), f"perna.{l}", True),
          (f"dedost.{l}", (0.046 * s, 0.088, 0.010), (0.043 * s, 0.058, 0.003), f"canela.{l}", True)]
eb = ad.edit_bones
for n, h, t, p, c in O:
    b = eb.new(n); b.head = Vector(h); b.tail = Vector(t)
    if p: b.parent = eb[p]; b.use_connect = c
for b in eb: b.align_roll(Vector((0, 0, 1)) if abs(b.vector.normalized().z) < 0.9 else Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT'); print("ossos", len(ad.bones)); bpy.ops.wm.save_mainfile()

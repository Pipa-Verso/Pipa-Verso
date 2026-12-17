# Osso auxiliar "axila.E/D" (filho da escápula, mesma cabeça do braço). Pele interna/frontal do braço e do peito perto do ombro
# passa parte do peso do braço para ele; na animação ele gira metade do braço.
import bpy
from mathutils import Vector
g = bpy.data.objects["Onca"]; arm = bpy.data.objects["Onca_rig"]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
arm.hide_set(False); bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = arm; arm.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones
for l in "ED":
    n = f"axila.{l}"
    if n in eb: eb.remove(eb[n])
    b = eb.new(n); br = eb[f"braco.{l}"]; b.head = br.head.copy(); b.tail = br.head + (br.tail - br.head) * 0.6; b.roll = br.roll; b.parent = eb[f"escapula.{l}"]; b.use_connect = False
bpy.ops.object.mode_set(mode='OBJECT'); B = arm.data.bones
vg = {x.name: x for x in g.vertex_groups}
for l in "ED":
    if f"axila.{l}" not in vg: vg[f"axila.{l}"] = g.vertex_groups.new(name=f"axila.{l}")
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
F = globals().get("F_AXO", 0.6); R = globals().get("R_AXO", 0.16); n = 0
for l, s in (("E", 1), ("D", -1)):
    h = B[f"braco.{l}"].head_local
    for v in g.data.vertices:
        d = (v.co - h).length
        if d > R: continue
        dentro = ss(0.0, 0.05, (h.x - v.co.x) * s + 0.02)            # lado de dentro (peito) e frente do braço
        frente = ss(0.0, 0.05, (h.y - v.co.y) + 0.01)
        f = F * ss(R, R * 0.5, d) * max(dentro, frente * 0.6)
        ws = {g.vertex_groups[x.group].name: x.weight for x in v.groups}
        wb = ws.get(f"braco.{l}", 0.0)
        if f < 0.02 or wb < 0.02: continue
        vg[f"braco.{l}"].add([v.index], wb * (1 - f), 'REPLACE'); vg[f"axila.{l}"].add([v.index], ws.get(f"axila.{l}", 0) + wb * f, 'REPLACE'); n += 1
print("pele no osso da axila:", n); bpy.ops.wm.save_mainfile()

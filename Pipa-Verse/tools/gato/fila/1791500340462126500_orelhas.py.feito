# Ossos das orelhas (filhos da cabeça) e pesos só nos vértices das orelhas; o resto da malha não muda (andar aprovado intacto).
import bpy
from mathutils import Vector
g = bpy.data.objects["Gato"]; arm = bpy.data.objects["Gato_rig"]
vs = g.data.vertices
def ss(a, b, x): x = max(0, min(1, (x - a) / (b - a))); return x * x * (3 - 2 * x)
cab = [v for v in vs if v.co.y < -0.17]
pontas = {}
for lado, s in (("E", 1), ("D", -1)):
    lv = [v for v in cab if v.co.x * s > 0.004]
    pontas[lado] = max(lv, key=lambda v: v.co.z).co.copy()
print("pontas", {k: tuple(round(x, 3) for x in p) for k, p in pontas.items()})
bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones
for lado in "ED":
    n = f"orelha.{lado}"
    if n in eb: eb.remove(eb[n])
    t = pontas[lado]; base = Vector((t.x * 0.75, t.y + 0.008, 0.322))
    b = eb.new(n); b.head = base; b.tail = t; b.parent = eb["cabeca"]; b.align_roll(Vector((0, -1, 0)))
bpy.ops.object.mode_set(mode='OBJECT')
for lado, s in (("E", 1), ("D", -1)):
    n = f"orelha.{lado}"; vg = g.vertex_groups.get(n) or g.vertex_groups.new(name=n); cnt = 0
    for v in cab:
        if v.co.x * s < 0.003: continue
        w = ss(0.322, 0.337, v.co.z)
        if w <= 0: continue
        for x in v.groups:
            if g.vertex_groups[x.group].name != n: x.weight *= (1 - w)
        vg.add([v.index], w, 'REPLACE'); cnt += 1
    print(n, "vértices", cnt)
bpy.ops.wm.save_mainfile()

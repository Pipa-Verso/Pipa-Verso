import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
esc = [o for o in [G] + list(G.children_recursive) if not o.hide_get()]
for o in esc: o.hide_set(True)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
def rc(p, d):
    ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, O + p, d)
    return (round(loc.x,3), round(loc.y,3), round(loc.z,3), ob.name) if ok else None
for y in [-3.4 - 0.1 * k for k in range(12)]:
    print("y", round(y,2), "baixo:", rc(Vector((0.684, y, 2.3)), Vector((0, 0, -1))))
for z in (1.45, 1.55, 1.7, 1.9):
    print("z", z, "para trás:", rc(Vector((0.684, -4.6, z)), Vector((0, 1, 0))))
for y in (-4.0, -4.3):
    print("lado y", y, "->+x", rc(Vector((0.684, y, 1.5)), Vector((1, 0, 0))), "->-x", rc(Vector((0.684, y, 1.5)), Vector((-1, 0, 0))))
print("teto", rc(Vector((0.684, -4.6, 1.6)), Vector((0, 0, 1))))
v = bpy.data.objects["Onibus_Volante"]; print("volante", [round(c,3) for c in (v.matrix_world.translation - O)])
for o in esc: o.hide_set(False)

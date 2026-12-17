import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
col = bpy.data.collections["Mot_Onibus"]
esc = [o for o in [G] + list(G.children_recursive) if not o.hide_get()]
for o in esc: o.hide_set(True)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
for y in (-4.2, -4.4, -4.6, -4.8, -5.0, -5.2, -5.4):
    lin = []
    for x in (0.45, 0.6, 0.7, 0.8, 0.95):
        z = 2.4; hits = []
        while z > 0.3 and len(hits) < 4:
            ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, O + Vector((x, y, z)), Vector((0, 0, -1)))
            if not ok: break
            hits.append(f"{loc.z:.2f}{ob.name[:9]}"); z = loc.z - 0.005
        lin.append(f"x{x}: " + ",".join(hits))
    print(f"y{y}", " | ".join(lin))
# horizontal: encosto, de q para trás (+y)
for z in (1.1, 1.3, 1.5):
    ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, O + Vector((0.684, -4.9, z)), Vector((0, 1, 0)))
    print("para trás z", z, ok and (round(loc.y, 3), ob.name))
for o in esc: o.hide_set(False)

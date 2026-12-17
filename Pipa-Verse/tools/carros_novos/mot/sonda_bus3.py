import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
esc = [o for o in [G] + list(G.children_recursive) if not o.hide_get()]
for o in esc: o.hide_set(True)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
for x, y in ((0.535, -4.99), (0.939, -4.845), (0.944, -5.005), (0.53, -5.075)):
    z = 1.6; hits = []
    while len(hits) < 4:
        ok, loc, nor, i, ob, _ = bpy.context.scene.ray_cast(dg, O + Vector((x, y, z)), Vector((0, 0, -1)))
        if not ok: break
        hits.append(f"{loc.z:.3f} {ob.name}"); z = loc.z - 0.002
    print(x, y, hits)
for k in ("Pedal_Acel", "Pedal_Embr"):
    o = bpy.data.objects[f"Onibus_{k}"]; vs = [o.matrix_world @ v.co - O for v in o.data.vertices]
    print(k, "zmin", round(min(v.z for v in vs), 3), "media", tuple(round(c, 3) for c in sum(vs, Vector()) / len(vs)))
for o in esc: o.hide_set(False)

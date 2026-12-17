import bpy
from mathutils import Vector
import sys
alvo = sys.argv[-1] if False else None
g = bpy.data.objects["T3_Elevador_Topo"]; c = g.matrix_world.translation
dg = bpy.context.evaluated_depsgraph_get()
o = Vector((c.x, c.y, c.z + 2.0))
for i in range(4):
    ok, loc, n, idx, ob, M = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, -1)))
    if not ok: break
    print("bateu", ob.name, round(loc.z, 3), "material", ob.material_slots[ob.data.polygons[idx].material_index].material.name if ob.type == 'MESH' and ob.material_slots else "")
    o = loc + Vector((0, 0, -0.001))
g = bpy.data.objects["T3_Elevador_Terreo"]; c = g.matrix_world.translation
o = Vector((c.x - 3.5, c.y + 4.0, c.z + 2.0))   # recepção
ok, loc, n, idx, ob, M = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, -1)))
print("recepção: bateu", ob.name if ok else None, round(loc.z, 3) if ok else "")

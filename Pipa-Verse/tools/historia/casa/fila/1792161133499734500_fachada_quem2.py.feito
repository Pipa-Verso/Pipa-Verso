import bpy
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
for z in (0.6, 1.4, 2.0, 2.5):
    linha = []
    for x in [ -41.0 + 0.5 * k for k in range(21)]:
        ok, loc, n, i, o, m = bpy.context.scene.ray_cast(dg, Vector((x, 58.0, z)), Vector((0, -1, 0)), distance=8)
        linha.append(f"{x:.1f}:{(o.name.replace('Casa_G131_','')[:8] + '/' + (o.material_slots[o.data.polygons[i].material_index].material.name[:14] if o.material_slots else '')) if ok else '-'}")
    print(z, " | ".join(linha))

import bpy
from mathutils import Vector
for g in ("T1_Elevador_Terreo", "T1_Elevador_Topo", "Elevador_T1", "Elevador_T1_Topo"):
    o = bpy.data.objects.get(g); print(g, tuple(round(v, 2) for v in o.matrix_world.translation) if o else None, "filhos", len(o.children) if o else "")
for o in bpy.data.objects:
    if o.name.startswith("T1_Elevador_Terreo_") and o.type == 'MESH':
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        print("  ", o.name, [round(min(v[i] for v in bb), 2) for i in range(3)], [round(max(v[i] for v in bb), 2) for i in range(3)], "visivel", o.visible_get())

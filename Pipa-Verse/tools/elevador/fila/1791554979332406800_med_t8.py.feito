import bpy
from mathutils import Vector
for n in ("Corpo.012", "Coroamento_cupula", "Janelas_faixas", "Corpo"):
    pass
for o in bpy.data.objects:
    if o.get("torre") == "T8" and o.type == 'MESH':
        me = o.data; M = o.matrix_world
        mats = {}
        for p in me.polygons:
            m = me.materials[p.material_index].name if me.materials else "-"
            c = M @ p.center; mats.setdefault(m, []).append(c.z)
        print(o.name, {m: (len(z), round(min(z), 2), round(max(z), 2)) for m, z in mats.items()})

import bpy, collections
for n in ("PosteEnergia_simples", "PosteEnergia_trafo"):
    me = bpy.data.meshes[n]; print(n, collections.Counter(p.material_index for p in me.polygons), [m.name for m in me.materials])

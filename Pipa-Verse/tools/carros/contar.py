import bpy
for c in ("Fusca", "Chevette", "Kia", "Onibus"):
    obs = [o for o in bpy.data.collections[c].all_objects if o.type == 'MESH']
    tri = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
    rodas = {o.name: tri(o) for o in obs if "_Roda_" in o.name}
    print(c, "triângulos total:", sum(tri(o) for o in obs), "rodas:", rodas)

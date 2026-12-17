import bpy
def tri(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
obs = sorted([o for o in bpy.data.collections["Onibus"].all_objects if o.type == "MESH"], key=lambda o: -tri(o))
print("total", sum(tri(o) for o in obs))
print(" | ".join(f"{o.name[:22]}={tri(o)}" for o in obs[:45]))

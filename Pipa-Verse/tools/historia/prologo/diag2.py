import bpy
from mathutils import Vector
for o in bpy.data.objects:
    if o.name.startswith(("Roupa_", "Lencol_", "Edredom", "Travesseiro")):
        vs = [o.matrix_world @ v.co for v in o.data.vertices]
        c = sum(vs, Vector()) / len(vs)
        print(o.name, "centro", tuple(round(x, 2) for x in c), "z", round(min(v.z for v in vs), 2), round(max(v.z for v in vs), 2), "loc", tuple(round(x,2) for x in o.location))

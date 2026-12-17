import bpy, numpy as np
from mathutils import Vector
o = bpy.data.objects['Bone_gari']; C = Vector((0, 0.039, 1.40))
co = [o.matrix_world @ v.co for v in o.data.vertices]
# vértices da coluna da frente (x≈0, y<0), ordenados por z
f = sorted([p for p in co if abs(p.x) < 0.003 and p.y < 0], key=lambda p: p.z)
for p in f: print(round(p.y,4), round(p.z,4), round((p-C).length,4))

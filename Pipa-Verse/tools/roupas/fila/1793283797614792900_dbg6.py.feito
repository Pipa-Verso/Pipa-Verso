import bpy, numpy as np
from mathutils import Vector
o = bpy.data.objects['Bone_gari']; me = o.data; la = me.attributes['peca']
C = Vector((0, 0.039, 1.40))
# vértices de faces da copa (peça 0) -> menor z por ângulo
from collections import defaultdict
lo = defaultdict(lambda: 9)
for p in me.polygons:
    if la.data[p.index].value != 0: continue
    for vi in p.vertices:
        v = o.matrix_world @ me.vertices[vi].co
        a = int(round(np.degrees(np.arctan2(v.x, -(v.y - C.y))) / 7.5)) % 48
        lo[a] = min(lo[a], v.z)
print([round(lo[a], 3) for a in range(48)])
print(o.name, len(me.vertices), me.name)

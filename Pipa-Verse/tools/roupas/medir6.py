import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa; importlib.reload(camisa)
from mathutils import Vector
b = camisa.corpo_bvh()
for z in (1.10, 1.12, 1.14, 1.16, 1.18, 1.20):
    rs = []
    for a in range(0, 360, 45):
        r = np.radians(a); d = Vector((np.cos(r), np.sin(r), 0))
        o = Vector((0, 0.045, z)) + d * 0.2
        h = b.ray_cast(o, -d, 0.25)
        rs.append(round((0.2 - h[3]) * 1000) if h[0] else None)
    print(z, rs)

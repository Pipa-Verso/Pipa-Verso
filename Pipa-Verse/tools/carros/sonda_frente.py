import bpy
from mathutils import Vector
for col in ("Fusca", "Kia", "Onibus", "Chevette"):
    for o in bpy.data.collections[col].all_objects:
        ms = [m.name.lower() for m in o.data.materials if m]
        if any(k in " ".join(ms) for k in ("light", "farol", "lanterna", "seta", "glass", "vidro", "far")):
            cs = [v.co for v in o.data.vertices]
            if not cs: continue
            mn = Vector([min(c[k] for c in cs) for k in range(3)]); mx = Vector([max(c[k] for c in cs) for k in range(3)])
            print(col, o.name[:30], ms[:2], "centro", tuple(round(v, 2) for v in (mn + mx) / 2), "tam", tuple(round(v, 2) for v in mx - mn))

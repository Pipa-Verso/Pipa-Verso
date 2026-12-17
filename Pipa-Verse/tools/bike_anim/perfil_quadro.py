import bpy
from mathutils import Vector
O = bpy.data.objects["Genies"].matrix_world.translation.copy(); O.z = 0
pts = []
for n in ("Body", "Saddle", "Handler_Part"):
    o = bpy.data.objects[n]
    for v in o.data.vertices:
        p = o.matrix_world @ v.co - O
        if abs(p.x) < 0.08: pts.append((n, p))
for y0 in [x / 100 for x in range(-40, 45, 5)]:
    c = [(n, p.z) for n, p in pts if y0 - 0.025 <= p.y < y0 + 0.025]
    if c:
        n, z = max(c, key=lambda t: t[1]); print(f"y {y0:+.2f}: topo {z:.3f} ({n})")

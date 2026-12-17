import bpy
from mathutils import Vector
R = bpy.data.objects["BMX_Azul"]; O = R.matrix_world.translation.copy()
pts = []
for o in R.children:
    if o.name.startswith(("Frameset", "Seat", "Forks", "Stem", "Bars", "Iron", "Silver", "Chain", "Dental")):
        for v in o.data.vertices:
            p = o.matrix_world @ v.co - O
            if abs(p.x) < 0.10: pts.append((o.name, p))
for y0 in [x / 100 for x in range(-65, 50, 5)]:
    cc = [(n, p.z) for n, p in pts if y0 - 0.025 <= p.y < y0 + 0.025 and p.z > 0.3]
    lo = [(n, p.z) for n, p in pts if y0 - 0.025 <= p.y < y0 + 0.025]
    if cc: n, z = max(cc, key=lambda t: t[1]); print(f"y {y0:+.2f}: topo {z:.3f} ({n})")

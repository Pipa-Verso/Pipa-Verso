import bpy, math
from mathutils import Vector
from mathutils.geometry import intersect_point_quad_2d
dg = bpy.context.evaluated_depsgraph_get(); sc = bpy.context.scene
# hexágono da raia (cantos da linha da armação), 1 cm para dentro
C = [(0, 0.634), (0.2546, 0.467), (0.2546, 0.173), (0, 0.006), (-0.2546, 0.173), (-0.2546, 0.467)]
def dentro(x, z, m=0.012):
    import math
    for k in range(6):
        ax, az = C[k]; bx, bz = C[(k + 1) % 6]
        nx, nz = (bz - az), -(bx - ax); l = math.hypot(nx, nz); nx, nz = nx / l, nz / l
        if (x - ax) * nx + (z - az) * nz < m: return False
    return True
tot = ok_ = 0; f = {}
for ix in range(-130, 131):
    for iz in range(0, 321):
        x, z = ix * 0.002, iz * 0.002
        if not dentro(x, z): continue
        o = None; org = Vector((x, -0.2, z))
        for _ in range(3):
            hit, loc, nr, i, o, m = sc.ray_cast(dg, org, Vector((0, 1, 0)))
            if not hit or "cabresto" not in o.name: break
            org = loc + Vector((0, 0.0005, 0))
        if not hit: continue
        tot += 1
        if "_papel" in o.name: ok_ += 1
        else: f.setdefault(o.name, []).append((round(x, 3), round(z, 3)))
print("dentro do hexágono:", tot, "papel na frente:", ok_)
for n, l in f.items(): print(n, len(l), "ex.", l[:4], "dist ao rasgo", round(min(math.hypot(a - 0.10, b - 0.25) for a, b in l), 3))

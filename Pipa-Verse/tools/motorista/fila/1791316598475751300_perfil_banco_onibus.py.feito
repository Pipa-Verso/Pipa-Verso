import bpy
from mathutils import Vector
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
o = bpy.data.objects["poltrona_0"]; M = o.matrix_world
ps = [M @ v.co - O for v in o.data.vertices]; ps = [p for p in ps if 0.66 < p.x < 0.86 and p.y < -3.8]
print("perfil no meio do banco (y: z mín..máx)")
y = -4.55
while y < -3.85:
    zs = sorted(p.z for p in ps if y <= p.y < y + 0.05)
    if zs: print(" y %.2f  z %s" % (y, [round(z, 2) for z in zs[::max(1, len(zs) // 8)]]))
    y += 0.05
print("encosto (z: y mais à frente..mais atrás)")
z = 1.0
while z < 2.15:
    ys = sorted(p.y for p in ps if z <= p.z < z + 0.08)
    if ys: print(" z %.2f  y %.2f .. %.2f" % (z, ys[0], ys[-1]))
    z += 0.08

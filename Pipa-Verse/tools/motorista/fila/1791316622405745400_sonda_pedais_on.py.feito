import bpy
from mathutils import Vector
R = bpy.data.objects["Veiculo_Onibus"].matrix_world.inverted()
for n in ("pedais-acelerador_0", "pedais-freio_0", "pedais-embreagem_0", "cambio_0"):
    o = bpy.data.objects[n]; M = o.matrix_world; ps = [R @ (M @ v.co) for v in o.data.vertices]
    print(n, "local raiz: x %.3f..%.3f" % (min(p.x for p in ps), max(p.x for p in ps)))
    zs = sorted(set(round(p.z, 2) for p in ps))
    for z in zs[::max(1, len(zs) // 10)]:
        ys = [p.y for p in ps if abs(p.z - z) < 0.006]
        if ys: print("   z %.2f  y %.3f..%.3f" % (z, min(ys), max(ys)))
    print("   origem objeto (local raiz)", tuple(round(x, 3) for x in R @ M.translation), "mats", [m.name for m in o.data.materials])

import bpy
from mathutils import Vector
dg = bpy.context.evaluated_depsgraph_get()
def raio(x, y):
    ok, loc, n, i, ob, _ = bpy.context.scene.ray_cast(dg, Vector((x, y, 200.0)), Vector((0, 0, -1)))
    return (round(loc.z, 2), ob.name[:18]) if ok else (None, None)
for nome in ("EscadaMao.110", "EscadaMao.109"):
    e = bpy.data.objects[nome]; b = [e.matrix_world @ Vector(c) for c in e.bound_box]
    mn = Vector([min(v[i] for v in b) for i in range(3)]); mx = Vector([max(v[i] for v in b) for i in range(3)])
    print(nome, "caixa", tuple(round(v, 2) for v in mn), tuple(round(v, 2) for v in mx), "visível", e.visible_get())
    c = (mn + mx) / 2
    # varredura em cruz em volta do topo da escada
    for dx, dy in ((0, 0), (0.6, 0), (-0.6, 0), (0, 0.6), (0, -0.6), (1.2, 0), (-1.2, 0), (0, 1.2), (0, -1.2), (0, 2.0), (0, -2.0), (2.0, 0), (-2.0, 0)):
        print("   ", (dx, dy), raio(c.x + dx, c.y + dy))

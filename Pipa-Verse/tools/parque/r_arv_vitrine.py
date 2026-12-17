import bpy, sys, importlib
from mathutils import Vector, Matrix
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import foto_eevee as F; importlib.reload(F)
lib = bpy.data.collections["Arvores_glb"]
bpy.context.view_layer.update()
grupos = {}
for o in lib.objects:
    if o.type == 'MESH': grupos.setdefault(o["glb"], []).append(o)
x = 400.0
for f, ms in sorted(grupos.items()):
    pts = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    s = 9.0 / (mx.z - mn.z); c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    raiz = [o for o in lib.objects if o["glb"] == f and o.parent is None]
    for r in raiz:
        r.matrix_world = Matrix.Translation((x, 0, 0)) @ Matrix.Scale(s, 4) @ Matrix.Translation(-c) @ r.matrix_world
    print(f, "escala", s, "x", x); x += 14
print(F.foto("vitrine_arvores", (428, -32, 7), (428, 0, 4.5), lente=35))

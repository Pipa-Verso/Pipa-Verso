import sys, bpy; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib; importlib.reload(foto_lib)
from mathutils import Vector
es = [o for o in bpy.data.collections["Predios_Escada"].all_objects if "escada_mao" in o.keys()]
for k, e in enumerate(es[:3]):
    b = [e.matrix_world @ Vector(c) for c in e.bound_box]; c = Vector((sum(v.x for v in b) / 8, sum(v.y for v in b) / 8, max(v.z for v in b)))
    e.hide_set(False)
    foto_lib.foto(f"pred_{k}", (c.x, c.y, c.z), 7, 30, 35, lente=28)
    e.hide_set(True)
    print(e.name, tuple(round(v, 2) for v in c))

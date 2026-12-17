import bpy
from mathutils import Vector
F = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Parque Solto\Parque_Solto.blend"
with bpy.data.libraries.load(F, link=False) as (src, dst):
    quer = [n for n in src.objects if n.startswith("LIB_ArvoreGLB_")]
    dst.objects = [n for n in quer if n not in bpy.data.objects]
lib = bpy.data.collections["Biblioteca_assets"]
for i, o in enumerate(dst.objects):
    if o:
        lib.objects.link(o); o.parent = None
        o.location = (40 + i * 12, -50, 0)
bpy.context.view_layer.update()
for o in lib.objects:
    if o.name.startswith("LIB_ArvoreGLB_"):
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        print(o.name, "dim", [round(max(v[i] for v in bb) - min(v[i] for v in bb), 2) for i in range(3)], "faces", len(o.data.polygons), [m.name for m in o.data.materials])
bpy.ops.wm.save_mainfile()

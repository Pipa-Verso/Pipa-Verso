import bpy, os
from mathutils import Vector
sc = bpy.context.scene
for f in range(12):
    sc.frame_set(f); bpy.context.view_layer.update()
    g = {"VISTA": globals().get("VISTA","lado"), "NOME": "correr_%02d" % f, "FIXO": (Vector((-0.02,-0.20,0.10)), Vector((0.02,0.12,0.26))), "OVERLAYS": False}
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read(), {**g, "bpy": bpy})

import bpy
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
P = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/blender/quadrada/gerar_pipa.py"
g = {"__name__": "__fila__", "bpy": bpy, "FORMATO": "quadrada", "VARETA": "fina", "LOD": 0}
exec(compile(open(P, encoding="utf-8").read(), P, "exec"), g)

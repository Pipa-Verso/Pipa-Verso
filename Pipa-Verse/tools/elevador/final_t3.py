import sys, bpy; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import importlib, foto_lib
c = bpy.data.collections.get("Comparar_Original")
if c:
    for o in list(c.all_objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(c)
importlib.reload(foto_lib)
foto_lib.foto("m1_recepcao_elevador", (413.9, 468.5, 1.5), 6.5, 180, 5, lente=22)
bpy.ops.wm.save_mainfile(); print("salvo")

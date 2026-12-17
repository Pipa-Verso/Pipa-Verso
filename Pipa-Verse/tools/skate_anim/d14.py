import bpy
B = "D:/Pipa Verse/Pipa-Verse/tools/skate_anim/"
exec(open(B + "gerar_aerea_xl.py", encoding="utf-8").read().replace("bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)", ""), {"bpy": bpy, "__name__": "__fila__", "AEREAS": ["kickflip"], "GERAR_ETAPA": "shape", "DEPURAR": True})
exec(open(B + "d13.py", encoding="utf-8").read().replace("xl_t_shove_360", "xl_t_kickflip"), {"bpy": bpy, "__name__": "__fila__"})

import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/encostar_pes_clipe.py", encoding="utf-8").read().replace("bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)", ""), {"bpy": bpy, "__name__": "__fila__", "ACOES_E": ["xl_t_kickflip", "xl_t_shove_360"]})

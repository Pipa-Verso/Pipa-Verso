import bpy, time
t0 = time.time()
ETAPAS = []
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/lago_floresta.py", encoding="utf-8").read(), "lago_floresta.py", "exec"))
etapa_terreno_lago(); etapa_lago(); etapa_floresta()
bpy.context.view_layer.update()
bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile(); print("salvo (%.0fs)" % (time.time() - t0))

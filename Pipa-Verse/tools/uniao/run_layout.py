import bpy, time
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/layout_aprovado.py", encoding="utf-8").read(), "layout_aprovado.py", "exec"))
ETAPAS = ["terreno", "ruas", "arvores_morro"]
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/uniao/terreno_ruas.py", encoding="utf-8").read(), "terreno_ruas.py", "exec"))
t = time.time(); bpy.context.preferences.filepaths.file_preview_type = 'NONE'; bpy.ops.wm.save_mainfile(); print("salvo em %.0fs" % (time.time() - t))

import bpy
print([a.name for a in bpy.data.actions if a.name.startswith("bmx_") and not a.name.endswith("APROVADA")])
bpy.ops.wm.save_mainfile()
print("salvo:", bpy.data.filepath)
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/bike_anim/tocar_manobras.py", encoding="utf-8").read(), "tocar_manobras.py", "exec"))

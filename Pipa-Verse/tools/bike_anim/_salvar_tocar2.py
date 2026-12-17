import bpy
bpy.ops.wm.save_mainfile(); print("salvo:", bpy.data.filepath)
LOTE_G = ["wheelie_andando", "fakie", "half_cab", "no_footer", "tabletop"]
TITULO_G = "MANOBRAS BMX — LOTE 2 + WHEELIE"
g = dict(globals())
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/bike_anim/tocar_manobras.py", encoding="utf-8").read(), "tocar_manobras.py", "exec"), g)

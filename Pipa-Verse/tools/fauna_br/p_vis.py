import bpy
col = bpy.data.collections["Capivara_jogo"]
for c in bpy.data.collections: c.hide_viewport = (c != col)
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "tres4", "cima"):
    COL = "Capivara_jogo"; VISTA = v; NOME = f"Capivara_prep_{v}"; OBJS = ["Capivara"]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
bpy.ops.wm.save_mainfile()

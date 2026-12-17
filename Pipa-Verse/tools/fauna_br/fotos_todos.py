import bpy
for o in bpy.data.objects:
    if o.type == 'MESH' and (o.name.startswith("Icosphere") or len(o.data.vertices) < 50): o.hide_set(True)
OVERLAYS = False; SHADING = 'MATERIAL'
for nome in ("Capivara", "Quati", "Gamba", "Tatu", "Onca"):
    for c in bpy.data.collections: c.hide_viewport = (c.name != nome)
    vis = [o.name for o in bpy.data.collections[nome].all_objects if o.type == 'MESH' and not o.hide_get()]
    for v in ("lado", "tres4"):
        COL = nome; VISTA = v; NOME = f"{nome}_{v}"; OBJS = vis
        exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto.py", encoding="utf-8").read())
for c in bpy.data.collections: c.hide_viewport = False

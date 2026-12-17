import bpy
for c in bpy.data.collections: c.hide_viewport = (c.name != "Gato_assado")
for o in bpy.context.scene.collection.objects: o.hide_set(True)
corpo = [o for o in bpy.data.collections["Gato_assado"].objects if o.type == 'MESH' and 'frip' in o.data.materials[0].name][0]
for o in bpy.data.collections["Gato_assado"].objects: o.hide_set(o != corpo)
OVERLAYS = False
for v, nm in (("lado", "corpo_lado"), ("tres4", "corpo_tres4"), ("frente", "corpo_frente"), ("cima", "corpo_cima")):
    COL="Gato_assado"; VISTA=v; NOME=nm; OBJS=[corpo.name]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())

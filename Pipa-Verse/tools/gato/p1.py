import bpy
bpy.data.collections["Gato_modelo"].hide_viewport = False; bpy.data.collections["Gato"].hide_viewport = True
for v, nm in (("lado", "orig_lado"), ("tres4", "orig_tres4")):
    COL="Gato_modelo"; VISTA=v; NOME=nm; OBJS=["Object_9"]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
for nm, OB in (("orig_olho", ["Object_7"]), ("orig_bigode", ["Object_44"])):
    COL="Gato_modelo"; VISTA="tres4"; NOME=nm; OBJS=OB
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())

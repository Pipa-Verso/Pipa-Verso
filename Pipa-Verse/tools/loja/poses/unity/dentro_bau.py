import bpy
PREF = [o.name for o in bpy.data.collections["bau_ref"].all_objects if o.type == "MESH"]; FR = [0, 15, 30, 45]
exec(open("D:/Pipa Verse/Pipa-Verse/tools/loja/poses/unity/dentro.py", encoding="utf-8").read())

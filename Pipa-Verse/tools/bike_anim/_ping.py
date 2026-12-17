import bpy; print("aberto:", bpy.data.filepath, "acoes bmx:", sorted(a.name for a in bpy.data.actions if "bmx" in a.name))

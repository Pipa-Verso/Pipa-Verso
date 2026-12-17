import bpy, re
velhas = [a for a in bpy.data.actions if re.fullmatch(r"(pipa_planar|cabresto_planar)\.\d+", a.name)]
for a in velhas: bpy.data.actions.remove(a)
for c in [c for c in bpy.data.curves if c.name.startswith("cabresto_planar") and c.users == 0]: bpy.data.curves.remove(c)
for m in [m for m in bpy.data.meshes if m.name.startswith("pipa_planar") and m.users == 0]: bpy.data.meshes.remove(m)
bpy.ops.wm.save_mainfile()
print("apagadas", len(velhas), "| restam:", [a.name for a in bpy.data.actions if "planar" in a.name])

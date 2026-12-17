import bpy
g = bpy.data.objects["Genies"]
print([b.name for b in g.data.bones if "Hand" in b.name and "Left" in b.name][:30])
for o in bpy.data.collections["Digo"].objects: print(o.name, o.type, len(o.data.vertices) if o.type == 'MESH' else "", [m.type for m in o.modifiers], o.parent.name if o.parent else None)
print([o.name for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == g])

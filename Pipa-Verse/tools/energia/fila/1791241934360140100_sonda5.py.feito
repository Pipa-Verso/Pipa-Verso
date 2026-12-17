import bpy
ps = [o for o in bpy.data.collections["Laje_Nova"].all_objects if o.name.startswith("Predio")]
print(len(ps), [(o.name, o.type, len(o.children)) for o in ps[:6]])
o = ps[0]; print([ (c.name, c.type) for c in o.children_recursive][:10])
print([c.name for c in bpy.data.collections["Laje_Nova"].children])

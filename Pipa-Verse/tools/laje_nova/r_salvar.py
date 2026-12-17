import bpy
lc = bpy.context.view_layer.layer_collection.children.get("Biblioteca_assets")
if lc: lc.exclude = True
bpy.ops.wm.save_mainfile()
print(len(bpy.data.objects), "objetos;", sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH' and o.visible_get()), "faces visíveis")
for c in bpy.data.collections["Laje_Nova"].children: print(c.name, len(c.all_objects))

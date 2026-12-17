import bpy, bmesh
sc = bpy.context.scene
for me in [m for m in bpy.data.meshes if m.name.startswith(("Movel_", "ArvGLB_")) and len(m.polygons) > 30000]:
    tmp = bpy.data.objects.new("tmp_dec", me); sc.collection.objects.link(tmp)
    antes = len(me.polygons)
    md = tmp.modifiers.new("dec", 'DECIMATE'); md.ratio = 24000 / antes
    bpy.context.view_layer.update()
    ev = tmp.evaluated_get(bpy.context.evaluated_depsgraph_get())
    novo = bpy.data.meshes.new_from_object(ev)
    bpy.data.objects.remove(tmp, do_unlink=True)
    bm = bmesh.new(); bm.from_mesh(novo); bm.to_mesh(me); bm.free(); bpy.data.meshes.remove(novo)
    print("decimado", me.name, antes, "->", len(me.polygons))

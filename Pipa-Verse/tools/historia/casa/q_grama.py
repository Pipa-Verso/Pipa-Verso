import bpy, bmesh
ref = bpy.data.collections.get("Referencia_nao_exportar") or bpy.data.collections.new("Referencia_nao_exportar")
if ref.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(ref)
if not bpy.data.objects.get("REF_grama"):
    bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1)
    me = bpy.data.meshes.new("REF_grama"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("REF_grama", me); ref.objects.link(o); o.location = (-22.7, 44.8, -0.081); o.scale = (9, 3.3, 1)
    m = bpy.data.materials.new("REF_grama"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.25, 0.42, 0.16, 1); me.materials.append(m)
bpy.ops.wm.save_mainfile(); print("grama de referência")

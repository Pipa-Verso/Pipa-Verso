import bpy, shutil
if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
a = bpy.data.actions["parada"]; ap = a.copy(); ap.name = "parada_APROVADA"; ap.use_fake_user = True
bpy.data.objects["Galinha_rig"].animation_data.action = ap; bpy.data.actions.remove(a)
bpy.ops.wm.save_mainfile(); f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_parada_aprovada_2026-10-06.blend"))
print([x.name for x in bpy.data.actions if not x.name.startswith("chicken")])
g = bpy.data.objects["Galinha"]
for m in g.data.materials:
    out = []
    for l in m.node_tree.links:
        if l.from_node.type == 'TEX_IMAGE': out.append(f"{l.from_node.image.name}({l.from_node.image.colorspace_settings.name})->{l.to_node.name}.{l.to_socket.name}")
        elif l.to_node.type == 'BSDF_PRINCIPLED': out.append(f"{l.from_node.name}->{l.to_socket.name}")
    print(m.name, out)
for i in bpy.data.images:
    if i.name.startswith("Image_"): print(i.name, i.filepath, i.packed_file is not None)

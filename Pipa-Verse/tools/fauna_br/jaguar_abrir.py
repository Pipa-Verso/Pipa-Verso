import bpy, os
A = r"D:\Pipa Verse\Pipa-Verse\Elementos Cenario\Animais Brasileiros\jaguar.glb"
if bpy.context.screen and bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
col = bpy.data.collections.get("Jaguar")
if col:
    for o in list(col.all_objects): bpy.data.objects.remove(o, do_unlink=True)
else:
    col = bpy.data.collections.new("Jaguar"); bpy.context.scene.collection.children.link(col)
antes = set(bpy.data.objects); acs = set(bpy.data.actions)
bpy.ops.import_scene.gltf(filepath=A, guess_original_bind_pose=False)
novos = [o for o in bpy.data.objects if o not in antes]
for o in novos:
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
arm = [o for o in novos if o.type == 'ARMATURE'][0]
ac = [a for a in bpy.data.actions if a not in acs]
print("armadura", arm.name, "| ações novas", [(a.name, tuple(a.frame_range)) for a in ac], "| fps", bpy.context.scene.render.fps)
dg = bpy.context.evaluated_depsgraph_get(); ws = []
for o in novos:
    if o.type == 'MESH':
        me = o.evaluated_get(dg).to_mesh(); ws += [o.matrix_world @ v.co for v in me.vertices]; o.evaluated_get(dg).to_mesh_clear()
print("tamanho no mundo", [round(max(w[i] for w in ws) - min(w[i] for w in ws), 3) for i in range(3)], "| min", [round(min(w[i] for w in ws), 3) for i in range(3)])
bpy.ops.wm.save_mainfile()

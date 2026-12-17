import bpy
print("arquivo", bpy.data.filepath, "fps", bpy.context.scene.render.fps)
for o in bpy.data.objects:
    if o.type in ('ARMATURE',) or o.name.startswith("Pipa"):
        ad = o.animation_data
        print(o.name, o.type, "parent", o.parent.name if o.parent else None, "acao", ad.action.name if ad and ad.action else None,
              "loc", tuple(round(x,3) for x in o.matrix_world.translation), "esc", tuple(round(x,4) for x in o.matrix_world.to_scale()),
              "nbones", len(o.data.bones) if o.type=='ARMATURE' else "", "filhos", [c.name for c in o.children][:6])
for a in bpy.data.actions:
    if any(k in a.name for k in ("galope","pipa","correr")):
        print("ACAO", a.name, tuple(a.frame_range), a.use_cyclic, a.users, a.use_fake_user)

import bpy
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
print("G loc", tuple(G.location), tuple(G.rotation_euler), "acao", G.animation_data.action.name if G.animation_data.action else None)
print("SK", tuple(SK.location), SK.animation_data.action.name if SK.animation_data and SK.animation_data.action else None, [c.name for c in SK.children_recursive])
print("filhos G", [(c.name, c.type, len(c.data.vertices) if c.type=='MESH' else 0, c.hide_viewport, c.hide_get()) for c in G.children_recursive])
for n in ['xl_remar_APROVADA','xl_remar_APROVADA_skate','xl_remar_entra_APROVADA','xl_remar_sai_APROVADA','xl_remar']:
    a = bpy.data.actions[n]; print(n, tuple(a.frame_range), a.users, a.use_fake_user, len(a.fcurves) if hasattr(a,'fcurves') else 'slots')
print("frame", sc.frame_start, sc.frame_end, "cena", sc.name, [s.name for s in bpy.data.scenes])
print("visiveis", [o.name for o in sc.objects if o.visible_get()][:80])
print([b.name for b in G.pose.bones if 'Leg' in b.name or 'Foot' in b.name or 'Toe' in b.name])

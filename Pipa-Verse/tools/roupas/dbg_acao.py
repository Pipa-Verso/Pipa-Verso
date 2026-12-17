import bpy
gen = bpy.data.objects['Genies_teste']; a = bpy.data.actions['andar_jeito_1_APROVADA']
ad = gen.animation_data
print('AC slots', [s.identifier for s in a.slots], 'layers', len(a.layers), 'atual', ad.action.name if ad.action else None, getattr(ad, 'action_slot', None))
ad.action = a
print('AC slot apos', ad.action_slot, [s for s in ad.action_suitable_slots] if hasattr(ad, 'action_suitable_slots') else '')
if ad.action_slot is None and a.slots: ad.action_slot = a.slots[0]
print('AC nla', len(ad.nla_tracks), 'mudo', [t.mute for t in ad.nla_tracks])
for f in (0, 19, 38):
    bpy.context.scene.frame_set(f); bpy.context.view_layer.update()
    pb = gen.pose.bones['LeftUpLeg']; print('AC', f, tuple(round(x, 3) for x in pb.rotation_quaternion), pb.rotation_mode, tuple(round(x,3) for x in pb.location))
cb = a.layers[0].strips[0].channelbags[0] if a.layers else None
print('AC curvas', len(cb.fcurves) if cb else None, [fc.data_path for fc in cb.fcurves][:5] if cb else None)

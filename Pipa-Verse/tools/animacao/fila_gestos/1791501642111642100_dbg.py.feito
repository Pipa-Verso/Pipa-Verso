import bpy
arm = bpy.data.objects['Genies']; ad = arm.animation_data; sc = bpy.context.scene
act = bpy.data.actions['gesto_acenar']; ad.action = act
print("slot:", ad.action_slot.identifier if ad.action_slot else None, "nla tracks", len(ad.nla_tracks), "influence", ad.action_influence, "blend", ad.action_blend_type)
for f in (0, 24, 47):
    sc.frame_set(f); bpy.context.view_layer.update()
    print(f, tuple(round(x, 3) for x in arm.pose.bones['RightHand'].head), tuple(round(x,3) for x in arm.pose.bones['RightArm'].rotation_quaternion))
cb = act.layers[0].strips[0].channelbag(act.slots[0]); print("curvas:", len(cb.fcurves), cb.fcurves[0].data_path, len(cb.fcurves[0].keyframe_points))

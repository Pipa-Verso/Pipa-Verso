import bpy
ac = bpy.data.actions["chicken-rig|walking"]
for slot in ac.slots:
    cb = ac.layers[0].strips[0].channelbag(slot)
    print("SLOT", slot.name_display, len(cb.fcurves))
    for fc in cb.fcurves:
        vs = [k.co[1] for k in fc.keyframe_points]
        print(f"  {fc.data_path}[{fc.array_index}] n{len(vs)} {min(vs):.3f}..{max(vs):.3f}")
arm = bpy.data.objects["Object_5.001"]
for o in bpy.data.collections["Galinha_rig_ref"].all_objects:
    for m in o.modifiers:
        if m.type == 'ARMATURE': print("mod", o.name, "->", m.object.name if m.object else None)
print("arm anim", arm.animation_data.action.name, arm.animation_data.action_slot.name_display if arm.animation_data.action_slot else None, "pose_position", arm.data.pose_position)

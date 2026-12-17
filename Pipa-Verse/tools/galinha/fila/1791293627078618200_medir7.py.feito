import bpy
arm = bpy.data.objects["Object_5.001"]; sc = bpy.context.scene; ad = arm.animation_data
print("acao", ad.action.name if ad.action else None, "slot", ad.action_slot.name_display if ad.action_slot else None, "handle", ad.action_slot_handle, "suggest", [s.name_display for s in ad.action_suitable_slots])
for t in ad.nla_tracks: print(" track", t.name, "mute", t.mute, "solo", t.is_solo, [ (s.name, s.action.name if s.action else None, s.frame_start, s.frame_end) for s in t.strips])
ac = bpy.data.actions["chicken-rig|walking"]
cb = ac.layers[0].strips[0].channelbag(ad.action_slot) if ad.action_slot else None
print("cb", cb, len(cb.fcurves) if cb else 0)
fc = [f for f in cb.fcurves if f.data_path == 'pose.bones["left-thigh_03"].location' and f.array_index == 1][0]
print("fcurve eval", [round(fc.evaluate(q),3) for q in (0,10,20,30)])
print("tweak", ad.use_tweak_mode, "drivers", len(ad.drivers))

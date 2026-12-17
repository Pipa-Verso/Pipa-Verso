import bpy
bpy.data.collections["Galinha_rig_ref"].hide_viewport = False
arm = bpy.data.objects["Object_5.001"]; rig = bpy.data.objects["chicken-rig"]; sc = bpy.context.scene
ac = bpy.data.actions["chicken-rig|walking"]
for ob in (arm, rig): ob.animation_data.use_nla = False; ob.animation_data.action = ac; ob.animation_data.action_slot = [s for s in ac.slots if s.name_display == ob.name][0]
print("modo", arm.mode, "pose_position", arm.data.pose_position, "use_nla", arm.animation_data.use_nla, "influence", arm.animation_data.action_influence, "tracks", len(arm.animation_data.nla_tracks))
for f in (0, 10, 20):
    sc.frame_set(f); bpy.context.view_layer.update()
    pb = arm.pose.bones["left-thigh_03"]
    print(f, "loc", tuple(round(x,3) for x in pb.location), "head mundo", tuple(round(x,1) for x in arm.matrix_world @ pb.head), "pe", tuple(round(x,1) for x in arm.matrix_world @ arm.pose.bones["left-foot_06"].head))

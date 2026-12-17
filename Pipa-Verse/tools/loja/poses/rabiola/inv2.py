import bpy
G = bpy.data.objects["Genies"]
for n in ("RightForeArmTwist1Bind","RightForeArmTwist3Bind","RightArmTwist1Bind","RightHandBind","RightForeArm"):
    pb=G.pose.bones[n]; print(n, pb.parent.name if pb.parent else None, [(c.type, getattr(c,'subtarget',''), getattr(c,'influence',0)) for c in pb.constraints], pb.rotation_mode)
print(G.animation_data.action.name if G.animation_data and G.animation_data.action else None)
print(len(G.data.bones))

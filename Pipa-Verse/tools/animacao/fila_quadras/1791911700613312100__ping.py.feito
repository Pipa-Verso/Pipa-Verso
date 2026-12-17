import bpy
arm = bpy.data.objects['Genies']; P = arm.pose.bones
print("blend", bpy.data.filepath)
print("objetos visiveis:", [o.name for o in bpy.data.objects if not o.hide_get() and o.type in ('MESH','ARMATURE','EMPTY')][:30])
print("acao atual:", arm.animation_data.action.name if arm.animation_data and arm.animation_data.action else None, "matriz", [list(r) for r in arm.matrix_world])
arm.animation_data.action = None
for pb in P: pb.rotation_mode='QUATERNION'; pb.location=(0,0,0); pb.rotation_quaternion=(1,0,0,0); pb.scale=(1,1,1)
bpy.context.view_layer.update()
W = arm.matrix_world
for b in ('Hips','Spine','Spine1','Spine2','Neck','Head','RightUpLeg','RightLeg','RightFoot','RightToeBase','RightArm','RightForeArm','RightHand','RightHandMiddle1','RightHandIndex1','RightHandPinky1','RightHandThumb1','LeftArm','LeftHand'):
    h = W @ P[b].head; print(f"{b:18s} {h.x:+.3f} {h.y:+.3f} {h.z:+.3f}")
print("cabeca topo", (W @ P['Head'].tail).z)
print("bones Bind exemplo:", [b.name for b in P if b.name.endswith('Bind')][:8], "total", len(P))

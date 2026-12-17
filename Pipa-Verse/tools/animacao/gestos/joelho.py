import bpy, math
arm = bpy.data.objects['Genies']; P = arm.pose.bones; arm.animation_data.action = None
for pb in P: pb.rotation_mode='QUATERNION'; pb.location=(0,0,0); pb.rotation_quaternion=(1,0,0,0)
bpy.context.view_layer.update()
for l in ('Right','Left'):
    print(l, "joelho repouso", round(math.degrees((P[l+'UpLeg'].tail-P[l+'UpLeg'].head).angle(P[l+'Leg'].tail-P[l+'Leg'].head)),1),
          "UpLeg.tail-Leg.head", round((P[l+'UpLeg'].tail-P[l+'Leg'].head).length*1000,1), "mm", "perna", round((P[l+'Foot'].head-P[l+'UpLeg'].head).length,3))
arm.animation_data.action = bpy.data.actions['gesto_gesticular']

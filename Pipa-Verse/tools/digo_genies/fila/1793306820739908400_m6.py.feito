import bpy
r = bpy.data.objects['Digo_novo_rig']; g = bpy.data.objects['Esq_Digo_genies']
r.data.pose_position = 'REST'; bpy.context.view_layer.update()
W = r.matrix_world
for n in ['Hips','LeftUpLeg','LeftLeg','LeftFoot','LeftToeBase','Spine','Spine1','Spine2','Neck','Head','head_end','LeftShoulder','LeftArm','LeftForeArm','LeftHand','LeftHandMiddle1','LeftHandMiddle3']:
    b = r.data.bones[n]; print('digo', n, [round(x,3) for x in (W @ b.head_local)], 'tail', [round(x,3) for x in (W @ b.tail_local)])
print('rig loc', r.location[:], 'escala', r.scale[:], 'pai', r.parent.name if r.parent else None, [o.name for o in r.children])

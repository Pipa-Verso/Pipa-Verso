import bpy
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions['gesto_acenar_APROVADA']
for f in (30, 45, 60):
    sc.frame_set(f); bpy.context.view_layer.update()
    up = (P['Neck'].head - P['Hips'].head).normalized()
    right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
    fwd = up.cross(right).normalized()
    if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
    eixo = (P['RightHand'].head - P['RightForeArm'].head).normalized()
    larg = P['RightHandIndex1'].head - P['RightHandPinky1'].head
    palma_real = -eixo.cross(larg).normalized()
    print(f, "palma real · frente =", round(palma_real.dot(fwd), 2))
arm.animation_data.action = bpy.data.actions['gesto_gesticular']

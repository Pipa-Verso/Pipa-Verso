import bpy
arm = bpy.data.objects['Genies']; P = arm.pose.bones; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions['idle_peso']; sc.frame_set(int(bpy.data.actions['idle_peso'].frame_range[0])); bpy.context.view_layer.update()
up = (P['Neck'].head - P['Hips'].head).normalized()
right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
fwd = up.cross(right).normalized()
if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
eixo = (P['RightHand'].head - P['RightForeArm'].head).normalized()
larg = (P['RightHandIndex1'].head - P['RightHandPinky1'].head)
palma = eixo.cross(larg).normalized()
# o polegar fica do lado da palma: ponta do polegar vs plano da mão
pol = (P['RightHandThumb3'].head - P['RightHand'].head)
print("palma·(-right) =", round(palma.dot(-right), 2), " palma·fwd =", round(palma.dot(fwd), 2), " palma·polegar =", round(palma.dot(pol.normalized()), 2))
print("indicador está à frente do mindinho?", round(larg.normalized().dot(fwd), 2))

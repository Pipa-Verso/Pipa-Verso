import bpy
arm = bpy.data.objects['Genies']; P = arm.pose.bones; arm.animation_data.action = None
for pb in P: pb.rotation_mode='QUATERNION'; pb.location=(0,0,0); pb.rotation_quaternion=(1,0,0,0)
bpy.context.view_layer.update()
up = (P['Neck'].head - P['Hips'].head).normalized()
right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
for lado, s in (('Right', 1), ('Left', -1)):
    eixo = (P[lado+'Hand'].head - P[lado+'ForeArm'].head).normalized()
    larg = P[lado+'HandIndex1'].head - P[lado+'HandPinky1'].head
    palma = eixo.cross(larg).normalized() * s
    # no repouso (T/A), a palma do Genies aponta para baixo; o polegar fica do lado da palma
    pol = (P[lado+'HandThumb2'].head - P[lado+'HandIndex1'].head)
    print(lado, "palma·up", round(palma.dot(up),2), "palma·(-right*s)", round(palma.dot(-right*s),2), "polegar·palma", round(pol.normalized().dot(palma),2))
    d = (P[lado+'HandMiddle2'].tail - P[lado+'HandMiddle1'].head)
    print("  dedo médio dobra repouso", round(d.normalized().dot(eixo),2))
arm.animation_data.action = bpy.data.actions['gesto_gesticular']

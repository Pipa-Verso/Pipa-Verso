import bpy
R = bpy.data.objects["Digo_novo_rig"]; P = R.pose.bones; mw = R.matrix_world
for q in (1, 9, 17, 25):
    bpy.context.scene.frame_set(q)
    y = lambda n, t=False: (mw @ (P[n].tail if t else P[n].head)).y
    print(f"q{q}: tornozelo E-D {100*(y('LeftFoot')-y('RightFoot')):+.0f} | mão E-D {100*(y('LeftHand')-y('RightHand')):+.0f} | quadril E-D {100*(y('LeftUpLeg')-y('RightUpLeg')):+.1f} | ombro E-D {100*(y('LeftArm')-y('RightArm')):+.1f} | quadril x {100*(mw @ P['Hips'].head).x:+.1f} | quadril z {100*(mw @ P['Hips'].head).z:.1f}   (y negativo = à frente)")

import bpy, math
R = bpy.data.objects["Digo_novo_rig"]; PB = R.pose.bones; mw = R.matrix_world
def cr(n): return mw @ R.data.bones[n].head_local
rest = math.degrees((cr("LeftLeg") - cr("LeftFoot")).angle(cr("LeftToeBase") - cr("LeftFoot")))
for q in range(1, 33, 2):
    bpy.context.scene.frame_set(q)
    k, t, b = (mw @ PB[n].head for n in ("LeftLeg", "LeftFoot", "LeftToeBase"))
    print(f"q{q:02d} fase {(q-1)/32:.2f} tornozelo {math.degrees((k-t).angle(b-t)) - rest:6.1f}°  tornozelo z {t.z:.3f}  bola z {b.z:.3f}")

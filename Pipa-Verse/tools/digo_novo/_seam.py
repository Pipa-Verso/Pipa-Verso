import bpy, math
R = bpy.data.objects["Digo_novo_rig"]; sc = bpy.context.scene
tr = R.animation_data.nla_tracks["previa_bmx"]; s1 = tr.strips["pedalar"]
print("pedalar: quadros", s1.frame_start, "a", s1.frame_end, "| parado começa", tr.strips["parado"].frame_start)
def pos(f):
    sc.frame_set(f); return (R.matrix_world @ R.pose.bones["LeftFoot"].head).copy(), bpy.data.objects["Crankset.001"].matrix_world.to_euler().x
for a, b in ((1, 37), (37, 73)):
    pa, ca = pos(a); pb, cb = pos(b)
    print(f"quadro {a} × {b}: pé esq difere {1000 * (pa - pb).length:.1f} mm; pedivela {math.degrees(ca):.1f}° × {math.degrees(cb):.1f}°")

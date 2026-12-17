import bpy, math
from mathutils import Vector, Matrix
G = bpy.data.objects["Genies"]; N = bpy.data.objects["Digo_novo_genies"]
for ob in (G, N):
    a = bpy.data.actions["andar"]; ob.animation_data_create(); ob.animation_data.action = a
    if ob.animation_data.action_slot is None and len(a.slots): ob.animation_data.action_slot = a.slots[0]
for q in (8, 12, 16, 24, 28):
    bpy.context.scene.frame_set(q)
    for ob in (G, N):
        out = []
        for L in ("Left", "Right"):
            f = ob.matrix_world @ ob.pose.bones[f"{L}Foot"].head; t = ob.matrix_world @ ob.pose.bones[f"{L}ToeBase"].head
            d = (t - f); ang = math.degrees(math.atan2(-d.z, d.xy.length))
            rf = ob.matrix_world.to_3x3() @ ob.pose.bones[f"{L}ToeBase"].matrix.to_3x3() @ Vector((0, 1, 0))
            out.append(f"{L[0]} pé {ang:5.1f}° dedo {math.degrees(math.atan2(-rf.z, rf.xy.length)):5.1f}°")
        print(q, ob.name[:6], " | ".join(out))
G.animation_data.action = None; N.animation_data.action = None
# repouso
for ob in (G, N):
    for pb in ob.pose.bones: pb.matrix_basis = Matrix.Identity(4)
bpy.context.view_layer.update()
for ob in (G, N):
    f = ob.matrix_world @ ob.data.bones["LeftFoot"].head_local; t = ob.matrix_world @ ob.data.bones["LeftToeBase"].head_local; d = t - f
    print("repouso", ob.name[:6], "pé %.1f°" % math.degrees(math.atan2(-d.z, d.xy.length)), "tornozelo z %.3f" % f.z)

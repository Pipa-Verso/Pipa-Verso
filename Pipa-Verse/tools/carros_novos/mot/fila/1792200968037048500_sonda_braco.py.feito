import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
for t in G.animation_data.nla_tracks: t.mute = True
for nome in ("marcha_1_2_onibus", "marcha_1_2_chevette"):
    G.animation_data.action = bpy.data.actions[nome]; prev = {}
    print(nome)
    for q in range(2, 40):
        sc.frame_set(q); lin = []
        for b in ("RightArm", "RightForeArm", "RightForeArmTwist3Bind", "RightHand"):
            pb = G.pose.bones[b]; Mw = (G.matrix_world @ pb.matrix).to_quaternion(); Ml = pb.matrix_basis.to_quaternion()
            d = math.degrees(prev[b].rotation_difference(Mw).angle) if b in prev else 0; prev[b] = Mw
            tw = math.degrees(2 * math.atan2(Ml.y, Ml.w))   # torção local em Y
            lin.append(f"{b[5:12]} d{d:5.1f} tw{tw:6.1f}")
        print(q, " | ".join(lin))
G.animation_data.action = None
for t in G.animation_data.nla_tracks: t.mute = False

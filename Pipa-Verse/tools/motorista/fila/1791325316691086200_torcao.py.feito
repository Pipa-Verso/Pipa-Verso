import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
for t in G.animation_data.nla_tracks: t.mute = True
def torc(l):
    fa = G.pose.bones[l + "ForeArm"]; h = G.pose.bones[l + "Hand"]
    q = (fa.matrix.to_quaternion().inverted() @ h.matrix.to_quaternion())
    sw, tw = q.to_swing_twist('Y'); return math.degrees(tw)
for nome in ("dirigir_chevette", "marcha_1_2_chevette", "dirigir_onibus", "marcha_1_2_onibus"):
    a = bpy.data.actions[nome]; G.animation_data.action = a; r = {"Left": [], "Right": []}
    for q in range(int(a.frame_range[0]), int(a.frame_range[1]) + 1, 3):
        sc.frame_set(q)
        for l in r: r[l].append(round(torc(l)))
    print(nome, {l: (min(v), max(v)) for l, v in r.items()})
G.animation_data.action = None
for t in G.animation_data.nla_tracks: t.mute = False

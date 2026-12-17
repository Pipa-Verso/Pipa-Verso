import bpy
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; G.animation_data.action = bpy.data.actions["bmx_bunnyhop"]
n = int(bpy.data.actions["bmx_bunnyhop"].frame_range[1]) + 1
OS = ("Hips", "Head", "LeftHand", "RightHand", "LeftForeArm", "RightForeArm", "LeftFoot", "RightFoot", "LeftLeg", "RightLeg")
pos = {}
for fr in range(n):
    sc.frame_set(fr); pos[fr] = {b: (G.matrix_world @ G.pose.bones[b].head).copy() for b in OS}
trem = []; amax = 0.0
for b in OS:
    acc = [((pos[min(k + 1, n - 1)][b] - pos[k][b]) - (pos[k][b] - pos[max(k - 1, 0)][b])) for k in range(n)]
    for k in range(1, n - 1):
        amax = max(amax, acc[k].length)
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
sc.frame_set(0)
print("TREMOR (inversões de aceleração > 4 mm/q²):", len(trem), trem[:10], "| maior aceleração", round(amax * 1000, 1), "mm/q²")

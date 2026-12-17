import bpy
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
for t in G.animation_data.nla_tracks: t.mute = True
for nome in ("dirigir_chevette", "dirigir_onibus"):
    a = bpy.data.actions[nome]; G.animation_data.action = a; pior = {}
    for q in range(int(a.frame_range[0]), int(a.frame_range[1]) + 1, 2):
        sc.frame_set(q)
        for l in ("Left", "Right"):
            fa = G.pose.bones[l + "ForeArm"]; h = G.pose.bones[l + "Hand"]
            d = ((G.matrix_world @ h.head) - (G.matrix_world @ fa.head)).length
            ar = ((G.matrix_world @ fa.head) - (G.matrix_world @ G.pose.bones[l + "Arm"].head)).length
            if d > pior.get(l, (0,))[0]: pior[l] = (round(d, 3), q)
    print(nome, "antebraço->punho (m, quadro):", pior)
G.animation_data.action = None
for t in G.animation_data.nla_tracks: t.mute = False

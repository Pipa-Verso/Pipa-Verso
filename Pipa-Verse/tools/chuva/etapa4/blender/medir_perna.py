import bpy
G = bpy.data.objects["Genies"]; b = G.data.bones; pb = G.pose.bones; sc = bpy.context.scene
for l in ("Left", "Right"):
    print(l, "coxa", round((b[l+"UpLeg"].head_local - b[l+"Leg"].head_local).length, 5), "canela", round((b[l+"Leg"].head_local - b[l+"Foot"].head_local).length, 5))
print("mao", round((b["RightHand"].head_local - b["RightHandMiddle1"].head_local).length, 5), "altura cabeça repouso", round(b["Head"].head_local.z, 4), "hips repouso", round(b["Hips"].head_local.z, 4))
a0 = G.animation_data.action; f0 = sc.frame_current
G.animation_data.action = bpy.data.actions["andar_guarda_chuva_APROVADA"]
for k in (0, 6, 12, 18, 24, 30, 36):
    sc.frame_set(k); print(k, "pé E", tuple(round(c,3) for c in pb["LeftFoot"].head), "pé D", tuple(round(c,3) for c in pb["RightFoot"].head), "quadril", tuple(round(c,3) for c in pb["Hips"].head))
G.animation_data.action = a0; sc.frame_set(f0); print("sujo", bpy.data.is_dirty)

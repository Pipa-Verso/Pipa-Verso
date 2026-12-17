import bpy, math
G = bpy.data.objects["Genies"]; N = bpy.data.objects["Digo_novo_genies"]
vis = [o.name for o in bpy.context.view_layer.objects if o.visible_get()]
print("visíveis agora:", vis[:10])
for o in (G, N):
    o.animation_data_create(); a = bpy.data.actions["andar"]; o.animation_data.action = a
    if o.animation_data.action_slot is None and len(a.slots): o.animation_data.action_slot = a.slots[0]
SEG = [("Hips", "Spine"), ("Spine", "Spine1"), ("Spine1", "Spine2"), ("Spine2", "Neck"), ("Neck", "Head"),
       ("LeftUpLeg", "LeftLeg"), ("LeftLeg", "LeftFoot"), ("LeftFoot", "LeftToeBase"), ("RightUpLeg", "RightLeg"), ("RightLeg", "RightFoot"),
       ("LeftArm", "LeftForeArm"), ("LeftForeArm", "LeftHand"), ("RightArm", "RightForeArm")]
def d(o, a, b): return ((o.matrix_world @ o.pose.bones[b].head) - (o.matrix_world @ o.pose.bones[a].head)).normalized()
for q in (1, 9, 17, 25):
    bpy.context.scene.frame_set(q)
    print(f"q{q}: " + " | ".join(f"{a[:6]}→{b[:6]} {math.degrees(d(G,a,b).angle(d(N,a,b))):4.0f}°" for a, b in SEG))
# repouso
for o in (G, N): o.animation_data.action = None
for o in (G, N):
    for pb in o.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
print("repouso: " + " | ".join(f"{a[:6]}→{b[:6]} {math.degrees(d(G,a,b).angle(d(N,a,b))):4.0f}°" for a, b in SEG))

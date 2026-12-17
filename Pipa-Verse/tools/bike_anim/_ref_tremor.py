import bpy, math
G = bpy.data.objects["Genies"]; sc = bpy.context.scene
def tremor(nome):
    G.animation_data.action = bpy.data.actions[nome]
    if hasattr(G.animation_data, "action_slot") and G.animation_data.action.slots: G.animation_data.action_slot = G.animation_data.action.slots[0]
    a0, a1 = map(int, G.animation_data.action.frame_range); ossos = [b.name for b in G.pose.bones if not any(s in b.name for s in ("Thumb", "Index", "Middle", "Ring", "Pinky")) and not b.name.endswith("Bind")]
    Q = {}
    for f in range(a0, a1 + 1):
        sc.frame_set(f); Q[f] = {b: G.pose.bones[b].matrix_basis.to_quaternion() for b in ossos}
    pior = []
    for f in range(a0 + 1, a1):
        for b in ossos:
            m = Q[f - 1][b].slerp(Q[f + 1][b], 0.5); d = math.degrees(2 * math.acos(min(1.0, abs(Q[f][b].dot(m))))) * 2
            pior.append((d, b, f))
    pior.sort(reverse=True); return pior[:5]
for n in ("bmx_bunnyhop_APROVADA", "bmx_hop_180", "bmx_one_hander"):
    print(n, [(round(d, 1), b, f) for d, b, f in tremor(n)])

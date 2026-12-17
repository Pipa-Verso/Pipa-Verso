exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
import math
MS = [o for o in SK.children_recursive if o.type == 'MESH']
print([(o.name, [m.type for m in o.modifiers], bool(o.data.shape_keys)) for o in MS])
RAIO = 0.025
for base in ("mn_5_0", "mn_nosegrind", "mn_crooked", "mn_feeble"):
    G.animation_data.action = bpy.data.actions[base]; SK.animation_data.action = bpy.data.actions[base + "_skate"]
    sc.frame_set(0); upd(); T = SK.matrix_world @ M0.inverted(); Ti = T.inverted(); R3 = T.to_3x3().normalized()
    Fb = R3 @ Vector((0, -1, 0)); d = Vector((Fb.x, Fb.y, 0)).normalized(); n = Vector((0, 0, 1)).cross(d)
    Z = T @ Vector((-0.079, 0.0, 0.0))
    cand = []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh()
        for v in me.vertices:
            p = o.matrix_world @ v.co; w = (p - Z).dot(n)
            if abs(w) < RAIO: cand.append((p.z - math.sqrt(RAIO * RAIO - w * w), o.name, Ti @ p))
        ev.to_mesh_clear()
    cand.sort(key=lambda x: x[0])
    print(base, "mais baixos sobre a linha do meio (z, objeto, local):", [(round(c[0], 3), c[1], tuple(round(x, 3) for x in c[2])) for c in cand[:3]])
    # mais baixo de cada trecho ao longo do shape
    for y0, y1 in ((-0.45, -0.3), (-0.3, -0.15), (-0.15, 0.15), (0.15, 0.3), (0.3, 0.45)):
        s = [c for c in cand if y0 <= c[2].y < y1]
        if s: m = min(s, key=lambda x: x[0]); print("   y", y0, y1, round(m[0], 3), m[1], tuple(round(x, 3) for x in m[2]))

G.animation_data.action = bpy.data.actions['mn_5050']; SK.animation_data.action = bpy.data.actions['mn_5050_skate']; sc.frame_set(0); upd()
T = SK.matrix_world @ M0.inverted(); Ti = T.inverted(); dg = bpy.context.evaluated_depsgraph_get()
o = DECK; ev = o.evaluated_get(dg); me = ev.to_mesh(); ps = [Ti @ (o.matrix_world @ v.co) for v in me.vertices]; ev.to_mesh_clear()
print("deck avaliado bbox", [round(min(p[i] for p in ps), 3) for i in range(3)], [round(max(p[i] for p in ps), 3) for i in range(3)])
for y0, y1 in ((-0.27, -0.19), (0.17, 0.25)):
    s_ = [p for p in ps if y0 <= p.y < y1 and abs(p.x + 0.079) < 0.03]
    if s_: m = min(s_, key=lambda p: p.z); print("truck", y0, y1, "mais baixo no meio", tuple(round(x, 3) for x in m), "n", len(s_))

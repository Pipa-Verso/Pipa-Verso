# P01c: geometria dos pés no clipe original (onde ficam em relação ao shape e um ao outro) + fotos "antes".
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/fotos_lib.py", encoding="utf-8").read())
G.animation_data.action = bpy.data.actions["xl_remar_APROVADA"]; SK.animation_data.action = bpy.data.actions["xl_remar_APROVADA_skate"]
T = SK.matrix_world @ M0.inverted()
print("shape T", [round(c, 3) for c in T.translation], "eixos", [[round(c, 2) for c in col] for col in T.to_3x3().col])
bb = [DECK.matrix_world @ Vector(c) for c in DECK.bound_box]
print("deck bbox x", round(min(b.x for b in bb), 3), round(max(b.x for b in bb), 3), "y", round(min(b.y for b in bb), 3), round(max(b.y for b in bb), 3), "z", round(max(b.z for b in bb), 3))
print("FWD", [round(c, 2) for c in FWD], "RIGHT", [round(c, 2) for c in RIGHT])
for f in range(42):
    sc.frame_set(f); upd(); vs = _malha(); s = f"q{f:2d}"
    for l in ('Left', 'Right'):
        a = PH(l + 'Foot'); t = PH(l + 'ToeBase'); d = (t - a); yaw = math.degrees(math.atan2(d.x, -d.y))
        xs = [vs[i].x for i in _PE[l]]; ys = [vs[i].y for i in _PE[l]]
        s += f" | {l[0]} torn ({a.x:.3f},{a.y:.3f},{a.z:.3f}) yaw {yaw:6.1f} malha x {min(xs):.3f}..{max(xs):.3f} y {min(ys):.3f}..{max(ys):.3f}"
    # par de pontos mais próximos pé × pé
    arv = BVHTree.FromPolygons(vs, _POL_PE['Left']); m = (9, None, None)
    for i in _PE['Right']:
        loc, nrm, k, d = arv.find_nearest(vs[i], 0.5)
        if loc is not None and d < m[0]: m = (d, vs[i].copy(), loc.copy())
    if m[1]: dv = m[1] - m[2]; s += f" | perto {m[0]*1000:.1f} mm em ({m[1].x:.3f},{m[1].y:.3f},{m[1].z:.3f}) dir D-E ({dv.x*1000:.0f},{dv.y*1000:.0f},{dv.z*1000:.0f})"
    print(s)
fs = fotos("xl_remar_APROVADA", "xl_remar_APROVADA_skate", [0, 3, 8, 11, 14, 20, 26, 29, 32, 35, 38], "antes_remar", zoom=[1, 3, 26, 30, 32, 39])
print(len(fs), "fotos")

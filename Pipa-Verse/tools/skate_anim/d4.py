exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
import math
HF, HB = Vector((-0.079, -0.230, 0.012)), Vector((-0.079, 0.214, 0.012))
for base in ("mn_5050", "mn_5_0", "mn_nosegrind", "mn_salad", "mn_feeble", "mn_crooked", "mn_5050_XL", "mn_5_0_XL", "mn_salad_XL", "mn_feeble_XL", "mn_crooked_XL", "mn_nosegrind_XL", "mn_smith"):
    a = bpy.data.actions.get(base); b = bpy.data.actions.get(base + "_skate")
    if not a or not b: print(base, "sem", bool(a), bool(b)); continue
    G.animation_data.action = a; SK.animation_data.action = b; N = int(a.frame_range[1]) + 1
    out = []
    for f in (0, N // 2, N - 1):
        sc.frame_set(f); upd(); T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized()
        Fb = R @ Vector((0, -1, 0)); Lb = R @ Vector((1, 0, 0))
        out.append((f, round(math.degrees(math.asin(Fb.z)), 1), round(math.degrees(math.asin(Lb.z)), 1), round((T @ HF).z, 3), round((T @ HB).z, 3)))
    print(base, N, "q (quadro, nose°, lado°, truck frente z, truck trás z):", out)

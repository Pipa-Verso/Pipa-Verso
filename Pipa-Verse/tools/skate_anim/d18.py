exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
import math
for base in ("mn_manual", "mn_nose_manual"):
    a = bpy.data.actions[base]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[base + "_skate"]; N = int(a.frame_range[1]) + 1
    sc.frame_set(0); upd(); T = SK.matrix_world @ M0.inverted(); F = (T.to_3x3() @ Vector((0, -1, 0))); F.z = 0; F.normalize()
    hs = []; ths = []
    for f in range(N):
        sc.frame_set(f); upd(); hs.append(PH('Hips').dot(F)); Tf = SK.matrix_world @ M0.inverted(); Ff = (Tf.to_3x3() @ Vector((0, -1, 0))).normalized(); ths.append(math.degrees(math.asin(Ff.z)))
    m = sum(hs) / N
    print(base, N, "quadril ao longo do shape (cm) min/max", round((min(hs) - m) * 100, 1), round((max(hs) - m) * 100, 1), "| inclinação do nose °", round(min(ths), 1), round(max(ths), 1),
          "| amostra", [round((h - m) * 100, 1) for h in hs[::10]])

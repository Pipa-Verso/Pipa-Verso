import bpy
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
for acao in ('sk_pegar', 'sk_largar'):
    arm.animation_data.action = bpy.data.actions[acao]; n = int(bpy.data.actions[acao].frame_range[1]) + 1; pos = []
    for f in range(n):
        sc.frame_set(f); upd(); pos.append({b: PH(b) for b in ('RightForeArm', 'RightHand', 'Hips', 'Head', 'RightFoot', 'LeftFoot')})
    trem = []; salto = []
    for b in pos[0]:
        for k in range(1, n - 1):
            a0 = (pos[k][b] - pos[k - 1][b]); a1 = (pos[k + 1][b] - pos[k][b]); acc = a1 - a0
            if acc.length > 0.02: salto.append((b, k, round(acc.length * 100, 1)))
    print(acao, "saltos (aceleração > 2 cm/q²):", salto[:10] or "0")

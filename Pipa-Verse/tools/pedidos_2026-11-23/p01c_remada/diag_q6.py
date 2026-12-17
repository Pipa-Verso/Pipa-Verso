exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
for corpo in ("xl_remar_APROVADA", "xl_remar_v2"):
    G.animation_data.action = bpy.data.actions[corpo]; SK.animation_data.action = bpy.data.actions[corpo + "_skate"]
    for f in (4, 5, 6, 7, 8):
        sc.frame_set(f); upd(); vs = _malha()
        for mb in ('perna_Left', 'perna_Right'):
            r = medir_membro(mb, vs)['membro']
            if r[2]:
                # quais vértices
                print(corpo, f, mb, "pen", round(r[0] * 1000, 1), "n", r[2], "fundo", [round(c, 3) for c in r[3]], "normal", [round(c, 2) for c in r[1]])
        print("   quadris", [round(c, 3) for c in PH('RightUpLeg')], [round(c, 3) for c in PH('LeftUpLeg')], "joelhos", [round(c, 3) for c in PH('RightLeg')], [round(c, 3) for c in PH('LeftLeg')])

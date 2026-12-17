SUF = "_APROVADA"
# P01c: emendas — posição dos pés e do quadril em relação ao SHAPE de cada clipe (é como o jogo encaixa), nos quadros de emenda,
# e quanto cada ponta de pé anda sobre o shape dentro do clipe. Só lê.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
OS = ['Hips', 'LeftFoot', 'LeftToeBase', 'RightFoot', 'RightToeBase', 'LeftLeg', 'RightLeg']
SUF = globals().get("SUF", "_v2")
def rs(acao, f):
    G.animation_data.action = bpy.data.actions[acao]; SK.animation_data.action = bpy.data.actions[acao + "_skate"]; sc.frame_set(f); upd()
    Ti = (SK.matrix_world @ M0.inverted()).inverted(); return {o: Ti @ PH(o) for o in OS}, [round(c, 4) for c in SK.matrix_world.translation]
for nome, qs in (("xl_andar", [0, 150, 299]), ("xl_remar_entra", [0, 1, 7, 14]), ("xl_remar", [0, 12, 25, 41]), ("xl_remar_sai", [0, 1, 10, 20])):
    for q in qs:
        p, sk = rs(nome + SUF, q)
        print(nome + SUF, q, "shape", sk, " | ".join(f"{o} ({p[o].x * 1000:.0f},{p[o].y * 1000:.0f},{p[o].z * 1000:.0f})" for o in OS[:5]))
    a = bpy.data.actions[nome + SUF]; n = int(a.frame_range[1]) + 1
    for o in ('LeftToeBase', 'RightToeBase'):
        ps = [rs(nome + SUF, f)[0][o] for f in range(0, n, 1 if n < 100 else 10)]
        print("   ", o, "anda sobre o shape: x", round((max(p.x for p in ps) - min(p.x for p in ps)) * 1000), "mm, y", round((max(p.y for p in ps) - min(p.y for p in ps)) * 1000), "mm")

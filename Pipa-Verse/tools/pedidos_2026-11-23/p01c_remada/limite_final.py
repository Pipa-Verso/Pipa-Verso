# P01c 24/11/2026 — último passo antes do reparo: depois das emendas exatas (que mexem nas rotações já limitadas pelo gerador) algum
# quadro pode ficar com o tornozelo no fio do limite de 20° de dorsiflexão. Aqui todo quadro das 4 ações com tornozelo abaixo de
# −19,9° tem o pé girado na dobradiça (canela × pé) até −19,9° (calcanhar sobe centésimos de grau; o resto fica intocado). Rodar reparo.py em seguida.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
ALVO_LIM = globals().get('ALVO_LIM', -19.9)      # para onde volta o tornozelo que passou de −19,9°
tot = []
for nome in ("xl_andar_v2", "xl_remar_v2", "xl_remar_entra_v2", "xl_remar_sai_v2"):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    for f in range(int(a.frame_range[1]) + 1):
        sc.frame_set(f); upd()
        for l in ('Left', 'Right'):
            m = bio.medir()[l + '_tornozelo']
            if m >= -19.9: continue
            toe = (P[l + 'ToeBase'].head - P[l + 'Foot'].head).normalized(); eixo = (P[l + 'Foot'].head - P[l + 'Leg'].head).normalized().cross(toe)
            if eixo.length < 1e-6: continue
            eixo.normalize(); m0 = P[l + 'Foot'].matrix.copy(); exc = math.radians(ALVO_LIM - m)
            for s in (1, -1):
                P[l + 'Foot'].matrix = m0; upd(); girar_em(P[l + 'Foot'], eixo, s * exc)
                if bio.medir()[l + '_tornozelo'] > m: break
            P[l + 'Foot'].keyframe_insert("rotation_quaternion", frame=f); tot.append((nome, f, l[0], round(m, 2), round(bio.medir()[l + '_tornozelo'], 2)))
print("limite_final (ação, quadro, pé, antes°, depois°):", tot)

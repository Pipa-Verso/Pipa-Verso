# P01c 24/11/2026 — limite do tornozelo (20° de dorsiflexão) na SAÍDA, aplicado de forma CONTÍNUA no tempo: o limite_final.py
# corrige quadro a quadro com degrau (um quadro girado e o vizinho não), e esse degrau aparecia como 1–2 mm de arrasto da bola do
# pé. Aqui: pedido(f) = quanto o tornozelo passa de ALVO (−19,8°), contínuo; o pedido é espalhado para os quadros vizinhos
# (0,66 e 0,33 do pico) e só então o pé gira na dobradiça (canela × pé). Só xl_remar_sai_v2. Rodar reparo.py em seguida.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
ALVO = globals().get('ALVO_LIM', -19.8); nome = globals().get("NOME_LIM", "xl_remar_sai_v2")
a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]; n = int(a.frame_range[1]) + 1
ped = {l: [0.0] * n for l in ('Left', 'Right')}
for f in range(1, n - 1):
    sc.frame_set(f); upd(); m = bio.medir()
    for l in ped: ped[l][f] = max(0.0, ALVO - m[l + '_tornozelo'])
tot = []
for l in ped:
    p = ped[l]; s = [max([p[f]] + [p[g] * w for k, w in ((1, 0.66), (2, 0.33)) for g in (f - k, f + k) if 0 < g < n - 1]) for f in range(n)]; s[0] = 0.0; s[n - 1] = 0.0
    for f in range(1, n - 1):
        if s[f] < 0.02: continue
        sc.frame_set(f); upd(); m = bio.medir()[l + '_tornozelo']
        toe = (P[l + 'ToeBase'].head - P[l + 'Foot'].head).normalized(); eixo = (P[l + 'Foot'].head - P[l + 'Leg'].head).normalized().cross(toe)
        if eixo.length < 1e-6: continue
        eixo.normalize(); m0 = P[l + 'Foot'].matrix.copy(); exc = math.radians(s[f])
        for sg in (1, -1):
            P[l + 'Foot'].matrix = m0; upd(); girar_em(P[l + 'Foot'], eixo, sg * exc)
            if bio.medir()[l + '_tornozelo'] > m: break
        P[l + 'Foot'].keyframe_insert("rotation_quaternion", frame=f); tot.append((f, l[0], round(m, 2), round(bio.medir()[l + '_tornozelo'], 2)))
print("limite_suave_sai (quadro, pé, antes°, depois°):", tot)

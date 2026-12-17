# P01c 24/11/2026 — ajuste fino da SAÍDA: nos q13–15 a bola do pé direito andava 0,1 mm a mais que o tolerado (aprovado + 1 mm)
# porque o calcanhar desce e a bola avança sobre o eixo do pé. Aqui o calcanhar direito desce um nada mais devagar: o pé gira na
# dobradiça (canela × pé), no sentido de levantar o calcanhar, 0,1° / 0,2° / 0,3° nos q13 / 14 / 15 e volta a zero até o q19
# (≈ 0,24 mm a menos por quadro na bola). Rodar reparo.py em seguida.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
PED = globals().get("PED", {13: 0.1, 14: 0.2, 15: 0.3, 16: 0.225, 17: 0.15, 18: 0.075}); nome = "xl_remar_sai_v2"; l = 'Right'
a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
if a.get("p01c_pitch_fino"): raise RuntimeError("pitch_fino_sai já foi aplicado")
tot = []
for f, graus in PED.items():
    sc.frame_set(f); upd(); m = bio.medir()[l + '_tornozelo']
    toe = (P[l + 'ToeBase'].head - P[l + 'Foot'].head).normalized(); eixo = (P[l + 'Foot'].head - P[l + 'Leg'].head).normalized().cross(toe); eixo.normalize()
    m0 = P[l + 'Foot'].matrix.copy()
    for sg in (1, -1):
        P[l + 'Foot'].matrix = m0; upd(); girar_em(P[l + 'Foot'], eixo, sg * math.radians(graus))
        if bio.medir()[l + '_tornozelo'] > m: break
    P[l + 'Foot'].keyframe_insert("rotation_quaternion", frame=f); tot.append((f, round(m, 2), round(bio.medir()[l + '_tornozelo'], 2)))
a["p01c_pitch_fino"] = "24/11: calcanhar direito desce 0,1–0,3° mais devagar nos q13–18"
print("pitch_fino_sai (quadro, tornozelo antes°, depois°):", tot)

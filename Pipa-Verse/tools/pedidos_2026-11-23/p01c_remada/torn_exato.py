# P01c: valor exato do tornozelo (dorsiflexão) na saída v2, só leitura. Rodar finalizar.py depois (devolve a tela: xl_remar_v2, quadro 32).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
a = bpy.data.actions["xl_remar_sai_v2"]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions["xl_remar_sai_v2_skate"]; r = []
for f in range(21):
    sc.frame_set(f); upd(); m = bio.medir(); r.append((f, round(m['Right_tornozelo'], 3), round(m['Left_tornozelo'], 3)))
print("mais dorsifletidos (quadro, D, E):", sorted(r, key=lambda x: min(x[1], x[2]))[:4])

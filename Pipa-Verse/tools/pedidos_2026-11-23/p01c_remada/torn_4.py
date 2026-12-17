# P01c: valor exato do tornozelo (dorsiflexão −, plantar +) nas 4 ações v2, todos os quadros, só leitura.
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
for nome in ("xl_remar_v2", "xl_remar_entra_v2", "xl_remar_sai_v2", "xl_andar_v2"):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]; mn = (99, None, None); mx = (-99, None, None); fora = 0
    for f in range(int(a.frame_range[1]) + 1):
        sc.frame_set(f); upd(); m = bio.medir(); fora += len(bio.fora(m))
        for l in ('Left', 'Right'):
            v = m[l + '_tornozelo']
            if v < mn[0]: mn = (v, f, l[0])
            if v > mx[0]: mx = (v, f, l[0])
    print("TORN", nome, "| mais para cima %.3f° (q%d, %s) | mais para baixo %.3f° (q%d, %s) | juntas fora na Biomecanica: %d" % (mn + mx + (fora,)))

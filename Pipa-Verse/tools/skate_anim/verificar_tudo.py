# 17/10/2026 — Conferência final (só lê): por ação e quadro — pé fora do shape, folga > 3 mm, pé dentro > 1,5 mm, corpo×shape,
# biomecânica (inclui tornozelo real e giro do pé em volta da canela ±30°).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
for nome in ACOES_VER:
    a = bpy.data.actions.get(nome); b = bpy.data.actions.get(nome + "_skate")
    G.animation_data.action = a; SK.animation_data.action = b; n = int(a.frame_range[1]) + 1
    gi, gf = a.get('giro_ini', -1), a.get('giro_fim', -2); ar = AR_VER.get(nome, ())
    fora_shape = []; solto = []; dentro = []; xs = []; bio_ = []
    for f in range(n):
        sc.frame_set(f); upd()
        if f not in ar:
            for l, g in folga_pe().items():
                if g is None: fora_shape.append((f, l[0]))
                elif g > 0.003: solto.append((f, l[0], round(g * 1000)))
        pp = pe_no_shape(DECK, normal_shape(), -10.0)
        if max(v[0] for v in pp.values()) > 0.0015: dentro.append(f)
        if corpo_x_obj(DECK): xs.append(f)
        fo = bio.fora(bio.medir())
        for l in ('Left', 'Right'):
            if abs(inversao(l)) > 30: fo.append((l + '_giro_pe', round(inversao(l))))
            t = torn_real(l)
            if t < -20 or t > 35: fo.append((l + '_tornozelo', round(t)))
        if fo: bio_.append((f, fo[:2]))
    ok = not (fora_shape or dentro or xs or bio_) and all(x[2] <= 8 for x in solto)
    print(f"VER {'OK ' if ok else 'RUIM'} {nome}: {n} q | pé fora do shape {len(fora_shape)} {fora_shape[:4]} | folga>3mm {len(solto)} pior {max([x[2] for x in solto] + [0])} mm | dentro {len(dentro)} | cruza {len(xs)} {xs[:5]} | biomec {len(bio_)} {bio_[:2]}")

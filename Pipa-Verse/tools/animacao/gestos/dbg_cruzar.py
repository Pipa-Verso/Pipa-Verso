exec(open(r'D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/gesto_cruzar.py', encoding='utf-8').read().split('# ---------------------------------------------------------------- pose dos braços (busca)')[0])
arm.animation_data.action = bpy.data.actions['gesto_cruzar']
for fq in (0, 20, 45, 70, 74, 100, 150):
    sc.frame_set(fq); bpy.context.view_layer.update(); co, nr = pele()
    kT = kd_de(co, TRONCO + OMBRO['Left'] + OMBRO['Right'])
    dm = sd(co, nr, MAO['Left'], kT); da = sd(co, nr, ANTE['Left'], kT)
    # qual parte da mão: dedos ou palma
    pior = min(((sd(co, nr, [i], kT), n) for n, ids in GRP.items() if n.startswith('LeftHand') for i in ids[:200:7]), default=(9, ''))
    print(fq, "mão esq", round(dm * 1000, 1), "antebraço esq", round(da * 1000, 1), "pior grupo", pior[1], round(pior[0] * 1000, 1))

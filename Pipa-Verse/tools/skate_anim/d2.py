exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
a=bpy.data.actions['xl_ollie_APROVADA']; G.animation_data.action=a; SK.animation_data.action=bpy.data.actions['xl_ollie_APROVADA_skate']
print("giro", a.get('giro_ini'), a.get('giro_fim'), "n", a.frame_range[:], "CHAO", round(CHAO,4))
for f in range(int(a.frame_range[1])+1):
    sc.frame_set(f); upd()
    z=min((SK.matrix_world@p).z for p in pontos_shape()); fg=folga_pe()
    vs=_malha(); zp={l:min(vs[i].z for i in _PE[l]) for l in _PE}
    print(f, "deck_min", round(z-CHAO,3), "pes_min", {k[0]:round(v-CHAO,3) for k,v in zp.items()}, "folga", {k[0]:(None if v is None else round(v*1000)) for k,v in fg.items()})

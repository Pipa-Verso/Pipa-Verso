exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
G.animation_data.action = bpy.data.actions["xl_t_varial_kickflip"]; SK.animation_data.action = bpy.data.actions["xl_t_varial_kickflip_skate"]
sc.frame_set(14); G.matrix_world = W; upd()
print("folga", folga_pe(), "cruza", corpo_x_obj(DECK), "bio", [x[:2] for x in bio.fora(bio.medir())], "inv", round(inversao('Left')), round(inversao('Right')), "torn", round(torn_real('Left')), round(torn_real('Right')))
nrm = normal_shape(); g = folga_pe()['Left']
for k in range(1, 6):
    pe_ao_alvo('Left', PH('LeftFoot') - nrm * 0.002)
    print(k, "folga", {a[0]: None if b is None else round(b*1000,1) for a, b in folga_pe().items()}, "cruza", corpo_x_obj(DECK), "bio", [x[:2] for x in bio.fora(bio.medir())], "estica", round((PH('LeftFoot')-PH('LeftUpLeg')).length/sum(LPERNA['Left']),3))

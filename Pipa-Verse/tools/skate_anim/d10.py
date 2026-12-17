exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
for nm, f, l in (("vm_shove_360", 14, 'Left'), ("vm_bigspin", 14, 'Left'), ("vm_kickflip", 14, 'Right')):
    G.animation_data.action = bpy.data.actions[nm]; SK.animation_data.action = bpy.data.actions[nm + "_skate"]; sc.frame_set(f); upd()
    Rz = G.matrix_world @ W.inverted(); G.animation_data.action = None; G.matrix_world = W
    SK.animation_data.action = None; SK.matrix_world = Rz.inverted() @ SK.matrix_world
    G.animation_data.action = bpy.data.actions[nm]; G.animation_data.action_slot = G.animation_data.action.slots[0] if hasattr(G.animation_data,'action_slot') else None
    upd(); G.matrix_world = W; upd()
    nrm = normal_shape(); g = folga_pe()
    t0 = PH(l + 'Foot'); alvo = t0 - nrm * (g[l] - 0.001)
    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l))
    print(nm, f, l, "folga", {k[0]: None if v is None else round(v*1000,1) for k, v in g.items()}, "falta IK mm", round(e * 1000, 1),
          "perna esticada %", round((PH(l+'Foot')-PH(l+'UpLeg')).length / (LPERNA[l][0]+LPERNA[l][1]) * 100, 1), "cruza", list(corpo_x_obj(DECK)))

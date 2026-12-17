exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
for base in ("shove_360", "varial_kickflip"):
    for f in (13, 14, 15):
        G.animation_data.action = bpy.data.actions["xl_t_" + base]; SK.animation_data.action = bpy.data.actions["xl_t_" + base + "_skate"]
        sc.frame_set(f); G.matrix_world = W; upd(); g1 = folga_pe(); h1 = PH('Hips').z; ms = SK.matrix_world.copy()
        st = (PH('LeftFoot')-PH('LeftUpLeg')).length / sum(LPERNA['Left'])
        G.animation_data.action = bpy.data.actions["vm_" + base]; SK.animation_data.action = bpy.data.actions["vm_" + base + "_skate"]
        sc.frame_set(f); upd(); g2 = folga_pe(); h2 = (G.matrix_world @ P['Hips'].head).z
        print(base, f, "xl_t folga", {k[0]: None if v is None else round(v*1000) for k,v in g1.items()}, "estica L", round(st,3), "hips", round(h1,3),
              "| vm folga", {k[0]: None if v is None else round(v*1000) for k,v in g2.items()}, "hips", round(h2,3), "shape igual", (SK.matrix_world.translation-ms.translation).length < 1e-4)

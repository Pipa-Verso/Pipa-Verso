exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/emendas_lib.py", encoding="utf-8").read())
def linha(ac, qs):
    _usar(G, bpy.data.actions[ac]); _usar(SK, bpy.data.actions[ac + "_skate"])
    for f in qs:
        sc.frame_set(f); _upd()
        print(ac, f, {o: [round(c * 1000) for c in _rel(o)] for o in ('RightFoot', 'RightToeBase', 'RightLeg', 'LeftFoot', 'Hips')})
linha("xl_remar_v2", range(20, 31)); linha("xl_remar_sai_v2", range(0, 8)); linha("xl_remar_v2", [38, 39, 40, 41, 0, 1, 2])

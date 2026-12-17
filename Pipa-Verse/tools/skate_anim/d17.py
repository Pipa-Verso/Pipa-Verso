exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
_PERNA = ('UpLeg', 'Leg', 'Foot', 'ToeBase')
_ids = {i for i, dn in enumerate(_DONO) if any(dn.startswith(l + b) for l in ('Left', 'Right') for b in _PERNA)}
G.animation_data.action = None
for _pb in P: _pb.rotation_mode = 'QUATERNION'; _pb.location = (0, 0, 0); _pb.rotation_quaternion = (1, 0, 0, 0); _pb.scale = (1, 1, 1)
upd(); VR = _malha()
ARE = [(e.vertices[0], e.vertices[1], (VR[e.vertices[0]] - VR[e.vertices[1]]).length) for e in CORPO.data.edges if e.vertices[0] in _ids or e.vertices[1] in _ids]
ARE = [a for a in ARE if a[2] > 1e-5]
for nome in ("vm_kickflip", "vm_crooked", "vm_grind_50_50", "xl_andar_APROVADA"):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions.get(nome + "_skate"); N = int(a.frame_range[1]) + 1
    por = {}
    for f in range(0, N, 2):
        sc.frame_set(f); upd(); vs = _malha()
        for i, j, l0 in ARE:
            r = (vs[i] - vs[j]).length / l0
            if r > 1.6 or r < 0.6:
                k = _DONO[i] + "|" + _DONO[j]; por[k] = max(por.get(k, 1.0), r if r > 1 else 1 / r)
    top = sorted(por.items(), key=lambda x: -x[1])[:8]
    print(nome, [(k, round(v, 1)) for k, v in top])

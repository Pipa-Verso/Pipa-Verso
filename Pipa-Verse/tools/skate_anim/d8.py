exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
Bd = G.data.bones
LC = {l: (Bd[l + 'Foot'].head_local - Bd[l + 'Leg'].head_local).length for l in ('Left', 'Right')}
LX = {l: (Bd[l + 'Leg'].head_local - Bd[l + 'UpLeg'].head_local).length for l in ('Left', 'Right')}
for nm in ("sk_trick_kickflip", "xl_t_kickflip", "vm_kickflip", "sk_trick_fs_180", "xl_t_fs_180"):
    a = bpy.data.actions[nm]; G.animation_data.action = a; SK.animation_data.action = None; N = int(a.frame_range[1]) + 1; out = []
    for f in range(N):
        sc.frame_set(f); upd()
        o = [(l[0], round((P[l+'Foot'].head-P[l+'Leg'].head).length/LC[l],2), round((P[l+'Leg'].head-P[l+'UpLeg'].head).length/LX[l],2)) for l in ('Left','Right')]
        o = [x for x in o if abs(x[1]-1)>0.01 or abs(x[2]-1)>0.01]
        b = [x[:2] for x in bio.fora(bio.medir())]
        if o or b: out.append((f, o, b[:2]))
    print(nm, out[:8])

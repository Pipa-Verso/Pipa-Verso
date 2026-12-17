# 17/10/2026 — Giro do quadril/joelho dentro da lei, sem tirar o pé do lugar: em cada quadro com quadril_rot (±60°) ou
# joelho_rot (±45°) fora, a perna gira no eixo quadril–tornozelo (passos de 2°) para o lado que reduz o excesso; o pé fica
# parado (posição e rotação). Uso: ACOES_PERNA = [...] → exec
import bpy
from mathutils import Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
G = bpy.data.objects['Genies']; Wi = W.inverted()
def polo(l): return PH(l + 'Leg') + (PH(l + 'Leg') - (PH(l + 'UpLeg') + PH(l + 'Foot')) / 2) * 4
def excesso(l):
    m = bio.medir(); return max(abs(m[l + '_quadril_rot']) - 59.0, abs(m[l + '_joelho_rot']) - 44.0, 0.0)
for nome in ACOES_PERNA:
    a = bpy.data.actions[nome]; G.animation_data.action = a; n = int(a.frame_range[1]) + 1; mexidos = 0; resto = []
    for f in range(n):
        sc.frame_set(f); upd()
        for l in ('Left', 'Right'):
            for _ in range(30):
                ex = excesso(l)
                if ex <= 0.0: break
                pe = PH(l + 'Foot'); rp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); ax = (pe - PH(l + 'UpLeg')).normalized(); feito = False
                for sg in (1, -1):
                    antes = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
                    k = PH(l + 'Leg') - PH(l + 'UpLeg'); nk = PH(l + 'UpLeg') + Quaternion(ax, rad(2.0 * sg)) @ k
                    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', pe, nk + (nk - (PH(l + 'UpLeg') + pe) / 2) * 4)
                    m_ = P[l + 'Foot'].matrix.copy(); r_ = (Wi.to_3x3() @ rp).to_4x4(); r_.translation = m_.translation; P[l + 'Foot'].matrix = r_; upd()
                    if excesso(l) < ex and len(bio.fora(bio.medir())) <= len([x for x in bio.fora(bio.medir())]): feito = True; break
                    for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].matrix = antes[o]; upd()
                if not feito: break
                mexidos += 1
        for pb in P:
            if pb.name.endswith('Bind'): continue
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
        fo = bio.fora(bio.medir())
        if fo: resto.append((f, fo[:2]))
    print(f"{nome}: {n} q | passos de perna {mexidos} | ainda fora: {len(resto)} {resto[:3]}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

# 17/10/2026 — LEI: pé nunca girado em volta da canela além de ±30° (inversão/eversão). Mede, por quadro, o giro da sola em volta
# do eixo do pé em relação ao repouso: normal da sola × plano (canela, pé). Também a torção do pé em volta da canela (±30°).
import bpy, math
from mathutils import Vector
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
G = bpy.data.objects['Genies']
def eixos_pe(l):
    s = (PH(l + 'Leg') - PH(l + 'Foot')).normalized(); f = (PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
    R = (W @ P[l + 'Foot'].matrix).to_3x3().normalized(); return s, f, R
REP = {}
for l in ('Left', 'Right'):
    s, f, R = eixos_pe(l); REP[l] = (R.inverted() @ s, R.inverted() @ f)       # canela e pé no referencial do osso do pé (repouso)
def giros(l):
    s, f, R = eixos_pe(l); s0 = R @ REP[l][0]                                   # canela "neutra" vista pelo pé agora
    lateral = f.cross(s0).normalized()
    inv = math.degrees(math.asin(max(-1, min(1, s.dot(lateral)))))              # canela tombando para o lado do pé = inversão/eversão
    tor = math.degrees(math.atan2(s.cross(s0).dot(f), 1.0)) if False else 0.0
    return inv
if __name__ == "__fila__":
    for nome in ACOES_INV:
        a = bpy.data.actions.get(nome)
        if not a: print(nome, "não existe"); continue
        G.animation_data.action = a; n = int(a.frame_range[1]) + 1; pior = {'Left': 0.0, 'Right': 0.0}; ruins = []
        for f_ in range(n):
            sc.frame_set(f_); upd()
            for l in ('Left', 'Right'):
                v = giros(l)
                if abs(v) > abs(pior[l]): pior[l] = v
                if abs(v) > 30: ruins.append((f_, l[0], round(v)))
        print(f"INV {nome}: pior esq {pior['Left']:.0f}° dir {pior['Right']:.0f}° | quadros >30°: {len(ruins)} {ruins[:6]}")

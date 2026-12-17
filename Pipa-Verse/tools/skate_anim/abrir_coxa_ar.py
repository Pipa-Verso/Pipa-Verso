# 18/10/2026 — Coxa encostando na barriga no ar (tre flip q8, 2,6 mm): no giro o pé está solto, então a perna inteira abre para
# fora (abdução no quadril, passos de 1°, máx. 15°) até a malha sair do corpo; ângulo suavizado entre quadros vizinhos.
# Uso: ACAO_AC = "...", QUADROS_AC = range(a, b) → exec
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
a = bpy.data.actions[ACAO_AC]; G.animation_data.action = a; SK.animation_data.action = None
def pen(l): return medir_membro('perna_' + l)['corpo'][0]
def abrir(l, ang):
    fp, rp, upp = bio._frame('Hips'); s = 1 if l == 'Right' else -1
    girar_em(P[l + 'UpLeg'], Wi.to_3x3() @ (-fp * s), rad(ang))
angs = {}
for f in QUADROS_AC:
    for l in ('Left', 'Right'):
        sc.frame_set(f); upd(); p0 = pen(l); ang = 0
        if p0 > 0.0005:
            for k in range(1, 16):
                for sg in (1, -1):
                    sc.frame_set(f); upd(); abrir(l, sg * k)
                    if pen(l) <= 0.0003 and not bio.fora(bio.medir()): ang = sg * k; break
                if ang: break
        angs[(f, l)] = ang
fs = list(QUADROS_AC); out = {}
for l in ('Left', 'Right'):
    for f in fs:
        v = 0.0
        for k in (-2, -1, 0, 1, 2):
            if (f + k, l) in angs:
                c = angs[(f + k, l)] * (1 - abs(k) / 3.0)
                if abs(c) > abs(v): v = c
        out[(f, l)] = v
for f in fs:
    sc.frame_set(f); upd()
    for l in ('Left', 'Right'):
        if out[(f, l)]:
            abrir(l, out[(f, l)])
            for o in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[o].keyframe_insert('location', frame=f); P[o].keyframe_insert('rotation_quaternion', frame=f)
pior = 0.0
for f in fs: sc.frame_set(f); upd(); pior = max(pior, pen('Left'), pen('Right'))
print("COXA", ACAO_AC, {k: round(v) for k, v in out.items() if v}, "| perna×corpo depois", round(pior * 1000, 1), "mm")

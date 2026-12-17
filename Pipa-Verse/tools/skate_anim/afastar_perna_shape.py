# 18/10/2026 — (variante) Perna que CRUZA O SHAPE (canela na borda do casper): a perna inteira gira em volta da linha quadril–tornozelo
# (o pé não sai do lugar nem gira), em passos de 1° (máx. 25°, o menor que tira), ângulo suavizado entre quadros vizinhos.
# Uso: ACAO_AJ = "..." → exec
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
a = bpy.data.actions[ACAO_AJ]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions.get(ACAO_AJ + "_skate"); n = int(a.frame_range[1]) + 1
TW = lambda l: [l + 'Leg'] + [l + 'LegTwist%dBind' % k for k in (1, 2, 3)]
from mathutils.bvhtree import BVHTree as _BT
def pen(l):
    vs_ = _malha(); n_ = sum(1 for ia, ib in _BT.FromPolygons(vs_, _POLYS).overlap(_bvh_obj(DECK)) if _DONO[_POLYS[ia][0]].startswith(l))
    return n_ * 0.001 + (medir_membro('perna_' + l)['corpo'][0] if n_ == 0 else 0.0)
def girar_perna(l, ang):
    eixo = (PH(l + 'Foot') - PH(l + 'UpLeg')).normalized(); rf = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
    rt = (W @ P[l + 'ToeBase'].matrix).to_3x3().normalized()
    girar_em(P[l + 'UpLeg'], Wi.to_3x3() @ eixo, rad(ang)); manter_pe(l, rf)
    m_ = P[l + 'ToeBase'].matrix.copy(); r_ = (Wi.to_3x3() @ rt).to_4x4(); r_.translation = m_.translation; P[l + 'ToeBase'].matrix = r_; upd()
angs = {l: [] for l in ('Left', 'Right')}
for f in range(n):
    for l in ('Left', 'Right'):
        sc.frame_set(f); upd(); p0 = pen(l); ang = 0.0
        if p0 > 0.0005:
            for k in range(1, globals().get('MAX_AJ', 25) + 1):
                for sg in (1, -1):
                    sc.frame_set(f); upd(); girar_perna(l, sg * k)
                    if pen(l) <= 0.0003 and not bio.fora(bio.medir()): ang = sg * k; break
                if ang: break
            print("q", f, l, "entra", round(p0 * 1000, 1), "mm → perna gira", ang, "°")
        angs[l].append(ang)
sm = {}
for l in angs:
    sm[l] = []
    for f in range(n):
        v = 0.0
        for k in range(-3, 4):
            if 0 <= f + k < n:
                c = angs[l][f + k] * (1 - abs(k) / 4.0)
                if abs(c) > abs(v): v = c
        sm[l].append(v)
OSS = [b for l in ('Left', 'Right') for b in (l + 'UpLeg', l + 'Leg', l + 'Foot', l + 'ToeBase')]
poses = []
for f in range(n):
    sc.frame_set(f); upd()
    for l in ('Left', 'Right'):
        if sm[l][f]: girar_perna(l, sm[l][f])
    poses.append({b: (P[b].location.copy(), P[b].rotation_quaternion.copy()) for b in OSS})
for f, ps in enumerate(poses):
    for b, (lo, ro) in ps.items():
        P[b].location, P[b].rotation_quaternion = lo, ro; P[b].keyframe_insert('location', frame=f); P[b].keyframe_insert('rotation_quaternion', frame=f)
pior = 0.0; bio_ = []; xs = []
for f in range(n):
    sc.frame_set(f); upd(); pior = max(pior, pen('Left'), pen('Right'))
    if bio.fora(bio.medir()): bio_.append(f)
    if corpo_x_obj(DECK): xs.append(f)
print("PERNA×SHAPE", ACAO_AJ, {l: [round(x) for x in sm[l]] for l in sm}, "| perna×corpo depois", round(pior * 1000, 1), "mm | biomec fora", bio_, "| corpo×shape", xs)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

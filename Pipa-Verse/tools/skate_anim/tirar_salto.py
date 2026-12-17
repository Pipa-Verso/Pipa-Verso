# 18/10/2026 — Salto isolado (mão do 50-50 no q27–28, joelho do manual no q15–19): no trecho [A+1 .. B-1] o corpo vira a transição
# suave entre o quadro A e o quadro B (giro de cada osso por slerp, posição por lerp, com rampa suave); os pés vão de onde estavam
# no shape em A até onde estavam em B (no espaço do shape) e voltam para o shape por IK. Confere juntas/contato/cruzamento; se
# algum quadro piorar, ele fica como era. Uso: SALTOS = [(acao, A, B), ...] → exec
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
MS_ = [o for o in SK.children_recursive if o.type == 'MESH']
OS_ = [pb.name for pb in P if not pb.name.endswith('Bind') and not any(pb.name.startswith(l + b) for l in ('Left', 'Right') for b in ('Foot', 'ToeBase'))]


def estado(a):
    nrm_ = normal_shape(); nrm_ = nrm_ if nrm_.z > 0 else -nrm_; vs_ = _malha(); arv_ = _bvh_obj(DECK); gm = 0.0
    for l_, idx in _PE.items():
        if l_[0] in a.get('sem_folga', []): continue
        menor = None
        for i in idx:
            h = arv_.ray_cast(vs_[i] + nrm_ * 0.002, -nrm_, 0.25)
            if h[0] is not None:
                d_ = (vs_[i] - h[0]).dot(nrm_); menor = d_ if menor is None or d_ < menor else menor
        if menor is not None: gm = max(gm, menor)
    cz = bool([k for k in corpo_x_obj(DECK) if k.startswith('perna')]) or any(corpo_x_obj(o) for o in MS_[1:])
    return len(bio.fora(bio.medir())) + sum(abs(inversao(x)) > 30 or not (-20 <= torn_real(x) <= 35) for x in ('Left', 'Right')), cz, gm


def tentar(nome, A, B):
    a = bpy.data.actions[nome]; G.animation_data.action = a; SK.animation_data.action = bpy.data.actions[nome + "_skate"]
    def pose(f):
        sc.frame_set(f); upd(); Td = SK.matrix_world @ M0.inverted(); Tdi = Td.inverted()
        return ({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OS_},
                {l: (Tdi @ PH(l + 'Foot'), (Tdi.to_3x3().normalized() @ (W @ P[l + 'Foot'].matrix).to_3x3().normalized()).to_quaternion()) for l in ('Left', 'Right')})
    pA, pB = pose(A), pose(B); feitos = []; voltou = []; novo = {}
    for f in range(A + 1, B):
        t = (f - A) / (B - A); t = t * t * (3 - 2 * t)
        sc.frame_set(f); upd(); e0 = estado(a); orig = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P if not pb.name.endswith('Bind')}
        for n in OS_:
            qa, qb = pA[0][n][1], pB[0][n][1]
            if qa.dot(qb) < 0: qb = -qb
            P[n].location = pA[0][n][0].lerp(pB[0][n][0], t); P[n].rotation_quaternion = qa.slerp(qb, t)
        upd(); Td = SK.matrix_world @ M0.inverted()
        for l in ('Left', 'Right'):
            qa, qb = pA[1][l][1], pB[1][l][1]
            if qa.dot(qb) < 0: qb = -qb
            alvo = Td @ pA[1][l][0].lerp(pB[1][l][0], t); r_ = Td.to_3x3().normalized() @ qa.slerp(qb, t).to_matrix()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l)); manter_pe(l, r_)
        e1 = estado(a)
        if e1[0] > e0[0] or (e1[1] and not e0[1]) or e1[2] > max(e0[2], 0.003) + 0.0005:
            for pb in P:
                if pb.name in orig: pb.location, pb.rotation_quaternion = orig[pb.name]
            upd(); voltou.append(f)
        else: feitos.append(f)
        novo[f] = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P if not pb.name.endswith('Bind')}
    if voltou: return False                                                  # tudo ou nada: quadro que volta ao original cria degrau
    for f, ps in novo.items():
        sc.frame_set(f)
        for n, (lo, ro) in ps.items(): P[n].location, P[n].rotation_quaternion = lo, ro; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    return True


for nome, A, B in SALTOS:
    ok_ = False
    for k in range(0, 8):
        if A - k < 0: break
        if tentar(nome, A - k, B + k): print(f"SALTO {nome}: trecho {A - k}–{B + k} suave"); ok_ = True; break
    if not ok_: print(f"SALTO {nome}: NENHUM trecho deu certo")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

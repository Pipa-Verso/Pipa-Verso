# 18/10/2026 — OLLIE refeito pela física do shape (o anterior enfiava o tail 15 cm no chão no pop, pousava 2 cm dentro do chão e
# deixava o pé de trás até 18 cm solto). Corpo = o do ollie aprovado (quadril, tronco, braços, cabeça). O SHAPE é calculado:
#  • 0–1: no chão, reto (vértice mais baixo da malha no chão);
#  • 2–3 (pop): o shape gira no eixo das rodas de trás e, quando o tail bate, na ponta do tail — o ponto mais baixo da MALHA
#    fica sempre no chão (nunca entra), até POP graus;
#  • 4–13 (ar): o shape segue o corpo — os tornozelos ficam à distância do quadril que o encolhimento das pernas dá (perfil
#    ENCOLHE), e o pé da frente nivela o shape até o quadro 7;
#  • 14–20: pouso nas 4 rodas, no chão.
# Os dois pés ficam colados no MESMO lugar do shape (posição e giro do quadro 0) por IK; se a perna não alcança, o quadril desce
# o que falta. Sola encostada na malha (1 mm), sem entrar. NOLLIE: o pop é no nose (gira nas rodas da frente).
# Grava xl_ollie_v2 / xl_nollie_v2 (+ _skate) e a faixa do flip ('livre') na ação.
import bpy, math
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
from mathutils import Matrix, Vector, Quaternion
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0); upd()
MS = [o for o in SK.children_recursive if o.type == 'MESH']
POP = globals().get("POP", 28.0); POP_NOLLIE = globals().get("POP_NOLLIE", 20.0)   # nollie: o pé da frente no nose (kick) — 28° enfiava o pé no nose
ENCOLHE = {4: 0.92, 5: 0.85, 6: 0.78, 7: 0.74, 8: 0.72, 9: 0.72, 10: 0.74, 11: 0.78, 12: 0.85, 13: 0.92}
NIVELA = {4: 0.72, 5: 0.42, 6: 0.16}
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
base = bpy.data.actions['xl_ollie_APROVADA']; bsk = bpy.data.actions['xl_ollie_APROVADA_skate']; N = int(base.frame_range[1]) + 1


def verts_mundo():
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in MS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); M = o.matrix_world; out += [M @ v.co for v in me.vertices]; ev.to_mesh_clear()
    return out


def folga_l(l, nrm):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; sobre = 0
    for i in _PE[l]:
        v = vs[i]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if h[0] is None: continue
        sobre += 1; d = (v - h[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    return menor if sobre >= 10 else None


G.animation_data.action = base; SK.animation_data.action = bsk; sc.frame_set(0); upd()
M00 = SK.matrix_world.copy(); T00 = M00 @ M0.inverted(); R00 = T00.to_3x3().normalized()
VLOC = [M00.inverted() @ v for v in verts_mundo()]                         # malha do shape no espaço do objeto Skate
F0 = (R00 @ Vector((0, -1, 0))).normalized(); L0 = (R00 @ Vector((1, 0, 0))).normalized()
REL = {l: T00.inverted() @ (W @ P[l + 'Foot'].matrix) for l in ('Left', 'Right')}
HZ = []; HXY = []
for f in range(N):
    sc.frame_set(f); upd(); h = PH('Hips'); HZ.append(h.z); HXY.append(Vector((h.x, h.y, 0)))
sc.frame_set(0); upd()
D0 = HZ[0] - sum(PH(l + 'Foot').z for l in ('Left', 'Right')) / 2


def zmin(M): return min((M @ v).z for v in VLOC)
def no_chao(M): return Matrix.Translation(Vector((0, 0, CHAO + 0.0003 - zmin(M)))) @ M


def girar(M, piv, eixo, ang): return Matrix.Translation(piv) @ Matrix.Rotation(ang, 4, eixo) @ Matrix.Translation(-piv) @ M


def sinal_nose_cima(M, piv, ang):
    for sg in (1, -1):
        Mt = girar(M, piv, L0, math.radians(sg * ang)); Fz = ((Mt @ M0.inverted()).to_3x3() @ Vector((0, -1, 0))).z
        if Fz > 0: return sg
    return 1


def pose_shape(f, nollie):
    mv = Matrix.Translation(HXY[f] - HXY[0]) @ M00
    if f <= 1 or f >= 14: return no_chao(mv)
    sg = sinal_nose_cima(M00, T00 @ SK_C, 10.0) * (-1 if nollie else 1)
    if f in (2, 3):                                                        # pop: gira nas rodas de trás (nollie: da frente)
        th = (POP_NOLLIE if nollie else POP) * (0.55 if f == 2 else 1.0)
        rodas = [v for v in VLOC if (M00 @ v).z < CHAO + 0.004]
        piv_l = max(rodas, key=lambda v: (M00 @ v - T00 @ SK_C).dot(-F0 if not nollie else F0))
        return no_chao(girar(mv, mv @ piv_l, L0, math.radians(sg * th)))
    th = POP * NIVELA.get(f, 0.0); c = mv @ (M0.inverted() @ (SK_C + Vector((0, 0, TOPO_SH))))
    M = girar(mv, (mv @ M0.inverted()) @ SK_C, L0, math.radians(sg * th))
    Tn = M @ M0.inverted(); zt = sum((Tn @ REL[l]).translation.z for l in REL) / 2
    alvo = HZ[f] - D0 * ENCOLHE[f]
    return Matrix.Translation(Vector((0, 0, alvo - zt))) @ M


for nome, nollie in (("xl_ollie_v2", False), ("xl_nollie_v2", True)):
    quadros = []; falta_max = 0.0; quadril = []
    for f in range(N):
        G.animation_data.action = base; SK.animation_data.action = bsk; sc.frame_set(f); upd()
        M = pose_shape(f, nollie); SK.animation_data.action = None; SK.matrix_world = M; upd()
        Tn = M @ M0.inverted(); nrm = normal_shape(); alvo = {l: Tn @ REL[l] for l in REL}; desce = 0.0
        for it in range(12):
            pior = 0.0
            for l in ('Left', 'Right'):
                ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo[l].translation, polo(l)); manter_pe(l, alvo[l].to_3x3().normalized())
                pior = max(pior, (PH(l + 'Foot') - alvo[l].translation).length)
            if pior <= 0.002: break
            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (pior + 0.002)); P['Hips'].matrix = mh; upd(); desce += pior + 0.002
        falta_max = max(falta_max, pior); quadril.append(round(desce * 100, 1))
        for l in ('Left', 'Right'):                                         # sola encostada a 1 mm (malha)
            for _ in range(5):
                g = folga_l(l, nrm)
                if g is None or abs(g - 0.001) < 0.0006: break
                pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
            limitar_inversao(l)
            for _ in range(4):                                              # o giro do pé pode ter aberto folga: encosta de novo
                g = folga_l(l, nrm)
                if g is None or abs(g - 0.001) < 0.0006: break
                pe_ao_alvo(l, PH(l + 'Foot') - nrm * (g - 0.001))
        for _ in range(40):
            xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
            for o in MS[1:]: xs += [k for k in corpo_x_obj(o) if k.startswith('perna')]
            if not xs: break
            for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + nrm * 0.001)
        quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, M.copy()))
    for x in (nome, nome + "_skate"):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    na = bpy.data.actions.new(nome); na.use_fake_user = True; G.animation_data.action = na
    nb = bpy.data.actions.new(nome + "_skate"); nb.use_fake_user = True; SK.animation_data.action = nb
    for f, (pose, M) in enumerate(quadros):
        for n in OSSOS:
            P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
        SK.matrix_world = M; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
    print(f"GERAR {nome}: {N} q | pé até o alvo ≤ {falta_max * 1000:.1f} mm | quadril desceu (cm) {quadril}")
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

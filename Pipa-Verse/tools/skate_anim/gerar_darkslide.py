# 18/10/2026 — DARKSLIDE: shape de PONTA-CABEÇA (trucks e rodas para cima) atravessado no trilho; corpo = boardslide conferido;
# os pés saem de cima dos trucks e vão para o nose e o tail (logo depois dos trucks), em pé na face de baixo do shape (agora em
# cima), sola paralela a ela e encostando (raio na normal). Confere biomecânica (tornozelo, giro do pé), corpo×shape, folga.
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
S_PE = globals().get("S_PE", 0.31); S_FORA = globals().get("S_FORA", 0.085)
base = bpy.data.actions['mn_boardslide']; bsk = bpy.data.actions['mn_boardslide_skate']; N = int(base.frame_range[1]) + 1
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
G.animation_data.action = base; SK.animation_data.action = bsk; sc.frame_set(0); upd()
R0 = (SK.matrix_world @ M0.inverted()).to_3x3().normalized(); nose0 = R0 @ Vector((0, -1, 0))
TR, FR = ('Right', 'Left') if PH('LeftFoot').dot(nose0) > PH('RightFoot').dot(nose0) else ('Left', 'Right')


def sola_para(l, n_):
    Ra = P[l + 'Foot'].matrix.to_3x3().normalized(); sola = (Ra @ RF[l].inverted() @ (Wi.to_3x3() @ UP)).normalized()
    q = sola.rotation_difference((Wi.to_3x3() @ n_).normalized()); m_ = P[l + 'Foot'].matrix.copy()
    r_ = (q.to_matrix() @ Ra).to_4x4(); r_.translation = m_.translation; P[l + 'Foot'].matrix = r_; upd()


def folga_cima(l, n_):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None
    for i_ in _PE[l]:
        v = vs[i_]; h = arv.ray_cast(v + n_ * 0.002, -n_, 0.25)
        if h[0] is not None:
            d = (v - h[0]).dot(n_); menor = d if menor is None or d < menor else menor
    return menor


quadros = []
TRECHO = 70                                                                # trecho sem o balanço da perna perto das rodas (vai e volta)
for f in range(N):
    k_ = f % (2 * (TRECHO - 1)); fb = k_ if k_ < TRECHO else 2 * (TRECHO - 1) - k_
    G.animation_data.action = base; SK.animation_data.action = bsk; sc.frame_set(fb); upd()
    T = SK.matrix_world @ M0.inverted(); R = T.to_3x3().normalized(); c = T @ (SK_C + Vector((0, 0, TOPO_SH - 0.006)))
    Fb = (R @ Vector((0, -1, 0))).normalized()
    Msk = Matrix.Translation(c) @ Matrix.Rotation(math.pi, 4, Fb) @ Matrix.Translation(-c) @ SK.matrix_world      # ponta-cabeça no meio da tábua
    SK.matrix_world = Msk; upd()
    n_ = -normal_shape()                                                       # a face de baixo agora aponta para cima
    # 18/10: pés FORA do vão das rodas (a perna batia nas rodas viradas para cima): meio do pé a ≥ 7 cm além do eixo do truck;
    # se a perna não alcança, o quadril desce o que falta
    Tq = SK.matrix_world @ M0.inverted()
    for l, sgn in ((FR, 1.0), (TR, -1.0)):
        y_l = -0.232 - S_FORA if sgn > 0 else 0.214 + S_FORA
        alvo = Tq @ Vector((SK_C.x, y_l, TOPO_SH - 0.006)) + n_ * (0.006 + ANK0[l])
        sola_para(l, n_)
        for _ in range(8):
            rp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l)); manter_pe(l, rp)
            falta = (PH(l + 'Foot') - alvo).length
            if falta <= 0.002: break
            mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (falta + 0.002)); P['Hips'].matrix = mh; upd()
            for l2 in (FR, TR):
                if l2 != l: pe_ao_alvo(l2, PH(l2 + 'Foot'))
        for _ in range(12):
            rp = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', alvo, polo(l)); manter_pe(l, rp)
            g = folga_cima(l, n_)
            if g is None: break
            if abs(g - 0.001) < 0.0008 and not [x for x in corpo_x_obj(DECK) if l in x]: break
            alvo = alvo - n_ * (g - 0.001) if g > 0.0018 else alvo + n_ * 0.001
        limitar_inversao(l); tornozelo_final(l)
    for _ in range(40):
        xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
        if not xs: break
        for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + n_ * 0.001)
    for _ in range(3):                                                        # último ajuste: pé solto desce até encostar, sem cruzar
        for l in (TR, FR):
            g = folga_cima(l, n_)
            if g is None or g <= 0.003: continue
            antes_ = {o: P[o].matrix.copy() for o in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
            pe_ao_alvo(l, PH(l + 'Foot') - n_ * (g - 0.001))
            if [x for x in corpo_x_obj(DECK) if l in x] or bio.fora(bio.medir()):
                for o in antes_: P[o].matrix = antes_[o]; upd()
        for _ in range(10):
            xs = [k for k in corpo_x_obj(DECK) if k.startswith('perna')]
            if not xs: break
            for k in xs: l_ = k.split('_')[1]; pe_ao_alvo(l_, PH(l_ + 'Foot') + n_ * 0.001)
    quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, SK.matrix_world.copy()))
for nm in ('mn_darkslide', 'mn_darkslide_skate'):
    if bpy.data.actions.get(nm): bpy.data.actions.remove(bpy.data.actions[nm])
a = bpy.data.actions.new('mn_darkslide'); a.use_fake_user = True; G.animation_data.action = a
b = bpy.data.actions.new('mn_darkslide_skate'); b.use_fake_user = True; SK.animation_data.action = b
for f, (pose, Msk) in enumerate(quadros):
    for n in OSSOS:
        P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    SK.matrix_world = Msk; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
fora_t = []; xs_t = []; folgas = []
for f in range(N):
    sc.frame_set(f); upd(); n_ = -normal_shape()
    fo = bio.fora(bio.medir())
    for l in ('Left', 'Right'):
        if abs(inversao(l)) > 30: fo.append((l + '_giro_pe', round(inversao(l))))
        t = torn_real(l)
        if t < -20 or t > 35: fo.append((l + '_tornozelo', round(t)))
    if fo: fora_t.append((f, fo[:2]))
    x = corpo_x_obj(DECK)
    for o_ in [o for o in SK.children_recursive if o.type == 'MESH' and o != DECK]:
        for k_, v_ in corpo_x_obj(o_).items(): x[o_.name + ':' + k_] = v_
    if x: xs_t.append((f, x))
    folgas.append(tuple(None if folga_cima(l, n_) is None else round(folga_cima(l, n_) * 1000) for l in (TR, FR)))
print("DARK biomecânica fora:", len(fora_t), fora_t[:3])
print("DARK corpo×shape:", len(xs_t), xs_t[:3])
print("DARK folga (trás, frente) mm:", folgas[::8])

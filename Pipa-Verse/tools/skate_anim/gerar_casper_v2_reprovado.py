# 18/10/2026 — CASPER (2ª versão; a 1ª foi reprovada: shape atravessado entre os pés, pernas dentro dele).
# Shape de PONTA-CABEÇA alinhado com a linha dos pés, ponta do tail no chão, nose subindo 20°. Pé de trás EM PÉ no tail (a
# face de baixo, agora em cima) entre a ponta e o truck de trás (os trucks ficam para cima); pé da frente levantado com o PEITO
# DO PÉ encostado por baixo do nose (segura o shape). Corpo de cima = manual conferido (mn_manual); o quadril desce o que a perna
# de trás pedir. Pés: só a inclinação da superfície (lei do pé). Confere biomecânica (com tornozelo e giro do pé), pé×shape,
# corpo×shape em todos os quadros.
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
TH = rad(20.0); MEIO = 0.405; TABUA = 0.012; S_TRAS = 0.075; S_FRENTE = 0.72
base = bpy.data.actions['mn_manual']; N = int(base.frame_range[1]) + 1
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
G.animation_data.action = base; SK.animation_data.action = bpy.data.actions['mn_manual_skate']; sc.frame_set(0); upd()
Rm = (SK.matrix_world @ M0.inverted()).to_3x3().normalized()
_nose = Rm @ Vector((0, -1, 0))
TR, FR = ('Right', 'Left') if PH('LeftFoot').dot(_nose) > PH('RightFoot').dot(_nose) else ('Left', 'Right')   # pé de trás / da frente
print("pé de trás:", TR)
quadros = []
for f in range(N):
    G.animation_data.action = base; sc.frame_set(f); upd()
    tras, frente = PH(TR + 'Foot'), PH(FR + 'Foot')
    F = frente - tras; F.z = 0; F.normalize(); L = F.cross(UP).normalized()
    ponta = Vector((tras.x, tras.y, CHAO)) - F * S_TRAS
    Rclipe = Matrix((Rm @ Vector((0, -1, 0)), Rm @ Vector((1, 0, 0)), Rm @ Vector((0, 0, 1)))).transposed()
    def por_shape(th):
        Fp = (F * math.cos(th) + UP * math.sin(th)).normalized(); N_ = L.cross(Fp).normalized()
        if N_.z < 0: N_ = -N_
        Rshape = Matrix((Fp, (-N_).cross(Fp), -N_)).transposed()
        Rn = Rshape @ Rclipe.inverted() @ Rm
        ct = ponta + Fp * MEIO + N_ * (TABUA * 0.5)
        T_ = Matrix.Translation(ct - Rn @ (SK_C + Vector((0, 0, TOPO_SH - TABUA * 0.5)))) @ Rn.to_4x4()
        SK.matrix_world = T_ @ M0; upd(); return Fp, N_
    # o nose desce sobre os dedos do pé da frente: a inclinação parte da linha ponta→dedos e sobe 0,5° até a perna da frente não cruzar
    dedos = PH(FR + 'ToeBase') + UP * 0.03; dd = dedos - ponta
    th = math.atan2(dd.z, max(0.05, Vector((dd.x, dd.y, 0)).length))
    for _ in range(80):
        Fp, N_ = por_shape(th)
        if not [x for x in corpo_x_obj(DECK) if FR in x]: break
        th += rad(0.5)
    # pé de trás: sola no tail (face de cima agora), só a inclinação do shape
    alvo_t = ponta + Fp * S_TRAS + N_ * TABUA
    presos_f = None
    for _ in range(10):
        rp = (W @ P[TR + 'Foot'].matrix).to_3x3().normalized()
        ik2(TR + 'UpLeg', TR + 'Leg', TR + 'Foot', alvo_t + N_ * ANK0[TR], polo(TR)); manter_pe(TR, rp)
        falta = (PH(TR + 'Foot') - (alvo_t + N_ * ANK0[TR])).length
        if falta <= 0.003: break
        mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (falta + 0.003)); P['Hips'].matrix = mh; upd()
    # sola paralela à face de cima do tail (normal N_; o normal_shape() aqui aponta para a lixa, que está para baixo)
    Ra = P[TR + 'Foot'].matrix.to_3x3().normalized(); sola = (Ra @ RF[TR].inverted() @ (Wi.to_3x3() @ UP)).normalized()
    q = sola.rotation_difference((Wi.to_3x3() @ N_).normalized()); m_ = P[TR + 'Foot'].matrix.copy()
    r_ = (q.to_matrix() @ Ra).to_4x4(); r_.translation = m_.translation; P[TR + 'Foot'].matrix = r_; upd()
    limitar_inversao(TR); tornozelo_final(TR)
    tornozelo_final(FR); limitar_inversao(FR)
    for _ in range(40):                                                     # pé de trás nunca dentro do shape
        if not [x for x in corpo_x_obj(DECK) if TR in x]: break
        pe_ao_alvo(TR, PH(TR + 'Foot') + N_ * 0.001)
    quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, SK.matrix_world.copy()))
for nm in ('mn_casper', 'mn_casper_skate'):
    if bpy.data.actions.get(nm): bpy.data.actions.remove(bpy.data.actions[nm])
a = bpy.data.actions.new('mn_casper'); a.use_fake_user = True; G.animation_data.action = a
b = bpy.data.actions.new('mn_casper_skate'); b.use_fake_user = True; SK.animation_data.action = b
for f, (pose, Msk) in enumerate(quadros):
    for n in OSSOS:
        P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    SK.matrix_world = Msk; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
print("mn_casper gerado", N, "q")

# conferência do casper (o shape está de ponta-cabeça: contato medido na face de cima = −normal da lixa)
fora_t = []; xs_t = []; folga_t = []
arv = None
for f in range(N):
    sc.frame_set(f); upd()
    fo = bio.fora(bio.medir())
    for l in ('Left', 'Right'):
        if abs(inversao(l)) > 30: fo.append((l + '_giro_pe', round(inversao(l))))
        t = torn_real(l)
        if t < -20 or t > 35: fo.append((l + '_tornozelo', round(t)))
    if fo: fora_t.append((f, fo[:2]))
    x = corpo_x_obj(DECK)
    if x: xs_t.append((f, x))
    nrm = -normal_shape(); vs = _malha(); arv = _bvh_obj(DECK); menor = None
    for i_ in _PE[TR]:
        v = vs[i_]; h = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if h[0] is not None:
            d = (v - h[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    folga_t.append(None if menor is None else round(menor * 1000))
print("CASPER biomecânica fora:", len(fora_t), fora_t[:3])
print("CASPER corpo×shape:", len(xs_t), xs_t[:3])
print("CASPER folga do pé de trás (mm):", folga_t[::4])
print("CASPER inclinação do shape no último quadro (graus):", round(math.degrees(th), 1))

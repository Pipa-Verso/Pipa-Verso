# 18/10/2026 — CASPER (3ª versão). Shape de PONTA-CABEÇA na linha dos pés, ponta do tail no chão, nose subindo 35°. Pé de trás
# EM PÉ no tail (a face de baixo, agora em cima), entre a ponta e o truck; pé da frente com o tornozelo AO LADO do nose e os dedos
# por baixo dele, segurando o shape (a perna da criança não alcança o nose de onde o manual deixa o quadril: o quadril vai para o
# meio, entre os dois pés, como o skatista faz). Tronco/braços = manual conferido. Pés: só a inclinação da superfície. Confere
# biomecânica (tornozelo e giro do pé), corpo×shape, folga do pé de trás em todos os quadros.
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
PESO_TRAS = globals().get("PESO_TRAS", 0.77); ALTURA_QUADRIL = globals().get("ALTURA_QUADRIL", 0.0); TH = rad(35.0); MEIO = 0.405; TABUA = 0.012; S_TRAS = 0.075; S_FRENTE = 0.70; LADO = 0.17
base = bpy.data.actions['mn_manual']; N = int(base.frame_range[1]) + 1
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
G.animation_data.action = base; SK.animation_data.action = bpy.data.actions['mn_manual_skate']; sc.frame_set(0); upd()
Rm = (SK.matrix_world @ M0.inverted()).to_3x3().normalized(); _nose = Rm @ Vector((0, -1, 0))
TR, FR = ('Right', 'Left') if PH('LeftFoot').dot(_nose) > PH('RightFoot').dot(_nose) else ('Left', 'Right')
Rclipe = Matrix((Rm @ Vector((0, -1, 0)), Rm @ Vector((1, 0, 0)), Rm @ Vector((0, 0, 1)))).transposed()
# a direção e o lugar do shape ficam fixos (do quadro 0): o casper é um equilíbrio parado
tras0, frente0 = PH(TR + 'Foot'), PH(FR + 'Foot'); F = frente0 - tras0; F.z = 0; F.normalize(); L = F.cross(UP).normalized()
ponta = Vector((tras0.x, tras0.y, CHAO)) - F * S_TRAS
Fp = (F * math.cos(TH) + UP * math.sin(TH)).normalized(); N_ = L.cross(Fp).normalized()
if N_.z < 0: N_ = -N_
Rn = Matrix((Fp, (-N_).cross(Fp), -N_)).transposed() @ Rclipe.inverted() @ Rm
ct = ponta + Fp * MEIO + N_ * (TABUA * 0.5)
MSK = Matrix.Translation(ct - Rn @ (SK_C + Vector((0, 0, TOPO_SH - TABUA * 0.5)))) @ Rn.to_4x4() @ M0
alvo_t = ponta + Fp * S_TRAS + N_ * (TABUA + ANK0[TR])
alvo_f = ponta + Fp * S_FRENTE - N_ * 0.03 + L * LADO
quadros = []
TRECHO = 28                                                                # trecho calmo do manual (vai e volta): o casper é um equilíbrio parado
for f in range(N):
    k_ = f % (2 * (TRECHO - 1)); fb = k_ if k_ < TRECHO else 2 * (TRECHO - 1) - k_
    G.animation_data.action = base; sc.frame_set(fb); upd()
    SK.matrix_world = MSK; upd()
    # quadril no meio dos pés (no chão), mantendo o balanço do clipe
    meio = alvo_t * PESO_TRAS + alvo_f * (1 - PESO_TRAS); h = PH("Hips")
    desl = Vector((meio.x - h.x, meio.y - h.y, ALTURA_QUADRIL))
    mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ desl; P['Hips'].matrix = mh; upd()
    # pé de trás no tail: sola paralela à face de cima (N_), quadril desce se a perna não alcança
    for _ in range(10):
        Ra = P[TR + 'Foot'].matrix.to_3x3().normalized(); sola = (Ra @ RF[TR].inverted() @ (Wi.to_3x3() @ UP)).normalized()
        q = sola.rotation_difference((Wi.to_3x3() @ N_).normalized()); m_ = P[TR + 'Foot'].matrix.copy()
        r_ = (q.to_matrix() @ Ra).to_4x4(); r_.translation = m_.translation; P[TR + 'Foot'].matrix = r_; upd()
        rp = (W @ P[TR + 'Foot'].matrix).to_3x3().normalized()
        ik2(TR + 'UpLeg', TR + 'Leg', TR + 'Foot', alvo_t, polo(TR)); manter_pe(TR, rp)
        falta = (PH(TR + 'Foot') - alvo_t).length
        if falta <= 0.003: break
        mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (falta + 0.003)); P['Hips'].matrix = mh; upd()
    limitar_inversao(TR); tornozelo_final(TR)
    # pé da frente: tornozelo ao lado do nose e os DEDOS APONTANDO PARA DENTRO (por baixo do nose), peito do pé na lixa
    af = alvo_f.copy()
    ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', af, polo(FR))
    dz = PH(FR + 'ToeBase') - PH(FR + 'Foot'); dz_h = Vector((dz.x, dz.y, 0)).normalized(); alvo_dir = -L if LADO > 0 else L
    ang = dz_h.angle(alvo_dir); sg = 1 if dz_h.cross(alvo_dir).z > 0 else -1
    Ra = (W @ P[FR + 'Foot'].matrix).to_3x3().normalized(); manter_pe(FR, Quaternion(UP, sg * ang).to_matrix() @ Ra)
    # sola para baixo (peito do pé para cima, encostando na lixa): a sola fica paralela ao shape
    Ra = P[FR + 'Foot'].matrix.to_3x3().normalized(); sola = (Ra @ RF[FR].inverted() @ (Wi.to_3x3() @ UP)).normalized()
    q = sola.rotation_difference((Wi.to_3x3() @ N_).normalized()); m_ = P[FR + 'Foot'].matrix.copy()
    r_ = (q.to_matrix() @ Ra).to_4x4(); r_.translation = m_.translation; P[FR + 'Foot'].matrix = r_; upd()
    for _ in range(60):
        rp = (W @ P[FR + 'Foot'].matrix).to_3x3().normalized()
        ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', af, polo(FR)); manter_pe(FR, rp)
        if not [x for x in corpo_x_obj(DECK) if FR in x]: break
        af = af - UP * 0.001
    tornozelo_final(FR); limitar_inversao(FR)
    for _ in range(40):                                                         # pé de trás nunca dentro do shape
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
print("mn_casper gerado", N, "q | pé de trás", TR)
fora_t = []; xs_t = []; folga_t = []; perto = []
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
        v = vs[i_]; hh = arv.ray_cast(v + nrm * 0.002, -nrm, 0.25)
        if hh[0] is not None:
            d = (v - hh[0]).dot(nrm); menor = d if menor is None or d < menor else menor
    folga_t.append(None if menor is None else round(menor * 1000))
    perto.append(round((PH(FR + 'Foot') - alvo_f).length * 1000))
print("CASPER biomecânica fora:", len(fora_t), fora_t[:3])
print("CASPER corpo×shape:", len(xs_t), xs_t[:3])
print("CASPER folga do pé de trás (mm):", folga_t[::6])
print("CASPER pé da frente até o alvo (mm):", perto[::6])

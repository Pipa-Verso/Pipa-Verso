# 18/10/2026 — CASPER (4ª versão; a 3ª foi reprovada: "o pé está fora do shape" — o pé da frente ficava AO LADO do nose).
# Shape de PONTA-CABEÇA na linha dos pés, ponta do tail no chão, nose subindo TH graus (balanço lento de ±1,5°, laço de 90 q).
#  • pé de trás EM PÉ no tail (a face de baixo do shape, agora em cima), sola paralela e encostada (1 mm), entre a ponta e o truck;
#  • pé da frente SEGURANDO o nose POR BAIXO: o peito do pé encosta na lixa (que está virada para baixo), os dedos atravessam por
#    baixo do shape e o tornozelo fica logo depois da borda do lado do calcanhar (a canela passa por fora da borda); contato
#    medido na malha (raio do pé para cima até a lixa, 1 mm) e nada cruzando;
#  • quadril no meio dos pés (mais peso no de trás), tronco/braços = manual conferido.
# A posição do pé da frente (ponto do nose, ângulo do pé) é escolhida, em cada quadro, entre as que passam na biomecânica.
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/colar_pes.py", encoding="utf-8").read().split("\nfor nome in ACOES_PES:")[0])
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
PESO_TRAS = globals().get("PESO_TRAS", 0.72); TH0 = globals().get("TH0", 26.0); MEIO = 0.405; TABUA = 0.012; S_TRAS = 0.075
base = bpy.data.actions['mn_manual']; N = int(base.frame_range[1]) + 1
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind')]
G.animation_data.action = base; SK.animation_data.action = bpy.data.actions['mn_manual_skate']; sc.frame_set(0); upd()
Rm = (SK.matrix_world @ M0.inverted()).to_3x3().normalized(); _nose = Rm @ Vector((0, -1, 0))
TR, FR = ('Right', 'Left') if PH('LeftFoot').dot(_nose) > PH('RightFoot').dot(_nose) else ('Left', 'Right')
Rclipe = Matrix((Rm @ Vector((0, -1, 0)), Rm @ Vector((1, 0, 0)), Rm @ Vector((0, 0, 1)))).transposed()
tras0, frente0 = PH(TR + 'Foot'), PH(FR + 'Foot'); F = frente0 - tras0; F.z = 0; F.normalize(); L = F.cross(UP).normalized()   # L = lado dos dedos
ponta = Vector((tras0.x, tras0.y, CHAO)) - F * S_TRAS
MS = [o for o in SK.children_recursive if o.type == 'MESH']


def shape(th):
    Fp = (F * math.cos(th) + UP * math.sin(th)).normalized(); N_ = L.cross(Fp).normalized()
    if N_.z < 0: N_ = -N_
    Rn = Matrix((Fp, (-N_).cross(Fp), -N_)).transposed() @ Rclipe.inverted() @ Rm
    ct = ponta + Fp * MEIO + N_ * (TABUA * 0.5)
    return Matrix.Translation(ct - Rn @ (SK_C + Vector((0, 0, TOPO_SH - TABUA * 0.5)))) @ Rn.to_4x4() @ M0, Fp, N_


def base_pe(up, toe):
    toe = (toe - up * toe.dot(up)).normalized(); return Matrix((toe, up.cross(toe), up)).transposed()


TOE0 = {l: PE0[l] for l in PE0}
def girar_pe_para(l, up, toe):
    """Pé com o 'para cima' (sola → peito do pé) = up e a ponta = toe, a partir do repouso."""
    Rw0 = W.to_3x3() @ RF[l]; Rb = base_pe(up, toe) @ base_pe(UP, TOE0[l]).transposed()
    manter_pe(l, (Rb @ Rw0).normalized())


def folga_baixo(l, N_):
    """Distância (m) do peito do pé até a lixa (raio do vértice do pé para cima, na normal); None se não está debaixo."""
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; n = 0
    for i in _PE[l]:
        h = arv.ray_cast(vs[i] - N_ * 0.002, N_, 0.10)
        if h[0] is None: continue
        n += 1; d = (h[0] - vs[i]).dot(N_); menor = d if menor is None or d < menor else menor
    return menor if n >= 12 else None


def folga_cima(l, N_):
    vs = _malha(); arv = _bvh_obj(DECK); menor = None; n = 0
    for i in _PE[l]:
        h = arv.ray_cast(vs[i] + N_ * 0.002, -N_, 0.25)
        if h[0] is None: continue
        n += 1; d = (vs[i] - h[0]).dot(N_); menor = d if menor is None or d < menor else menor
    return menor if n >= 10 else None


def cruza(l): return [k for k in corpo_x_obj(DECK) if l in k] or any(l in k for o in MS[1:] for k in corpo_x_obj(o))


TRECHO = 28
quadros = []; rel_ok = []; escolhas = []
for f in range(N):
    th = rad(TH0 + 1.5 * math.sin(2 * math.pi * f / 90.0))
    k_ = f % (2 * (TRECHO - 1)); fb = k_ if k_ < TRECHO else 2 * (TRECHO - 1) - k_
    G.animation_data.action = base; SK.animation_data.action = None; sc.frame_set(fb); upd()
    MSK, Fp, N_ = shape(th); SK.matrix_world = MSK; upd()
    alvo_t = ponta + Fp * S_TRAS + N_ * (TABUA + ANK0[TR])
    toe_f = (L - N_ * L.dot(N_)).normalized()
    # quadril no meio dos pés
    cfr = ponta + Fp * 0.70
    meio = alvo_t * PESO_TRAS + cfr * (1 - PESO_TRAS); h = PH("Hips")
    mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ Vector((meio.x - h.x, meio.y - h.y, 0.0)); P['Hips'].matrix = mh; upd()
    # pé de trás no tail
    for _ in range(10):
        Ra = P[TR + 'Foot'].matrix.to_3x3().normalized(); sola = (Ra @ RF[TR].inverted() @ (Wi.to_3x3() @ UP)).normalized()
        q = sola.rotation_difference((Wi.to_3x3() @ N_).normalized()); m_ = P[TR + 'Foot'].matrix.copy()
        r_ = (q.to_matrix() @ Ra).to_4x4(); r_.translation = m_.translation; P[TR + 'Foot'].matrix = r_; upd()
        rp = (W @ P[TR + 'Foot'].matrix).to_3x3().normalized()
        ik2(TR + 'UpLeg', TR + 'Leg', TR + 'Foot', alvo_t, polo(TR)); manter_pe(TR, rp)
        falta = (PH(TR + 'Foot') - alvo_t).length
        if falta <= 0.003: break
        mh = P['Hips'].matrix.copy(); mh.translation += Wi.to_3x3() @ (-UP * (falta + 0.003)); P['Hips'].matrix = mh; upd()
    limitar_inversao(TR)
    for _ in range(5):
        g = folga_cima(TR, N_)
        if g is None or abs(g - 0.001) < 0.0006: break
        pe_ao_alvo(TR, PH(TR + 'Foot') - N_ * (g - 0.001))
    for _ in range(30):
        if not cruza(TR): break
        pe_ao_alvo(TR, PH(TR + 'Foot') + N_ * 0.001)
    # pé da frente por baixo do nose: o pé na DIAGONAL (dedos para a frente e para dentro, por baixo do nose), tornozelo fora da
    # borda; procura (lado, ângulo, saída da borda, ponto do nose, inclinação) — no quadro 0 tudo, depois começa pela escolha anterior
    salvo = {o: P[o].matrix.copy() for o in (FR + 'UpLeg', FR + 'Leg', FR + 'Foot')}
    Fh_ = (Fp - N_ * Fp.dot(N_)).normalized(); Lb_ = (L - N_ * L.dot(N_)).normalized()
    cands = [(1, ang, a_lat, s_c, mix, rl, pt) for ang in (25, 15) for a_lat in (0.125, 0.115) for s_c in (0.70, 0.73) for mix in (0.3, 0.2)
             for rl in (0, 5, -5, 10, -10) for pt in (0, 5, -5)]
    if escolhas and escolhas[-1]: cands = [escolhas[-1][:7]] + cands
    melhor = None
    for s_, ang, a_lat, s_c, mix, rl, pt in cands:
        for o in salvo: P[o].matrix = salvo[o]; upd()
        up_f = (N_ * mix + UP * (1 - mix)).normalized()
        toe_d = (Fh_ * math.cos(rad(ang)) - Lb_ * (s_ * math.sin(rad(ang)))).normalized()
        lado_p = up_f.cross(toe_d).normalized(); Rp = Quaternion(lado_p, rad(pt))   # inclinação do pé: ponta (pt) e de lado (rl)
        toe_d = (Rp @ toe_d).normalized(); up_f = (Quaternion(toe_d, rad(rl)) @ (Rp @ up_f)).normalized()
        alvo = ponta + Fp * s_c + Lb_ * (s_ * a_lat) - toe_d * 0.03 - up_f * 0.03
        girar_pe_para(FR, up_f, toe_d)
        joelho_p = alvo + toe_d * 0.6 + UP * 0.4                               # joelho na direção do pé (sem torcer a canela)
        ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', alvo, joelho_p); girar_pe_para(FR, up_f, toe_d)
        if (PH(FR + 'Foot') - alvo).length > 0.004: continue
        for _ in range(5):                                                     # peito do pé encosta na lixa (1 mm)
            g = folga_baixo(FR, N_)
            if g is None or abs(g - 0.001) < 0.0006: break
            rp = (W @ P[FR + 'Foot'].matrix).to_3x3().normalized()
            ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', PH(FR + 'Foot') + N_ * (g - 0.001), joelho_p); manter_pe(FR, rp)
        for _ in range(25):                                                    # côncavo: a borda da lixa desce — o pé se afasta até não cruzar
            if not cruza(FR): break
            rp = (W @ P[FR + 'Foot'].matrix).to_3x3().normalized()
            ik2(FR + 'UpLeg', FR + 'Leg', FR + 'Foot', PH(FR + 'Foot') - N_ * 0.001, joelho_p); manter_pe(FR, rp)
        g = folga_baixo(FR, N_)
        if g is None or g > 0.0025 or cruza(FR): continue
        if [x for x in bio.fora(bio.medir()) if FR in x[0]] or abs(inversao(FR)) > 28 or not (-19 <= torn_real(FR) <= 34): continue
        melhor = (s_, ang, a_lat, s_c, mix, rl, pt, round(g * 1000, 1)); break
    if melhor is None:
        for o in salvo: P[o].matrix = salvo[o]; upd()
    escolhas.append(melhor)
    quadros.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, SK.matrix_world.copy()))
for nm in ('mn_casper', 'mn_casper_skate'):
    if bpy.data.actions.get(nm): bpy.data.actions.remove(bpy.data.actions[nm])
a = bpy.data.actions.new('mn_casper'); a.use_fake_user = True; G.animation_data.action = a
b = bpy.data.actions.new('mn_casper_skate'); b.use_fake_user = True; SK.animation_data.action = b
for f, (pose, Msk) in enumerate(quadros):
    for n in OSSOS:
        P[n].location, P[n].rotation_quaternion = pose[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    SK.matrix_world = Msk; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
a['pe_por_baixo'] = [FR[0]]
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
sem = [f for f, e in enumerate(escolhas) if e is None]
print("CASPER v4:", N, "q | pé de trás", TR, "| pé da frente por baixo do nose em", N - len(sem), "q | SEM solução em", sem[:10], "| exemplo", escolhas[0], escolhas[N // 2])

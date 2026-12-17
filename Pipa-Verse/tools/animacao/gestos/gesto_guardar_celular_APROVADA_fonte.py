# Gesto GUARDAR O CELULAR (09/10/2026, Eduardo: "quando bati no cara que segura o celular… ele precisa guardar o celular e começar
# a luta"). Ação "gesto_guardar_celular" no esqueleto Genies, 42 q (1,4 s), uma vez.
# Começa EXATAMENTE no quadro 0 do gesto_celular_APROVADA (mesma pegada e mesmo celular, encaixe celular_encaixe_APROVADO.json):
#   q0–10  levanta a cabeça para quem bateu (frente), o tronco desencurva, o celular desce um pouco;
#   q10–22 leva o celular ao bolso da frente da calça (lado direito): celular em pé, tela virada para a coxa, palma para a coxa;
#   q22–29 enfia o celular no bolso (desce 10 cm; o bolso fica na superfície da malha da coxa, medida aqui);
#   q29–34 a mão solta e sai do bolso (dedos abrem);
#   q34–41 braço relaxa ao lado do corpo (como o esquerdo).
# Pés plantados (pernas por IK como no celular aprovado); calcula com a ação desligada e grava no fim.
import bpy, math, json
from mathutils import Vector, Quaternion, Matrix

N = 42
Q_ENTRA, Q_FUNDO, Q_SOLTA, Q_FORA = 22, 29, 34, 41
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones
cel = bpy.data.objects['Celular']
ENC = json.load(open(r'D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/celular_encaixe_APROVADO.json'))


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def upd(): bpy.context.view_layer.update()


def girar_em(pb, eixo, ang):
    m = pb.matrix.copy(); q = Quaternion(eixo.normalized(), ang)
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r; upd()


def girar_seg(pb, filho, novo):
    m = pb.matrix.copy(); atual = (P[filho].head - pb.head).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r; upd()


def ref():
    up = (P['Neck'].head - P['Hips'].head).normalized()
    right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
    fwd = up.cross(right).normalized()
    if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
    return up, right, fwd


def mao_ref(lado='Right', s=1.0):
    eixo = (P[lado + 'HandMiddle1'].head - P[lado + 'Hand'].head).normalized()
    larg = P[lado + 'HandIndex1'].head - P[lado + 'HandPinky1'].head
    palma = (-eixo.cross(larg) * s).normalized()
    larg = (larg - eixo * larg.dot(eixo) - palma * larg.dot(palma)).normalized()
    return eixo, palma, larg


def ik_braco(lado, alvo, polo):
    S = P[lado + 'Arm'].head.copy()
    l1 = (P[lado + 'ForeArm'].head - S).length; l2 = (P[lado + 'Hand'].head - P[lado + 'ForeArm'].head).length
    d = min((alvo - S).length, l1 + l2 - 1e-4); dv = (alvo - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = (polo - S); pp = (pp - dv * pp.dot(dv)).normalized(); E = S + dv * a + pp * h
    girar_seg(P[lado + 'Arm'], lado + 'ForeArm', E - S); girar_seg(P[lado + 'ForeArm'], lado + 'Hand', alvo - P[lado + 'ForeArm'].head)


def ler_pose(acao, f):
    arm.animation_data.action = bpy.data.actions[acao]; sc.frame_set(f); upd()
    p = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy() if pb.rotation_mode == 'QUATERNION' else pb.matrix_basis.to_quaternion()) for pb in P}
    arm.animation_data.action = None; upd()
    return p


def por_pose(p):
    for pb in P:
        pb.rotation_mode = 'QUATERNION'; pb.scale = (1, 1, 1)
        pb.location, pb.rotation_quaternion = p[pb.name]
    upd()


if arm.animation_data is None: arm.animation_data_create()
P0 = ler_pose('gesto_celular_APROVADA', 0)
por_pose(P0)
up, right, fwd = ref()
PE0 = {l: P[l + 'Foot'].matrix.copy() for l in ('Right', 'Left')}
M_cel_mao = Matrix.LocRotScale(Vector(ENC['pos']), Quaternion(ENC['rot_wxyz']), None)      # celular no espaço do osso RightHand
HY, HZ = 0.5 * ENC['comprimento_m_aqui'], 0.0045 * ENC['comprimento_m_aqui'] / 0.15
M_mao_A = P['RightHand'].matrix.copy()
# olhar do celular aprovado no espaço do osso da cabeça (para girar a partir do olhar real, não do celular que desce)
_olhos = (P['Head'].head + P['Head'].tail) / 2
OLHAR_LOCAL = P['Head'].matrix.to_3x3().inverted() @ ((M_mao_A @ M_cel_mao).translation - _olhos).normalized()
DEDOS_A = {pb.name: pb.rotation_quaternion.copy() for pb in P if pb.name.startswith('RightHand') and len(pb.name) > 9}

# ---------------------------------------------------------------- bolso: frente da coxa direita, na superfície da malha
dg = bpy.context.evaluated_depsgraph_get()
corpo = bpy.data.objects['Default'].evaluated_get(dg); me = corpo.to_mesh()
Minv = arm.matrix_world.inverted() @ corpo.matrix_world
quad = P['RightUpLeg'].head.copy()
h_bolso = quad - up * 0.045                                    # boca do bolso ~4,5 cm abaixo da articulação do quadril (escala 1,35 m)
melhor = None
for v in me.vertices:
    p = Minv @ v.co; d = p - h_bolso
    if abs(d.dot(up)) > 0.012: continue
    lat = d.dot(right)
    if lat < -0.02 or lat > 0.05: continue                    # frente da coxa, um pouco para fora do centro (onde fica o bolso)
    fr = d.dot(fwd)
    if melhor is None or fr > melhor[0]: melhor = (fr, p.copy())
corpo.to_mesh_clear()
BOLSO = melhor[1]
print(f"boca do bolso: {melhor[0]*100:.1f} cm à frente do osso da coxa, altura {(BOLSO - P['RightFoot'].head).dot(up)*100:.0f} cm do tornozelo")

# orientação da mão no bolso: palma para a coxa (um pouco para dentro), dedos apontando para dentro e um pouco para baixo
palma_B = (-fwd + right * 0.15).normalized()
eixo_B = (-right - up * 0.55); eixo_B = (eixo_B - palma_B * eixo_B.dot(palma_B)).normalized()
e0, p0_, _ = mao_ref()
R_A = M_mao_A.to_3x3().normalized()


def base(e, p):
    e = e.normalized(); p = (p - e * p.dot(e)).normalized(); return Matrix((e, p, e.cross(p))).transposed()


R_B = base(eixo_B, palma_B) @ base(e0, p0_).inverted() @ R_A     # mesma mão, girada para (eixo_B, palma_B)
comp_B = (R_B @ M_cel_mao.to_3x3()).col[1].normalized()
print(f"celular no bolso: comprido·cima {comp_B.dot(up):+.2f} (±1 = em pé)")


def pos_mao(Rm, ins):
    """posição do punho para o celular ficar encostado na coxa com 'ins' m dentro do bolso."""
    Rc = Rm @ M_cel_mao.to_3x3()
    comp = Rc.col[1].normalized(); s = 1.0 if comp.dot(up) < 0 else -1.0       # ponta de baixo do celular
    baixo = comp * s
    centro = BOLSO + fwd * (HZ + 0.004) - baixo * (HY - ins)
    return centro - Rm @ M_cel_mao.translation


# trajetória da mão (posição e rotação nos quadros-chave)
olhos0 = (P['Head'].head + P['Head'].tail) / 2
CH = []
CH.append((0, M_mao_A.translation.copy(), R_A))
CH.append((10, M_mao_A.translation - up * 0.05 + fwd * 0.01, R_A.to_quaternion().slerp(R_B.to_quaternion(), 0.35).to_matrix()))
CH.append((Q_ENTRA - 4, pos_mao(R_B, -0.03) + fwd * 0.03, R_B))
CH.append((Q_ENTRA, pos_mao(R_B, 0.015), R_B))
CH.append((Q_FUNDO, pos_mao(R_B, 0.10), R_B))
R_solta = (Quaternion(up, math.radians(0)) @ R_B.to_quaternion()).to_matrix()
CH.append((Q_SOLTA, pos_mao(R_B, 0.10) + fwd * 0.045 + up * 0.03, R_solta))


def chave(f):
    for (fa, pa, ra), (fb, pb_, rb) in zip(CH, CH[1:]):
        if fa <= f <= fb:
            u = ss((f - fa) / (fb - fa))
            return pa.lerp(pb_, u), ra.to_quaternion().slerp(rb.to_quaternion(), u).to_matrix()
    return None


quadros = []; med = {'desliza': 0.0, 'torn': [], 'punho': [], 'cel_fundo': 0.0}
TORN0 = {l: math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) for l in ('Right', 'Left')}
pose_braco_fim = None
for f in range(N):
    por_pose(P0)
    up, right, fwd = ref()
    olhar = ss(f / 10.0)                                  # 0 = tela, 1 = frente (quem bateu)
    relax = ss((f - Q_SOLTA) / (Q_FORA - Q_SOLTA))       # braço voltando ao lado do corpo
    # tronco desencurva (o celular aprovado curva Spine2 −4°) e vira um pouco para o bolso
    girar_em(P['Spine2'], right, math.radians(4.0) * olhar)
    bolso_u = ss((f - 8) / 14.0) * (1 - ss((f - Q_SOLTA) / 7.0))
    girar_em(P['Spine1'], up, math.radians(-5.0) * bolso_u)
    girar_em(P['Spine1'], right, math.radians(-3.0) * bolso_u)          # inclina um pouco para frente para alcançar o bolso
    up, right, fwd = ref()
    # mão direita
    if True:
        fc = min(f, Q_SOLTA)                              # depois de soltar, parte da mão fora do bolso
        pm, Rm = chave(fc)
        ik_braco('Right', pm, P['RightArm'].head + right * 0.30 - up * 0.30 - fwd * 0.20)
        fa = P['RightForeArm']; eixo_fa = (P['RightHand'].head - fa.head).normalized()
        Rfa = fa.matrix.to_3x3().normalized(); Rrel = (Rfa.inverted() @ Rm).to_quaternion()
        tw = 2 * math.atan2(Rrel.y, Rrel.w)
        if tw > math.pi: tw -= 2 * math.pi
        if tw < -math.pi: tw += 2 * math.pi
        for n, fr in (('RightForeArmTwist1Bind', 0.25), ('RightForeArmTwist2Bind', 0.5), ('RightForeArmTwist3Bind', 0.75)):
            if n in P: girar_em(P[n], eixo_fa, tw * fr)
        mm = Rm.to_4x4(); mm.translation = P['RightHand'].head.copy(); P['RightHand'].matrix = mm; upd()
        # dedos: pegada aprovada; soltando, abrem (voltam 70% para o repouso)
        abre = ss((fc - Q_FUNDO) / (Q_SOLTA - Q_FUNDO))
        for n, q in DEDOS_A.items(): P[n].rotation_quaternion = q.slerp(Quaternion(), 0.7 * abre)
        upd()
        if f <= Q_SOLTA: med['punho'].append(math.degrees(eixo_fa.angle((P['RightHandMiddle1'].head - P['RightHand'].head))))
    if f >= Q_SOLTA:
        # relaxa: mistura da mão fora do bolso para o braço solto ao lado (espelho do esquerdo do celular aprovado)
        antes = {n: P[n].matrix.copy() for n in ('RightArm', 'RightForeArm')}
        girar_seg(P['RightArm'], 'RightForeArm', -up + right * 0.14 + fwd * 0.05)
        girar_seg(P['RightForeArm'], 'RightHand', -up + right * 0.08 + fwd * 0.20)
        depois = {n: P[n].matrix.copy() for n in antes}
        for n in ('RightArm', 'RightForeArm'):
            a_, b_ = antes[n], depois[n]
            q = a_.to_quaternion().slerp(b_.to_quaternion(), relax).to_matrix().to_4x4(); q.translation = P[n].matrix.translation
            P[n].matrix = q; upd()
        for n in ('RightHand', 'RightForeArmTwist1Bind', 'RightForeArmTwist2Bind', 'RightForeArmTwist3Bind'):
            if n in P: P[n].rotation_quaternion = P[n].rotation_quaternion.slerp(Quaternion(), relax)
        upd()
    # cabeça: da tela para a frente (pescoço 40 %, cabeça 60 %)
    olhar_atual = (P['Head'].matrix.to_3x3() @ OLHAR_LOCAL).normalized()
    alvo = olhar_atual.slerp((fwd - up * 0.03).normalized(), olhar)
    atual = (P['Head'].matrix.to_3x3() @ Vector((0, 0, 1))).normalized()
    # a cabeça do celular aprovado já olha a tela: gira do olhar atual para o alvo
    olhar_atual = (P['Head'].matrix.to_3x3() @ OLHAR_LOCAL).normalized()
    q = olhar_atual.rotation_difference(alvo)
    girar_em(P['Neck'], q.axis, q.angle * 0.4); girar_em(P['Head'], q.axis, q.angle * 0.6)
    # pernas: pés plantados como no celular aprovado (só conferir)
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
    if f == Q_FUNDO:
        Rc = (P['RightHand'].matrix @ M_cel_mao)
        med['cel_fundo'] = (Rc.translation - BOLSO).dot(up)
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_guardar_celular')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_guardar_celular'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
# celular: segue a mão quadro a quadro até o fundo do bolso; depois some (fica no bolso)
for nome in ('celular_objeto_APROVADA', 'gesto_celular_APROVADA'): bpy.data.actions[nome].use_fake_user = True
ca = bpy.data.actions.get('guardar_celular_objeto')
if ca: bpy.data.actions.remove(ca)
cel.animation_data_create(); cel.animation_data.action = None
cel.parent = None; cel.rotation_mode = 'QUATERNION'
esc = cel.scale[0] if cel.scale[0] > 1e-4 else 0.075 * ENC['altura_esqueleto_m'] / 1.70
ca = bpy.data.actions.new('guardar_celular_objeto'); ca.use_fake_user = True; cel.animation_data.action = ca
for fq in range(N):
    sc.frame_set(fq); upd()
    cel.matrix_world = arm.matrix_world @ P['RightHand'].matrix @ M_cel_mao @ Matrix.Scale(esc if fq <= Q_FUNDO else 1e-4, 4)
    cel.keyframe_insert('location', frame=fq); cel.keyframe_insert('rotation_quaternion', frame=fq); cel.keyframe_insert('scale', frame=fq)
for o in cel.children: o.hide_set(False); o.hide_viewport = False
sc.frame_start, sc.frame_end = 0, N - 1; sc.frame_set(0); upd()
print(f"punho (antebraço×mão): {min(med['punho']):.0f}–{max(med['punho']):.0f}° | pés deslizam {med['desliza']*1000:.1f} mm | tornozelo {min(med['torn']):+.1f}…{max(med['torn']):+.1f}°")
print(f"centro do celular no fundo: {med['cel_fundo']*100:+.1f} cm em relação à boca do bolso")
print("ação gesto_guardar_celular:", N, "q")

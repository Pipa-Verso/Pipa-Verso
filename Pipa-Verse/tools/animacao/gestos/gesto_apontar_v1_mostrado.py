# Gesto APONTAR (09/10/2026). Ação "gesto_apontar" no esqueleto Genies, 120 q (4 s) em LOOP.
# Roteiro: parado (q0–14) → ergue o braço apontando (q14–34) → olha para o alvo e marca 2 batidas (q34–54) → vira a cabeça para quem
# ouve, ainda apontando ("é ali, ó") (q54–84) → baixa o braço (q84–104) → parado (q104–119).
# Mão: indicador estendido (leve curva natural), médio/anelar/mínimo fecham até a PELE encostar na palma, polegar quase reto deitado
# sobre o médio (base só aponta, sem torcer; juntas ≤30°/45° no eixo X do próprio osso — lição da lata, 09/10).
# Braço quase esticado (cotovelo ~20°), punho alinhado com o antebraço, palma virada para baixo e um pouco para dentro.
# Corpo vivo (troca de peso com pés plantados, respiração, tronco gira um pouco para o alvo). Calcula com a ação desligada.
import bpy, math
from mathutils import Vector, Quaternion, Matrix, kdtree

N = 120
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones; corpo = bpy.data.objects['Default']


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def sino(f, c, meia):
    d = (f - c) / meia
    return 0.5 * (1 + math.cos(math.pi * d)) if abs(d) < 1 else 0.0


def girar_seg(pb, filho, novo):
    m = pb.matrix.copy(); atual = (P[filho].head - pb.head).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def girar_em(pb, eixo, ang):
    m = pb.matrix.copy(); q = Quaternion(eixo.normalized(), ang)
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def ref():
    up = (P['Neck'].head - P['Hips'].head).normalized()
    right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
    fwd = up.cross(right).normalized()
    if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
    return up, right, fwd


def zerar():
    for pb in P:
        pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()


def ponta(d, lado='Right'):
    pb = P[f'{lado}Hand{d}3']; L = 0.8 * (pb.head - P[f'{lado}Hand{d}2'].head).length
    return pb.head + pb.matrix.to_3x3().col[1].normalized() * L


def mao_ref():
    eixo = (P['RightHandMiddle1'].head - P['RightHand'].head).normalized()
    larg = P['RightHandIndex1'].head - P['RightHandPinky1'].head
    palma = (-eixo.cross(larg)).normalized()
    return eixo, palma


if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
for nome in ('Celular', 'Lata'):
    if nome in bpy.data.objects:
        for o in [bpy.data.objects[nome]] + list(bpy.data.objects[nome].children_recursive): o.hide_set(True); o.hide_render = True
zerar()
up0, right0, fwd0 = ref()
PE0 = {l: P[l + 'Foot'].matrix.copy() for l in ('Right', 'Left')}
PERNA = {l: ((P[l + 'Leg'].head - P[l + 'UpLeg'].head).length, (P[l + 'Foot'].head - P[l + 'Leg'].head).length) for l in ('Right', 'Left')}
TORN0 = {l: math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) for l in ('Right', 'Left')}

# ---------------------------------------------------------------- mão (no repouso): pele por grupo *Bind
idx_g = {vg.index: vg.name for vg in corpo.vertex_groups}
SEG = {}
for v in corpo.data.vertices:
    for e in v.groups:
        n = idx_g.get(e.group, '')
        if e.weight > 0.4 and n.startswith('RightHand') and n.endswith('Bind'): SEG.setdefault(n, []).append(v.index)
TODOS = sorted({i for l in SEG.values() for i in l})


def pele():
    bpy.context.view_layer.update()
    dg_ = bpy.context.evaluated_depsgraph_get(); ev_ = corpo.evaluated_get(dg_); me_ = ev_.to_mesh()
    Mc_ = arm.matrix_world.inverted() @ corpo.matrix_world
    out = {i: Mc_ @ me_.vertices[i].co for i in TODOS}
    ev_.to_mesh_clear(); return out


def kd_de(pts, nomes):
    ids = [i for n in nomes for i in SEG.get(n, [])]
    kd = kdtree.KDTree(len(ids))
    for k, i in enumerate(ids): kd.insert(pts[i], k)
    kd.balance(); return kd


def dist_seg(pts, nome, kd):
    return min((kd.find(pts[i])[2] for i in SEG.get(nome, [])), default=9.0)


eixo, palma = mao_ref()
DOBR = {d: (P[f'RightHand{d}2'].head - P[f'RightHand{d}1'].head).normalized().cross(palma).normalized() for d in ('Index', 'Middle', 'Ring', 'Pinky')}


def por_dedo(d, a1, a2, a3):
    for k in (1, 2, 3):
        pb = P[f'RightHand{d}{k}']; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    for k, a in zip((1, 2, 3), (a1, a2, a3)):
        if abs(a) > 1e-6: girar_em(P[f'RightHand{d}{k}'], DOBR[d], math.radians(a))


# relaxado (mão solta ao lado do corpo): leve curva
RELAX = {'Index': (8, 12, 6), 'Middle': (10, 15, 8), 'Ring': (12, 18, 9), 'Pinky': (14, 20, 10)}
for d, a in RELAX.items(): por_dedo(d, *a)
Q_RELAX = {pb.name: pb.rotation_quaternion.copy() for pb in P if pb.name.startswith('RightHand') and len(pb.name) > 9 and pb.name[9] in 'IMRPT' and not pb.name.endswith('Bind')}
# apontando: indicador quase reto; médio/anelar/mínimo fecham até a pele encostar na palma (1º toque)
por_dedo('Index', 4, 7, 4)
ANG = {}
for d in ('Middle', 'Ring', 'Pinky'):
    t = 0.0
    while t < 1.0:
        tn = t + 0.02; por_dedo(d, 88 * tn, 100 * tn, 70 * tn)
        pts = pele(); kd = kd_de(pts, ['RightHandBind'])
        if min(dist_seg(pts, f'RightHand{d}{k}Bind', kd) for k in (2, 3)) <= 0.0015: t = tn; break
        t = tn
    ANG[d] = t; por_dedo(d, 88 * t, 100 * t, 70 * t)
# polegar: deita sobre a falange do meio do médio — base só aponta (sem torcer), juntas pouco dobradas até a pele encostar
pts = pele()
alvo_p = (P['RightHandMiddle2'].head + P['RightHandMiddle3'].head) / 2 + eixo * 0.006
for k in (1, 2, 3):
    pb = P[f'RightHandThumb{k}']; pb.rotation_quaternion = (1, 0, 0, 0)
bpy.context.view_layer.update()
t2 = P['RightHandThumb2'].head.copy(); q = (ponta('Thumb') - t2).normalized().rotation_difference((alvo_p - t2).normalized())
girar_em(P['RightHandThumb1'], q.axis, q.angle)
melhor = None
for sinal in (1.0, -1.0):
    a2 = a3 = 0.0
    while a2 <= 30 and a3 <= 45:
        for k, ang in ((2, a2), (3, a3)): P[f'RightHandThumb{k}'].rotation_quaternion = (1, 0, 0, 0)
        bpy.context.view_layer.update()
        if a2: girar_em(P['RightHandThumb2'], P['RightHandThumb2'].matrix.to_3x3().normalized().col[0], math.radians(a2 * sinal))
        if a3: girar_em(P['RightHandThumb3'], P['RightHandThumb3'].matrix.to_3x3().normalized().col[0], math.radians(a3 * sinal))
        pts = pele(); kd = kd_de(pts, ['RightHandMiddle2Bind', 'RightHandMiddle3Bind', 'RightHandIndex1Bind'])
        dmin = dist_seg(pts, 'RightHandThumb3Bind', kd)
        if dmin <= 0.0015: break
        a2 += 1.5; a3 += 2.25
    if melhor is None or dmin < melhor[0]: melhor = (dmin, sinal, a2, a3, {k: P[f'RightHandThumb{k}'].rotation_quaternion.copy() for k in (1, 2, 3)})
for k in (1, 2, 3): P[f'RightHandThumb{k}'].rotation_quaternion = melhor[4][k]
bpy.context.view_layer.update()
Q_APONTA = {pb.name: pb.rotation_quaternion.copy() for pb in P if pb.name in Q_RELAX}
print(f"mão: fechamento médio/anelar/mínimo {ANG} | polegar dobra {melhor[2]:.0f}°/{melhor[3]:.0f}°, polpa a {melhor[0]*1000:.1f} mm do médio | base girou {math.degrees(q.angle):.0f}°")
# referenciais da mão no osso (para orientar a mão pelo antebraço)
M_mao0 = P['RightHand'].matrix.copy()
E0, N0 = mao_ref()
F0 = Matrix((E0, N0, E0.cross(N0))).transposed()
DEDO_IDX_L = M_mao0.to_3x3().inverted() @ (P['RightHandIndex3'].head - P['RightHandIndex1'].head).normalized()

# ---------------------------------------------------------------- roteiro
def braco(f):
    if f < 14: return 0.0
    if f < 34: return ss((f - 14) / 20.0)
    if f < 84: return 1.0
    if f < 104: return 1.0 - ss((f - 84) / 20.0)
    return 0.0


def olhar(f):
    """0 = frente, 1 = alvo, 2 = quem ouve"""
    if f < 22: return 0.0, 0.0
    if f < 54: return ss((f - 22) / 12.0), 0.0
    if f < 84: u = ss((f - 54) / 12.0); return 1.0 - u, u
    u = ss((f - 84) / 18.0); return 0.0, 1.0 - u


def batida(f): return 0.8 * sino(f, 40, 4.0) + 0.6 * sino(f, 48, 4.0) + 0.5 * sino(f, 70, 4.0)


def peso_lado(f):
    x = math.sin(2 * math.pi * f / N + 0.3); return math.tanh(2.4 * x) / math.tanh(2.4)


def ik_perna(l, fwd):
    S = P[l + 'UpLeg'].head.copy(); T = PE0[l].translation.copy(); l1, l2 = PERNA[l]
    d = min((T - S).length, l1 + l2 - 1e-4); dv = (T - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = fwd - dv * fwd.dot(dv); pp.normalize(); E = S + dv * a + pp * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', E - S); girar_seg(P[l + 'Leg'], l + 'Foot', T - P[l + 'Leg'].head)
    m = PE0[l].copy(); m.translation = P[l + 'Foot'].head.copy(); P[l + 'Foot'].matrix = m
    bpy.context.view_layer.update()


L1 = (P['RightForeArm'].head - P['RightArm'].head).length; L2 = (P['RightHand'].head - P['RightForeArm'].head).length
ALVO = P['RightArm'].head + fwd0 * 6.0 + right0 * 2.6 + up0 * 0.25        # um lugar a ~6 m, à frente e à direita

med = {'desliza': 0.0, 'torn': [], 'joelho': [], 'cot': [], 'punho': [], 'mira': []}
quadros = []
for f in range(N):
    zerar()
    up, right, fwd = ref(); ap = peso_lado(f); w = braco(f); oa, oo = olhar(f); bt = batida(f)
    mh = P['Hips'].matrix.copy(); mh.translation = mh.translation + right * (0.022 * ap) - up * (0.003 + 0.004 * abs(ap))
    P['Hips'].matrix = mh; bpy.context.view_layer.update()
    girar_em(P['Hips'], fwd, math.radians(-2.4) * ap)
    girar_em(P['Hips'], up, math.radians(-3.0) * w)
    for l in ('Right', 'Left'): ik_perna(l, fwd)
    girar_em(P['Spine'], fwd, math.radians(1.4) * ap)
    girar_em(P['Spine1'], fwd, math.radians(1.1) * ap)
    girar_em(P['Spine1'], up, math.radians(-6.0) * w)                                # tronco vira um pouco para o alvo
    girar_em(P['Spine2'], right, math.radians(1.0) * math.sin(2 * math.pi * f / 90.0))
    up, right, fwd = ref()
    # braço: repouso (caído) → apontando (quase esticado na direção do alvo); batidas = pequeno impulso para baixo e volta
    S = P['RightArm'].head.copy()
    dp = (ALVO - S).normalized()
    dp = Quaternion(dp.cross(up).normalized(), math.radians(4.0) * bt) @ dp
    Wp = S + dp * (L1 + L2) * 0.955
    d = (Wp - S).length; dv = (Wp - S) / d; aa = (L1 * L1 - L2 * L2 + d * d) / (2 * d); hh = math.sqrt(max(0.0, L1 * L1 - aa * aa))
    polo = -up * 0.8 + right * 0.6; pp = (polo - dv * polo.dot(dv)).normalized(); E = S + dv * aa + pp * hh
    b_braco = (-up + right * 0.16 + fwd * 0.04).normalized(); b_ante = (-up + right * 0.10 + fwd * 0.24).normalized()
    girar_seg(P['RightArm'], 'RightForeArm', b_braco.slerp((E - S).normalized(), w) if w < 0.999 else (E - S))
    girar_seg(P['RightForeArm'], 'RightHand', b_ante.slerp((Wp - E).normalized(), w) if w < 0.999 else (Wp - E))
    # mão: eixo = antebraço (punho reto); palma: para dentro (repouso) → para baixo e um pouco para dentro (apontando)
    fa = P['RightForeArm']; a_ = (P['RightHand'].head - fa.head).normalized()
    n_ = (-right).slerp((-up * 0.85 - right * 0.5).normalized(), w); n_ = (n_ - a_ * n_.dot(a_)).normalized()
    Fd = Matrix((a_, n_, a_.cross(n_))).transposed()
    Rm = Fd @ F0.inverted() @ M_mao0.to_3x3()
    Rrel = (fa.matrix.to_3x3().normalized().inverted() @ Rm).to_quaternion()
    tw = 2 * math.atan2(Rrel.y, Rrel.w); tw = (tw + math.pi) % (2 * math.pi) - math.pi
    for n, fr in (('RightForeArmTwist1Bind', 0.25), ('RightForeArmTwist2Bind', 0.5), ('RightForeArmTwist3Bind', 0.75)):
        if n in P: girar_em(P[n], a_, tw * fr)
    mm = Rm.to_4x4(); mm.translation = P['RightHand'].head.copy(); P['RightHand'].matrix = mm
    bpy.context.view_layer.update()
    wd = ss(min(1.0, w * 1.4))                                                       # a mão forma o "apontar" enquanto sobe
    for n in Q_RELAX: P[n].rotation_quaternion = Q_RELAX[n].slerp(Q_APONTA[n], wd)
    bpy.context.view_layer.update()
    # cabeça: alvo / quem ouve (à frente e um pouco à esquerda) — pescoço 40%, cabeça 60%
    olhos = (P['Head'].head + P['Head'].tail) / 2
    d_alvo = (ALVO - olhos).normalized(); d_ouve = (fwd - right * 0.35 + up * 0.02).normalized()
    alvo_o = fwd.slerp(d_alvo, oa) if oa > 0 else fwd
    if oo > 0: alvo_o = alvo_o.slerp(d_ouve, oo)
    q = fwd.rotation_difference(alvo_o)
    if q.angle > 1e-4:
        girar_em(P['Neck'], q.axis, q.angle * 0.4); girar_em(P['Head'], q.axis, q.angle * 0.6)
    girar_em(P['Head'], right, math.radians(3) * bt)                                 # acompanha a batida
    # braço esquerdo solto
    girar_seg(P['LeftArm'], 'LeftForeArm', -up + right * (-0.14) + fwd * 0.04)
    girar_seg(P['LeftForeArm'], 'LeftHand', -up + right * (-0.08) + fwd * (0.18 + 0.03 * ap))
    bpy.context.view_layer.update()
    # medidas
    if w > 0.99:
        med['cot'].append(math.degrees((P['RightForeArm'].head - P['RightArm'].head).angle(P['RightHand'].head - P['RightForeArm'].head)))
        med['punho'].append(math.degrees(a_.angle(P['RightHandMiddle1'].head - P['RightHand'].head)))
        ind = (P['RightHandIndex3'].head - P['RightHandIndex1'].head).normalized()
        med['mira'].append(math.degrees(ind.angle(ALVO - P['RightHandIndex3'].head)))
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
        med['joelho'].append(math.degrees((P[l + 'Leg'].head - P[l + 'UpLeg'].head).angle(P[l + 'Foot'].head - P[l + 'Leg'].head)))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_apontar')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_apontar'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros + [quadros[0]]):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, N - 1; sc.frame_set(0)
print(f"apontando: cotovelo dobra {min(med['cot']):.0f}–{max(med['cot']):.0f}° | punho {min(med['punho']):.0f}–{max(med['punho']):.0f}° | indicador mira o alvo com erro {min(med['mira']):.0f}–{max(med['mira']):.0f}°")
print(f"pés: deslizamento {med['desliza']*1000:.1f} mm | tornozelo {min(med['torn']):+.1f}…{max(med['torn']):+.1f}° | joelho {min(med['joelho']):.0f}–{max(med['joelho']):.0f}°")
print("ação gesto_apontar:", N, "q")

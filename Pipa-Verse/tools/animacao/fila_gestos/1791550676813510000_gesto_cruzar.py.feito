# Gesto BRAÇOS CRUZADOS (09/10/2026). Ação "gesto_cruzar" no esqueleto Genies, 180 q (6 s) em LOOP.
# Pose: antebraço esquerdo por baixo, encostado no corpo; antebraço direito por cima, apoiado no esquerdo; mão direita segura o braço
# esquerdo por fora (dedos fecham até a pele encostar); mão esquerda enfiada debaixo do braço direito.
# A pose sai de uma busca (descida por coordenadas) que mede a PELE com sinal (normal do vértice mais perto): nada atravessa e as
# partes que devem se tocar se tocam. Dedos: dobradiça por dedo, eixo levado junto com a mão posada; polegar quase reto (lição 09/10).
# Animação: corpo vivo (respiração, troca de peso com pés plantados), cabeça olha em volta, o indicador direito dá 2 batidinhas no
# braço; os braços seguem o tronco (rotações locais da pose encontrada).
import bpy, math
from mathutils import Vector, Quaternion, Matrix, kdtree

N = 180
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


def mao_ref(lado):
    s = 1.0 if lado == 'Right' else -1.0
    eixo = (P[lado + 'HandMiddle1'].head - P[lado + 'Hand'].head).normalized()
    larg = P[lado + 'HandIndex1'].head - P[lado + 'HandPinky1'].head
    palma = (-eixo.cross(larg) * s).normalized()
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

# ---------------------------------------------------------------- conjuntos de pele
idx_g = {vg.index: vg.name for vg in corpo.vertex_groups}
GRP = {}
for v in corpo.data.vertices:
    if not v.groups: continue
    g = max(v.groups, key=lambda e: e.weight); GRP.setdefault(idx_g[g.group], []).append(v.index)


def junta(*pref):
    return sorted({i for n, l in GRP.items() for i in l if any(n.startswith(p) for p in pref)})


TRONCO = junta('SpineBind', 'Spine1Bind', 'Spine2Bind', 'HipsBind')
OMBRO = {l: junta(l + 'ShoulderBind') for l in ('Left', 'Right')}
BRACO = {l: junta(l + 'ArmTwist') for l in ('Left', 'Right')}
ANTE = {l: junta(l + 'ForeArmTwist') for l in ('Left', 'Right')}
MAO = {l: junta(l + 'Hand') for l in ('Left', 'Right')}
DEDO = {(l, d, k): GRP.get(f'{l}Hand{d}{k}Bind', []) for l in ('Left', 'Right') for d in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky') for k in (1, 2, 3)}
TODOS = sorted(set(TRONCO) | set(OMBRO['Left']) | set(OMBRO['Right']) | set(BRACO['Left']) | set(BRACO['Right']) | set(ANTE['Left']) | set(ANTE['Right']) | set(MAO['Left']) | set(MAO['Right']))


def pele():
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); ev = corpo.evaluated_get(dg); me = ev.to_mesh()
    Mc = arm.matrix_world.inverted() @ corpo.matrix_world; R3 = Mc.to_3x3().normalized()
    co = {i: Mc @ me.vertices[i].co for i in TODOS}; nr = {i: (R3 @ me.vertices[i].normal).normalized() for i in TODOS}
    ev.to_mesh_clear(); return co, nr


def kd_de(co, ids):
    kd = kdtree.KDTree(len(ids))
    for k, i in enumerate(ids): kd.insert(co[i], i)
    kd.balance(); return kd


def sd(co, nr, A, kdB):
    """menor distância com sinal dos pontos A até a superfície B (negativo = dentro)."""
    m = 9.0
    for i in A:
        c, j, d = kdB.find(co[i])
        if d > 0.05: continue
        s_ = (co[i] - c).dot(nr[j])
        if s_ < m: m = s_
    return m


# ---------------------------------------------------------------- pose dos braços (busca)
M_MAO0 = {l: P[l + 'Hand'].matrix.copy() for l in ('Left', 'Right')}
F0 = {}
for l in ('Left', 'Right'):
    e_, n_ = mao_ref(l); F0[l] = Matrix((e_, n_, e_.cross(n_))).transposed()
L1 = (P['RightForeArm'].head - P['RightArm'].head).length; L2 = (P['RightHand'].head - P['RightForeArm'].head).length


def ik2(l, Wp, polo):
    S = P[l + 'Arm'].head.copy()
    d = min((Wp - S).length, L1 + L2 - 1e-4); dv = (Wp - S).normalized()
    aa = (L1 * L1 - L2 * L2 + d * d) / (2 * d); hh = math.sqrt(max(0.0, L1 * L1 - aa * aa))
    pp = (polo - S); pp = (pp - dv * pp.dot(dv)).normalized(); E = S + dv * aa + pp * hh
    girar_seg(P[l + 'Arm'], l + 'ForeArm', E - S); girar_seg(P[l + 'ForeArm'], l + 'Hand', Wp - P[l + 'ForeArm'].head)


def ponto_braco(l, u, saida):
    """ponto na frente/fora do braço l, a fração u do ombro ao cotovelo, afastado do eixo por 'saida'."""
    up, right, fwd = ref(); s = 1.0 if l == 'Right' else -1.0
    a0 = P[l + 'Arm'].head; a1 = P[l + 'ForeArm'].head; ax = (a1 - a0).normalized()
    fora = (fwd * 0.8 + right * s * 0.6); fora = (fora - ax * fora.dot(ax)).normalized()
    return a0.lerp(a1, u) + fora * saida


def mao_para(l, alvo, rol):
    """mão continua o antebraço curvando para o alvo (punho ≤ 35°), palma virada para o corpo/braço (+ rol)."""
    up, right, fwd = ref(); s = 1.0 if l == 'Right' else -1.0
    fa = P[l + 'ForeArm']; a_fa = (P[l + 'Hand'].head - fa.head).normalized()
    a_ = (alvo - P[l + 'Hand'].head).normalized()
    if a_fa.angle(a_) > math.radians(35): a_ = a_fa.slerp(a_, math.radians(35) / a_fa.angle(a_))
    n_ = (-fwd - a_ * (-fwd).dot(a_)).normalized(); n_ = Quaternion(a_, math.radians(rol) * s) @ n_
    Rm = Matrix((a_, n_, a_.cross(n_))).transposed() @ F0[l].inverted() @ M_MAO0[l].to_3x3()
    Rrel = (fa.matrix.to_3x3().normalized().inverted() @ Rm).to_quaternion()
    tw = 2 * math.atan2(Rrel.y, Rrel.w); tw = (tw + math.pi) % (2 * math.pi) - math.pi
    for n, fr in ((l + 'ForeArmTwist1Bind', 0.25), (l + 'ForeArmTwist2Bind', 0.5), (l + 'ForeArmTwist3Bind', 0.75)):
        if n in P: girar_em(P[n], a_fa, tw * fr)
    mm = Rm.to_4x4(); mm.translation = P[l + 'Hand'].head.copy(); P[l + 'Hand'].matrix = mm
    bpy.context.view_layer.update()


C1 = None


def mao_natural(l, tras, desce=8.0):
    """mão continua o antebraço, dobra para TRÁS em volta do corpo (tras °) e um pouco para baixo; palma virada para o corpo."""
    up, right, fwd = ref(); s = 1.0 if l == 'Right' else -1.0
    fa = P[l + 'ForeArm']; a_fa = (P[l + 'Hand'].head - fa.head).normalized()
    a_ = Quaternion(up, math.radians(tras) * s) @ a_fa
    lat = a_.cross(up).normalized(); a_ = Quaternion(lat, math.radians(desce) * s) @ a_
    n_ = (-fwd - a_ * (-fwd).dot(a_)).normalized()
    Rm = Matrix((a_, n_, a_.cross(n_))).transposed() @ F0[l].inverted() @ M_MAO0[l].to_3x3()
    Rrel = (fa.matrix.to_3x3().normalized().inverted() @ Rm).to_quaternion()
    tw = 2 * math.atan2(Rrel.y, Rrel.w); tw = (tw + math.pi) % (2 * math.pi) - math.pi
    for n, fr in ((l + 'ForeArmTwist1Bind', 0.25), (l + 'ForeArmTwist2Bind', 0.5), (l + 'ForeArmTwist3Bind', 0.75)):
        if n in P: girar_em(P[n], a_fa, tw * fr)
    mm = Rm.to_4x4(); mm.translation = P[l + 'Hand'].head.copy(); P[l + 'Hand'].matrix = mm
    bpy.context.view_layer.update()


def posar(prm):
    """prm[l] = cotovelo (lado, frente, altura) + punho (lado, frente, altura) em relação ao Spine1 (m) + rol da palma (°).
    O braço aponta para o cotovelo e o antebraço para o punho (comprimentos reais dos ossos)."""
    zerar()
    up, right, fwd = ref(); c = P['Spine1'].head.copy()
    def pt(v): return c + right * v[0] + fwd * v[1] + up * v[2]
    for l in ('Left', 'Right'):
        girar_seg(P[l + 'Arm'], l + 'ForeArm', pt(prm[l][0:3]) - P[l + 'Arm'].head)
        girar_seg(P[l + 'ForeArm'], l + 'Hand', pt(prm[l][3:6]) - P[l + 'ForeArm'].head)
    # mão esquerda: enfiada entre o braço direito e o corpo; mão direita: na frente/fora do braço esquerdo
    mao_natural('Left', prm['Left'][6]); mao_natural('Right', prm['Right'][6])


def custo(prm, detalhe=False):
    posar(prm); co, nr = pele()
    kT = kd_de(co, TRONCO + OMBRO['Left'] + OMBRO['Right'])
    kAL = kd_de(co, ANTE['Left'] + BRACO['Left']); kAR = kd_de(co, ANTE['Right'] + BRACO['Right'])
    t_L = sd(co, nr, ANTE['Left'] + MAO['Left'], kT); t_R = sd(co, nr, ANTE['Right'] + MAO['Right'], kT)
    # braço x tronco sem a axila (até 6 cm abaixo do ombro o Genies já encosta no repouso)
    def sem_axila(l): return [i for i in BRACO[l] if (P[l + 'Arm'].head - co[i]).length > 0.08]
    b_L = sd(co, nr, sem_axila('Left'), kd_de(co, TRONCO)); b_R = sd(co, nr, sem_axila('Right'), kd_de(co, TRONCO))
    rl = sd(co, nr, ANTE['Right'] + MAO['Right'], kAL); lr = sd(co, nr, ANTE['Left'] + MAO['Left'], kAR)
    mR = sd(co, nr, MAO['Right'], kd_de(co, BRACO['Left'] + TRONCO + OMBRO['Left'])); mL = sd(co, nr, MAO['Left'], kd_de(co, BRACO['Right'] + TRONCO))
    pen = sum(max(0.0, -x) for x in (t_L, t_R, b_L, b_R, rl, lr, mR, mL) if x < 5)
    # CRUZADO é obrigatório: punhos perto da pose cruzada (folga 2,5 cm), direito acima e à frente do esquerdo, cada punho do outro lado
    desvio = sum(max(0.0, (Vector(prm[l][0:3]) - Vector(ANC0[l][0:3])).length - 0.03) + max(0.0, (Vector(prm[l][3:6]) - Vector(ANC0[l][3:6])).length - 0.03) for l in prm)
    ordem = max(0.0, 0.035 - (prm['Right'][5] - prm['Left'][5])) + max(0.0, 0.025 - (prm['Right'][4] - prm['Left'][4]))
    lados = max(0.0, prm['Right'][3] + 0.02) + max(0.0, 0.015 - prm['Left'][3])
    folga = sum(max(0.0, 0.010 - x) for x in (t_L, t_R, rl, lr, b_L, b_R) if x < 5)        # sobra p/ respiração/troca de peso
    folga += max(0.0, 0.012 - mL) if mL < 5 else 0.0                                   # mão esquerda perto da barriga: mais espaço (troca de peso)
    c = (desvio + ordem + lados) * 4000 + pen * 3000 + folga * 1500 + abs(min(t_L, 0.03) - 0.009) * 300 + abs(min(rl, 0.05) - 0.006) * 300 + abs(min(mR, 0.05) - 0.004) * 400 + abs(min(mL, 0.05) - 0.006) * 150
    if detalhe:
        print('custo partes: desvio', round(desvio, 4), 'ordem', round(ordem, 4), 'lados', round(lados, 4), 'pen', round(pen, 4))
        return c, {'antebraço esq–tronco': t_L, 'antebraço dir–tronco': t_R, 'braço esq–tronco': b_L, 'braço dir–tronco': b_R,
                   'dir sobre esq': rl, 'esq sob dir': lr, 'mão dir–braço esq': mR, 'mão esq–braço dir/tronco': mL}
    return c


L1 = (P['RightForeArm'].head - P['RightArm'].head).length; L2 = (P['RightHand'].head - P['RightForeArm'].head).length
ANC0 = {'Left': [-0.19, 0.095, -0.005, 0.04, 0.155, -0.035, 45.0], 'Right': [0.195, 0.102, 0.045, -0.07, 0.195, 0.058, 30.0]}
prm = {l: list(v) for l, v in ANC0.items()}
melhor = custo(prm)
for passo in (0.02, 0.01, 0.005, 0.0025):
    for it in range(8):
        mudou = False
        for l in ('Left', 'Right'):
            for k in range(7):
                for sinal in (1, -1):
                    novo = {a_: list(b_) for a_, b_ in prm.items()}; novo[l][k] += sinal * (passo if k < 6 else passo * 600)
                    c_ = custo(novo)
                    if c_ < melhor - 1e-6: melhor, prm, mudou = c_, novo, True
        if not mudou: break
c_, det = custo(prm, True)
print("cotovelo/punho (lado, frente, altura cm) e rol:", {l: [round(x * 100, 1) for x in prm[l][:6]] + [round(prm[l][6])] for l in prm}, "custo", round(c_, 2))
print("pele (mm, negativo = atravessa):", {k: (round(v * 1000, 1) if v < 5 else 'longe') for k, v in det.items()})

# ---------------------------------------------------------------- dedos (na pose)
posar(prm)


def dobradica(l, d):
    e_, p_ = mao_ref(l)
    return (P[f'{l}Hand{d}2'].head - P[f'{l}Hand{d}1'].head).normalized().cross(p_).normalized()


def por_dedo(l, d, a1, a2, a3, ax):
    for k in (1, 2, 3):
        pb = P[f'{l}Hand{d}{k}']; pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    for k, a in zip((1, 2, 3), (a1, a2, a3)):
        if abs(a) > 1e-6: girar_em(P[f'{l}Hand{d}{k}'], ax, math.radians(a))


def fechar(l, d, alvo_ids, lim=(80.0, 95.0, 70.0), toque=0.001):
    ax = dobradica(l, d); a = [0.0, 0.0, 0.0]
    for etapa in (0, 1, 2):
        juntas = (0, 1, 2) if etapa == 0 else ((1, 2) if etapa == 1 else (2,))
        while True:
            prox = list(a)
            for j in juntas: prox[j] = min(lim[j], a[j] + 3.0 * (0.66 if (j == 2 and etapa < 2) else 1.0))
            if prox == a: break
            por_dedo(l, d, *prox, ax); co, nr = pele(); kB = kd_de(co, alvo_ids)
            m = [sd(co, nr, DEDO[(l, d, k)], kB) for k in (1, 2, 3)]
            if min(m[j] for j in range(etapa, 3)) <= toque:
                if min(m) < -0.0015: por_dedo(l, d, *a, ax)
                else: a = prox
                break
            a = prox
    por_dedo(l, d, *a, ax)
    return a


ANG = {}
for d in ('Index', 'Middle', 'Ring', 'Pinky'): ANG[('Right', d)] = fechar('Right', d, BRACO['Left'] + ANTE['Left'] + TRONCO + OMBRO['Left'], lim=(22.0, 28.0, 16.0))
for d in ('Index', 'Middle', 'Ring', 'Pinky'): ANG[('Left', d)] = fechar('Left', d, BRACO['Right'] + ANTE['Right'] + TRONCO, lim=(22.0, 28.0, 16.0), toque=0.008)
# polegares quase retos: só dobram um pouco (eixo X do próprio osso) se não estiverem encostando, até encostar; nunca gancho
for l, alvo_ids in (('Right', BRACO['Left'] + ANTE['Left']), ('Left', BRACO['Right'] + ANTE['Right'] + TRONCO)):
    melhor_p = None
    for sinal in (1.0, -1.0):
        a2 = a3 = 0.0
        while a2 <= 12 and a3 <= 14:
            for k in (2, 3): P[f'{l}HandThumb{k}'].rotation_quaternion = (1, 0, 0, 0)
            bpy.context.view_layer.update()
            if a2: girar_em(P[f'{l}HandThumb2'], P[f'{l}HandThumb2'].matrix.to_3x3().normalized().col[0], math.radians(a2 * sinal))
            if a3: girar_em(P[f'{l}HandThumb3'], P[f'{l}HandThumb3'].matrix.to_3x3().normalized().col[0], math.radians(a3 * sinal))
            co, nr = pele(); kB = kd_de(co, alvo_ids); m = min(sd(co, nr, DEDO[(l, 'Thumb', k)], kB) for k in (1, 2, 3))
            if m <= 0.002: break
            a2 += 2.5; a3 += 3.0
        if m >= -0.0015 and (melhor_p is None or abs(m) < abs(melhor_p[0])): melhor_p = (m, sinal, a2, a3, {k: P[f'{l}HandThumb{k}'].rotation_quaternion.copy() for k in (2, 3)})
    if melhor_p:
        for k in (2, 3): P[f'{l}HandThumb{k}'].rotation_quaternion = melhor_p[4][k]
    else:
        for k in (2, 3): P[f'{l}HandThumb{k}'].rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    print(f"polegar {l}: dobra {melhor_p[2] if melhor_p else 0:.0f}°/{melhor_p[3] if melhor_p else 0:.0f}°, pele a {(melhor_p[0] if melhor_p else 9)*1000:.1f} mm")
print("dedos (MCP, PIP, DIP °):", {f'{l[0]}{d}': tuple(round(x) for x in a) for (l, d), a in ANG.items()})
CADEIA = [n for l in ('Left', 'Right') for n in (l + 'Arm', l + 'ForeArm', l + 'ForeArmTwist1Bind', l + 'ForeArmTwist2Bind', l + 'ForeArmTwist3Bind', l + 'Hand')] + \
         [pb.name for pb in P if (pb.name.startswith('RightHand') or pb.name.startswith('LeftHand')) and pb.name not in ('RightHand', 'LeftHand') and not pb.name.endswith('Bind')]
POSE_Q = {n: P[n].rotation_quaternion.copy() for n in CADEIA if n in P}
IDX1_AX = P['RightHandIndex1'].matrix.to_3x3().normalized().col[0].copy()

# ---------------------------------------------------------------- animação
def peso_lado(f):
    x = math.sin(2 * math.pi * f / N + 0.8); return math.tanh(2.4 * x) / math.tanh(2.4)


def ik_perna(l, fwd):
    S = P[l + 'UpLeg'].head.copy(); T = PE0[l].translation.copy(); l1, l2 = PERNA[l]
    d = min((T - S).length, l1 + l2 - 1e-4); dv = (T - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = fwd - dv * fwd.dot(dv); pp.normalize(); E = S + dv * a + pp * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', E - S); girar_seg(P[l + 'Leg'], l + 'Foot', T - P[l + 'Leg'].head)
    m = PE0[l].copy(); m.translation = P[l + 'Foot'].head.copy(); P[l + 'Foot'].matrix = m
    bpy.context.view_layer.update()


med = {'desliza': 0.0, 'torn': [], 'joelho': []}
quadros = []
for f in range(N):
    zerar()
    up, right, fwd = ref(); ap = peso_lado(f)
    mh = P['Hips'].matrix.copy(); mh.translation = mh.translation + right * (0.024 * ap) - up * (0.003 + 0.004 * abs(ap))
    P['Hips'].matrix = mh; bpy.context.view_layer.update()
    girar_em(P['Hips'], fwd, math.radians(-2.6) * ap)
    for l in ('Right', 'Left'): ik_perna(l, fwd)
    # braços cruzados presos no peito: a coluna mexe menos (a barriga anda junto com os braços)
    girar_em(P['Spine'], fwd, math.radians(0.8) * ap)
    girar_em(P['Spine1'], fwd, math.radians(0.6) * ap)
    girar_em(P['Spine2'], right, math.radians(0.5) * math.sin(2 * math.pi * f / 90.0))
    up, right, fwd = ref()
    for n, q in POSE_Q.items(): P[n].rotation_quaternion = q
    bpy.context.view_layer.update()
    # 2 batidinhas do indicador direito no braço (levanta ~14° e volta)
    tap = sino(f, 64, 4.0) + sino(f, 74, 4.0)
    if tap > 1e-3: girar_em(P['RightHandIndex1'], P['RightHandIndex1'].matrix.to_3x3().normalized().col[0], math.radians(-14) * tap)
    # cabeça olha em volta devagar (e uma olhada mais longa para o lado)
    yaw = math.radians(14) * math.sin(2 * math.pi * f / N + 0.2) + math.radians(10) * sino(f, 130, 18)
    girar_em(P['Neck'], up, yaw * 0.4); girar_em(P['Head'], up, yaw * 0.6)
    girar_em(P['Head'], right, math.radians(2.5) * math.sin(2 * math.pi * f / 60.0))
    bpy.context.view_layer.update()
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
        med['joelho'].append(math.degrees((P[l + 'Leg'].head - P[l + 'UpLeg'].head).angle(P[l + 'Foot'].head - P[l + 'Leg'].head)))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_cruzar')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_cruzar'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros + [quadros[0]]):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, N - 1
# pele conferida nos quadros (com o corpo se mexendo)
pior = 0.0; onde = None
for fq in (0, 30, 45, 64, 70, 74, 90, 120, 135, 160):
    sc.frame_set(fq); bpy.context.view_layer.update(); co, nr = pele()
    kT = kd_de(co, TRONCO + OMBRO['Left'] + OMBRO['Right'])
    pares = {'ante/mão esq–tronco': sd(co, nr, ANTE['Left'] + MAO['Left'], kT), 'ante/mão dir–tronco': sd(co, nr, ANTE['Right'] + MAO['Right'], kT),
             'dir–esq': sd(co, nr, ANTE['Right'] + MAO['Right'], kd_de(co, ANTE['Left'] + BRACO['Left'])),
             'mão esq–braço dir': sd(co, nr, MAO['Left'], kd_de(co, ANTE['Right'] + BRACO['Right']))}
    for k, v in pares.items():
        if v < pior: pior, onde = v, (fq, k)
print("pior quadro/par:", onde)
sc.frame_set(0)
print(f"pele atravessando nos quadros animados: {-pior*1000:.1f} mm")
print(f"pés: deslizamento {med['desliza']*1000:.1f} mm | tornozelo {min(med['torn']):+.1f}…{max(med['torn']):+.1f}° | joelho {min(med['joelho']):.0f}–{max(med['joelho']):.0f}°")
print("ação gesto_cruzar:", N, "q")

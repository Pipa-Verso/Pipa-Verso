# Gesto CELULAR (08/10/2026). Ação "gesto_celular" no esqueleto Genies, 180 q (6 s) em LOOP; objeto "Celular" (Objetos dos npcs/
# celular.glb, 7,6 × 15 × 0,9 cm) preso no osso RightHand.
# Pegada de uma mão (direita): o celular apoia nas falanges proximais dobradas, os dedos contornam a borda de trás, o polegar fica
# sobre a tela. Tela a ~32 cm dos olhos, na altura do peito; cabeça baixa olhando a tela (pescoço 40% / cabeça 60%), tronco
# levemente curvado. Polegar rola a tela em momentos irregulares; uma vez no loop a pessoa levanta o olhar (~1 s) e volta.
# Corpo vivo como no gesticular aprovado: troca de peso lenta (1× por loop), quadril com pés plantados por IK, respiração.
# Calcula com a ação desligada e grava no fim.
import bpy, math
from mathutils import Vector, Quaternion, Matrix

N = 180
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones
cel = bpy.data.objects['Celular']


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def sino(f, c, meia):
    v = 0.0
    for k in (-N, 0, N):
        d = (f - c - k) / meia
        if abs(d) < 1: v += 0.5 * (1 + math.cos(math.pi * d))
    return v


def girar_para(pb, novo):
    m = pb.matrix.copy(); atual = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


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


def mao_ref(lado='Right', s=1.0):
    """eixo (punho→base do médio), palma real, 'larg' (mindinho→indicador) ortogonalizados, no espaço da armadura."""
    eixo = (P[lado + 'HandMiddle1'].head - P[lado + 'Hand'].head).normalized()
    larg = P[lado + 'HandIndex1'].head - P[lado + 'HandPinky1'].head
    palma = (-eixo.cross(larg) * s).normalized()
    larg = (larg - eixo * larg.dot(eixo) - palma * larg.dot(palma)).normalized()
    return eixo, palma, larg


if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
cel.parent = None
zerar()
PE0 = {l: P[l + 'Foot'].matrix.copy() for l in ('Right', 'Left')}
PERNA = {l: ((P[l + 'Leg'].head - P[l + 'UpLeg'].head).length, (P[l + 'Foot'].head - P[l + 'Leg'].head).length) for l in ('Right', 'Left')}
TORN0 = {l: math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) for l in ('Right', 'Left')}

# ---------------------------------------------------------------- 1) calibração da pegada (no repouso)
# dedos: MCP 32°, PIP 72°, DIP 38° (indicador um pouco menos: apoia atrás); flexão = gira o osso em direção à palma
# escala: o esqueleto aqui tem ~1,35 m; no jogo o adulto vai a 1,70 m e o celular (preso na mão) cresce junto → aqui ele fica
# proporcional, para virar 15 cm num adulto
ALTURA = (P['Head'].tail - P['RightToeBase'].head).z + 0.02
ESC = ALTURA / 1.70
cel.scale = (0.075 * ESC,) * 3; bpy.context.view_layer.update()
HX, HY, HZ = 0.0383 * ESC, 0.075 * ESC, 0.0045 * ESC
print(f"altura do esqueleto {ALTURA:.2f} m → celular {15*ESC:.1f} cm aqui (15 cm num adulto de 1,70 m)")


def ponta(d, lado='Right'):
    # o osso da falange distal do Genies tem comprimento zero: a ponta é estimada pela direção dele e ~80% da falange do meio
    pb = P[f'{lado}Hand{d}3']; L = 0.8 * (pb.head - P[f'{lado}Hand{d}2'].head).length
    return pb.head + pb.matrix.to_3x3().col[1].normalized() * L


DOBRA = {'Index': (26, 62, 34), 'Middle': (32, 72, 38), 'Ring': (34, 74, 38), 'Pinky': (36, 74, 36)}
eixo, palma, larg = mao_ref(); W = P['RightHand'].head.copy()
Zc = palma; Yc = larg; Xc = Yc.cross(Zc)                       # Xc = −eixo: +X é o lado do pulso/polegar, −X o lado das pontas dos dedos
q0 = {pb.name: pb.rotation_quaternion.copy() for pb in P if pb.name.startswith('RightHand')}
alvo_z = HZ + 0.005          # ponta estimada no meio da polpa: ~0,5 cm acima = polpa encostando na tela


def local(p):  # ponto no referencial da mão alinhado ao celular (origem no punho)
    v = p - W; return Vector((v.dot(Xc), v.dot(Yc), v.dot(Zc)))


def curvar(mult):
    for n, q in q0.items(): P[n].rotation_quaternion = q; P[n].location = (0, 0, 0); P[n].scale = (1, 1, 1)   # sem deriva numérica
    bpy.context.view_layer.update()
    for dedo, angs in DOBRA.items():
        for k, a in zip((1, 2, 3), angs):
            pb = P[f'RightHand{dedo}{k}']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
            if ax.length > 1e-4: girar_em(pb, ax, math.radians(a * mult))


def entra(M, dedos, pular_ponta_pol=True):
    inv = M.inverted(); pior = 0.0; onde = None
    if 'Palma' in dedos:
        # palma: do punho até a base de cada dedo, meia espessura da mão ~1,1 cm
        for d in ('Index', 'Middle', 'Ring', 'Pinky'):
            for u in (0.15, 0.4, 0.65, 0.9):
                p = inv @ W.lerp(P[f'RightHand{d}1'].head, u)
                fora = max(abs(p.x) - HX, abs(p.y) - HY, abs(p.z) - HZ) - 0.011
                if -fora > pior: pior = -fora; onde = ('palma', d, u)
    for d in dedos:
        if d == 'Palma': continue
        for k in (1, 2, 3):
            pb = P[f'RightHand{d}{k}']
            for u in (0.0, 0.5, 1.0):
                if pular_ponta_pol and d == 'Thumb' and k == 3 and u == 1.0: continue
                p = inv @ pb.head.lerp(ponta(d) if k == 3 else pb.tail, u)
                fora = max(abs(p.x) - HX, abs(p.y) - HY, abs(p.z) - HZ) - 0.007
                if -fora > pior: pior = -fora; onde = (pb.name, u)
    return pior, onde


def pose_pol(lat, sobe, dobra):
    """lat: gira o polegar no plano da tela; sobe: falange proximal sobe por fora da borda; dobra: falange distal desce sobre a tela."""
    for k in (1, 2, 3):
        pb = P[f'RightHandThumb{k}']; pb.rotation_quaternion = q0[pb.name]; pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    girar_em(P['RightHandThumb1'], palma, math.radians(lat))
    pb = P['RightHandThumb2']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
    if ax.length > 1e-4: girar_em(pb, ax, math.radians(sobe))
    pb = P['RightHandThumb3']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
    if ax.length > 1e-4: girar_em(pb, ax, math.radians(-dobra))


# 1ª etapa: só a pegada dos dedos (rápida) — guarda as 3 melhores
cands = []
for mult in (0.9, 1.05, 1.2, 1.35, 1.5, 1.65):
    curvar(mult)
    t2 = local(P['RightHandThumb2'].head)
    for folga in (0.004, 0.010, 0.016):
        cx = t2.x - folga - HX                                       # borda do lado do pulso logo antes da base do polegar
        for dy in (-0.02, -0.005, 0.01, 0.025, 0.04):
            M = None
            for zi in range(0, 40):                                  # desce até encostar na palma/falanges proximais
                c = W + Xc * cx + Yc * (t2.y * 0.3 + dy) + Zc * (zi * 0.002 + HZ)
                Mt = Matrix((Xc, Yc, Zc)).transposed().to_4x4(); Mt.translation = c
                if entra(Mt, ('Palma', 'Index', 'Middle', 'Ring', 'Pinky'))[0] <= 0.0005: M = Mt; break
            if M is None: continue
            inv = M.inverted(); abraco = 0.0
            for d in ('Index', 'Middle', 'Ring'):
                tp = inv @ ponta(d)
                abraco += max(0.0, -tp.z) + max(0.0, -(HX + 0.010) - tp.x) + max(0.0, tp.x + HX - 0.004)
            cands.append((abraco, mult, M.copy()))
cands.sort(key=lambda c: c[0])
print("pegadas de dedos:", len(cands), "melhores desvios (cm):", [round(c[0] * 100, 2) for c in cands[:3]])
# 2ª etapa: polegar só nas 3 melhores
melhor = None; testes = 0
for abraco, mult, M in cands[:3]:
    curvar(mult); inv = M.inverted(); pen_d = 0.0
    for lat in range(-60, 61, 15):
        for sobe in range(0, 91, 15):
            pose_pol(lat, sobe, -40); za = (inv @ ponta('Thumb')).z
            pose_pol(lat, sobe, 100); zb = (inv @ ponta('Thumb')).z
            if (za - alvo_z) * (zb - alvo_z) > 0: continue
            lo, hi = (-40.0, 100.0) if za > zb else (100.0, -40.0)
            for _ in range(11):
                t = (lo + hi) / 2; pose_pol(lat, sobe, t)
                if (inv @ ponta('Thumb')).z > alvo_z: lo = t
                else: hi = t
            testes += 1
            pt = inv @ ponta('Thumb')
            if abs(pt.z - alvo_z) > 0.002: continue
            if abs(pt.x) > HX - 0.008 or abs(pt.y) > HY - 0.01: continue
            pen_p, _ = entra(M, ('Thumb',))
            nota = pen_p * 20 + abraco * 3 + abs(t) * 0.00005
            if melhor is None or nota < melhor[0]: melhor = (nota, mult, M.copy(), lat, sobe, t, pen_p, pen_d, abraco)
print("combinações de polegar testadas:", testes)
nota, MULT, Mcel, LAT, SOBE, DOBRA_P, pen_p, pen_d, ABRACO = melhor
print(f"dedos contornando a borda: desvio {ABRACO*100:.2f} cm (0 = pontas subindo pela lateral)")
curvar(MULT); pose_pol(LAT, SOBE, DOBRA_P)
DEDOS_Q = {pb.name: pb.rotation_quaternion.copy() for pb in P if len(pb.name) > 9 and pb.name.startswith('RightHand') and pb.name[9] in 'IMRP'}
POL_Q = {k: P[f'RightHandThumb{k}'].rotation_quaternion.copy() for k in (1, 2, 3)}
inv_cel = Mcel.inverted(); pt = inv_cel @ ponta('Thumb')
print(f"pegada: dedos ×{MULT} | polegar lateral {LAT}° sobe {SOBE}° dobra {DOBRA_P:.0f}° | ponta {(pt.z-HZ)*100:.2f} cm acima da tela em x {pt.x*100:.1f} y {pt.y*100:.1f} cm | entra: polegar {pen_p*1000:.1f} mm, dedos {pen_d*1000:.1f} mm")
Mcel_mundo = arm.matrix_world @ Mcel @ Matrix.Scale(cel.scale[0], 4)
cel.parent = arm; cel.parent_type = 'BONE'; cel.parent_bone = 'RightHand'; cel.matrix_parent_inverse = Matrix()
bpy.context.view_layer.update(); cel.matrix_world = Mcel_mundo; bpy.context.view_layer.update()
# mão no espaço do celular (para mirar a tela nos olhos)
M_mao0 = P['RightHand'].matrix.copy()
M_cel_mao = M_mao0.inverted() @ Mcel                          # celular relativo à mão


def penetra():
    """maior entrada de um ponto de dedo (raio 0,7 cm) na caixa do celular."""
    inv = (P['RightHand'].matrix @ M_cel_mao).inverted(); pior = 0.0
    for d in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
        for k in (1, 2, 3):
            pb = P[f'RightHand{d}{k}']
            for u in (0.0, 0.5, 1.0):
                if d == 'Thumb' and k == 3 and u == 1.0: continue          # a ponta do polegar fica de propósito 0,6 cm acima da tela
                p = inv @ pb.head.lerp(ponta(d) if k == 3 else pb.tail, u)
                fora = max(abs(p.x) - HX, abs(p.y) - HY, abs(p.z) - HZ) - 0.007
                if -fora > pior: pior = -fora; globals()['_pior'] = (pb.name, u, tuple(round(c * 100, 1) for c in p))
    return pior


print(f"entrada máx dos dedos no celular (repouso): {penetra()*1000:.1f} mm", globals().get('_pior'))

# ---------------------------------------------------------------- 2) quadros
ROLA = [(16, 1.0), (40, 0.7), (58, 0.9), (148, 1.0), (163, 0.6)]          # roladas do polegar (início, força)
OLHAR = (104, 140)                                                         # levanta o olhar


def rolar(f):
    v = 0.0
    for c, a in ROLA:
        for k in (-N, 0, N):
            x = f - c - k
            if 0 <= x < 6: v += a * ss(x / 6.0)                 # arrasta rápido para cima
            elif 6 <= x < 16: v += a * (1 - ss((x - 6) / 10.0))  # volta devagar
    return v


def levanta(f):
    a, b = OLHAR
    if f < a or f > b: return 0.0
    return ss((f - a) / 8.0) * ss((b - f) / 10.0)


def peso_lado(f):
    x = math.sin(2 * math.pi * f / N + 0.4); return math.tanh(2.4 * x) / math.tanh(2.4)


def ik_perna(l, fwd):
    S = P[l + 'UpLeg'].head.copy(); T = PE0[l].translation.copy(); l1, l2 = PERNA[l]
    d = min((T - S).length, l1 + l2 - 1e-4); dv = (T - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = fwd - dv * fwd.dot(dv); pp.normalize(); E = S + dv * a + pp * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', E - S); girar_seg(P[l + 'Leg'], l + 'Foot', T - P[l + 'Leg'].head)
    m = PE0[l].copy(); m.translation = P[l + 'Foot'].head.copy(); P[l + 'Foot'].matrix = m
    bpy.context.view_layer.update()


def ik_braco(lado, alvo, polo):
    S = P[lado + 'Arm'].head.copy()
    l1 = (P[lado + 'ForeArm'].head - S).length; l2 = (P[lado + 'Hand'].head - P[lado + 'ForeArm'].head).length
    d = min((alvo - S).length, l1 + l2 - 1e-4); dv = (alvo - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = (polo - S); pp = (pp - dv * pp.dot(dv)).normalized(); E = S + dv * a + pp * h
    girar_seg(P[lado + 'Arm'], lado + 'ForeArm', E - S); girar_seg(P[lado + 'ForeArm'], lado + 'Hand', alvo - P[lado + 'ForeArm'].head)


med = {'desliza': 0.0, 'torn': [], 'joelho': [], 'pen': 0.0, 'punho': [], 'olho_tela': []}
quadros = []
for f in range(N):
    zerar()
    up, right, fwd = ref(); apoio_ = peso_lado(f); lv = levanta(f)
    # quadril e pernas
    mh = P['Hips'].matrix.copy(); mh.translation = mh.translation + right * (0.024 * apoio_) - up * (0.003 + 0.004 * abs(apoio_))
    P['Hips'].matrix = mh; bpy.context.view_layer.update()
    girar_em(P['Hips'], fwd, math.radians(-2.6) * apoio_)
    for l in ('Right', 'Left'): ik_perna(l, fwd)
    # coluna: compensa, curva um pouco para a tela (menos quando levanta o olhar), respira
    girar_em(P['Spine'], fwd, math.radians(1.5) * apoio_)
    girar_em(P['Spine1'], fwd, math.radians(1.2) * apoio_)
    girar_em(P['Spine1'], up, math.radians(4.0))                                       # tronco virado um pouco para o celular
    girar_em(P['Spine2'], right, math.radians(-4.0) * (1 - 0.5 * lv) + math.radians(1.0) * math.sin(2 * math.pi * f / 90.0))
    up, right, fwd = ref()
    olhos = (P['Head'].head + P['Head'].tail) / 2
    # alvo da tela: ~32 cm dos olhos, na altura do peito, levemente à direita do meio
    tela = olhos + fwd * 0.27 - up * 0.20 + right * 0.04
    tela = tela + up * (0.01 * math.sin(2 * math.pi * f / 60.0 + 0.7)) + right * (0.006 * math.sin(2 * math.pi * f / 45.0))  # mão não fica parada no ar
    # orientação desejada da mão: tela (Z do celular) para os olhos; dedos (eixo) atravessando as costas para a esquerda
    z_t = (olhos - tela).normalized()
    x_t = (-right) - z_t * (-right).dot(z_t); x_t.normalize()
    eixo0, palma0, larg0 = Vector((0, 1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0))
    # base da mão na pose do celular: Mcel = Mmao @ M_cel_mao → Mmao = Mcel @ M_cel_mao^-1
    Mc_rot = M_cel_mao.to_3x3()
    Xcel = Mc_rot.col[0]; Zcel = Mc_rot.col[2]
    # monta a rotação do celular desejada: Z = z_t; o lado dos dedos do celular (−X ou +X, conforme a calibração) = x_t
    eixo_no_cel = (M_cel_mao.inverted().to_3x3() @ (M_mao0.to_3x3().inverted() @ (P['RightHandMiddle1'].head - P['RightHand'].head)))
    sx = 1.0 if eixo_no_cel.x >= 0 else -1.0
    Xd = x_t * sx; Yd = z_t.cross(Xd); Rc = Matrix((Xd, Yd, z_t)).transposed()
    Rm = Rc @ Mc_rot.inverted()
    pos_mao = tela - Rm @ M_cel_mao.translation
    # braço até a mão (cotovelo para baixo e para fora, perto das costelas)
    ik_braco('Right', pos_mao, P['RightArm'].head + right * 0.25 - up * 0.45 - fwd * 0.05)
    # torção do antebraço distribuída (1/4, 1/2, 3/4) e mão na orientação desejada
    fa = P['RightForeArm']; eixo_fa = (P['RightHand'].head - fa.head).normalized()
    Rfa = fa.matrix.to_3x3().normalized(); Rrel = (Rfa.inverted() @ Rm).to_quaternion()
    tw = 2 * math.atan2(Rrel.y, Rrel.w)
    if tw > math.pi: tw -= 2 * math.pi
    if tw < -math.pi: tw += 2 * math.pi
    for n, fr in (('RightForeArmTwist1Bind', 0.25), ('RightForeArmTwist2Bind', 0.5), ('RightForeArmTwist3Bind', 0.75)):
        if n in P: girar_em(P[n], eixo_fa, tw * fr)
    mm = Rm.to_4x4(); mm.translation = P['RightHand'].head.copy(); P['RightHand'].matrix = mm
    bpy.context.view_layer.update()
    # dedos (pegada calibrada) e polegar (rola a tela: arrasta para cima pela tela e volta)
    for n, q in DEDOS_Q.items(): P[n].rotation_quaternion = q
    for k in (1, 2, 3): P[f'RightHandThumb{k}'].rotation_quaternion = POL_Q[k]
    bpy.context.view_layer.update()
    r = rolar(f) * (1 - lv)
    if r > 1e-4:
        eixo_m, palma_m, larg_m = mao_ref()
        girar_em(P['RightHandThumb1'], palma_m, math.radians(-14) * r)     # varre pela tela (no plano da tela)
    # braço esquerdo: solto ao lado, cotovelo levemente dobrado, balança pouco com a troca de peso
    girar_seg(P['LeftArm'], 'LeftForeArm', -up + right * (-0.14) + fwd * 0.05)
    girar_seg(P['LeftForeArm'], 'LeftHand', -up + right * (-0.08) + fwd * (0.20 + 0.03 * apoio_))
    for pb in P:
        if len(pb.name) > 8 and pb.name.startswith('LeftHand') and pb.name[8] in 'IMRP' and not pb.name.endswith('Bind'):
            eixo_m, palma_m, _ = mao_ref('Left', -1.0); d = (pb.tail - pb.head).normalized(); ax = d.cross(palma_m)
            if ax.length > 1e-4: girar_em(pb, ax, math.radians(12))
    # cabeça: olha a tela (pescoço 40%, cabeça 60%); ao levantar o olhar, olha à frente e um pouco para o lado
    olhos = (P['Head'].head + P['Head'].tail) / 2
    cel_pos = (P['RightHand'].matrix @ M_cel_mao).translation
    olhar_tela = (cel_pos - olhos).normalized()
    olhar_frente = (fwd + right * 0.25 - up * 0.02).normalized()
    alvo = olhar_tela.slerp(olhar_frente, lv)
    q = fwd.rotation_difference(alvo)
    ang = q.angle; ax = q.axis
    girar_em(P['Neck'], ax, ang * 0.4)
    girar_em(P['Head'], ax, ang * 0.6)
    bpy.context.view_layer.update()
    # medidas
    med['pen'] = max(med['pen'], penetra())
    med['punho'].append(math.degrees(eixo_fa.angle((P['RightHandMiddle1'].head - P['RightHand'].head))))
    olhos = (P['Head'].head + P['Head'].tail) / 2; med['olho_tela'].append(((P['RightHand'].matrix @ M_cel_mao).translation - olhos).length)
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
        med['joelho'].append(math.degrees((P[l + 'Leg'].head - P[l + 'UpLeg'].head).angle(P[l + 'Foot'].head - P[l + 'Leg'].head)))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})
    if f == 0: globals()['_m0'] = {n: P[n].matrix.copy() for n in ('RightArm', 'RightForeArm', 'RightForeArmTwist3Bind', 'RightHand')}; globals()['_esc'] = {pb.name: tuple(round(x, 3) for x in pb.scale) for pb in P if any(abs(x - 1) > 1e-3 for x in pb.scale)}

act = bpy.data.actions.get('gesto_celular')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_celular'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros + [quadros[0]]):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, N - 1; sc.frame_set(0); bpy.context.view_layer.update()
# celular: em vez de "filho do osso" (no Blender o vínculo saía girado 90°), anima o objeto quadro a quadro pela mão animada.
# O encaixe na mão (espaço do osso RightHand) vai para celular_encaixe.json, para prender no Unity igual.
import json
cel.parent = None
if cel.animation_data: cel.animation_data_clear()
cel.rotation_mode = 'QUATERNION'
for fq in range(N + 1):
    sc.frame_set(fq); bpy.context.view_layer.update()
    cel.matrix_world = arm.matrix_world @ P['RightHand'].matrix @ M_cel_mao @ Matrix.Scale(cel.scale[0], 4)
    cel.keyframe_insert('location', frame=fq); cel.keyframe_insert('rotation_quaternion', frame=fq)
loc, rot, _ = M_cel_mao.decompose()
json.dump({'osso': 'RightHand', 'pos': list(loc), 'rot_wxyz': list(rot), 'comprimento_m_aqui': 0.15 * ESC, 'altura_esqueleto_m': ALTURA,
           'nota': 'pos/rot no espaço do osso RightHand do Genies (Blender, Z para cima); celular 15 cm num adulto de 1,70 m'},
          open(r'D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/celular_encaixe.json', 'w'), indent=1)
for fq in (0, 45, 90, 120, 160):
    sc.frame_set(fq); bpy.context.view_layer.update()
    R = cel.matrix_world.to_3x3().normalized(); upw = (arm.matrix_world.to_3x3() @ (P['Neck'].head - P['Hips'].head)).normalized()
    olhos = arm.matrix_world @ ((P['Head'].head + P['Head'].tail) / 2)
    print(f"q{fq}: comprido·cima {R.col[1].dot(upw):+.2f} | tela·olhos {R.col[2].dot((olhos - cel.matrix_world.translation).normalized()):+.2f}")
sc.frame_set(0)
print(globals().get('_pior')); print(f"dedos dentro do celular: máx {med['pen']*1000:.1f} mm | punho (antebraço×mão) {min(med['punho']):.0f}–{max(med['punho']):.0f}° | olhos–tela {min(med['olho_tela'])*100:.0f}–{max(med['olho_tela'])*100:.0f} cm")
print(f"pés: deslizamento {med['desliza']*1000:.1f} mm | tornozelo {min(med['torn']):+.1f}…{max(med['torn']):+.1f}° | joelho {min(med['joelho']):.0f}–{max(med['joelho']):.0f}°")
print("ação gesto_celular:", N, "q")

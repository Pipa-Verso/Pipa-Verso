# Gesto BEBER (08/10/2026). Ação "gesto_beber" no esqueleto Genies, 180 q (6 s) em LOOP; objeto "Lata" (Objetos dos npcs/
# coca_cola_soda_can.glb) animado quadro a quadro pela mão direita (filho de osso girava errado no Blender), encaixe em
# lata_encaixe.json. Lata proporcional: 12,2 cm num adulto de 1,70 m (aqui ALTURA/1,70).
# Roteiro: segura a lata em pé na altura da cintura (q0–38) → leva à boca (q38–62) → 1º gole, lata inclina e a cabeça vai um
# pouco para trás (q62–84) → afasta 2 cm e respira (q84–92) → 2º gole (q92–112) → baixa (q112–136) → segura (q136–179).
# Pegada: dedos envolvem a lata (cada dedo dobra até encostar no cilindro), polegar do outro lado. Corpo vivo (troca de peso com
# pés plantados por IK, respiração). Boca medida na malha do rosto (repouso) e levada pelo osso da cabeça.
# Calcula com a ação desligada e grava no fim. Lição do celular: o filtro de dedos NÃO pode pegar o osso da mão.
import bpy, math, json
from mathutils import Vector, Quaternion, Matrix

N = 180
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones
lata = bpy.data.objects['Lata']; corpo = bpy.data.objects['Default']; rosto_m = bpy.data.objects['unified-face']


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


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


def eh_dedo(nome, lado):
    n = len(lado + 'Hand')
    return len(nome) > n and nome.startswith(lado + 'Hand') and nome[n] in 'IMRPT' and not nome.endswith('Bind')


def ponta(d, lado='Right'):
    pb = P[f'{lado}Hand{d}3']; L = 0.8 * (pb.head - P[f'{lado}Hand{d}2'].head).length
    return pb.head + pb.matrix.to_3x3().col[1].normalized() * L


def mao_ref():
    eixo = (P['RightHandMiddle1'].head - P['RightHand'].head).normalized()
    larg = P['RightHandIndex1'].head - P['RightHandPinky1'].head
    palma = (-eixo.cross(larg)).normalized()
    larg = (larg - eixo * larg.dot(eixo) - palma * larg.dot(palma)).normalized()
    return eixo, palma, larg


if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
lata.parent = None
for nome in ('Celular',):
    if nome in bpy.data.objects:
        for o in [bpy.data.objects[nome]] + list(bpy.data.objects[nome].children_recursive): o.hide_set(True); o.hide_render = True
for o in [lata] + list(lata.children_recursive): o.hide_set(False); o.hide_render = False
if lata.animation_data: lata.animation_data_clear()
zerar()
up0, right0, fwd0 = ref()
PE0 = {l: P[l + 'Foot'].matrix.copy() for l in ('Right', 'Left')}
PERNA = {l: ((P[l + 'Leg'].head - P[l + 'UpLeg'].head).length, (P[l + 'Foot'].head - P[l + 'Leg'].head).length) for l in ('Right', 'Left')}
TORN0 = {l: math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) for l in ('Right', 'Left')}
ALTURA = (P['Head'].tail - P['RightToeBase'].head).z + 0.02
ESC = ALTURA / 1.70
H, R = 0.122 * ESC, 0.033 * ESC                                  # lata 350 ml: 12,2 × 6,6 cm num adulto
lata.scale = (H / 4.021,) * 3; lata.rotation_mode = 'QUATERNION'; bpy.context.view_layer.update()
print(f"altura do esqueleto {ALTURA:.2f} m → lata {H*100:.1f} cm aqui")

# ---------------------------------------------------------------- boca (na malha, no repouso) no espaço do osso Head
dg = bpy.context.evaluated_depsgraph_get(); ev = rosto_m.evaluated_get(dg); me = ev.to_mesh()
Ainv = arm.matrix_world.inverted(); Mc = Ainv @ rosto_m.matrix_world
cab = P['Head'].head
vs = [Mc @ v.co for v in me.vertices]
rosto = [v for v in vs if (v - cab).dot(up0) > -0.04 and abs((v - cab).dot(right0)) < 0.02 and (v - cab).dot(fwd0) > 0]
frente = max(rosto, key=lambda v: (v - cab).dot(fwd0))                      # ponta do nariz
queixo = min((v for v in rosto if (v - cab).dot(fwd0) > (frente - cab).dot(fwd0) - 0.035), key=lambda v: (v - cab).dot(up0))
ev.to_mesh_clear()
boca = queixo.lerp(frente, 0.42)
boca = boca - right0 * (boca - cab).dot(right0)                             # no meio do rosto
BOCA_H = P['Head'].matrix.inverted() @ boca
print(f"boca: {(boca - cab).dot(up0)*100:.1f} cm acima e {(boca - cab).dot(fwd0)*100:.1f} cm à frente do osso da cabeça")

# ---------------------------------------------------------------- pegada (no repouso)
DOBRA = {'Index': (30, 55, 30), 'Middle': (32, 58, 32), 'Ring': (34, 60, 32), 'Pinky': (36, 60, 30)}
eixo, palma, larg = mao_ref(); W = P['RightHand'].head.copy()
q0 = {pb.name: pb.rotation_quaternion.copy() for pb in P if eh_dedo(pb.name, 'Right')}
# lata: eixo = larg (abertura para o lado do indicador), encostada na palma
centro_e = (P['RightHandMiddle1'].head - W).dot(eixo) * 0.80
centro = W + eixo * centro_e + palma * (R + 0.022) + larg * 0.015   # lata 1,5 cm para o lado do polegar
Zl = larg; Xl = palma; Yl = Zl.cross(Xl)
Mlata = Matrix((Xl, Yl, Zl)).transposed().to_4x4(); Mlata.translation = centro


def dist_eixo(p):
    v = p - centro; return (v - Zl * v.dot(Zl)).length


def dobrar(dedo, mult):
    for k in (1, 2, 3):
        pb = P[f'RightHand{dedo}{k}']; pb.rotation_quaternion = q0[pb.name]; pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    angs = DOBRA[dedo]
    for k, a in zip((1, 2, 3), angs):
        pb = P[f'RightHand{dedo}{k}']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
        if ax.length > 1e-4: girar_em(pb, ax, math.radians(a * mult))


# cada dedo dobra até a ponta encostar na lata (ponta = meio da polpa: ~0,6 cm da superfície)
def toca(dedo, folga):
    # algum ponto do dedo (articulações e ponta) já encostou na lata?
    pts = [P[f'RightHand{dedo}{k}'].head for k in (2, 3)] + [ponta(dedo)]
    return any(dist_eixo(p) <= R + folga and abs((p - centro).dot(Zl)) < H / 2 for p in pts)


# varre a dobra do aberto para o fechado e para no PRIMEIRO toque (bisseção sozinha deixava a ponta atravessar a lata)
MULT = {}
for dedo in DOBRA:
    m_ant, m = 0.2, 0.2
    while m < 2.4:
        dobrar(dedo, m)
        if toca(dedo, 0.006): break
        m_ant = m; m += 0.05
    lo, hi = m_ant, m
    for _ in range(12):
        mm_ = (lo + hi) / 2; dobrar(dedo, mm_)
        if toca(dedo, 0.006): hi = mm_
        else: lo = mm_
    MULT[dedo] = lo
# polegar: do outro lado, dobra até encostar
def pol(ang):
    for k in (1, 2, 3):
        pb = P[f'RightHandThumb{k}']; pb.rotation_quaternion = q0[pb.name]; pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    for k, fr in ((1, 0.4), (2, 0.35), (3, 0.25)):
        pb = P[f'RightHandThumb{k}']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
        if ax.length > 1e-4: girar_em(pb, ax, math.radians(ang * fr))
def pol2(giro, flex, opos=0.0):
    for k in (1, 2, 3):
        pb = P[f'RightHandThumb{k}']; pb.rotation_quaternion = q0[pb.name]; pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    girar_em(P['RightHandThumb1'], eixo, math.radians(opos))               # oposição: o polegar cruza a lata em direção aos dedos
    girar_em(P['RightHandThumb1'], Zl, math.radians(giro))                 # dá a volta na lata
    for k, fr in ((1, 0.35), (2, 0.35), (3, 0.30)):
        pb = P[f'RightHandThumb{k}']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
        if ax.length > 1e-4: girar_em(pb, ax, math.radians(flex * fr))


def ang_volta(p):
    # ângulo em volta da lata, medido a partir do lado da palma (0° = colado na palma, 180° = do lado oposto)
    v = p - centro; v = v - Zl * v.dot(Zl)
    return math.degrees(v.normalized().angle(-palma)) if v.length > 1e-6 else 0.0


melhor_p = None
import itertools
for opos, giro, flex in itertools.product(range(-80, 81, 10), range(-120, 121, 15), range(-30, 121, 10)):
        pol2(giro, flex, opos)
        tp = ponta('Thumb'); dt = dist_eixo(tp)
        if not (R + 0.003 <= dt <= R + 0.012): continue                     # ponta encostando (polpa 0,3–1,2 cm)
        if abs((tp - centro).dot(Zl)) > H / 2 + 0.004: continue          # ponta na lateral, até a borda de cima (pegada comum de lata)
        dentro = 0.0
        for k, u in ((2, 0.5), (3, 0.0), (3, 0.5)):                          # metade de fora do polegar (a base encosta na lata de propósito)
            pb = P[f'RightHandThumb{k}']
            p = pb.head.lerp(ponta('Thumb') if k == 3 else pb.tail, u)
            if abs((p - centro).dot(Zl)) < H / 2: dentro = max(dentro, (R + 0.007) - dist_eixo(p))
        alt = abs((tp - centro).dot(Zl) - (P['RightHandIndex2'].head - centro).dot(Zl))
        if dentro > 0.003: continue
        nota = max(0.0, dentro) * 50 - ang_volta(tp) / 180.0 + alt * 5 + abs(dt - (R + 0.006)) * 20
        if melhor_p is None or nota < melhor_p[0]: melhor_p = (nota, giro, flex, ang_volta(tp), dentro, opos)
_, GIRO, FLEX, VOLTA, DENTRO, OPOS = melhor_p
pol2(GIRO, FLEX, OPOS)
POL = FLEX
print(f"polegar ponta: altura na lata {((ponta('Thumb') - centro).dot(Zl))*100:.1f} cm (±{H*50:.1f})"); print(f"polegar: oposição {OPOS}°, giro {GIRO}°, dobra {FLEX}°, ponta a {VOLTA:.0f}° em volta da lata, entrada {max(0, DENTRO)*1000:.1f} mm")
for dedo, m in MULT.items(): dobrar(dedo, m)
pol2(GIRO, FLEX, OPOS)
DEDOS_Q = {pb.name: pb.rotation_quaternion.copy() for pb in P if eh_dedo(pb.name, 'Right')}
entra = 0.0
for d in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
    for k in (1, 2, 3):
        pb = P[f'RightHand{d}{k}']
        for u in (0.0, 0.5, 1.0):
            p = pb.head.lerp(ponta(d) if k == 3 else pb.tail, u)
            if d == 'Thumb' and k == 3 and u == 1.0: continue
            if d != 'Thumb' and k == 3 and u == 1.0: continue
            h = (p - centro).dot(Zl)
            if abs(h) < H / 2 and (R + 0.007) - dist_eixo(p) > entra: entra = (R + 0.007) - dist_eixo(p); pior_dedo = (pb.name, u, round(h * 100, 1), round(dist_eixo(p) * 100, 1))
print('pior dedo (osso, u, altura na lata cm, dist ao eixo cm):', globals().get('pior_dedo'), 'R', round(R*100,1))
print("dobra dos dedos:", {k: round(v, 2) for k, v in MULT.items()}, f"polegar {POL:.0f}° | entrada máx na lata {max(0, entra)*1000:.1f} mm")
M_mao0 = P['RightHand'].matrix.copy()
M_lata_mao = M_mao0.inverted() @ Mlata
C_LATA = M_lata_mao.to_3x3()

# ---------------------------------------------------------------- roteiro
def fase(f):
    """(a: 0 segurando → 1 na boca, inclinação da lata em graus a partir do vertical, cabeça para trás 0..1)"""
    if f < 38: return 0.0, 0.0, 0.0
    if f < 62: u = ss((f - 38) / 24.0); return u, 30 * u, 0.0
    if f < 84: u = ss((f - 62) / 10.0); return 1.0, 30 + 62 * u, u
    if f < 92: u = ss((f - 84) / 8.0); return 1.0 - 0.15 * math.sin(math.pi * u), 92 - 40 * math.sin(math.pi * u), 1 - 0.6 * math.sin(math.pi * u)
    if f < 112: u = ss((f - 92) / 8.0); return 1.0, 92 + 14 * u, 1.0
    if f < 136: u = ss((f - 112) / 24.0); return 1.0 - u, (106 * (1 - u)), 1.0 - u
    return 0.0, 0.0, 0.0


def peso_lado(f):
    x = math.sin(2 * math.pi * f / N + 1.0); return math.tanh(2.4 * x) / math.tanh(2.4)


def ik_perna(l, fwd):
    S = P[l + 'UpLeg'].head.copy(); T = PE0[l].translation.copy(); l1, l2 = PERNA[l]
    d = min((T - S).length, l1 + l2 - 1e-4); dv = (T - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = fwd - dv * fwd.dot(dv); pp.normalize(); E = S + dv * a + pp * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', E - S); girar_seg(P[l + 'Leg'], l + 'Foot', T - P[l + 'Leg'].head)
    m = PE0[l].copy(); m.translation = P[l + 'Foot'].head.copy(); P[l + 'Foot'].matrix = m
    bpy.context.view_layer.update()


def ik_braco(alvo, polo):
    S = P['RightArm'].head.copy()
    l1 = (P['RightForeArm'].head - S).length; l2 = (P['RightHand'].head - P['RightForeArm'].head).length
    d = min((alvo - S).length, l1 + l2 - 1e-4); dv = (alvo - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = (polo - S); pp = (pp - dv * pp.dot(dv)).normalized(); E = S + dv * a + pp * h
    girar_seg(P['RightArm'], 'RightForeArm', E - S); girar_seg(P['RightForeArm'], 'RightHand', alvo - P['RightForeArm'].head)


med = {'desliza': 0.0, 'torn': [], 'joelho': [], 'boca': [], 'alcance': 0.0}
quadros = []; lata_m = []
for f in range(N):
    zerar()
    up, right, fwd = ref(); ap = peso_lado(f); a, incl, tras = fase(f)
    mh = P['Hips'].matrix.copy(); mh.translation = mh.translation + right * (0.022 * ap) - up * (0.003 + 0.004 * abs(ap))
    P['Hips'].matrix = mh; bpy.context.view_layer.update()
    girar_em(P['Hips'], fwd, math.radians(-2.4) * ap)
    for l in ('Right', 'Left'): ik_perna(l, fwd)
    girar_em(P['Spine'], fwd, math.radians(1.4) * ap)
    girar_em(P['Spine1'], fwd, math.radians(1.1) * ap)
    girar_em(P['Spine2'], right, math.radians(1.0) * math.sin(2 * math.pi * f / 90.0) + math.radians(2.0) * tras)   # respira; tórax abre no gole
    up, right, fwd = ref()
    # cabeça: no gole vai um pouco para trás (12°); segurando, olha em volta devagar
    girar_em(P['Neck'], right, math.radians(5) * tras)
    girar_em(P['Head'], right, math.radians(7) * tras)
    girar_em(P['Head'], up, math.radians(9) * math.sin(2 * math.pi * f / N + 0.5) * (1 - a))
    boca_w = P['Head'].matrix @ BOCA_H
    # lata: segurando = em pé, à frente da cintura, um pouco à direita; na boca = abertura nos lábios, inclinada para o rosto
    pos_seg = P['Spine'].head + fwd * 0.20 + right * 0.10 + up * (0.03 + 0.008 * math.sin(2 * math.pi * f / 70.0))
    th = math.radians(incl)
    Z_t = (up * math.cos(th) - fwd * math.sin(th)).normalized()           # base → abertura
    X_t = -right - Z_t * (-right).dot(Z_t); X_t.normalize()                # palma vira para dentro (mão do lado de fora da lata)
    Y_t = Z_t.cross(X_t)
    Rl = Matrix((X_t, Y_t, Z_t)).transposed()
    pos_boca = boca_w + fwd * 0.006 - Z_t * (H / 2) - up * (R * 0.75)     # borda de cima no lábio de baixo; lata abaixo do nariz
    pos = pos_seg.lerp(pos_boca, a)
    Rm = Rl @ C_LATA.inverted()
    pos_mao = pos - Rm @ M_lata_mao.translation
    ik_braco(pos_mao, P['RightArm'].head + right * 0.30 - up * 0.40 - fwd * 0.10)
    med['alcance'] = max(med['alcance'], (P['RightHand'].head - pos_mao).length)
    fa = P['RightForeArm']; eixo_fa = (P['RightHand'].head - fa.head).normalized()
    Rrel = (fa.matrix.to_3x3().normalized().inverted() @ Rm).to_quaternion()
    tw = 2 * math.atan2(Rrel.y, Rrel.w)
    tw = (tw + math.pi) % (2 * math.pi) - math.pi
    for n, fr in (('RightForeArmTwist1Bind', 0.25), ('RightForeArmTwist2Bind', 0.5), ('RightForeArmTwist3Bind', 0.75)):
        if n in P: girar_em(P[n], eixo_fa, tw * fr)
    mm = Rm.to_4x4(); mm.translation = P['RightHand'].head.copy(); P['RightHand'].matrix = mm
    bpy.context.view_layer.update()
    for n, q in DEDOS_Q.items(): P[n].rotation_quaternion = q
    bpy.context.view_layer.update()
    # braço esquerdo solto
    girar_seg(P['LeftArm'], 'LeftForeArm', -up + right * (-0.14) + fwd * 0.04)
    girar_seg(P['LeftForeArm'], 'LeftHand', -up + right * (-0.08) + fwd * (0.18 + 0.03 * ap))
    for pb in P:
        if eh_dedo(pb.name, 'Left'):
            d = (pb.tail - pb.head).normalized()
            el = (P['LeftHandMiddle1'].head - P['LeftHand'].head).normalized(); lg = P['LeftHandIndex1'].head - P['LeftHandPinky1'].head
            pl = (eli := el.cross(lg)).normalized()                             # palma esquerda = +(eixo×larg) (espelho)
            ax = d.cross(pl)
            if ax.length > 1e-4: girar_em(pb, ax, math.radians(10))
    bpy.context.view_layer.update()
    lm = P['RightHand'].matrix @ M_lata_mao; lata_m.append(lm.copy())
    if a > 0.99: med['boca'].append(((lm.translation + lm.to_3x3().col[2] * (H / 2)) - (P['Head'].matrix @ BOCA_H)).length)
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
        med['joelho'].append(math.degrees((P[l + 'Leg'].head - P[l + 'UpLeg'].head).angle(P[l + 'Foot'].head - P[l + 'Leg'].head)))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_beber')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_beber'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros + [quadros[0]]):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
for f, m in enumerate(lata_m + [lata_m[0]]):
    lata.matrix_world = arm.matrix_world @ m @ Matrix.Scale(lata.scale[0], 4)
    lata.keyframe_insert('location', frame=f); lata.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, N - 1; sc.frame_set(0)
loc, rot, _ = M_lata_mao.decompose()
json.dump({'osso': 'RightHand', 'pos': list(loc), 'rot_wxyz': list(rot), 'altura_m_aqui': H, 'altura_esqueleto_m': ALTURA},
          open(r'D:/Pipa Verse/Pipa-Verse/tools/animacao/gestos/lata_encaixe.json', 'w'), indent=1)
# lata no rosto? (malha avaliada nos quadros do gole)
pior = 0.0
for fq in (70, 80, 100, 108):
    sc.frame_set(fq); bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    for ob in (corpo, rosto_m):
        ev = ob.evaluated_get(dg); me = ev.to_mesh()
        inv = (arm.matrix_world @ lata_m[fq]).inverted(); Mw = ob.matrix_world
        mao_w = arm.matrix_world @ P['RightHand'].head
        for v in me.vertices:
            vw = Mw @ v.co
            if (vw - mao_w).length < 0.12: continue                      # a própria mão que segura
            p = inv @ vw
            if abs(p.z) < H / 2:
                pior = max(pior, R - math.hypot(p.x, p.y))
        ev.to_mesh_clear()
sc.frame_set(0)
print(f"lata no rosto/corpo: entrada máx {max(0, pior)*1000:.1f} mm | abertura–boca no gole {min(med['boca'])*100:.1f}–{max(med['boca'])*100:.1f} cm | mão fora do alcance {med['alcance']*100:.1f} cm")
print(f"pés: deslizamento {med['desliza']*1000:.1f} mm | tornozelo {min(med['torn']):+.1f}…{max(med['torn']):+.1f}° | joelho {min(med['joelho']):.0f}–{max(med['joelho']):.0f}°")
print("ação gesto_beber:", N, "q")

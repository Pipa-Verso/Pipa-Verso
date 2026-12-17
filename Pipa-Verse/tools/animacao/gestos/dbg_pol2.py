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
centro = W + eixo * centro_e + palma * (R + 0.015) + larg * 0.015   # lata 1,5 cm para o lado do polegar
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
CNT = {'tot': 0, 'dist': 0, 'alt': 0, 'ok': 0, 'dentro_min': 9}
import itertools
for opos, giro, flex in itertools.product(range(-80, 81, 10), range(-120, 121, 15), range(-30, 121, 10)):
        pol2(giro, flex, opos)
        tp = ponta('Thumb'); dt = dist_eixo(tp)
        CNT['tot'] += 1
        if not (R + 0.003 <= dt <= R + 0.012): continue
        CNT['dist'] += 1                     # ponta encostando (polpa 0,3–1,2 cm)
        if abs((tp - centro).dot(Zl)) > H / 2 - 0.008: continue
        CNT['alt'] += 1          # ponta na lateral da lata, não por cima da tampa
        dentro = 0.0
        for k, u in ((2, 0.5), (3, 0.0), (3, 0.5)):                          # metade de fora do polegar (a base encosta na lata de propósito)
            pb = P[f'RightHandThumb{k}']
            p = pb.head.lerp(ponta('Thumb') if k == 3 else pb.tail, u)
            if abs((p - centro).dot(Zl)) < H / 2: dentro = max(dentro, (R + 0.007) - dist_eixo(p))
        alt = abs((tp - centro).dot(Zl) - (P['RightHandIndex2'].head - centro).dot(Zl))
        CNT['dentro_min'] = min(CNT['dentro_min'], dentro)
        if dentro > 0.003: continue
        CNT['ok'] += 1
        nota = max(0.0, dentro) * 50 - ang_volta(tp) / 180.0 + alt * 5 + abs(dt - (R + 0.006)) * 20
        if melhor_p is None or nota < melhor_p[0]: melhor_p = (nota, giro, flex, ang_volta(tp), dentro, opos)
print('CNT', CNT)

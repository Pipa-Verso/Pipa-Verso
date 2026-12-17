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
    r = (q.to_matrix() @ m.to_3x3()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def girar_seg(pb, filho, novo):
    m = pb.matrix.copy(); atual = (P[filho].head - pb.head).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def girar_em(pb, eixo, ang):
    m = pb.matrix.copy(); q = Quaternion(eixo.normalized(), ang)
    r = (q.to_matrix() @ m.to_3x3()).to_4x4(); r.translation = m.translation; pb.matrix = r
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
DOBRA = {'Index': (26, 62, 34), 'Middle': (32, 72, 38), 'Ring': (34, 74, 38), 'Pinky': (36, 74, 36)}
eixo, palma, larg = mao_ref(); W = P['RightHand'].head.copy()
Zc = palma; Yc = larg; Xc = Yc.cross(Zc)                       # Xc = −eixo: +X é o lado do pulso/polegar, −X o lado das pontas dos dedos
q0 = {pb.name: pb.rotation_quaternion.copy() for pb in P if pb.name.startswith('RightHand')}
alvo_z = 0.0045 + 0.006


def local(p):  # ponto no referencial da mão alinhado ao celular (origem no punho)
    v = p - W; return Vector((v.dot(Xc), v.dot(Yc), v.dot(Zc)))


def curvar(mult):
    for n, q in q0.items(): P[n].rotation_quaternion = q
    bpy.context.view_layer.update()
    for dedo, angs in DOBRA.items():
        for k, a in zip((1, 2, 3), angs):
            pb = P[f'RightHand{dedo}{k}']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
            if ax.length > 1e-4: girar_em(pb, ax, math.radians(a * mult))


def entra(M, dedos, pular_ponta_pol=True):
    inv = M.inverted(); pior = 0.0; onde = None
    for d in dedos:
        for k in (1, 2, 3):
            pb = P[f'RightHand{d}{k}']
            for u in (0.0, 0.5, 1.0):
                if pular_ponta_pol and d == 'Thumb' and k == 3 and u == 1.0: continue
                p = inv @ pb.head.lerp(pb.tail, u)
                fora = max(abs(p.x) - 0.0383, abs(p.y) - 0.075, abs(p.z) - 0.0045) - 0.007
                if -fora > pior: pior = -fora; onde = (pb.name, u)
    return pior, onde


def pose_pol(lat, sobe, dobra):
    """lat: gira o polegar no plano da tela; sobe: falange proximal sobe por fora da borda; dobra: falange distal desce sobre a tela."""
    for k in (1, 2, 3): P[f'RightHandThumb{k}'].rotation_quaternion = q0[f'RightHandThumb{k}']
    bpy.context.view_layer.update()
    girar_em(P['RightHandThumb1'], palma, math.radians(lat))
    pb = P['RightHandThumb2']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
    if ax.length > 1e-4: girar_em(pb, ax, math.radians(sobe))
    pb = P['RightHandThumb3']; d = (pb.tail - pb.head).normalized(); ax = d.cross(palma)
    if ax.length > 1e-4: girar_em(pb, ax, math.radians(-dobra))



for mult in (1.0,):
    curvar(mult)
    for k in (1, 2, 3): P[f'RightHandThumb{k}'].rotation_quaternion = q0[f'RightHandThumb{k}']
    bpy.context.view_layer.update()
    for d in ('Index', 'Middle', 'Pinky', 'Thumb'):
        print(d, [tuple(round(c*100, 1) for c in local(P[f'RightHand{d}{k}'].head)) for k in (1, 2, 3)], "ponta", tuple(round(c*100, 1) for c in local(P[f'RightHand{d}3'].tail)))
    costas = max(local(P[f'RightHand{d}{k}'].head).z for d in ('Index', 'Middle', 'Ring', 'Pinky') for k in (1, 2)) + 0.008
    t2 = local(P['RightHandThumb2'].head); print("costas", round(costas*100, 2), "t2", tuple(round(c*100,1) for c in t2))
    for folga in (0.004, 0.016):
        cx = t2.x - folga - 0.0383
        c = W + Xc * cx + Yc * (t2.y * 0.3) + Zc * (costas + 0.0045)
        M = Matrix((Xc, Yc, Zc)).transposed().to_4x4(); M.translation = c
        print("folga", folga, "entra dedos", entra(M, ('Index', 'Middle', 'Ring', 'Pinky')))
arm.animation_data.action = bpy.data.actions.get('gesto_celular')

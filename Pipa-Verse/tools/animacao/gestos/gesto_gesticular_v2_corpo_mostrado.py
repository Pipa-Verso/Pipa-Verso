# Gesto GESTICULAR conversando (08/10/2026). Ação "gesto_gesticular" no esqueleto Genies, 120 q (4 s) em LOOP (1º = último).
# Base: repouso Genies com braços abaixados (igual ao aceno aprovado). Pose de conversa: cotovelos perto do corpo, antebraços à
# frente na altura da cintura, palmas meio viradas para dentro/cima, dedos relaxados (curvos). Por cima, os "eventos" da fala
# (McNeill: batidas pequenas no ritmo da fala + gesto de mão aberta "então, né?"), alternando as mãos, com a mão atrasada em relação
# ao antebraço (punho solto), cabeça acenando nas batidas e o tronco girando de leve para a mão ativa.
# Calcula com a ação desligada e grava no fim (Blender 5: view_layer.update reavalia a ação ligada).
import bpy, math
from mathutils import Vector, Quaternion

N = 120
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def sino(f, c, meia):
    d = (f - c) / meia
    return 0.5 * (1 + math.cos(math.pi * d)) if abs(d) < 1 else 0.0


def girar_para(pb, novo):
    m = pb.matrix.copy(); atual = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3()).to_4x4(); r.translation = m.translation; pb.matrix = r
    bpy.context.view_layer.update()


def girar_seg(pb, filho, novo):
    """gira o osso para o segmento cabeça→cabeça do FILHO apontar em novo (no Genies a ponta da coxa não fica no joelho)."""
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


# ---- roteiro da fala (quadros): batidas (meia-largura 5 q) e mãos abertas (meia-largura 13 q); 'D' direita, 'E' esquerda
BATIDAS = [('D', 20, 0.8), ('D', 30, 0.6), ('A', 46, 0.7), ('E', 74, 0.6), ('D', 86, 0.9), ('D', 95, 0.7), ('D', 103, 0.5)]
ABRIR = [('D', 38, 1.0), ('E', 62, 0.85), ('A', 112, 0.0)]


def batida(lado, f):
    v = 0.0
    for l, c, a in BATIDAS:
        if l == lado or l == 'A':
            for k in (-N, 0, N): v += a * sino(f, c + k, 5.0)
    return v


def abrir(lado, f):
    v = 0.0
    for l, c, a in ABRIR:
        if l == lado or l == 'A':
            for k in (-N, 0, N): v += a * sino(f, c + k, 13.0)
    return v


def respirar(f): return math.sin(f / N * 2 * math.pi)            # 1 ciclo por loop (4 s ≈ 15/min)


if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
# repouso: pés (ficam plantados) e comprimentos das pernas
for pb in P:
    pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
bpy.context.view_layer.update()
PE0 = {l: P[l + 'Foot'].matrix.copy() for l in ('Right', 'Left')}
PERNA = {l: ((P[l + 'Leg'].head - P[l + 'UpLeg'].head).length, (P[l + 'Foot'].head - P[l + 'Leg'].head).length) for l in ('Right', 'Left')}
TORN0 = {l: math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) for l in ('Right', 'Left')}


def peso_lado(f):
    # +1 = peso na perna direita; troca de apoio 1× por loop, com patamares (gente fica num apoio e depois troca)
    x = math.sin(2 * math.pi * f / N - 0.6); return math.tanh(2.4 * x) / math.tanh(2.4)


def ik_perna(l, fwd):
    S = P[l + 'UpLeg'].head.copy(); T = PE0[l].translation.copy(); l1, l2 = PERNA[l]
    d = min((T - S).length, l1 + l2 - 1e-4); dv = (T - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d); h = math.sqrt(max(0.0, l1 * l1 - a * a))
    pp = fwd - dv * fwd.dot(dv); pp.normalize()
    E = S + dv * a + pp * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', E - S); girar_seg(P[l + 'Leg'], l + 'Foot', T - P[l + 'Leg'].head)
    m = PE0[l].copy(); m.translation = P[l + 'Foot'].head.copy(); P[l + 'Foot'].matrix = m     # pé plano como no repouso
    bpy.context.view_layer.update()


med = {'desliza': 0.0, 'torn': [], 'joelho': []}
quadros = []; pulsos = {'D': [], 'E': []}; corpo_min = 9.0
for f in range(N):
    for pb in P:
        pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    up, right, fwd = ref()
    ativo = max(-1, min(1, (abrir('D', f) + batida('D', f)) - (abrir('E', f) + batida('E', f))))
    enf = max(batida('D', f), batida('E', f)); ab = max(abrir('D', f), abrir('E', f)); apoio = peso_lado(f)
    # quadril: desliza para a perna de apoio, abaixa um pouco, cai do lado da perna solta, gira para a mão ativa
    mh = P['Hips'].matrix.copy()
    mh.translation = mh.translation + right * (0.028 * apoio) - up * (0.003 + 0.004 * abs(apoio))   # 1 cm já dobraria o joelho ~20°; 3–7 mm ≈ joelho destravado + fwd * (0.006 * enf)
    P['Hips'].matrix = mh; bpy.context.view_layer.update()
    girar_em(P['Hips'], fwd, math.radians(-3.0) * apoio)
    girar_em(P['Hips'], up, math.radians(-2.5) * ativo)
    # pernas: IK com o pé plantado
    for l in ('Right', 'Left'): ik_perna(l, fwd)
    # coluna: compensa a inclinação do quadril (ombros quase nivelados), gira mais para a mão ativa,
    # inclina para a frente nas batidas e um pouco para trás ao abrir a mão; respira
    girar_em(P['Spine'], fwd, math.radians(1.6) * apoio)
    girar_em(P['Spine1'], fwd, math.radians(1.4) * apoio)
    girar_em(P['Spine1'], up, math.radians(-4.0) * ativo)
    girar_em(P['Spine1'], right, math.radians(-3.5) * enf + math.radians(2.0) * ab)
    girar_em(P['Spine2'], right, math.radians(1.2) * respirar(f))
    up, right, fwd = ref()
    # ombros sobem ao abrir a mão ("sei lá, né?")
    girar_em(P['RightShoulder'], fwd, math.radians(-6) * ab)
    girar_em(P['LeftShoulder'], fwd, math.radians(6) * ab)
    for lado, s in (('Right', 1.0), ('Left', -1.0)):
        L = 'D' if s > 0 else 'E'
        b = batida(L, f); a = abrir(L, f)
        b_atr = batida(L, f - 3); a_atr = abrir(L, f - 4)
        # braço: perto do corpo; abrir afasta o cotovelo 10°
        db = (-up * 0.93 + right * (0.14 * s) + fwd * 0.18).normalized()
        db = Quaternion(fwd, math.radians(-10 * s) * a) @ db
        girar_para(P[lado + 'Arm'], db)
        # antebraço: à frente, um pouco para fora e acima da horizontal; batida = desce e volta (gira no eixo lateral);
        # abrir = gira para fora (eixo vertical) e sobe
        da = (fwd * 0.92 + right * (0.22 * s) - up * 0.06).normalized()   # mãos na altura da cintura
        da = Quaternion(right, math.radians(-14) * b * s * s) @ da
        da = Quaternion(up, math.radians(-32 * s) * a) @ da
        da = Quaternion(right, math.radians(8) * a) @ da
        girar_para(P[lado + 'ForeArm'], da)
        # palma: para dentro e um pouco para cima; abrir = palma para cima (supinação)
        eixo = (P[lado + 'Hand'].head - P[lado + 'ForeArm'].head).normalized()
        larg = P[lado + 'HandIndex1'].head - P[lado + 'HandPinky1'].head
        palma = -eixo.cross(larg).normalized() * s   # palma real (conferido: no aceno aprovado ela fica de frente)
        alvo = (-right * s * (0.75 - 0.45 * a) + up * (0.45 + 0.6 * a)).normalized()
        ap = alvo - eixo * alvo.dot(eixo); pl = palma - eixo * palma.dot(eixo)
        if ap.length > 1e-4 and pl.length > 1e-4:
            ap.normalize(); pl.normalize()
            ang = math.atan2(eixo.dot(pl.cross(ap)), pl.dot(ap))
            for n, fr in (('ForeArmTwist1Bind', 0.25), ('ForeArmTwist2Bind', 0.5), ('ForeArmTwist3Bind', 0.75)):
                if lado + n in P: girar_em(P[lado + n], eixo, ang * fr)
            girar_em(P[lado + 'Hand'], eixo, ang)
        # punho solto: a mão vem atrás do antebraço
        girar_em(P[lado + 'Hand'], right, math.radians(10) * max(-1, min(1, b_atr - b)) * s * s)
        girar_em(P[lado + 'Hand'], up, math.radians(-8 * s) * max(-1, min(1, a_atr - a)))
        # dedos relaxados: curvam em direção à palma (menos quando a mão abre)
        eixo = (P[lado + 'Hand'].head - P[lado + 'ForeArm'].head).normalized()
        larg = P[lado + 'HandIndex1'].head - P[lado + 'HandPinky1'].head
        palma = -eixo.cross(larg).normalized() * s   # palma real (conferido: no aceno aprovado ela fica de frente)
        for dedo, curva in (('Index', 10), ('Middle', 13), ('Ring', 15), ('Pinky', 17), ('Thumb', 0)):
            for k in (1, 2, 3):
                n = f'{lado}Hand{dedo}{k}'
                if n not in P: continue
                d = (P[n].tail - P[n].head).normalized(); ax = d.cross(palma)
                if ax.length > 1e-4: girar_em(P[n], ax, math.radians(curva * (1 - 0.5 * a)))
    # cabeça: acena nas batidas (pequeno) e inclina para o lado do gesto aberto
    bt = max(batida('D', f - 1), batida('E', f - 1))
    girar_em(P['Head'], right, math.radians(4) * bt)
    girar_em(P['Head'], fwd, math.radians(3) * (abrir('E', f) - abrir('D', f)) - math.radians(1.5) * apoio)
    girar_em(P['Head'], up, math.radians(7) * math.sin(2 * math.pi * f / N + 1.2))          # olha um pouco para os lados
    # medidas: pés não deslizam; tornozelo dentro da LEI; joelho
    for l in ('Right', 'Left'):
        med['desliza'] = max(med['desliza'], (P[l + 'Foot'].head - PE0[l].translation).length)
        med['torn'].append(math.degrees((P[l + 'Foot'].head - P[l + 'Leg'].head).angle(P[l + 'Foot'].tail - P[l + 'Foot'].head)) - TORN0[l])
        med['joelho'].append(math.degrees((P[l + 'Leg'].head - P[l + 'UpLeg'].head).angle(P[l + 'Foot'].head - P[l + 'Leg'].head)))
    bpy.context.view_layer.update()
    for lado, L in (('Right', 'D'), ('Left', 'E')):
        w = P[lado + 'Hand'].head.copy(); pulsos[L].append(w)
        # mão não pode entrar no corpo: distância ao eixo do tronco (Hips→Spine2) menos raio aproximado
        a0, a1 = P['Hips'].head, P['Spine2'].head; seg = a1 - a0
        t = max(0.0, min(1.0, (w - a0).dot(seg) / seg.length_squared)); corpo_min = min(corpo_min, (w - (a0 + seg * t)).length)
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_gesticular')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_gesticular'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros + [quadros[0]]):                       # q120 = q0 → loop sem salto
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, N - 1; sc.frame_set(0)
for L in ('D', 'E'):
    pts = pulsos[L] + [pulsos[L][0]]
    v = [(pts[i + 1] - pts[i]).length for i in range(N)]
    print(f"pulso {L}: maior deslocamento por quadro {max(v)*100:.1f} cm; salto no loop {v[-1]*100:.2f} cm")
print(f"mão–eixo do tronco mínimo {corpo_min*100:.1f} cm (tronco ~12 cm de raio)")
print(f"pés: deslizamento máx {med['desliza']*1000:.1f} mm | tornozelo vs repouso {min(med['torn']):+.1f}…{max(med['torn']):+.1f}° (LEI: +20/-35) | joelho dobra {min(med['joelho']):.0f}–{max(med['joelho']):.0f}°")
print("ação gesto_gesticular:", N, "q")

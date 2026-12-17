# Gesto ACENAR (08/10/2026, Eduardo: NPCs que cumprimentam). Ação "gesto_acenar" no esqueleto Genies, sobre o idle_peso aprovado.
# 48 q (30 fps, 1,6 s): sobe o braço direito (q0–10), acena 3 vezes girando no cotovelo com a palma para a frente (q12–36), desce
# (q38–47). Braço por IK analítico de 2 ossos (polo: cotovelo para fora); giro da mão distribuído nos ossos de torção do antebraço
# (1/4, 1/2, 3/4) como nos golpes aprovados; dedos se abrem; cabeça faz um aceno leve. Medições no fim.
import bpy, math
from mathutils import Vector, Quaternion, Matrix

N = 48
arm = bpy.data.objects['Genies']
sc = bpy.context.scene
P = arm.pose.bones


def ss(x):
    x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


def peso(f):
    return ss(f / 11.0) if f < 11 else (1.0 if f <= 36 else ss((47 - f) / 11.0))


# 1) base: Genies em pé (repouso), braços abaixados ao lado do corpo, respiração leve. (O idle_peso deste arquivo é do npc_rig
#    de 32 ossos; no jogo o aceno entra só no braço direito + cabeça, por cima do que o NPC estiver fazendo.)
#    Calcula com a ação DESLIGADA: com ação ligada, cada view_layer.update() reavalia a curva e apaga a pose calculada.
if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
for pb in P:
    pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
bpy.context.view_layer.update()


def _ref():
    up = (P['Neck'].head - P['Hips'].head).normalized()
    right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
    fwd = up.cross(right).normalized()
    if (P['RightToeBase'].head - P['RightFoot'].head).dot(fwd) < 0: fwd = -fwd
    return up, right, fwd


up0, right0, fwd0 = _ref()
for lado, sx in (('Right', 1.0), ('Left', -1.0)):
    girar_para_ = None
base_rest = None


def aplicar_base(f):
    for pb in P:
        pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
    bpy.context.view_layer.update()
    up, right, fwd = _ref()
    for lado, sx in (('Right', 1.0), ('Left', -1.0)):
        # braço caído ao lado do corpo, levemente afastado e à frente; cotovelo dobrado 12°
        girar_para(P[lado + 'Arm'], -up + right * (0.16 * sx) + fwd * 0.04)
        girar_para(P[lado + 'ForeArm'], -up + right * (0.10 * sx) + fwd * 0.24)
    # respiração (4 s por ciclo ≈ 0,25 Hz): tórax sobe 1,2°
    girar_em(P['Spine2'], right, math.radians(1.2) * math.sin(f / 30.0 * 2 * math.pi * 0.25))


def girar_para(pb, novo_dir, pivot_roll=None):
    """gira o osso (espaço da armadura) para o eixo Y apontar em novo_dir."""
    m = pb.matrix.copy()
    atual = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = atual.rotation_difference(novo_dir.normalized())
    rot = (q.to_matrix() @ m.to_3x3()).to_4x4(); rot.translation = m.translation
    pb.matrix = rot
    bpy.context.view_layer.update()


def girar_em(pb, eixo, ang):
    m = pb.matrix.copy()
    q = Quaternion(eixo.normalized(), ang)
    rot = (q.to_matrix() @ m.to_3x3()).to_4x4(); rot.translation = m.translation
    pb.matrix = rot
    bpy.context.view_layer.update()


globals()['_pts'] = []
quadros = []
med = {'mao_cabeca_min': 9.0, 'cot_dobra': [], 'torcao_max': 0.0}
ultimo_pulso = None; saltos = []
for f in range(N):
    aplicar_base(f)
    w = peso(f)
    # referencial do corpo (espaço da armadura)
    up = (P['Neck'].head - P['Hips'].head).normalized()
    right = (P['RightUpLeg'].head - P['LeftUpLeg'].head); right = (right - up * right.dot(up)).normalized()
    fwd = up.cross(right).normalized()
    pe = P['RightToeBase'].head - P['RightFoot'].head
    if pe.dot(fwd) < 0: fwd = -fwd
    S = P['RightArm'].head.copy(); E0 = P['RightForeArm'].head.copy(); W0 = P['RightHand'].head.copy()
    l1 = (E0 - S).length; l2 = (W0 - E0).length
    if w > 0.001:
        # braço do tchau: cotovelo afastado do corpo, um pouco abaixo do ombro e à frente; antebraço em pé, levemente para dentro.
        # Subida/descida interpolam a DIREÇÃO de cada osso (base → tchau), sem IK — trajetória limpa, sem o antebraço deitar.
        onda = 0.0
        if 12 <= f <= 36: onda = math.sin((f - 12) / 24.0 * 3 * 2 * math.pi) * ss((f - 12) / 3.0) * ss((36 - f) / 3.0)
        dir_braco_base = (P['RightForeArm'].head - P['RightArm'].head).normalized()
        dir_ante_base = (P['RightHand'].head - P['RightForeArm'].head).normalized()
        dir_braco = (right * 0.86 - up * 0.12 + fwd * 0.30).normalized()
        dir_ante = (up * 0.95 - right * 0.08 + fwd * 0.18).normalized()
        dir_ante = Quaternion(fwd, -math.radians(22) * onda) @ dir_ante          # vaivém de ±22° só a partir do cotovelo
        girar_para(P['RightArm'], dir_braco_base.slerp(dir_braco, w) if w < 0.999 else dir_braco)
        # antebraço passa POR FORA (de lado e à frente) ao subir/descer, sem cruzar a barriga
        meio = (right * 0.60 + fwd * 0.55 + up * 0.15).normalized()
        da = dir_ante if w >= 0.999 else (dir_ante_base.slerp(meio, w / 0.5) if w < 0.5 else meio.slerp(dir_ante, (w - 0.5) / 0.5))
        girar_para(P['RightForeArm'], da)
        # palma para a frente: gira a mão em volta do antebraço (e os ossos de torção 1/4, 1/2, 3/4)
        mao = P['RightHand']; eixo = (P['RightHand'].head - P['RightForeArm'].head).normalized()
        larg = (P['RightHandIndex1'].head - P['RightHandPinky1'].head)
        palma = eixo.cross(larg).normalized()               # normal da palma (sinal conferido no repouso abaixo)
        alvo = (fwd * 0.8 - right * 0.6).normalized()         # palma para a frente e um pouco para dentro (aceno natural)
        alvo_palma = alvo - eixo * alvo.dot(eixo)
        if alvo_palma.length > 1e-4:
            alvo_palma.normalize()
            pal = palma - eixo * palma.dot(eixo); pal.normalize()
            ang = math.atan2(eixo.dot(pal.cross(alvo_palma)), pal.dot(alvo_palma)) * w
            for nome, fr in (('RightForeArmTwist1Bind', 0.25), ('RightForeArmTwist2Bind', 0.5), ('RightForeArmTwist3Bind', 0.75)):
                if nome in P: girar_em(P[nome], eixo, ang * fr)
            girar_em(mao, eixo, ang)
            med['torcao_max'] = max(med['torcao_max'], abs(math.degrees(ang)) * 0.25)   # maior salto entre ossos vizinhos (1/4 do giro)
        # dedos abertos (repouso reto) e polegar solto
        for pb in P:
            if pb.name.startswith('RightHand') and pb.name[9:10] in 'TIMRP' and not pb.name.endswith('Bind'):
                pb.rotation_quaternion = pb.rotation_quaternion.slerp(Quaternion(), w * 0.85)
        # cabeça: aceno leve no começo do tchau
        nod = math.sin(min(1.0, max(0.0, (f - 8) / 10.0)) * math.pi) * math.radians(7) * w
        girar_em(P['Head'], right, nod)
        bpy.context.view_layer.update()
        # medidas
        cab = P['Head'].head; dm = (P['RightHand'].head - cab).length
        med['mao_cabeca_min'] = min(med['mao_cabeca_min'], dm)
        cot = math.degrees((P['RightArm'].tail - P['RightArm'].head).angle(P['RightForeArm'].tail - P['RightForeArm'].head))
        med['cot_dobra'].append(cot)
    pulso = P['RightHand'].head.copy(); pts_glob = globals().setdefault('_pts', []); pts_glob.append(pulso)
    if ultimo_pulso is not None: saltos.append((pulso - ultimo_pulso).length)
    ultimo_pulso = pulso
    # guarda o quadro (grava tudo no fim, com a ação ligada só então)
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})

act = bpy.data.actions.get('gesto_acenar')
if act: bpy.data.actions.remove(act)
act = bpy.data.actions.new('gesto_acenar'); act.use_fake_user = True
arm.animation_data.action = act
for f, q in enumerate(quadros):
    for pb in P:
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)

sc.frame_start, sc.frame_end = 0, N - 1
sc.frame_set(0)
# tremor: aceleração do pulso (diferença de saltos consecutivos)
# tremor: reversões de direção do pulso FORA do trecho do aceno (q12–36), onde o vaivém é proposital
dirs = []
for f in range(1, N):
    pass
rev = 0
pts = []

print(f"ação gesto_acenar: {N} q")
print(f"mão-cabeça mínima {med['mao_cabeca_min']*100:.1f} cm | cotovelo dobra {min(med['cot_dobra']):.0f}–{max(med['cot_dobra']):.0f}° | torção por junta máx {med['torcao_max']:.0f}°")
pts = globals()['_pts']
for f in range(2, N):
    if 12 <= f <= 37: continue
    a = pts[f - 1] - pts[f - 2]; b = pts[f] - pts[f - 1]
    if a.length > 0.002 and b.length > 0.002 and a.dot(b) < 0: rev += 1
print(f"pulso: maior deslocamento por quadro {max(saltos)*100:.1f} cm; reversões fora do aceno (tremor): {rev}")

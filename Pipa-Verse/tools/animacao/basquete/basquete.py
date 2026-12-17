# FUTEBOL v2 (13/10/2026) — roteirizado por ÂNGULOS ARTICULARES reais (design/research/biomecanica_futebol.md), não por
# posições de pé "no olho". Perna de chute = cinemática direta (quadril flex/abd/rot, joelho, tornozelo por fase); perna de apoio
# = IK no pé plantado com a FLEXÃO DO JOELHO como alvo (26° ao pisar → 42° no impacto); pelve retrai→protrai; tronco recua e
# inclina para o lado oposto; braço oposto abduzido/estendido → flexiona; bola NASCE onde o peito do pé passa no impacto.
# Sinais dos eixos calibrados com tools/animacao/biomecanica.py (13/10): quadril_flex + em volta de RIGHT; abd + em volta de
# −FWD (dir.) / +FWD (esq.); rot. externa + em volta do eixo da coxa (dir.) / − (esq.); joelho flexão em volta de −RIGHT;
# tornozelo plantar + em volta de RIGHT; coluna/pescoço flexão em volta de −RIGHT; ombro flex + RIGHT, abd + em volta de −FWD (dir.).
# Conferências dentro: Biomecanica (todas as juntas), tornozelo, tremor, apoio sem deslizar, coxa×corpo (a cada 3 q), fotos.
import bpy, math, bmesh, os
from mathutils import Vector, Quaternion, Matrix
from mathutils.bvhtree import BVHTree
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
LIMITES.update({'umero_rot': (-70, 90), 'torcao_ForeArmTwist1': (0, 36), 'torcao_ForeArmTwist2': (0, 36), 'torcao_ForeArmTwist3': (0, 36), 'torcao_Hand': (0, 36)})   # 15/10: juntas do braço medidas no gerador
ACAO = globals().get("ACAO", "bq_drible_parado")
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\fotos"; os.makedirs(PASTA, exist_ok=True)
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones; CORPO = bpy.data.objects['Default']; W = arm.matrix_world


def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def upd(): bpy.context.view_layer.update()
def PH(b): return W @ P[b].head
def PT(b): return W @ P[b].tail
def rad(d): return math.radians(d)


def girar_em(pb, eixo, ang):
    m = pb.matrix.copy(); q = Quaternion(eixo.normalized(), ang)
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r; upd()


def girar_seg(pb, filho, novo):
    m = pb.matrix.copy(); atual = (P[filho].head - pb.head).normalized()
    q = atual.rotation_difference(novo.normalized())
    r = (q.to_matrix() @ m.to_3x3().normalized()).to_4x4(); r.translation = m.translation; pb.matrix = r; upd()


def zerar():
    for pb in P:
        pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    upd()


def cr(keys, f, i=1):
    ks = [(k[0], k[i]) for k in keys]
    if f <= ks[0][0]: return ks[0][1]
    if f >= ks[-1][0]: return ks[-1][1]
    for j in range(len(ks) - 1):
        if ks[j][0] <= f <= ks[j + 1][0]: break
    p0 = ks[max(0, j - 1)]; p1 = ks[j]; p2 = ks[j + 1]; p3 = ks[min(len(ks) - 1, j + 2)]
    t = (f - p1[0]) / (p2[0] - p1[0])
    m1 = (p2[1] - p0[1]) / max(1e-6, (p2[0] - p0[0])) * (p2[0] - p1[0]); m2 = (p3[1] - p1[1]) / max(1e-6, (p3[0] - p1[0])) * (p2[0] - p1[0])
    if abs(p1[1] - p2[1]) < 1e-9: m1 = m2 = 0.0
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * p1[1] + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2[1] + (t3 - t2) * m2


# ---------------------------------------------------------------- repouso, referencial, biomecânica
if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
for o in ("Celular", "Lata"):
    ob = bpy.data.objects.get(o)
    if ob: ob.hide_set(True)
zerar(); bio = Biomecanica(arm); FWD, RIGHT, UP = (Vector(v) for v in bio.ax0)
UP = Vector((0, 0, 1)); FWD = (FWD - UP * FWD.dot(UP)).normalized(); RIGHT = FWD.cross(UP).normalized()
if RIGHT.dot(PH('RightUpLeg') - PH('LeftUpLeg')) < 0: RIGHT = -RIGHT
ALTURA = (PT('Head') - PH('RightToeBase')).z + 0.02; ESC = ALTURA / 1.70
CHAO = min(PH('LeftToeBase').z, PH('RightToeBase').z) - 0.012 * ESC
ORIG = Vector((PH('Hips').x, PH('Hips').y, CHAO)); H0 = PH('Hips').z - CHAO
ANK0 = {l: PH(l + 'Foot').z - CHAO for l in ('Right', 'Left')}
PE0 = {l: (PH(l + 'ToeBase') - PH(l + 'Foot')) for l in ('Right', 'Left')}
RF = {l: P[l + 'Foot'].matrix.to_3x3().normalized() for l in ('Right', 'Left')}
LPERNA = {l: ((PH(l + 'Leg') - PH(l + 'UpLeg')).length, (PH(l + 'Foot') - PH(l + 'Leg')).length) for l in ('Right', 'Left')}
JQ = {l: PH(l + 'UpLeg') - PH('Hips') for l in ('Right', 'Left')}      # articulação do quadril em relação ao osso Hips (repouso)
R_BOLA = 0.11 * ESC
def torn_real(l):
    """Ângulo do tornozelo em relação ao repouso, + = ponta para BAIXO (plantar), − = ponta para cima (dorsiflexão)."""
    s_ = (PH(l + 'Leg') - PH(l + 'Foot')).normalized(); f_ = (PH(l + 'ToeBase') - PH(l + 'Foot')).normalized()
    return math.degrees(s_.angle(f_)) - TORNR[l]
TORNR = {l: 0.0 for l in ('Right', 'Left')}; TORNR = {l: math.degrees((PH(l + 'Leg') - PH(l + 'Foot')).normalized().angle((PH(l + 'ToeBase') - PH(l + 'Foot')).normalized())) for l in ('Right', 'Left')}
# calibração do sentido: girar o pé em volta de RIGHT por +10° abaixa a ponta?
_m = P['RightFoot'].matrix.copy(); _z0 = PH('RightToeBase').z
_q = Quaternion(RIGHT, rad(10)); _r = (_q.to_matrix() @ _m.to_3x3().normalized()).to_4x4(); _r.translation = _m.translation; P['RightFoot'].matrix = _r; upd()
SINAL_PLANTAR = 1.0 if PH('RightToeBase').z < _z0 else -1.0
P['RightFoot'].matrix = _m; upd()
print("sentido plantar em volta de RIGHT:", SINAL_PLANTAR)
LAT = {l: PH(l + 'Foot').dot(RIGHT) - ORIG.dot(RIGHT) for l in ('Right', 'Left')}       # pés no repouso (lateral)
print(f"altura {ALTURA:.2f} m (ESC {ESC:.3f}) | quadril {H0:.3f} | perna {sum(LPERNA['Right']):.3f} | bola Ø{2*R_BOLA*100:.1f} cm")


def mundo(fwd, lat, alt): return ORIG + FWD * (fwd * ESC) + RIGHT * (lat * ESC) + UP * (alt * ESC)   # metros de adulto (1,70 m)


def eixos_pelve():
    """Eixos da pelve atual (frente, direita, cima) a partir do osso Hips."""
    D = (W @ P['Hips'].matrix).to_3x3().normalized() @ bio.R0['Hips'].inverted()
    return (D @ FWD).normalized(), (D @ RIGHT).normalized(), (D @ UP).normalized()


def perna_fk(l, flex, abd, rot, joelho, torn, torn_lat=0.0):
    """Perna por ângulos (graus): quadril flexão/abdução/rotação externa, joelho flexão, tornozelo plantar(+)."""
    fp, rp, upp = eixos_pelve(); s = 1 if l == 'Right' else -1
    girar_em(P[l + 'UpLeg'], rp, rad(flex + 4.8))                 # repouso do rig tem −4,8° (extensão): compensa
    girar_em(P[l + 'UpLeg'], -fp * s, rad(abd))
    eixo_coxa = (PH(l + 'Leg') - PH(l + 'UpLeg')).normalized()
    girar_em(P[l + 'UpLeg'], eixo_coxa * s, rad(rot))
    lat_coxa = (fp.cross(eixo_coxa)); lat_coxa = (rp - eixo_coxa * rp.dot(eixo_coxa)).normalized()
    girar_em(P[l + 'Leg'], -lat_coxa, rad(joelho))
    eixo_can = (PH(l + 'Foot') - PH(l + 'Leg')).normalized(); lat_can = (lat_coxa - eixo_can * lat_coxa.dot(eixo_can)).normalized()
    girar_em(P[l + 'Foot'], lat_can * SINAL_PLANTAR, rad(torn))
    if abs(torn_lat) > 1e-3: girar_em(P[l + 'Foot'], eixo_can, rad(torn_lat) * s)


def ik2(a, b, c, alvo, polo):
    A, B, C = PH(a), PH(b), PH(c); la = (B - A).length; lb = (C - B).length
    d = alvo - A; dist = min(d.length, (la + lb) * 0.995); n = d.normalized()
    ca = max(-1.0, min(1.0, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    girar_seg(P[a], b, n * la * ca + pp * la * sa); girar_seg(P[b], c, A + n * dist - PH(b))
    return (PH(c) - alvo).length


def pe_apoio(l, ponto, calcanhar=0.0, yaw_g=0.0, polo_fora=0.08):
    """Pé de apoio: tornozelo em 'ponto' (metros de adulto, alt = acima da altura de repouso do tornozelo); pé no chão, virado yaw_g;
    'calcanhar' (graus) levanta o calcanhar (ponta no chão)."""
    fora = RIGHT if l == 'Right' else -RIGHT
    qy = Quaternion(UP, rad(-yaw_g)); qp = Quaternion(qy @ RIGHT, rad(calcanhar) * SINAL_PLANTAR)
    torn = (ponto + UP * ANK0[l] + PE0[l]) - (qp @ qy) @ PE0[l]      # ponta do pé fixa; o tornozelo gira em volta dela
    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', torn, PH(l + 'UpLeg') + FWD * 0.6 + fora * polo_fora + UP * 0.2)
    m = P[l + 'Foot'].matrix.copy(); r = ((qp @ qy).to_matrix() @ RF[l]).to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
    return e


def dist_joelho(l, flex):
    """Distância quadril→tornozelo (m) para uma flexão de joelho (graus)."""
    a, b = LPERNA[l]; return math.sqrt(a * a + b * b + 2 * a * b * math.cos(rad(flex)))


def braco_fk(l, flex, abd, cot, rot_umero=0.0):
    """Braço por ângulos ANATÔMICOS no referencial do peito (15/10: a versão antiga girava em eixos fixos e o braço ia para o lado):
    flexão (+ à frente; 90 = horizontal à frente, 180 = para cima), abdução (+ para fora), cotovelo flexão,
    rot_umero (+ = rotação externa do úmero). O cotovelo dobra só no plano da dobradiça do esqueleto (braco_dir)."""
    fc, rc, uc = eixos_peito(); out = rc if l == 'Right' else -rc
    qa = Quaternion((-uc).cross(out).normalized(), rad(abd)); qf = Quaternion((-uc).cross(fc).normalized(), rad(flex))
    d = (qf @ qa) @ (-uc); ant = (qf @ qa) @ fc                     # direção do braço e a FRENTE do braço com o úmero neutro
    ant = Quaternion(d, rad(rot_umero) * (-1 if l == 'Right' else 1)) @ ant
    braco_dir(l, d, d.cross(ant), cot)


def dedos_relaxados():
    for lado in ('Right', 'Left'):
        eixo = (PH(lado + 'HandMiddle1') - PH(lado + 'Hand')).normalized(); larg = PH(lado + 'HandIndex1') - PH(lado + 'HandPinky1')
        palma = (-eixo.cross(larg) * (1 if lado == 'Right' else -1)).normalized()
        for d in ('Index', 'Middle', 'Ring', 'Pinky'):
            for k in (1, 2, 3):
                pb = P[f'{lado}Hand{d}{k}']; dd = (PT(pb.name) - PH(pb.name)).normalized(); ax = dd.cross(palma)
                if ax.length > 1e-4: girar_em(pb, ax, rad(14))


def tronco(flex, lat, rot, pesc_flex=0.0):
    """Coluna (3 ossos) por ângulos totais: flexão + à frente, lateral + para a DIREITA, rotação + ombro direito para trás."""
    fp, rp, upp = eixos_pelve()
    for b, w in (('Spine', 0.4), ('Spine1', 0.35), ('Spine2', 0.25)):
        girar_em(P[b], -rp, rad(flex * w)); girar_em(P[b], fp, rad(lat * w)); girar_em(P[b], upp, rad(rot * w))


def olhar(alvo_dir):
    atual = (PH('Head') - PH('Neck')).normalized()
    fc = (W @ P['Spine2'].matrix).to_3x3().normalized() @ bio.R0['Spine2'].inverted() @ FWD
    q = fc.normalized().rotation_difference(alvo_dir.normalized()); ang = min(q.angle, rad(42))   # pescoço: no máximo 42° (lei 50)
    girar_em(P['Neck'], q.axis, ang * 0.4); girar_em(P['Head'], q.axis, ang * 0.6)


def bola_obj():
    ob = bpy.data.objects.get('Bola')
    if ob is None:
        me = bpy.data.meshes.new('Bola'); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('Bola', me); sc.collection.objects.link(ob)
        mat = bpy.data.materials.new('Bola_capotao'); mat.diffuse_color = (0.9, 0.9, 0.88, 1); me.materials.append(mat)
    ob.hide_set(False); ob.hide_viewport = False; ob.scale = (R_BOLA,) * 3; ob.rotation_mode = 'QUATERNION'
    if ob.animation_data: ob.animation_data_clear()
    return ob


def peito_do_pe(l):
    """Ponto do peito do pé (dorso, 60 % do tornozelo à ponta, 3 cm acima da linha do osso)."""
    a, b = PH(l + 'Foot'), PH(l + 'ToeBase'); n = (b - a).normalized(); cima = (UP - n * UP.dot(n)).normalized()
    return a + (b - a) * 0.6 + cima * 0.03 * ESC



def quadril_de_apoio(L, torn, joelho, hips_xy=None, lat=0.0, fwd=0.0):
    """Articulação do quadril do lado L a partir do tornozelo plantado e da flexão do joelho; ou por inclinação (lat/fwd, graus)
    ou pela posição horizontal desejada do quadril (hips_xy, mundo)."""
    dq = dist_joelho(L, joelho)
    if hips_xy is not None:
        h = hips_xy - torn; h.z = 0.0
        v = math.sqrt(max(0.0, dq * dq - h.length_squared)); return torn + h + UP * v
    dirq = (UP + RIGHT * math.tan(rad(lat)) + FWD * math.tan(rad(fwd))).normalized(); return torn + dirq * dq


def pousar(l, alvo, w):
    """Mistura a perna livre (FK) para pousar o pé no chão em 'alvo' (mundo, tornozelo)."""
    if w <= 0: return
    atual = PH(l + 'Foot'); fora = RIGHT if l == 'Right' else -RIGHT
    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', atual.lerp(alvo, w), PH(l + 'UpLeg') + FWD * 0.6 + fora * 0.08 + UP * 0.2)
    mF = P[l + 'Foot'].matrix.copy(); r = RF[l].to_4x4(); r.translation = mF.translation
    rr = mF.to_quaternion().slerp(r.to_quaternion(), w).to_matrix().to_4x4(); rr.translation = mF.translation; P[l + 'Foot'].matrix = rr; upd()


def pelve(jq, L, yaw, tilt, plat):
    Rp = Quaternion(UP, rad(-yaw)) @ Quaternion(RIGHT, rad(-tilt)) @ Quaternion(FWD, rad(-plat))
    m = P['Hips'].matrix.copy(); m.translation = W.inverted() @ (jq - Rp @ JQ[L]); P['Hips'].matrix = m; upd()
    girar_em(P['Hips'], UP, rad(-yaw)); girar_em(P['Hips'], RIGHT, rad(-tilt)); girar_em(P['Hips'], FWD, rad(-plat))



# ================================================================ BASQUETE — movimentos por ângulos (design/research/biomecanica_basquete.md)
# Cabeçalho = tools/animacao/futebol/futebol2.py (pelve a partir da perna de apoio, pernas por FK, braços por FK, tronco, olhar).
# Mãos NA BOLA por IK + medição da pele (≤ 5 mm, nunca dentro). ACOES (global) = lista de movimentos; fotos por fase.
ACOES = globals().get("ACOES", ["bq_drible_parado"])
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\fotos"; os.makedirs(PASTA, exist_ok=True)
Wi = W.inverted(); G = 9.81; FPS = 30
R_B = 0.12 * ESC; ARO_Z = 3.05 * ESC; ARO_FWD = 4.2 * ESC; ARO_R = 0.225 * ESC
OMB = PH('RightArm').z - CHAO; PEITO = PH('Spine2').z - CHAO; LBR = (PH('RightForeArm') - PH('RightArm')).length + (PH('RightHand') - PH('RightForeArm')).length
MAO = {}
for l, s_ in (('Right', 1.0), ('Left', -1.0)):
    e = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); lg = PH(l + 'HandIndex1') - PH(l + 'HandPinky1')
    pa = (-e.cross(lg) * s_).normalized(); lg = (lg - e * lg.dot(e) - pa * lg.dot(pa)).normalized()
    Rm = (W @ P[l + 'Hand'].matrix).to_3x3().normalized().inverted()
    MAO[l] = dict(e=Rm @ e, l=Rm @ lg, p=Rm @ pa, sinal=1.0 if (pa.cross(e)).dot(lg) > 0 else -1.0)
GRP = {gr.index: gr.name for gr in CORPO.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else '' for v in CORPO.data.vertices]
VMAO = {l: [i for i, dn in enumerate(DONO) if dn.startswith(l + 'Hand')] for l in ('Right', 'Left')}
print(f"bola Ø{2*R_B*100:.1f} cm | aro {ARO_Z:.2f} m a {ARO_FWD:.2f} m | ombro {OMB:.3f} peito {PEITO:.3f} braço {LBR:.3f}")


# ---------------------------------------------------------------- BRAÇO E MÃO SEM TORCER (15/10/2026, lei dos membros)
# Neste esqueleto a pele do braço segue SÓ os ossos *TwistNBind* (Arm/ForeArm/Hand não têm peso). Girar a mão sozinha
# torcia a pele do punho como papel de bala (102–180° medidos). Agora: giro do antebraço separado do dobrar do punho,
# limitado ao humano e repartido em ForeArmTwist1/2/3 (1/4, 1/2, 3/4); cotovelo só na dobradiça; úmero medido.
Wi3 = W.to_3x3().normalized().inverted()
def rot_w(b): return (W @ P[b].matrix).to_3x3().normalized()
def set_rot_w(b, R):
    mm = W @ P[b].matrix; M = R.to_4x4(); M.translation = mm.translation; P[b].matrix = Wi @ M; upd()
def girar_w(b, q): set_rot_w(b, q.to_matrix() @ rot_w(b))


def eixos_peito():
    D = rot_w('Spine2') @ bio.R0['Spine2'].inverted()
    return (D @ FWD).normalized(), (D @ RIGHT).normalized(), (D @ UP).normalized()


SUP = {'Right': 1.0, 'Left': -1.0}                  # supinação = giro + em volta do eixo cotovelo→mão (dir.), − (esq.)
TOR_LIM = (-75.0, 80.0)                             # pronação / supinação a partir do repouso (palma para baixo = neutro)
PUNHO_LIM = 65.0; DESVIO_LIM = 10.0
BRACO0 = {}
for l in ('Right', 'Left'):
    a0 = (PH(l + 'ForeArm') - PH(l + 'Arm')).normalized(); f0 = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized()
    h0 = a0.cross(f0)
    if h0.length < 1e-3: h0 = a0.cross(FWD)
    BRACO0[l] = dict(hinge=rot_w(l + 'Arm').inverted() @ h0.normalized(), la=(PH(l + 'ForeArm') - PH(l + 'Arm')).length,
                     lb=(PH(l + 'Hand') - PH(l + 'ForeArm')).length, ant=rot_w(l + 'Arm').inverted() @ (f0 - a0 * f0.dot(a0)).normalized())
TWB = ('ForeArmTwist1Bind', 'ForeArmTwist2Bind', 'ForeArmTwist3Bind'); TWF = (0.25, 0.5, 0.75)
TORCAO = {}                                         # por lado: giro do antebraço aplicado (graus), punho flex/desvio, úmero


def braco_dir(l, d, h, cot):
    """Braço na direção d, dobradiça do cotovelo no eixo h (⊥ d), cotovelo dobrado 'cot' graus. Zera braço/antebraço/mão/twist antes."""
    for b in ('Arm', 'ForeArm', 'Hand') + TWB: P[l + b].rotation_quaternion = (1, 0, 0, 0)
    upd(); d = d.normalized()
    a = (PH(l + 'ForeArm') - PH(l + 'Arm')).normalized(); girar_w(l + 'Arm', a.rotation_difference(d))
    hc = rot_w(l + 'Arm') @ BRACO0[l]['hinge']; hc = (hc - d * hc.dot(d)).normalized(); hp = (h - d * h.dot(d))
    if hp.length > 1e-4:
        hp.normalize(); ang = hc.angle(hp); girar_w(l + 'Arm', Quaternion(d, ang if hc.cross(hp).dot(d) > 0 else -ang))
    else: hp = hc
    fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized(); alvo = Quaternion(hp, rad(max(0.0, min(140.0, cot)))) @ d
    girar_w(l + 'ForeArm', fa.rotation_difference(alvo))
    # rotação do úmero em relação ao neutro (frente do braço = frente do peito girada junto com o braço)
    fc, rc, uc = eixos_peito(); out = rc if l == 'Right' else -rc
    neutro = (-uc).rotation_difference(d) @ fc; neutro = (neutro - d * neutro.dot(d))
    ant = rot_w(l + 'Arm') @ BRACO0[l]['ant']; ant = (ant - d * ant.dot(d))
    if neutro.length > 1e-3 and ant.length > 1e-3:
        r = math.degrees(neutro.angle(ant)) * (1 if neutro.cross(ant).dot(d) * (-1 if l == 'Right' else 1) > 0 else -1)
        TORCAO.setdefault(l, {})['umero'] = r


def braco_ik(l, alvo, polo):
    """Punho em 'alvo' com o cotovelo para o lado do 'polo'; resolve as posições e monta pela dobradiça (braco_dir)."""
    A = PH(l + 'Arm'); la, lb = BRACO0[l]['la'], BRACO0[l]['lb']
    dv = alvo - A; dist = max(0.05, min(dv.length, (la + lb) * 0.995)); n = dv.normalized()
    ca = max(-1.0, min(1.0, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    cot_p = A + n * la * ca + pp * la * sa; d = (cot_p - A).normalized(); fd = (A + n * dist - cot_p).normalized()
    h = d.cross(fd)
    if h.length < 1e-4: h = d.cross(pp)
    braco_dir(l, d, h.normalized(), math.degrees(d.angle(fd)))
    return (PH(l + 'Hand') - alvo).length


def mao_orientar(l, e_des, pa_des, so_palma=False):
    """Mão com os dedos para e_des e a palma para pa_des, DENTRO do humano: giro do antebraço em TOR_LIM, repartido nos Twist;
    punho flexão/extensão ≤ PUNHO_LIM e desvio ≤ DESVIO_LIM. Devolve o erro de orientação (graus) que sobrou."""
    for b in ('Hand',) + TWB: P[l + b].rotation_quaternion = (1, 0, 0, 0)
    for pb in P:                                        # 15/10: dedos zerados a cada chamada (antes a busca de contato dobrava 6× → garra)
        if pb.name.startswith(l + 'Hand') and pb.name != l + 'Hand': pb.rotation_quaternion = (1, 0, 0, 0)
    upd(); fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized(); Rc = rot_w(l + 'Hand'); m = MAO[l]
    e = e_des.normalized(); pa = (pa_des - e * pa_des.dot(e)).normalized(); lg = pa.cross(e).normalized() * m['sinal']
    Rn = Matrix((e, lg, pa)).transposed() @ Matrix((m['e'], m['l'], m['p'])).transposed().inverted()
    if so_palma:                                        # 15/10: só a PALMA manda (menor rotação); os dedos seguem o antebraço — sem pular de lado
        Rn = (Rc @ m['p']).normalized().rotation_difference(pa).to_matrix() @ Rc
    qd = (Rn @ Rc.inverted()).to_quaternion()
    if qd.w < 0: qd.negate()
    v = Vector((qd.x, qd.y, qd.z)); pj = fa * v.dot(fa)
    t = 2 * math.atan2(pj.dot(fa), qd.w)                                   # giro em volta do antebraço (rad, sinal do eixo fa)
    tsup = max(TOR_LIM[0], min(TOR_LIM[1], math.degrees(t) * SUP[l])); t = rad(tsup * SUP[l]); qt = Quaternion(fa, t)
    qs = qd @ Quaternion(fa, 2 * math.atan2(pj.dot(fa), qd.w)).inverted()   # o que sobra = dobrar o punho
    ax, ang = qs.to_axis_angle(); rv = ax * ang
    if ang > math.pi: rv = ax * (ang - 2 * math.pi)
    lg_t = (qt.to_matrix() @ Rc) @ m['l']; pa_t = (qt.to_matrix() @ Rc) @ m['p']
    fl = max(-rad(PUNHO_LIM), min(rad(PUNHO_LIM), rv.dot(lg_t))); dv = max(-rad(DESVIO_LIM), min(rad(DESVIO_LIM), rv.dot(pa_t)))
    rv2 = lg_t * fl + pa_t * dv; qs2 = Quaternion(rv2.normalized(), rv2.length) if rv2.length > 1e-6 else Quaternion()
    for b, fr in zip(TWB, TWF): girar_w(l + b, Quaternion(fa, t * fr))
    # o conferidor mede o punho nos eixos do osso ForeArm (sem o giro): reduz o dobrar até caber também na medida dele (≤ 28° lateral, ≤ 75°)
    ffa, rfa, _ = bio._frame(l + 'ForeArm'); sg = 1 if l == 'Right' else -1
    for esc in (1.0, 0.85, 0.7, 0.55, 0.4, 0.25, 0.1, 0.0):
        qe = Quaternion().slerp(qs2, esc); set_rot_w(l + 'Hand', (qe @ qt).to_matrix() @ Rc)
        hd = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); angp = math.degrees(fa.angle(hd)); db = hd - fa * fa.dot(hd)
        if db.length < 1e-6: break
        db.normalize()
        if abs(angp * db.dot(rfa) * sg) <= 28 and abs(angp * db.dot(ffa)) <= 75: break
    TORCAO.setdefault(l, {}).update(antebraco=tsup, punho=math.degrees(fl), desvio=math.degrees(dv))
    e_now = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized()
    return math.degrees(e_now.angle(e))


def torcao_par(a, b):
    """Giro (graus) do osso b em volta do próprio eixo em relação ao osso a, descontado o repouso (igual ao kb/torcao.py)."""
    ra = arm.data.bones[a].matrix_local.to_3x3().normalized(); rb = arm.data.bones[b].matrix_local.to_3x3().normalized()
    wa = rot_w(a); wb = rot_w(b); q = ((ra.inverted() @ rb).inverted() @ wa.inverted() @ wb).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180


def lim_ang(v, ref, graus):
    v = v.normalized(); ref = ref.normalized(); a = v.angle(ref)
    if a <= rad(graus): return v
    ex = ref.cross(v)
    return ref if ex.length < 1e-6 else Quaternion(ex.normalized(), rad(graus)) @ ref


def orientar_mao(l, eixo_n, palma_n):
    fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized()
    e = lim_ang(eixo_n, fa, 60); pa = (palma_n - e * palma_n.dot(e)).normalized(); lg = pa.cross(e).normalized() * MAO[l]['sinal']
    m = MAO[l]; Rn = Matrix((e, lg, pa)).transposed() @ Matrix((m['e'], m['l'], m['p'])).transposed().inverted()
    mm = P[l + 'Hand'].matrix.copy(); r = Rn.to_4x4(); r.translation = (W @ mm).translation; P[l + 'Hand'].matrix = Wi @ r; upd()


def palma_atual(l):
    e = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); lg = PH(l + 'HandIndex1') - PH(l + 'HandPinky1')
    return (-e.cross(lg) * (1 if l == 'Right' else -1)).normalized()


def dedos(l, pa, a1, a2, a3, polegar=(0, 0)):
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        for k, a in zip((1, 2, 3), (a1, a2, a3)):
            n = f'{l}Hand{d}{k}'; dd = (PT(n) - PH(n)).normalized(); ax = dd.cross(pa)
            if ax.length > 1e-4: girar_em(P[n], ax, rad(a))
    if polegar[0]: girar_em(P[l + 'HandThumb1'], pa, rad(-polegar[0] * MAO[l]['sinal']))
    for k in (2, 3):
        n = f'{l}HandThumb{k}'; dd = (PT(n) - PH(n)).normalized(); ax = dd.cross(pa)
        if ax.length > 1e-4 and polegar[1]: girar_em(P[n], ax, rad(polegar[1]))


CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)          # dobra dos dedos/polegar na bola (o passe usa a mão mais aberta)


def mao_na_bola(l, centro, n, dedos_dir, aj=0.0, polo=None, so_palma=False):
    """Palma na superfície da bola (n = do centro da bola para a palma); cotovelo para fora/trás; dedos abraçam a esfera."""
    n = n.normalized(); e = (dedos_dir - n * dedos_dir.dot(n)).normalized(); pa = -n
    pc = centro + n * (R_B + 0.004 + aj); punho = pc - e * 0.05 * ESC / 0.76 - pa * 0.012
    fora = RIGHT if l == 'Right' else -RIGHT
    err = braco_ik(l, punho, polo if polo is not None else PH(l + 'Arm') - FWD * 0.25 + fora * 0.45 - UP * 0.15)
    mao_orientar(l, e, pa, so_palma); dedos(l, palma_atual(l), *CURL_BOLA, polegar=POLEGAR_BOLA)
    return err


def contato_mao(l, centro):
    dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world
    dmin = min((Mc @ me.vertices[i].co - centro).length for i in VMAO[l]) - R_B
    CORPO.evaluated_get(dg).to_mesh_clear(); return dmin


AJ_PREV = {}
def mao_bola_contato(l, centro, n, dedos_dir, toca, cont, polo=None, so_palma=False, aj_fixo=None, janela=None):
    if aj_fixo is not None:                             # 15/10 (dribles novos): afastamento fixo durante o contato → a mão segue a bola sem pular
        mao_na_bola(l, centro, n, dedos_dir, aj_fixo, polo, so_palma); AJ_PREV[l] = aj_fixo
        if toca: cont[l] = contato_mao(l, centro)
        return
    """Mão na bola (ou no centro virtual): o ajuste de contato continua do quadro anterior (±1,5 mm/q) — sem salto/tremor."""
    aj0 = AJ_PREV.get(l, 0.0); aj = aj0; e_ik = mao_na_bola(l, centro, n, dedos_dir, aj, polo, so_palma)
    if toca and so_palma:                               # 15/10 (arremesso): busca do zero a cada quadro — menor afastamento sem pele dentro da bola
        lo, hi = -0.01, 0.12; c_hi = None
        if janela is not None: lo = max(lo, aj0 - janela[0]); hi = min(hi, aj0 + janela[1])   # busca perto do quadro anterior (sem pulo)
        for _ in range(11):                             # 11 passos: precisão < 0,1 mm
            md = (lo + hi) / 2; mao_na_bola(l, centro, n, dedos_dir, md, polo, so_palma); cm = contato_mao(l, centro)
            if cm >= 0.0005: hi = md; c_hi = cm
            else: lo = md
        aj = hi; mao_na_bola(l, centro, n, dedos_dir, aj, polo, so_palma); c = contato_mao(l, centro)
        if c > 0.006:                                       # distância irregular (um dedo entra antes de a palma chegar): varredura fina perto
            for k_ in range(1, 21):
                t_ = hi - 0.015 + 0.0015 * k_; mao_na_bola(l, centro, n, dedos_dir, t_, polo, so_palma); ct = contato_mao(l, centro)
                if 0.0005 <= ct <= 0.006: aj = t_; c = ct; break
            mao_na_bola(l, centro, n, dedos_dir, aj, polo, so_palma); c = contato_mao(l, centro)
        cont[l] = c; AJ_PREV[l] = aj; return
    if toca:
        for _ in range(5):
            c = contato_mao(l, centro)
            if -0.0005 <= c <= 0.006 or (c > 0.006 and e_ik > 0.004): break
            aj += 0.002 - c; e_ik = mao_na_bola(l, centro, n, dedos_dir, aj, polo, so_palma)   # modo antigo = EXATAMENTE o dos dribles aprovados (o limite que pus em 15/10 mudou o drible)
        cont[l] = c
    AJ_PREV[l] = aj


def braco_livre(l, flex, abd, cot, dedos_dir=None, palma=None, curl=(10, 12, 6)):
    braco_fk(l, flex, abd, cot)
    if dedos_dir is not None: mao_orientar(l, dedos_dir, palma if palma is not None else -(RIGHT if l == 'Right' else -RIGHT))
    dedos(l, palma_atual(l), *curl)


def pelve_livre(jq_pos, yaw, tilt, plat): pelve(jq_pos, 'Left', yaw, tilt, plat)


def voo(p0, alvo, T, t):
    d = alvo - p0; vxy = Vector((d.x, d.y, 0)) / T; vz = d.z / T + G * T / 2
    return p0 + vxy * t + UP * (vz * t - G * t * t / 2)


def objetos():
    ob = bpy.data.objects.get('BolaBasquete')
    if ob is None:
        me = bpy.data.meshes.new('BolaBasquete'); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('BolaBasquete', me); sc.collection.objects.link(ob)
        mat = bpy.data.materials.new('Bola_laranja'); mat.diffuse_color = (0.85, 0.40, 0.12, 1); me.materials.append(mat)
    ob.hide_set(False); ob.hide_viewport = False; ob.scale = (R_B,) * 3; ob.rotation_mode = 'QUATERNION'
    if ob.animation_data: ob.animation_data_clear()
    b2 = bpy.data.objects.get('Bola')
    if b2: b2.hide_set(True)
    if bpy.data.objects.get('Tabela') is None:
        me = bpy.data.meshes.new('Tabela'); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bm.to_mesh(me); bm.free()
        tb = bpy.data.objects.new('Tabela', me); sc.collection.objects.link(tb)
        tb.rotation_mode = 'QUATERNION'; tb.rotation_quaternion = FWD.to_track_quat('Y', 'Z')
        tb.scale = (1.80 * ESC, 0.03, 1.05 * ESC); tb.location = ORIG + FWD * (ARO_FWD + 0.375 * ESC) + UP * ((2.90 + 0.525) * ESC)
        me3 = bpy.data.meshes.new('Aro'); bm = bmesh.new(); anel = []
        for i in range(32):
            a = 2 * math.pi * i / 32; c = Vector((math.cos(a), math.sin(a), 0)); ring = []
            for j in range(8):
                b = 2 * math.pi * j / 8; ring.append(bm.verts.new(c + c * (0.035 * math.cos(b)) + Vector((0, 0, 0.035 * math.sin(b)))))
            anel.append(ring)
        for i in range(32):
            for j in range(8): bm.faces.new((anel[i][j], anel[(i + 1) % 32][j], anel[(i + 1) % 32][(j + 1) % 8], anel[i][(j + 1) % 8]))
        bm.to_mesh(me3); bm.free()
        aro = bpy.data.objects.new('Aro', me3); sc.collection.objects.link(aro); aro.scale = (ARO_R,) * 3; aro.location = ORIG + FWD * ARO_FWD + UP * ARO_Z
        for o, cor in ((tb, (0.9, 0.9, 0.9, 1)), (aro, (0.9, 0.3, 0.1, 1))):
            m = bpy.data.materials.new(o.name + '_mat'); m.diffuse_color = cor; o.data.materials.append(m)
    return ob


# ---------------------------------------------------------------- drible: física da bola (alturas em % da estatura, hábeis)
H_PEGA = 0.46 * ALTURA; H_SOLTA = 0.40 * ALTURA      # 15/10: Genies tem braço de criança (alcance)


V_SOLTA = 2.89; V_PEGA = 0.89                       # 15/10: calculados p/ o ciclo de 0,6 s: solta a 2,8 m/s para baixo, quica (e = 0,8) e
E_PISO = 0.80; DRB_T = 0.6                                        # chega na mão SUBINDO a 0,69 m/s (antes 1,75 m/s: a bola nem chegava na mão)


def bola_drible(u):
    """Batida de 18 q (0,6 s): pega em u=0 (bola subindo a V_PEGA), acompanha, empurra até u=0,39 (−V_SOLTA), cai, quica, sobe. → (z, toca)"""
    T = DRB_T; t = u * T
    if u < 0.39:                                   # contato: UMA curva de Hermite (pega subindo, empurra até −V_SOLTA)
        tc = 0.39 * T; x = u / 0.39; p0, p1 = H_PEGA, H_SOLTA; m0, m1 = V_PEGA * tc, -V_SOLTA * tc
        h00 = 2 * x ** 3 - 3 * x ** 2 + 1; h10 = x ** 3 - 2 * x ** 2 + x; h01 = -2 * x ** 3 + 3 * x ** 2; h11 = x ** 3 - x ** 2
        return h00 * p0 + h10 * m0 + h01 * p1 + h11 * m1, True
    t2 = t - 0.39 * T; v0 = V_SOLTA; z = H_SOLTA - v0 * t2 - 0.5 * G * t2 * t2
    if z > R_B: return z, False
    tq = (-v0 + math.sqrt(v0 * v0 + 2 * G * (H_SOLTA - R_B))) / G; vq = E_PISO * (v0 + G * tq); t3 = t2 - tq
    return R_B + vq * t3 - 0.5 * G * t3 * t3, False


def mao_espera(u):
    """Centro virtual sob a mão depois de soltar: Hermite único (sai a −V_SOLTA, freia, sobe e recebe a bola a +V_PEGA)."""
    x = max(0.0, min(1.0, (u - 0.39) / 0.61)); Tv = 0.61 * DRB_T; p0, p1 = H_SOLTA, H_PEGA; m0, m1 = -V_SOLTA * Tv * 0.35, V_PEGA * Tv
    return (2 * x ** 3 - 3 * x ** 2 + 1) * p0 + (x ** 3 - 2 * x ** 2 + x) * m0 + (-2 * x ** 3 + 3 * x ** 2) * p1 + (x ** 3 - x ** 2) * m1


def pos_abs(fwd, lat, alt): return ORIG + FWD * (fwd * ESC) + RIGHT * (lat * ESC) + UP * alt     # fwd/lat em metros de adulto, alt absoluto


# ================================================================ 1) DRIBLE PARADO (laço 36 q = 2 batidas; joelhos 42°, tronco 18°)
def pose_drible_parado(f, N):
    zerar(); t = f / N; sw = math.sin(2 * math.pi * t); u = (f % (N / 2)) / (N / 2)
    tL = mundo(0.03, -0.17, 0.0) + UP * ANK0['Left']; tR = mundo(0.04, 0.17, 0.0) + UP * ANK0['Right']
    jq = quadril_de_apoio('Left', tL, 38 + 3 * math.cos(4 * math.pi * t), hips_xy=mundo(-0.09, 0.03 * sw, 0.0))
    pelve(jq, 'Left', -8 + 3 * sw, 8, 2.5 * sw)
    tronco(23 + 1.5 * math.sin(4 * math.pi * t + 1), 2 * sw, 4 * sw)
    e = max(pe_apoio('Left', tL - UP * ANK0['Left'], 4 * max(0.0, sw)), pe_apoio('Right', tR - UP * ANK0['Right'], 4 * max(0.0, -sw)))
    braco_livre('Left', 35, 28, 70, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    zb, toca = bola_drible(u); bola = pos_abs(0.31, 0.30, zb)          # 15/10: bola mais à frente (antes 0,22 → punho no limite)
    cont = {}; nR = (UP * 0.92 - FWD * 0.35).normalized()
    mao_bola_contato('Right', bola if toca else pos_abs(0.31, 0.30, mao_espera(u)), nR, FWD + RIGHT * 0.15, toca, cont)
    olhar(FWD + UP * 0.05 + RIGHT * 0.2 * sw); return e, bola, cont


# ================================================================ 2) DRIBLE ANDANDO (laço 36 q = 2 passos, NO LUGAR / esteira; 1 batida por passo)
# 15/10: passada reescrita (a antiga trocava o pé de apoio aos saltos: pé pulava 19–48 cm num quadro). Cada pé faz um ciclo contínuo:
# apoio 60 % (vai para trás junto com o chão) + balanço 40 % (arco de 6,5 cm). Quadril por curva suave (desce no apoio duplo).
AND_PASSO = 0.44; AND_APOIO = 0.60; AND_JOELHO = 28.0
ESTEIRA = {'bq_drible_andando': AND_PASSO * ESC / (AND_APOIO * 36)}      # m/quadro que o chão "anda" (desconto no deslize e na prévia)


def pe_ciclo(l, p):
    """Posição (fwd, alt em m de adulto) e calcanhar (graus) do pé na fase p do ciclo dele."""
    if p < AND_APOIO:
        s_ = p / AND_APOIO; return AND_PASSO / 2 - AND_PASSO * s_, 0.0, 25 * ss((s_ - 0.55) / 0.45)
    s_ = (p - AND_APOIO) / (1 - AND_APOIO); m = -AND_PASSO * (1 - AND_APOIO) / AND_APOIO
    h00 = 2 * s_ ** 3 - 3 * s_ ** 2 + 1; h10 = s_ ** 3 - 2 * s_ ** 2 + s_; h01 = -2 * s_ ** 3 + 3 * s_ ** 2; h11 = s_ ** 3 - s_ ** 2
    x = h00 * (-AND_PASSO / 2) + h10 * m + h01 * (AND_PASSO / 2) + h11 * m
    return x, 0.065 * math.sin(math.pi * s_), cr([(0, 25), (0.25, 30), (0.55, 10), (0.8, -4), (1.0, 0)], s_)   # ponta p/ baixo depois de sair do chão


def pose_drible_andando(f, N):
    zerar(); t = f / N
    sway = -0.022 * math.cos(2 * math.pi * (t - 0.30))                         # quadril sobre o pé de apoio (esq. em t≈0,3)
    jq = quadril_de_apoio('Left', mundo(0.0, -0.11, 0.0) + UP * ANK0['Left'], AND_JOELHO, hips_xy=mundo(0.0, sway - 0.11 * 0, 0.0))
    jq = jq + UP * (0.012 * ESC * math.cos(4 * math.pi * (t - 0.30)))         # alto no meio do apoio, baixo no apoio duplo
    yaw = 5 * math.cos(2 * math.pi * t)                                        # pelve gira com a perna que vai à frente
    pelve(jq, 'Left', -8 + yaw, 9, 2.5 * math.cos(2 * math.pi * (t - 0.30)))
    tronco(22, -1.5 * math.cos(2 * math.pi * (t - 0.30)), -0.6 * yaw)            # postura atlética: tronco 20–30°
    e = 0.0
    for l, ph in (('Left', 0.0), ('Right', 0.5)):
        x, z, calc = pe_ciclo(l, (t + ph) % 1.0)
        e = max(e, pe_apoio(l, mundo(x, 0.11 if l == 'Right' else -0.11, z), calc))
    braco_livre('Left', 30 + 8 * math.cos(2 * math.pi * t), 26, 60, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    uu = ((f % (N // 2)) / (N // 2) + 0.25) % 1.0; zb, toca = bola_drible(uu); bola = pos_abs(0.31, 0.34, zb)   # 0,34: braço longe do peito
    cont = {}; nR = (UP * 0.88 - FWD * 0.45).normalized()
    mao_bola_contato('Right', bola if toca else pos_abs(0.31, 0.34, mao_espera(uu)), nR, FWD + RIGHT * 0.15, toca, cont)
    olhar(FWD + UP * 0.05); return e, bola, cont


# ================================================================ 3) ARREMESSO (48 q) — reescrito 15/10 (o antigo pulava o quadril na saída/pouso e a bola
# seguia alturas fixas: 29 tremores, mão 2,9 cm dentro da bola, braço no peito). Agora: quadril numa curva ÚNICA (desce, impulsiona,
# sai do chão com a velocidade certa, parábola real g = 9,81, pousa amortecendo); pés presos no chão (calcanhar sobe na impulsão,
# ponta toca primeiro no pouso); bola relativa ao OMBRO (sobe junto no salto): peito → bolso → ponto de armar → soltura logo após o pico.
ARR_SAI = 15; ARR_H = 0.25 * ESC; ARR_V0 = math.sqrt(2 * G * ARR_H); ARR_TAR = 2 * ARR_V0 / G      # salto, s no ar
ARR_POUSA = ARR_SAI + ARR_TAR * FPS; ARR_SOLTA = 22; ARR_CALC = 28.0; ARR_T0, ARR_T1 = 9, 15
ARR_TV = 0.95; ARR_SEGUE = 4.0; ARR_AMORT = 6; ARR_RECUO = 0.0; ARR_INCL = 0.0; ARO_W = ORIG + FWD * ARO_FWD + UP * ARO_Z            # 15/10: aro fixo no mundo (o arremesso de 3 recua o jogador, não o aro)


def arr_config(H, tv=0.95, segue=4.0, amort=6):
    """Salto do arremesso: H = altura (0 = lance livre, só sobe na ponta dos pés); tv = tempo de voo da bola até o aro;
    segue = quadros da finalização do braço depois da soltura."""
    global ARR_H, ARR_V0, ARR_TAR, ARR_POUSA, ARR_TV, ARR_SEGUE, ARR_AMORT
    ARR_H = H; ARR_TV = tv; ARR_SEGUE = segue; ARR_AMORT = amort
    if H > 0: ARR_V0 = math.sqrt(2 * G * H); ARR_TAR = 2 * ARR_V0 / G; ARR_POUSA = ARR_SAI + ARR_TAR * FPS
    else: ARR_V0 = 0.0; ARR_TAR = 0.0; ARR_POUSA = 26                   # lance livre: fica na ponta dos pés até o q26


def arr_recuo(f):
    """Fadeaway: (recuo do quadril, recuo dos pés) em m de adulto (+ = para trás). O corpo ganha velocidade para trás na impulsão,
    voa em velocidade constante (física) e freia no pouso; 0 no arremesso normal."""
    if ARR_RECUO <= 0 or ARR_H <= 0: return 0.0, 0.0
    v = ARR_RECUO / ARR_TAR; T9 = (ARR_SAI - 9) / FPS; d_s = v * T9 / 2
    if f <= 9: return 0.0, 0.0
    if f <= ARR_SAI: return herm(0.0, d_s, 0.0, v * T9, (f - 9) / (ARR_SAI - 9)), 0.0
    if f <= ARR_POUSA:
        t = (f - ARR_SAI) / FPS; x = min(1.0, t / (0.8 * ARR_TAR))         # termina o recuo aos 80% do voo: o pé desce só na vertical
        return d_s + v * t, (ARR_RECUO + d_s) * x * x * x * (x * (6 * x - 15) + 10)    # pés saem e pousam parados, embaixo do quadril
    x = min(1.0, (f - ARR_POUSA) / 12.0); return herm(d_s + ARR_RECUO, d_s + ARR_RECUO, v * 12 / FPS, 0.0, x), ARR_RECUO + d_s   # freia e volta sobre os pés


def herm(p0, p1, m0, m1, x):
    return (2 * x ** 3 - 3 * x ** 2 + 1) * p0 + (x ** 3 - 2 * x ** 2 + x) * m0 + (-2 * x ** 3 + 3 * x ** 2) * p1 + (x ** 3 - x ** 2) * m1


def arr_z(f, Z):
    """Altura da articulação do quadril esq. (mundo) no quadro f: curva contínua com a parábola do voo."""
    dt = 1.0 / FPS
    if f <= 9: return herm(Z['pe'], Z['baixo'], 0, 0, ss(f / 9.0) if False else f / 9.0)
    if ARR_H <= 0:                                                       # lance livre: estende até a ponta dos pés, segura e volta
        if f <= ARR_SOLTA: return herm(Z['baixo'], Z['ponta'], 0, 0, (f - 9) / (ARR_SOLTA - 9))
        if f <= ARR_POUSA: return Z['ponta']
        return herm(Z['ponta'], Z['pe'], 0, 0, min(1.0, (f - ARR_POUSA) / 8.0))      # desce junto com o calcanhar (senão o pé fica no ar)
    if f <= ARR_SAI: x = (f - 9) / (ARR_SAI - 9); return herm(Z['baixo'], Z['ext'], 0, ARR_V0 * (ARR_SAI - 9) * dt, x)
    if f <= ARR_POUSA: t = (f - ARR_SAI) * dt; return Z['ext'] + ARR_V0 * t - 0.5 * G * t * t
    if f <= ARR_POUSA + ARR_AMORT: x = (f - ARR_POUSA) / ARR_AMORT; return herm(Z['ext'], Z['amort'], -ARR_V0 * ARR_AMORT * dt, 0, x)
    x = min(1.0, (f - ARR_POUSA - ARR_AMORT) / (47 - ARR_POUSA - ARR_AMORT)); return herm(Z['amort'], Z['pe'], 0, 0, x)


def ossos_bracos():
    return [pb.name for pb in P if pb.name.startswith(('RightArm', 'LeftArm', 'RightForeArm', 'LeftForeArm', 'RightHand', 'LeftHand'))]


def pose_arremesso(f, N):
    if f == 0 and not _ARR.get('cap'): _ARR.clear()                # cada ação começa do zero (lance livre / de 3 usam este corpo)
    if ARR_T0 < f < ARR_T1 and 'A1' not in _ARR:          # a pose do fim da troca é calculada antes (depois o quadro f é refeito do zero)
        _ARR['cap'] = True; pose_arremesso(ARR_T1, N); _ARR.pop('cap')
    zerar(); k = lambda ks: cr(ks, f)
    tL = mundo(-0.02, -0.14, 0.0) + UP * ANK0['Left']; tR = mundo(0.02, 0.14, 0.0) + UP * ANK0['Right']
    hx = k([(0, -0.03), (9, -0.10), (ARR_SAI, -0.01), (int(ARR_POUSA), -0.01), (int(ARR_POUSA) + 6, -0.07), (47, -0.03)])
    sobe = PE0['Left'].length * math.sin(rad(ARR_CALC))
    Z = {'pe': quadril_de_apoio('Left', tL, 16, hips_xy=mundo(-0.03, 0, 0)).z, 'baixo': quadril_de_apoio('Left', tL, 46, hips_xy=mundo(-0.10, 0, 0)).z,
         'ext': quadril_de_apoio('Left', (tL + UP * sobe) if ARR_RECUO <= 0 else ((tL + PE0['Left']) - Quaternion(RIGHT, rad(ARR_CALC) * SINAL_PLANTAR) @ PE0['Left']),
                                 32, hips_xy=mundo(-0.01 - arr_recuo(ARR_SAI)[0], 0, 0)).z, 'amort': quadril_de_apoio('Left', tL, 36, hips_xy=mundo(-0.07, 0, 0)).z,   # fadeaway: tornozelo EXATO (o aprovado fica igual)
         'ponta': quadril_de_apoio('Left', tL + UP * sobe, 22, hips_xy=mundo(-0.01, 0, 0)).z}   # joelho 22°: o pé alcança o chão na ponta
    rq, rp = arr_recuo(f); hx -= rq
    jq = mundo(hx, 0, 0); jq.z = arr_z(f, Z)
    pelve(jq, 'Left', k([(0, 10), (ARR_SAI, 6), (ARR_SOLTA, 2), (47, 4)]), k([(0, 8), (9, 13), (ARR_SAI, 3), (int(ARR_POUSA), 3), (int(ARR_POUSA) + 6, 10), (47, 8)]), 0.0)
    incl = ARR_INCL * ss((f - 12) / 6.0) * (1 - ss((f - ARR_POUSA) / 10.0))      # fadeaway: tronco vai para trás no voo
    tronco(k([(0, 8), (9, 12), (ARR_SAI, 3), (ARR_SOLTA, 2), (int(ARR_POUSA), 3), (int(ARR_POUSA) + 6, 9), (47, 7)]) - incl, 0.0, k([(0, -6), (ARR_SAI, -4), (ARR_SOLTA, -1), (47, -2)]))
    # pés: no chão até a saída (calcanhar sobe na impulsão), no ar sobem com o corpo (ponta para baixo, joelhos encolhem um pouco), pousam ponta → calcanhar
    if ARR_H <= 0:                                                       # lance livre: calcanhar sobe até a soltura, desce depois
        h = 0.0; calc = ARR_CALC * ss((f - 10) / (ARR_SOLTA - 10)) if f <= ARR_POUSA else ARR_CALC * (1 - ss((f - ARR_POUSA) / 8.0))
    elif f <= ARR_SAI: calc = ARR_CALC * ss((f - 10) / (ARR_SAI - 10)); h = 0.0
    elif f < ARR_POUSA:
        t = (f - ARR_SAI) / FPS; h = ARR_V0 * t - 0.5 * G * t * t; calc = ARR_CALC + 4 * math.sin(math.pi * t / ARR_TAR) - 0.8 * ARR_INCL * math.sin(math.pi * t / ARR_TAR)
        h += 0.035 * ESC * min(1.0, ARR_TAR / 0.39) ** 2 * math.sin(math.pi * (f - ARR_SAI) / (ARR_POUSA - ARR_SAI))   # encolhe os pés (menos em salto curto: pouso sem tranco)
        h *= ss(t / 0.05)                                                # pés saem acelerando (~1,5 q); no pouso descem junto com o corpo                     # pés saem/chegam ao chão acelerando em ~2 q (o tornozelo estica), sem tranco
    else: h = 0.0; calc = ARR_CALC * (1 - ss((f - ARR_POUSA) / float(ARR_AMORT)))
    e = max(pe_apoio('Left', tL - UP * ANK0['Left'] + UP * h - FWD * (rp * ESC), calc), pe_apoio('Right', tR - UP * ANK0['Right'] + UP * h - FWD * (rp * ESC), calc))
    # bola relativa ao ombro direito (adulto m → mundo)
    S = PH('RightArm'); fc, rc, uc = eixos_peito()
    rel = lambda a, b, c: S + (fc * a + rc * b + uc * c) * ESC
    BK = [(0, (0.36, -0.15, -0.13)), (9, (0.38, -0.13, -0.16)), (12, (0.39, -0.10, 0.07)), (ARR_SAI, (0.33, -0.02, 0.42)), (19, (0.30, -0.01, 0.48)), (ARR_SOLTA, (0.26, 0.0, 0.57))]   # armar ACIMA da testa (antes na frente do rosto)   # armar acima da testa, no alcance
    if f <= ARR_SOLTA:
        bola = rel(*(cr([(q, v[0]) for q, v in BK], f), cr([(q, v[1]) for q, v in BK], f), cr([(q, v[2]) for q, v in BK], f)))
        if f == ARR_SOLTA: _ARR['P0'] = bola.copy()
    else:
        ALVO = ARO_W + UP * 0.02; bola = voo(_ARR['P0'], ALVO, ARR_TV, (f - ARR_SOLTA) / FPS)
    cont = {}
    if ARR_T0 < f < ARR_T1:                                 # 15/10: troca preparação → armar = mistura das poses PRONTAS dos braços (sem busca: sem tremor)
        x = (f - ARR_T0) / (ARR_T1 - ARR_T0); w = x * x * (2 - x)          # sai devagar da preparação e chega na velocidade da subida
        for nm in ossos_bracos(): P[nm].rotation_quaternion = _ARR['A0'][nm].slerp(_ARR['A1'][nm], w)
        upd(); e_m = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); pa_m = (rot_w('RightHand') @ MAO['Right']['p']).normalized()
        mao_orientar('Right', e_m, pa_m)                                     # repassa no limitador do punho (a mistura pode sair do limite)
        dedos('Right', palma_atual('Right'), 14, 16, 8, polegar=(22, 10))
        b0, b1 = _ARR['B0'], _ARR['B1']; bd = b0.normalized().slerp(b1.normalized(), w) * (b0.length * (1 - w) + b1.length * w)   # direção e distância (a reta cortava a esfera)
        bola = PH('RightHand') + rot_w('RightHand') @ bd
        pa_w = (rot_w('RightHand') @ MAO['Right']['p']).normalized()
        for _ in range(12):                                  # se a pele ainda entra, empurra a BOLA para fora pela palma (a mão não pula)
            if contato_mao('Right', bola) >= 0.0005: break
            bola = bola + pa_w * 0.002
        cont['Right'] = contato_mao('Right', bola)
        mao_bola_contato('Left', bola, (-rc * 0.95 + fc * 0.15 - uc * 0.15).normalized(), uc * 0.6 + fc * 0.6, True, cont,
                         polo=(PH('LeftArm') - rc * 0.45 - uc * 0.2 + fc * 0.1).lerp(PH('LeftArm') + fc * 0.35 - uc * 0.35, ss((f - 12) / 5.0)), so_palma=True)
        olhar((ARO_W - PH('Head')).normalized()); return e, bola, cont
    sg = ss((f - 9) / 9.0)                                 # troca atrás → embaixo da bola em 9 q (em 6 q o antebraço girava 110° de uma vez)
    poloR = (S - uc * 0.40 + rc * 0.35 - fc * 0.05).lerp(S + fc * 0.35 - uc * 0.35 + rc * 0.12, ss((f - 6) / 7.0))   # cotovelo vai p/ baixo da bola ANTES da palma girar     # cotovelo junto ao corpo → sob a bola
    if f <= ARR_SOLTA:
        # preparação: palma ATRÁS da bola (virada para a cesta); da impulsão em diante: mão sob a bola
        n_r = ((rc * 0.45 - fc * 0.75 - uc * 0.45) * (1 - sg) + (-fc * 0.70 - uc * 0.72) * sg).normalized()   # já começa trás-baixo: gira menos   # trás-lado → palma 45° p/ cima-frente
        mao_bola_contato('Right', bola, n_r, (uc + fc * 0.25).normalized() * (1 - sg) + (uc + fc * 0.6).normalized() * sg, True, cont, polo=poloR, so_palma=True)
        if f == ARR_SOLTA: _ARR['punhoR'] = PH('RightHand') - S
    else:
        # depois da soltura: o punho segue em frente e para cima (acompanhamento), segura até o pouso e desce — caminho contínuo
        p0 = _ARR['punhoR']; p1 = (fc * 0.36 + uc * 0.50 + rc * 0.02) * ESC; p2 = (fc * 0.28 + rc * 0.12 - uc * 0.40) * ESC
        a1 = ss((f - ARR_SOLTA) / ARR_SEGUE); a2 = ss((f - ARR_POUSA - 2) / 12.0) if f > ARR_POUSA + 2 else 0.0
        def arco(u, v, w_):                                  # direção por arco (slerp) e distância por mistura: o caminho não corta perto do rosto
            return u.normalized().slerp(v.normalized(), w_) * (u.length * (1 - w_) + v.length * w_)
        braco_ik('Right', S + arco(arco(p0, p1, a1), p2, a2), (S + fc * 0.35 - uc * 0.35 + rc * 0.12).lerp(S - uc * 0.4 + rc * 0.15 - fc * 0.1, a2))
        TORCAO.setdefault('Right', {})['alvo_dist'] = arco(arco(p0, p1, a1), p2, a2).length
        mao_orientar('Right', (fc * 0.55 - uc * 0.85) * (1 - a2) + (fc * 0.3 - uc) * a2, (fc * 0.3 - uc) * (1 - a2) + (-rc) * a2, so_palma=True)   # palma p/ baixo-frente (gooseneck)
        dedos('Right', palma_atual('Right'), 6, 8, 4)
    SL = PH('LeftArm')
    if f <= ARR_SOLTA - 2:
        mao_bola_contato('Left', bola, (-rc * 0.95 + fc * 0.15 - uc * 0.15).normalized(), uc * 0.6 + fc * 0.6, True, cont, polo=(SL - rc * 0.45 - uc * 0.2 + fc * 0.1).lerp(SL + fc * 0.35 - uc * 0.35, ss((f - 12) / 5.0)), so_palma=True)   # bola no alto: cotovelo esq. p/ frente-baixo (úmero 35–53°, medido)
        _ARR['punhoL'] = PH('LeftHand') - SL
        if f in (ARR_T0, ARR_T1):                           # guarda a pose dos braços e a bola no referencial da mão direita
            tag = '0' if f == ARR_T0 else '1'
            _ARR['A' + tag] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
            _ARR['B' + tag] = rot_w('RightHand').inverted() @ (bola - PH('RightHand'))
        if _ARR.get('cap'): return e, bola, cont
    else:
        q0 = _ARR['punhoL']; q1 = (fc * 0.18 - rc * 0.16 + uc * 0.34) * ESC; q2 = (fc * 0.16 - rc * 0.10 - uc * 0.44) * ESC
        a1 = ss((f - ARR_SOLTA + 2) / 5.0); a2 = ss((f - ARR_POUSA - 2) / 12.0) if f > ARR_POUSA + 2 else 0.0
        braco_ik('Left', SL + q0.lerp(q1, a1).lerp(q2, a2), (SL - rc * 0.45 - uc * 0.2 + fc * 0.1).lerp(SL - uc * 0.4 - rc * 0.15 - fc * 0.1, a2))
        mao_orientar('Left', (uc + fc * 0.3) * (1 - a2) + (fc * 0.4 - uc) * a2, -rc * (1 - a2) + rc * 0.6 * a2 + fc * 0.1, so_palma=True)
        dedos('Left', palma_atual('Left'), 6, 8, 4)
    olhar((ARO_W - PH('Head')).normalized()); return e, bola, cont


_ARR = {}



def pose_lance_livre(f, N):
    """Lance livre: o corpo do arremesso APROVADO sem salto — estende até a ponta dos pés e solta lá em cima."""
    arr_config(0.0, 1.0, 7.0)
    try: return pose_arremesso(f, N)
    finally: arr_config(0.25 * ESC, 0.95)


def pose_fadeaway(f, N):
    """Fadeaway: o corpo do arremesso APROVADO saltando ~35 cm para trás (velocidade constante no voo), tronco ~12° para trás."""
    global ARR_RECUO, ARR_INCL
    arr_config(0.25 * ESC, 1.0, 7.0, 8); ARR_RECUO = 0.35; ARR_INCL = 12.0       # salto do aprovado (pouso no mesmo instante do quadro)
    try: return pose_arremesso(f, N)
    finally: ARR_RECUO = 0.0; ARR_INCL = 0.0; arr_config(0.25 * ESC, 0.95)


def pose_arremesso_3(f, N):
    """Arremesso de 3 (6,75 m): o jogador recua 2,55 m; salto menor (mais força para a distância) e voo da bola mais longo."""
    global ORIG
    o = ORIG.copy(); ORIG = o - FWD * (2.55 * ESC); arr_config(0.21 * ESC, 1.15, 7.0, 8)
    try: return pose_arremesso(f, N)
    finally: ORIG = o; arr_config(0.25 * ESC, 0.95)


# ================================================================ 4) BANDEJA (48 q) — reescrita 15/10 com a estrutura do arremesso aprovado (a antiga: pé
# deslizando 61 cm, 19 tremores, mão 5 cm dentro da bola). Corrida PARA A FRENTE de verdade: apoio direito q0–8, apoio esquerdo
# (impulsão) q9–17 com joelho 21→46° (ISBS 2012), quadril numa curva contínua (sai do chão na velocidade certa, parábola g = 9,81),
# joelho direito sobe no voo (quadril ~90°, joelho ~90°), soltura no pico com o braço direito esticado, pouso nos dois pés.
BAN_SAI = 17; BAN_H = 0.22 * ESC; BAN_V0 = math.sqrt(2 * G * BAN_H); BAN_TAR = 2 * BAN_V0 / G
BAN_POUSA = BAN_SAI + BAN_TAR * FPS; BAN_SOLTA = 24; BAN_T0, BAN_T1 = 8, 21      # mistura começa com a bola parada junto ao corpo
BAN_X0 = ARO_FWD / ESC - 2.05                      # largada: a soltura acontece ~0,7 m antes do aro (metros de adulto)
BAN_VX = 0.04                                      # avanço no voo (m de adulto por quadro = 1,2 m/s)
_BAN = {}


def ban_x(f):
    """Avanço do quadril (m de adulto) no quadro f: corrida → freia na impulsão → voo → pouso e para."""
    if f <= 9: return herm(0.0, 0.58, 0.07 * 9, 0.052 * 9, f / 9.0)                     # freada espalhada pelas duas passadas
    if f <= BAN_SAI: return herm(0.58, 0.88, 0.052 * (BAN_SAI - 9), BAN_VX * (BAN_SAI - 9), (f - 9) / (BAN_SAI - 9))
    if f <= BAN_POUSA: return 0.88 + BAN_VX * (f - BAN_SAI)
    xp = 0.88 + BAN_VX * (BAN_POUSA - BAN_SAI); u = min(1.0, (f - BAN_POUSA) / 9.0)
    return herm(xp, xp + 0.12, BAN_VX * 9, 0.0, u)


def ban_z(f, Z):
    dt = 1.0 / FPS
    if f <= 13: return cr([(0, Z['k26']), (4, Z['k20']), (9, Z['k30']), (13, Z['k46'])], f)
    if f <= BAN_SAI: return herm(Z['k46'], Z['ext'], 0.0, BAN_V0 * (BAN_SAI - 13) * dt, (f - 13) / (BAN_SAI - 13))
    if f <= BAN_POUSA: t = (f - BAN_SAI) * dt; return Z['ext'] + BAN_V0 * t - 0.5 * G * t * t
    if f <= BAN_POUSA + 7: return herm(Z['ext'], Z['k40'], -BAN_V0 * 7 * dt, 0.0, (f - BAN_POUSA) / 7.0)
    return herm(Z['k40'], Z['k16'], 0.0, 0.0, min(1.0, (f - BAN_POUSA - 7) / (47 - BAN_POUSA - 7)))


def ban_arco(u, v, w_):
    return u.normalized().slerp(v.normalized(), w_) * (u.length * (1 - w_) + v.length * w_)


def ban_mao_esq(f, SL, fc, rc, uc):
    """Mão esquerda depois de largar a bola (q20): sobe para a frente/fora protegendo, desce depois do pouso — caminho contínuo."""
    q0 = _BAN['punhoL']; q1 = (fc * 0.30 - rc * 0.22 + uc * 0.18) * ESC; q2 = (fc * 0.16 - rc * 0.10 - uc * 0.44) * ESC
    a1 = ss((f - 19) / 5.0); a2 = ss((f - BAN_POUSA - 2) / 12.0) if f > BAN_POUSA + 2 else 0.0
    braco_ik('Left', SL + ban_arco(ban_arco(q0, q1, a1), q2, a2), (SL + fc * 0.35 - uc * 0.35).lerp(SL - uc * 0.4 - rc * 0.15 - fc * 0.1, a2))
    mao_orientar('Left', (uc + fc * 0.5) * (1 - a2) + (fc * 0.4 - uc) * a2, (fc * 0.8 + rc * 0.3) * (1 - a2) + rc * 0.6 * a2, so_palma=True)
    dedos('Left', palma_atual('Left'), 6, 8, 4)


def ban_esq_na_bola(f, bola, SL, fc, rc, uc, cont):
    mao_bola_contato('Left', bola, (-rc * 0.95 + fc * 0.15 - uc * 0.15).normalized(), uc * 0.6 + fc * 0.6, True, cont,
                     polo=(SL - rc * 0.45 - uc * 0.2 + fc * 0.1).lerp(SL + fc * 0.30 - uc * 0.35 - rc * 0.20, ss((f - 12) / 5.0)), so_palma=True)   # cotovelo esq. um pouco p/ fora (braço longe do peito)
    _BAN['punhoL'] = PH('LeftHand') - SL


def pe_segue_canela(l, w, plantar):
    """Mistura a orientação do pé (peso w) com 'pé alinhado à canela + plantar' — o tornozelo não fica dobrado no ar."""
    if w <= 0: return
    R_ap = rot_w(l + 'Foot'); P[l + 'Foot'].rotation_quaternion = (1, 0, 0, 0); upd()
    fp, rp, upp = eixos_pelve(); eixo_can = (PH(l + 'Foot') - PH(l + 'Leg')).normalized(); lat = (rp - eixo_can * rp.dot(eixo_can)).normalized()
    girar_em(P[l + 'Foot'], lat * SINAL_PLANTAR, rad(plantar)); R_ov = rot_w(l + 'Foot')
    set_rot_w(l + 'Foot', R_ap.to_quaternion().slerp(R_ov.to_quaternion(), min(1.0, w)).to_matrix())


EURO = 0.0                                          # 20/10: euro step = bandeja com os passos em zigue-zague (0 na bandeja aprovada)


def eu_lat(f):
    """Deslocamento lateral do quadril no euro step (m de adulto, + = direita): vai para a direita com o 1º passo, cruza para a esquerda no 2º."""
    if f <= 3: return 0.08 * ss(f / 3.0)
    return herm(0.08, -0.24, 0.0, 0.0, min(1.0, (f - 3) / 6.0))             # termina ANTES do pé esq. apoiar (q9): o joelho não é arrastado


def pose_euro_step(f, N):
    global EURO
    if f == 0: _BAN.clear()
    EURO = 1.0
    try: return pose_bandeja(f, N)
    finally: EURO = 0.0


def pose_bandeja(f, N):
    if BAN_T0 < f < BAN_T1 and 'A1' not in _BAN:            # pose do fim da troca calculada antes; o quadro f é refeito do zero
        _BAN['cap'] = True; pose_bandeja(BAN_T1, N); _BAN.pop('cap')
    zerar(); k = lambda ks: cr(ks, f)
    g0 = mundo(BAN_X0, -0.10, 0.0) + UP * ANK0['Left']; sobe = PE0['Left'].length * math.sin(rad(30))
    Z = {kk: quadril_de_apoio('Left', g0, v, hips_xy=mundo(BAN_X0, 0, 0)).z for kk, v in (('k26', 26), ('k20', 20), ('k30', 30), ('k46', 46), ('k40', 28), ('k16', 16))}
    Z['ext'] = quadril_de_apoio('Left', g0 + UP * sobe, 32, hips_xy=mundo(BAN_X0, 0, 0)).z
    xh = ban_x(f); jq = mundo(BAN_X0 + xh, EURO * eu_lat(f), 0); jq.z = ban_z(f, Z)
    pelve(jq, 'Left', k([(0, 6), (9, 10), (BAN_SAI, 4), (BAN_SOLTA, 2), (47, 3)]), k([(0, 10), (9, 12), (BAN_SAI, 5), (BAN_SOLTA, 3), (int(BAN_POUSA) + 6, 10), (47, 8)]), 0.0)
    tronco(k([(0, 12), (9, 15), (BAN_SAI, 8), (BAN_SOLTA, 4), (int(BAN_POUSA), 6), (int(BAN_POUSA) + 6, 12), (47, 8)]), EURO * k([(0, 0), (4, 6), (12, -8), (BAN_SAI, -4), (47, 0)]), k([(0, -4), (BAN_SAI, -2), (47, -1)]))
    xp = 0.88 + BAN_VX * (BAN_POUSA - BAN_SAI)                                   # quadril no pouso → pés pousam ao lado
    dt = 1.0 / FPS; tv = max(0.0, min(BAN_TAR, (f - BAN_SAI) * dt)); hv = BAN_V0 * tv - 0.5 * G * tv * tv     # altura do voo
    # ---- pé direito: apoio q0–8 → balanço até o joelho alto (q17) → segura → desce e pousa
    PR0 = mundo(BAN_X0 + 0.0, 0.10 + EURO * 0.10, 0.0); PRL = mundo(BAN_X0 + xp + 0.10, 0.10 - EURO * 0.24, 0.0)          # pousa À FRENTE do quadril (freia)
    if f <= 5: pr = PR0; cR = 25 * ss((f - 1) / 4.0)
    else:
        KD = jq + (FWD * 0.40 + RIGHT * 0.19 - UP * 0.42) * ESC - UP * ANK0['Right']     # joelho alto: pé sob o joelho, à frente
        if f <= BAN_SAI: u = ss((f - 5) / (BAN_SAI - 5)); pr = PR0.lerp(KD, u) + UP * (0.10 * ESC * math.sin(math.pi * u) + 0.04 * ESC * ss((f - 5) / 1.5) * (1 - u)); cR = 25 - 5 * u   # a ponta sai do chão já no 1º quadro
        elif f <= BAN_SOLTA:
            pr = KD; cR = 20
            if f == BAN_SOLTA: _BAN['KDs'] = KD - jq
        elif f < BAN_POUSA:
            u = ss((f - BAN_SOLTA) / (BAN_POUSA - BAN_SOLTA)); pr = (jq + _BAN['KDs']).lerp(PRL, u); cR = 20 + 5 * u
        else: pr = PRL; cR = 25 * (1 - ss((f - BAN_POUSA) / 6.0))
    # ---- pé esquerdo: balanço q0–9 → apoio/impulsão q9–17 → no ar atrás → vem à frente e pousa
    PL0 = mundo(BAN_X0 - 0.20, -0.10, 0.0); PL1 = mundo(BAN_X0 + 0.70, -0.10 - EURO * 0.20, 0.0); PLL = mundo(BAN_X0 + xp + 0.04, -0.10 - EURO * 0.24, 0.0)
    if f <= 9: u = herm(0.0, 1.0, 1.3, 0.0, f / 9.0); pl = PL0.lerp(PL1, u) + UP * (0.13 * ESC * (1 - (f / 9.0) ** 4)); cL = 10 * (1 - u)   # balanço: a ponta passa 5–10 cm acima do chão   # freia no fim do balanço: chega ao chão quase parado
    elif f <= BAN_SAI: pl = PL1; cL = 30 * ss((f - 10) / (BAN_SAI - 10))
    elif f < BAN_POUSA:
        t = (f - BAN_SAI) * dt; u = ss((f - BAN_SAI) / (BAN_POUSA - BAN_SAI))
        pl = PL1.lerp(PLL, u) + UP * (hv * ss(t / 0.05) + 0.05 * ESC * math.sin(math.pi * u)); cL = 30 - 5 * u
    else: pl = PLL; cL = 25 * (1 - ss((f - BAN_POUSA) / 6.0))
    e = max(pe_apoio('Right', pr, cR), pe_apoio('Left', pl, cL))
    # no ar o pé segue a CANELA (ponta para baixo), não o chão — com transição de 3 q ao sair e antes de pousar
    fim = lambda q: 1 - ss((f - (BAN_POUSA - 3)) / 3.0)
    if 5 < f < BAN_POUSA: pe_segue_canela('Right', ss((f - 5) / 3.0) * fim(f), 18)
    if BAN_SAI < f < BAN_POUSA: pe_segue_canela('Left', ss((f - BAN_SAI) / 3.0) * fim(f), 22)
    if f < 9: pe_segue_canela('Left', 1 - ss((f - 5) / 4.0), 5)
    # ---- bola e braços (mesma solução do arremesso aprovado)
    S = PH('RightArm'); SL = PH('LeftArm'); fc, rc, uc = eixos_peito()
    rel = lambda a, b, c: S + (fc * a + rc * b + uc * c) * ESC
    B_CARR = ((0.40, -0.10, -0.17), (0.41, -0.09, -0.18)); B_LEV = [(BAN_T1, (0.30, 0.02, 0.48)), (BAN_SOLTA, (0.28, 0.03, 0.56))]
    if f <= BAN_SOLTA:
        if f <= BAN_T0: u = ss(f / BAN_T0); bola = rel(*[B_CARR[0][i] * (1 - u) + B_CARR[1][i] * u for i in range(3)])   # parada junto ao corpo (a subida é da mistura)
        else: bola = rel(*(cr([(q, v[0]) for q, v in B_LEV], f), cr([(q, v[1]) for q, v in B_LEV], f), cr([(q, v[2]) for q, v in B_LEV], f)))
        if f == BAN_SOLTA: _BAN['P0'] = bola.copy()
    else:
        bola = voo(_BAN['P0'], ORIG + FWD * ARO_FWD + UP * (ARO_Z + 0.02), 0.42, (f - BAN_SOLTA) / FPS)
    cont = {}
    if BAN_T0 < f < BAN_T1:                                 # troca carregar → levantar = mistura das poses prontas (sem busca: sem tremor)
        x = (f - BAN_T0) / (BAN_T1 - BAN_T0); w = x * x * (2 - x)
        for nm in ossos_bracos(): P[nm].rotation_quaternion = _BAN['A0'][nm].slerp(_BAN['A1'][nm], w)
        upd(); e_m = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); pa_m = (rot_w('RightHand') @ MAO['Right']['p']).normalized()
        mao_orientar('Right', e_m, pa_m); dedos('Right', palma_atual('Right'), 14, 16, 8, polegar=(22, 10))
        b0, b1 = _BAN['B0'], _BAN['B1']; bd = b0.normalized().slerp(b1.normalized(), w) * (b0.length * (1 - w) + b1.length * w)
        bola = PH('RightHand') + rot_w('RightHand') @ bd; pa_w = (rot_w('RightHand') @ MAO['Right']['p']).normalized()
        for _ in range(12):
            if contato_mao('Right', bola) >= 0.0005: break
            bola = bola + pa_w * 0.002
        cont['Right'] = contato_mao('Right', bola)
        if f <= 19: ban_esq_na_bola(f, bola, SL, fc, rc, uc, cont)
        else: ban_mao_esq(f, SL, fc, rc, uc)
        olhar((ORIG + FWD * ARO_FWD + UP * ARO_Z - PH('Head')).normalized()); return e, bola, cont
    sg = 1.0 if f >= BAN_T1 else 0.0                        # cotovelo de carregar até q8; a mistura das poses leva para baixo da bola
    poloR = (S - uc * 0.40 + rc * 0.35 - fc * 0.05).lerp(S + fc * 0.35 - uc * 0.35 + rc * 0.12, sg)
    if f <= BAN_SOLTA:
        n_r = (rc * 0.45 - fc * 0.75 - uc * 0.45).normalized() if f <= BAN_T0 else (-fc * 0.70 - uc * 0.72).normalized()
        mao_bola_contato('Right', bola, n_r, (uc + fc * 0.25).normalized(), True, cont, polo=poloR, so_palma=True)
        if f == BAN_SOLTA: _BAN['punhoR'] = PH('RightHand') - S
    else:
        p0 = _BAN['punhoR']; p1 = (fc * 0.36 + uc * 0.50 + rc * 0.02) * ESC; p2 = (fc * 0.28 + rc * 0.12 - uc * 0.40) * ESC
        a1 = ss((f - BAN_SOLTA) / 4.0); a2 = ss((f - BAN_POUSA - 2) / 12.0) if f > BAN_POUSA + 2 else 0.0
        braco_ik('Right', S + ban_arco(ban_arco(p0, p1, a1), p2, a2), (S + fc * 0.35 - uc * 0.35 + rc * 0.12).lerp(S - uc * 0.4 + rc * 0.15 - fc * 0.1, a2))
        mao_orientar('Right', (fc * 0.55 - uc * 0.85) * (1 - a2) + (fc * 0.3 - uc) * a2, (fc * 0.3 - uc) * (1 - a2) + (-rc) * a2, so_palma=True)
        dedos('Right', palma_atual('Right'), 6, 8, 4)
    if f <= 19: ban_esq_na_bola(f, bola, SL, fc, rc, uc, cont)
    else: ban_mao_esq(f, SL, fc, rc, uc)
    if f in (BAN_T0, BAN_T1):                                # guarda a pose dos braços e a bola no referencial da mão direita
        tag = '0' if f == BAN_T0 else '1'
        _BAN['A' + tag] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
        _BAN['B' + tag] = rot_w('RightHand').inverted() @ (bola - PH('RightHand'))
    if _BAN.get('cap'): return e, bola, cont
    olhar((ORIG + FWD * ARO_FWD + UP * ARO_Z - PH('Head')).normalized()); return e, bola, cont


# ================================================================ 5) PASSE DE PEITO (30 q) — reescrito 15/10 com a estrutura das aprovadas (o antigo trocava a
# perna de apoio aos saltos, a bola seguia alturas fixas: mãos 2–6 cm dentro da bola, mão esq. 7 cm no tronco). Pé direito plantado
# atrás (calcanhar sobe no empurrão), passo do pé esquerdo 0,22 m (q0–9), quadril numa curva contínua; bola relativa aos OMBROS:
# peito → recua → empurrada até os braços esticarem (q12); depois os polegares descem (pronação + flexão do punho) e os braços relaxam.
PAS_SOLTA = 12
_PAS = {}; PAS_QUICA = False


def pose_passe_peito(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (6, 8, 4); POLEGAR_BOLA = (8, 2)            # passe: dedos abertos e polegar atrás da bola (a ponta não entra)
    zerar(); k = lambda ks: cr(ks, f)
    gR = mundo(-0.06, 0.14, 0.0); gL0 = mundo(0.0, -0.16, 0.0); gL1 = mundo(0.22, -0.16, 0.0)
    ank = mundo(0.10, -0.16, 0.0) + UP * ANK0['Left']
    Z = {kk: quadril_de_apoio('Left', ank, v, hips_xy=mundo(0.10, 0, 0)).z for kk, v in (('k18', 18), ('k24', 24), ('k30', 30), ('k22', 22))}
    hx = cr([(0, -0.02), (9, 0.06), (PAS_SOLTA, 0.10), (20, 0.09), (29, 0.07)], f)
    jq = mundo(hx, 0, 0); jq.z = cr([(0, Z['k18']), (6, Z['k24']), (PAS_SOLTA, Z['k30']), (20, Z['k24']), (29, Z['k22'])], f)
    pelve(jq, 'Left', k([(0, 0), (PAS_SOLTA, 2), (29, 1)]), k([(0, 8), (PAS_SOLTA, 11), (29, 8)]), 0.0)
    tronco(k([(0, 8), (5, 9), (PAS_SOLTA, 14), (20, 11), (29, 8)]), 0.0, 0.0)
    # pés: direito plantado (calcanhar sobe no empurrão); esquerdo dá o passo e pousa quase parado
    cR = 18 * ss((f - 4) / 7.0) * (1 - 0.35 * ss((f - 20) / 9.0))          # calcanhar de trás sobe cedo (tornozelo ≤ 20° p/ cima)
    if f <= 9:
        x = f / 9.0; u = herm(0.0, 1.0, 0.0, 0.0, x); pl = gL0.lerp(gL1, u) + UP * (0.06 * ESC * math.sin(math.pi * x)); cL = 0.0
    else: pl = gL1; cL = 0.0
    e = max(pe_apoio('Right', gR, cR), pe_apoio('Left', pl, cL))
    if 0 < f < 9: pe_segue_canela('Left', math.sin(math.pi * f / 9.0) * 0.6, 6)
    # bola relativa ao meio dos ombros (referencial do peito)
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    rel = lambda a, b, c: M + (fc * a + rc * b + uc * c) * ESC
    BK = [(0, 0.41, -0.10), (5, 0.38, -0.11), (PAS_SOLTA, 0.66, -0.14) if PAS_QUICA else (PAS_SOLTA, 0.68, -0.06)]   # 15/10: 0,35/0,32 entrava 1,7 cm no peito   # solta com os braços quase esticados (quicado: mais baixo)
    if f <= PAS_SOLTA:
        bola = rel(cr([(q, a) for q, a, b in BK], f), 0.0, cr([(q, b) for q, a, b in BK], f))
        if f == PAS_SOLTA: _PAS['P0'] = bola.copy()
    else:
        t = (f - PAS_SOLTA) / FPS
        if not PAS_QUICA: bola = _PAS['P0'] + FWD * (7.5 * ESC * t) + UP * (0.9 * ESC * t - 0.5 * G * t * t)
        else:                                                         # quica a 2/3 de 3 m (e = 0,80) e sobe para a cintura do recebedor
            vx = 6.0 * ESC; tb = 2.0 * ESC / vx; z0 = _PAS['P0'].z - CHAO; vz = (R_B - z0 + 0.5 * G * tb * tb) / tb
            if t <= tb: bola = _PAS['P0'] + FWD * (vx * t) + UP * (vz * t - 0.5 * G * t * t)
            else:
                t2 = t - tb; vz2 = -0.8 * (vz - G * tb); b0 = _PAS['P0'] + FWD * (vx * tb); b0.z = CHAO + R_B
                bola = b0 + FWD * (vx * t2) + UP * (vz2 * t2 - 0.5 * G * t2 * t2)
    cont = {}
    poloR = S - uc * 0.40 + rc * 0.30 - fc * 0.10; poloL = SL - uc * 0.40 - rc * 0.30 - fc * 0.10      # cotovelos para baixo e para fora
    if f <= PAS_SOLTA:
        mao_bola_contato('Right', bola, (rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(), (uc * 0.5 + fc * 0.8).normalized(), True, cont, polo=poloR, so_palma=True)
        mao_bola_contato('Left', bola, (-rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(), (uc * 0.5 + fc * 0.8).normalized(), True, cont, polo=poloL, so_palma=True)
        if f == PAS_SOLTA: _PAS['pR'] = PH('RightHand') - S; _PAS['pL'] = PH('LeftHand') - SL
    else:
        # acompanhamento: braços seguem esticados (polegares descem, palmas para fora/baixo) e relaxam a partir do q20
        a1 = ss((f - PAS_SOLTA) / 4.0); a2 = ss((f - 20) / 9.0) if f > 20 else 0.0
        for l, S_, pol, sg in (('Right', S, poloR, 1.0), ('Left', SL, poloL, -1.0)):
            p0 = _PAS['pR' if l == 'Right' else 'pL']; p1 = ((fc * 0.56 + rc * 0.06 * sg - uc * 0.24) if PAS_QUICA else (fc * 0.60 + rc * 0.06 * sg - uc * 0.08)) * ESC; p2 = (fc * 0.22 + rc * 0.10 * sg - uc * 0.42) * ESC
            braco_ik(l, S_ + ban_arco(ban_arco(p0, p1, a1), p2, a2), pol)
            mao_orientar(l, (fc * 0.7 - uc * 0.5) * (1 - a2) + (fc * 0.3 - uc) * a2, (rc * 0.6 * sg + fc * 0.3 - uc * 0.6) * (1 - a2) + (-rc * sg) * a2, so_palma=True)
            dedos(l, palma_atual(l), 6, 8, 4)
    olhar(FWD + UP * 0.05); return e, bola, cont


# ================================================================ 6) BASE DE DEFESA (laço 36 q) e 7) DESLIZE LATERAL (laço 16 q, no lugar) — 15/10
# Pesquisa em design/research/biomecanica_basquete.md ("Defesa"): quadril ~30–35°, joelhos 32–38°, tronco 25°, pés ~1,5× a
# largura dos ombros, peso na frente do pé; deslize: pés nunca se cruzam nem ficam mais perto que os ombros, quadril sem pular.
HW = (PH('RightUpLeg') - PH('LeftUpLeg')).length / 2                 # meia largura do quadril (mundo)
BOLA_FORA = ORIG + RIGHT * (1.6 * ESC) + FWD * (0.6 * ESC) + UP * R_B  # bola parada no chão ao lado (defesa não tem bola)
DES_DUTY = 0.70; DES_D = 0.30; DES_C = 0.30                         # apoio 70 %, curso do pé no apoio, centro de cada pé (m de adulto)
ESTEIRA_LAT = {'bq_deslize_lateral': (DES_D / DES_DUTY) * ESC / 16}  # chão "anda" para a esquerda (m/quadro) quando ele desliza p/ direita


def braco_defesa(l, flex, abd, cot, dedos_dir, palma, rot_umero=0.0):
    braco_fk(l, flex, abd, cot, rot_umero); mao_orientar(l, dedos_dir, palma, so_palma=True); dedos(l, palma_atual(l), 8, 10, 5)


def pose_base_defesa(f, N):
    zerar(); t = f / N; sw = math.sin(2 * math.pi * t)
    gL = mundo(-0.02, -0.26, 0.0); gR = mundo(0.02, 0.26, 0.0)
    jxy = mundo(-0.07, 0.022 * sw, 0.0) - RIGHT * HW                       # troca de peso lenta de um pé para o outro
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 35 + 2 * math.sin(4 * math.pi * t), hips_xy=jxy)
    pelve(jq, 'Left', 1.5 * sw, 13, 1.5 * sw)
    tronco(25 + 1.0 * math.sin(4 * math.pi * t + 0.6), -1.2 * sw, 2 * sw)
    e = max(pe_apoio('Left', gL, 5 + 2 * max(0.0, -sw)), pe_apoio('Right', gR, 5 + 2 * max(0.0, sw)))
    fc, rc, uc = eixos_peito()
    braco_defesa('Right', 112 + 4 * math.sin(2 * math.pi * t + 1.0), 22, 32, uc * 0.85 + fc * 0.35, fc)            # braço alto (contesta)
    braco_defesa('Left', 32 + 3 * math.sin(2 * math.pi * t + 2.0), 52, 42, fc * 0.6 - rc * 0.55 + uc * 0.25, fc * 0.85 - rc * 0.3)   # aberto baixo
    olhar(FWD + UP * 0.08); return e, BOLA_FORA.copy(), {}


def des_pe(p, c):
    """Posição lateral (m de adulto, em relação ao centro), altura e calcanhar do pé na fase p do ciclo dele (desliza p/ a DIREITA)."""
    if p < DES_DUTY: return c + DES_D / 2 - DES_D * (p / DES_DUTY), 0.0, 5.0
    s_ = (p - DES_DUTY) / (1 - DES_DUTY); m = -DES_D * (1 - DES_DUTY) / DES_DUTY
    return herm(c - DES_D / 2, c + DES_D / 2, m, m, s_), 0.028 * math.sin(math.pi * s_), 5.0


def pose_deslize_lateral(f, N):
    zerar(); t = f / N
    jxy = mundo(-0.07, 0.0, 0.0) - RIGHT * HW
    jq = quadril_de_apoio('Left', mundo(-0.02, -DES_C, 0.0) + UP * ANK0['Left'], 38, hips_xy=jxy)
    jq = jq + UP * (0.004 * ESC * math.cos(4 * math.pi * t))                  # quadril praticamente na mesma altura
    pelve(jq, 'Left', 0.0, 13, 0.0)
    tronco(25, 0.0, 0.0)
    e = 0.0
    for l, c, ph, fw in (('Right', DES_C, 0.0, 0.02), ('Left', -DES_C, 0.5, -0.02)):
        x, z, calc = des_pe((t + ph) % 1.0, c); e = max(e, pe_apoio(l, mundo(fw, x, z), calc))
    fc, rc, uc = eixos_peito()
    braco_defesa('Right', 42, 58, 45, fc * 0.55 + rc * 0.45 + uc * 0.35, fc * 0.85 + rc * 0.3)
    braco_defesa('Left', 42, 58, 45, fc * 0.55 - rc * 0.45 + uc * 0.35, fc * 0.85 - rc * 0.3)
    olhar(FWD + UP * 0.08); return e, BOLA_FORA.copy(), {}


# ================================================================ 8) CONTESTAR (30 q) e 9) TOCO (40 q) — 15/10 (pesquisa: biomecanica_basquete.md "Contestar, toco")
# Contestar: sem salto, sobe na ponta dos pés, braço direito na vertical com a palma para o arremessador, volta à base.
# Toco: prepara (joelhos 52°), salto de 2 pés (curva contínua + parábola real), braço sobe esticado, a PALMA toca a bola no pico
# (contato na malha), punho bate para baixo, pouso macio (joelhos ~50°), volta à base.
TOC_SAI = 11; TOC_H = 0.25 * ESC; TOC_V0 = math.sqrt(2 * G * TOC_H); TOC_TAR = 2 * TOC_V0 / G
TOC_POUSA = TOC_SAI + TOC_TAR * FPS; TOC_CONT = int(round(TOC_SAI + TOC_TAR * FPS / 2)); TOC_CALC = 28.0
_TOC = {}


def pose_contestar(f, N):
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(-0.02, -0.26, 0.0); gR = mundo(0.02, 0.26, 0.0)
    calc = k([(0, 5), (10, 22), (18, 22), (29, 5)]); sobe = PE0['Left'].length * math.sin(rad(calc))
    jq = quadril_de_apoio('Left', gL + UP * (ANK0['Left'] + sobe), k([(0, 35), (10, 19), (18, 19), (29, 35)]), hips_xy=mundo(k([(0, -0.07), (10, -0.02), (18, -0.02), (29, -0.07)]), 0.0, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', 0.0, k([(0, 13), (10, 6), (18, 6), (29, 13)]), 0.0)
    tronco(k([(0, 25), (10, 12), (18, 12), (29, 25)]), 0.0, k([(0, 0), (10, -4), (18, -4), (29, 0)]))
    e = max(pe_apoio('Left', gL, calc), pe_apoio('Right', gR, calc))
    fc, rc, uc = eixos_peito()
    braco_defesa('Right', k([(0, 112), (10, 165), (18, 165), (29, 112)]), k([(0, 22), (10, 10), (18, 10), (29, 22)]), k([(0, 32), (10, 10), (18, 10), (29, 32)]), uc * 0.9 + fc * 0.25, fc)
    braco_defesa('Left', k([(0, 32), (10, 42), (18, 42), (29, 32)]), k([(0, 52), (10, 60), (18, 60), (29, 52)]), 42, fc * 0.6 - rc * 0.55 + uc * 0.25, fc * 0.85 - rc * 0.3)
    olhar(FWD + UP * k([(0, 0.08), (10, 0.35), (18, 0.35), (29, 0.08)])); return e, BOLA_FORA.copy(), {}


def toc_z(f, Z):
    dt = 1.0 / FPS
    if f <= 7: return herm(Z['base'], Z['baixo'], 0.0, 0.0, f / 7.0)
    if f <= TOC_SAI: return herm(Z['baixo'], Z['ext'], 0.0, TOC_V0 * (TOC_SAI - 7) * dt, (f - 7) / (TOC_SAI - 7))
    if f <= TOC_POUSA: t = (f - TOC_SAI) * dt; return Z['ext'] + TOC_V0 * t - 0.5 * G * t * t
    if f <= TOC_POUSA + 7: return herm(Z['ext'], Z['amort'], -TOC_V0 * 7 * dt, 0.0, (f - TOC_POUSA) / 7.0)
    return herm(Z['amort'], Z['base'], 0.0, 0.0, min(1.0, (f - TOC_POUSA - 7) / (39 - TOC_POUSA - 7)))


def palma_centro(l):
    return (PH(l + 'Hand') + PH(l + 'HandMiddle1')) / 2, (rot_w(l + 'Hand') @ MAO[l]['p']).normalized()


def pose_toco(f, N):
    if 'Pc' not in _TOC and not _TOC.get('cap'):               # ponto de contato da bola = palma no pico (calculado antes)
        _TOC['cap'] = True; pose_toco(TOC_CONT, N); _TOC.pop('cap')
    zerar(); k = lambda ks: cr(ks, f); P1 = int(TOC_POUSA)
    gL = mundo(-0.02, -0.17, 0.0); gR = mundo(0.02, 0.17, 0.0); g0 = gL + UP * ANK0['Left']; sobe = PE0['Left'].length * math.sin(rad(TOC_CALC))
    xy = lambda x: mundo(x, 0.0, 0.0) - RIGHT * HW
    Z = {'base': quadril_de_apoio('Left', g0, 38, hips_xy=xy(-0.06)).z, 'baixo': quadril_de_apoio('Left', g0, 52, hips_xy=xy(-0.09)).z,
         'ext': quadril_de_apoio('Left', g0 + UP * sobe, 34, hips_xy=xy(-0.02)).z, 'amort': quadril_de_apoio('Left', g0, 50, hips_xy=xy(-0.08)).z}
    jq = xy(k([(0, -0.06), (7, -0.09), (TOC_SAI, -0.02), (P1, -0.02), (P1 + 7, -0.08), (39, -0.06)])); jq.z = toc_z(f, Z)
    pelve(jq, 'Left', 0.0, k([(0, 13), (7, 15), (TOC_SAI, 5), (TOC_CONT, 3), (P1, 5), (P1 + 7, 13), (39, 13)]), 0.0)
    tronco(k([(0, 25), (7, 28), (TOC_SAI, 8), (TOC_CONT, 4), (P1, 8), (P1 + 7, 22), (39, 25)]), 0.0, k([(0, 0), (TOC_CONT, -6), (39, 0)]))
    dt = 1.0 / FPS
    if f <= TOC_SAI: h = 0.0; calc = max(6.0, TOC_CALC * ss((f - 5) / (TOC_SAI - 5)))          # calcanhar sempre leve (tornozelo ≤ 20° p/ cima)
    elif f < TOC_POUSA:
        t = (f - TOC_SAI) * dt; h = (TOC_V0 * t - 0.5 * G * t * t + 0.03 * ESC * math.sin(math.pi * t / TOC_TAR)) * ss(t / 0.08); calc = TOC_CALC
    else: h = 0.0; calc = max(6.0, TOC_CALC * (1 - ss((f - TOC_POUSA) / 6.0)))
    e = max(pe_apoio('Left', gL + UP * h, calc), pe_apoio('Right', gR + UP * h, calc))
    if TOC_SAI < f < TOC_POUSA:
        wv = ss((f - TOC_SAI) / 3.0) * (1 - ss((f - (TOC_POUSA - 3)) / 3.0))
        pe_segue_canela('Left', wv, 25); pe_segue_canela('Right', wv, 25)
    fc, rc, uc = eixos_peito()
    bate = ss((f - TOC_CONT) / 3.0) * (1 - ss((f - P1) / 6.0))                   # depois do toque o punho "bate" para baixo
    braco_defesa('Right', k([(0, 112), (7, 118), (TOC_SAI, 150), (TOC_CONT, 172), (TOC_CONT + 3, 166), (P1 + 4, 120), (39, 112)]),
                 k([(0, 22), (TOC_CONT, 8), (39, 22)]), k([(0, 32), (TOC_SAI, 15), (TOC_CONT, 6), (P1 + 4, 30), (39, 32)]),
                 (uc * 0.9 + fc * 0.25) * (1 - bate) + (fc * 0.7 + uc * 0.3) * bate, fc * (1 - bate) + (fc * 0.4 - uc * 0.9) * bate,
                 rot_umero=k([(0, 0), (TOC_SAI, 10), (TOC_CONT, 25), (P1 + 4, 8), (39, 0)]))
    braco_defesa('Left', k([(0, 32), (TOC_SAI, 100), (TOC_CONT, 118), (P1 + 4, 60), (39, 32)]), k([(0, 52), (TOC_CONT, 35), (39, 52)]),
                 k([(0, 42), (TOC_CONT, 22), (39, 42)]), fc * 0.6 - rc * 0.55 + uc * 0.25, fc * 0.85 - rc * 0.3)
    if f == TOC_CONT and _TOC.get('cap'):
        pc, pa = palma_centro('Right'); bola = pc + pa * (R_B + 0.004)
        for _ in range(15):                                   # a bola encosta na PALMA sem a pele entrar (≤ 1 mm)
            if contato_mao('Right', bola) >= 0.0005: break
            bola = bola + pa * 0.002
        _TOC['Pc'] = bola.copy(); return e, bola, {}
    Pc = _TOC['Pc']; S0 = ORIG + FWD * (1.9 * ESC) + RIGHT * (0.15 * ESC) + UP * (1.35 * ESC)   # arremesso do atacante à frente
    PL = ORIG + FWD * (1.4 * ESC) + RIGHT * (0.9 * ESC) + UP * R_B                              # bola desviada cai à frente/direita
    if f <= TOC_CONT: bola = voo(S0, Pc, TOC_CONT / FPS, f / FPS)
    else:
        t = (f - TOC_CONT) / FPS; T2 = 0.45
        bola = voo(Pc, PL, T2, min(t, T2)) if t <= T2 else PL + (PL - voo(Pc, PL, T2, T2 - 0.02)).normalized() * 0.0
    cont = {'Right': contato_mao('Right', bola)} if f == TOC_CONT else {}
    olhar((bola - PH('Head')).normalized() * 0.7 + FWD * 0.3); return e, bola, cont


# ================================================================ 10) REBOTE (40 q) e 11) ROUBO (24 q) — 15/10 (pesquisa: biomecanica_basquete.md "Contestar, toco e rebote")
# Rebote: mesmo salto do toco; a bola cai do aro e chega às mãos no pico; braços da base ao alto por MISTURA de poses prontas
# (sem tremor); depois as duas mãos trazem a bola ao peito, cotovelos abertos protegendo, durante o pouso macio.
# Roubo: da base, avanço rápido do pé direito; a mão direita vai à bola que o atacante quica à frente e toca nela de lado
# (contato na malha), a bola sai rolando; volta à base.
_REB = {}; _ROU = {}


def salto_defesa(f, Z_ext_joelho=34, tronco_keys=None):
    """Quadril, tronco e pés do salto de 2 pés (mesma curva do toco aprovado). Devolve o erro de IK dos pés."""
    k = lambda ks: cr(ks, f); P1 = int(TOC_POUSA)
    gL = mundo(-0.02, -0.17, 0.0); gR = mundo(0.02, 0.17, 0.0); g0 = gL + UP * ANK0['Left']; sobe = PE0['Left'].length * math.sin(rad(TOC_CALC))
    xy = lambda x: mundo(x, 0.0, 0.0) - RIGHT * HW
    Z = {'base': quadril_de_apoio('Left', g0, 38, hips_xy=xy(-0.06)).z, 'baixo': quadril_de_apoio('Left', g0, 52, hips_xy=xy(-0.09)).z,
         'ext': quadril_de_apoio('Left', g0 + UP * sobe, Z_ext_joelho, hips_xy=xy(-0.02)).z, 'amort': quadril_de_apoio('Left', g0, 50, hips_xy=xy(-0.08)).z}
    jq = xy(k([(0, -0.06), (7, -0.09), (TOC_SAI, -0.02), (P1, -0.02), (P1 + 7, -0.08), (39, -0.06)])); jq.z = toc_z(f, Z)
    pelve(jq, 'Left', 0.0, k([(0, 13), (7, 15), (TOC_SAI, 5), (TOC_CONT, 3), (P1, 5), (P1 + 7, 14), (39, 13)]), 0.0)
    tronco(k(tronco_keys or [(0, 25), (7, 28), (TOC_SAI, 8), (TOC_CONT, 4), (P1, 8), (P1 + 7, 22), (39, 25)]), 0.0, 0.0)
    dt = 1.0 / FPS
    if f <= TOC_SAI: h = 0.0; calc = max(6.0, TOC_CALC * ss((f - 5) / (TOC_SAI - 5)))
    elif f < TOC_POUSA:
        t = (f - TOC_SAI) * dt; h = (TOC_V0 * t - 0.5 * G * t * t + 0.03 * ESC * math.sin(math.pi * t / TOC_TAR)) * ss(t / 0.08); calc = TOC_CALC
    else: h = 0.0; calc = max(6.0, TOC_CALC * (1 - ss((f - TOC_POUSA) / 6.0)))
    e = max(pe_apoio('Left', gL + UP * h, calc), pe_apoio('Right', gR + UP * h, calc))
    if TOC_SAI < f < TOC_POUSA:
        wv = ss((f - TOC_SAI) / 3.0) * (1 - ss((f - (TOC_POUSA - 3)) / 3.0)); pe_segue_canela('Left', wv, 25); pe_segue_canela('Right', wv, 25)
    return e


def pose_rebote(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (8, 10, 5); POLEGAR_BOLA = (8, 2)                 # mãos abertas na bola (a ponta do polegar não entra)
    if 'A1' not in _REB and not _REB.get('cap') and f > 10:
        _REB['cap'] = True; pose_rebote(TOC_CONT, N); _REB.pop('cap')
    if 'Pc' not in _REB and not _REB.get('cap') and f <= 10:
        _REB['cap'] = True; pose_rebote(TOC_CONT, N); _REB.pop('cap')
    zerar(); k = lambda ks: cr(ks, f); P1 = int(TOC_POUSA)
    e = salto_defesa(f, tronco_keys=[(0, 25), (7, 28), (TOC_SAI, 8), (TOC_CONT, 4), (P1, 10), (P1 + 7, 28), (39, 26)])
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    rel = lambda v: M + (fc * v[0] + rc * v[1] + uc * v[2]) * ESC
    nR0 = (rc * 0.85 + uc * 0.25 - fc * 0.25).normalized(); nL0 = (-rc * 0.85 + uc * 0.25 - fc * 0.25).normalized()     # no alto: mãos dos lados/cima
    nR1 = (rc * 0.97 - fc * 0.10 - uc * 0.20).normalized(); nL1 = (-rc * 0.97 - fc * 0.10 - uc * 0.20).normalized()     # no peito: palmas nas laterais
    poR0 = S + rc * 0.40 + fc * 0.15 - uc * 0.15; poL0 = SL - rc * 0.40 + fc * 0.15 - uc * 0.15
    poR1 = S - uc * 0.30 + rc * 0.35 + fc * 0.05; poL1 = SL - uc * 0.30 - rc * 0.35 + fc * 0.05                          # cotovelos abertos (sem exagero: punho no limite)
    cont = {}
    if f <= 10:                                                     # braços sobem da base (FK)
        a = ss(f / 10.0)
        braco_defesa('Right', 112 * (1 - a) + 140 * a, 22 * (1 - a) + 20 * a, 32 * (1 - a) + 25 * a, uc * 0.9 + fc * 0.3, fc * 0.8 + uc * 0.2)
        braco_defesa('Left', 32 * (1 - a) + 140 * a, 52 * (1 - a) + 20 * a, 42 * (1 - a) + 25 * a, uc * 0.9 + fc * 0.3, fc * 0.8 + uc * 0.2)
        if f == 10: _REB['A0'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
    elif f < TOC_CONT:                                              # mistura das poses prontas até a pegada
        x = (f - 10) / (TOC_CONT - 10); w = x * x * (2 - x)
        for nm in ossos_bracos(): P[nm].rotation_quaternion = _REB['A0'][nm].slerp(_REB['A1'][nm], w)
        upd()
        for l in ('Right', 'Left'):
            e_m = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); mao_orientar(l, e_m, (rot_w(l + 'Hand') @ MAO[l]['p']).normalized())
            dedos(l, palma_atual(l), *CURL_BOLA, polegar=POLEGAR_BOLA)
    if f < TOC_CONT and not _REB.get('cap'):
        Pc = _REB['Pc']; S0 = Pc + FWD * (0.9 * ESC) + UP * (0.8 * ESC)          # bola vem do aro, à frente e acima
        bola = voo(S0, Pc, TOC_CONT / FPS, f / FPS)
        olhar((bola - PH('Head')).normalized()); return e, bola, cont
    # pegada no pico e bola trazida ao peito (mãos por IK na bola, busca de contato a cada quadro)
    BK = [(TOC_CONT, (0.20, 0.0, 0.52)), (TOC_CONT + 7, (0.40, 0.0, 0.10)), (P1 + 7, (0.36, 0.0, 0.04)), (39, (0.36, 0.0, 0.04))]   # desce pela frente e fica no QUEIXO, sem encostar
    bola = rel([cr([(q, v[i]) for q, v in BK], f) for i in range(3)])
    s2 = ss((f - TOC_CONT) / (P1 + 7 - TOC_CONT))
    mao_bola_contato('Right', bola, nR0.lerp(nR1, s2).normalized(), (uc * 0.7 + fc * 0.5) * (1 - s2) + (fc * 0.8 + uc * 0.4) * s2, True, cont, polo=poR0.lerp(poR1, s2), so_palma=True)
    mao_bola_contato('Left', bola, nL0.lerp(nL1, s2).normalized(), (uc * 0.7 + fc * 0.5) * (1 - s2) + (fc * 0.8 + uc * 0.4) * s2, True, cont, polo=poL0.lerp(poL1, s2), so_palma=True)
    if f == TOC_CONT:
        _REB['A1'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}; _REB['Pc'] = bola.copy()
    olhar(((bola - PH('Head')).normalized() * 0.6 + FWD * 0.4)); return e, bola, cont


def pose_roubo(f, N):
    """Roubo (24 q): avanço do pé direito; o braço direito faz UM golpe contínuo (curva de Bézier nas rotações: base → toque →
    acompanhamento) e a bola do atacante é posta na PALMA no instante do toque (q8) — contato exato, sem tremor."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (8, 10, 5); POLEGAR_BOLA = (8, 2)
    RC = 8
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(-0.02, -0.26, 0.0); xR0, xR1 = 0.02, 0.30
    if f <= 2: xr, zR = xR0, 0.0
    elif f < RC: x = (f - 2) / (RC - 2); xr = herm(xR0, xR1, 0.0, 0.0, x); zR = 0.11 * ESC * math.sin(math.pi * x) ** 2          # sai e pousa sem velocidade vertical
    elif f <= 13: xr, zR = xR1, 0.0
    elif f < 20: x = (f - 13) / 7.0; xr = herm(xR1, xR0, 0.0, 0.0, x); zR = 0.10 * ESC * math.sin(math.pi * x) ** 2
    else: xr, zR = xR0, 0.0
    latR = 0.26 + (0.20 - 0.26) * ((xr - xR0) / (xR1 - xR0))
    gR = mundo(xr, latR, 0.0)
    jxy = mundo(k([(0, -0.07), (RC, 0.10), (12, 0.08), (20, -0.05), (23, -0.07)]), k([(0, 0.0), (RC, 0.03), (23, 0.0)]), 0.0) - RIGHT * HW
    calcL = k([(0, 5), (RC, 14), (12, 12), (20, 5), (23, 5)])
    jq = quadril_de_apoio('Left', gL + UP * (ANK0['Left'] + PE0['Left'].length * math.sin(rad(calcL))), k([(0, 35), (RC, 46), (12, 44), (20, 36), (23, 35)]), hips_xy=jxy)
    pelve(jq, 'Left', k([(0, 0), (RC, -8), (23, 0)]), k([(0, 13), (RC, 18), (23, 13)]), 0.0)
    tronco(k([(0, 25), (RC, 36), (12, 34), (20, 26), (23, 25)]), 0.0, k([(0, 0), (RC, -10), (14, -6), (23, 0)]))
    e = max(pe_apoio('Left', gL, calcL), pe_apoio('Right', gR + UP * zR, 4.0))
    if 2 < f < RC: pe_segue_canela('Right', math.sin(math.pi * (f - 2) / (RC - 2)) * 0.4, 0)
    if 13 < f < 20: pe_segue_canela('Right', math.sin(math.pi * (f - 13) / 7.0) * 0.4, 0)
    fc, rc, uc = eixos_peito(); S = PH('RightArm')
    braco_defesa('Left', k([(0, 112), (RC, 70), (23, 112)]), k([(0, 22), (RC, 40), (23, 22)]), k([(0, 32), (RC, 40), (23, 32)]), uc * 0.6 + fc * 0.5, fc)
    BASE = (35, 45, 40); SEGUE = (55, 12, 25)
    if 'A1' not in _ROU:                                             # poses do golpe (calculadas uma vez, no corpo do quadro do toque)
        sv = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
        braco_defesa('Right', *BASE, fc * 0.6 + rc * 0.4 - uc * 0.3, fc * 0.7 - rc * 0.5); _ROU['A0'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos() if nm.startswith('Right')}
        braco_defesa('Right', *SEGUE, fc * 0.6 + rc * 0.4 - uc * 0.3, fc * 0.7 - rc * 0.5); _ROU['A2'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos() if nm.startswith('Right')}
        alvo = mundo(0.62, 0.06, 0.0) + UP * (0.40 * ALTURA)
        cc = {}; mao_bola_contato('Right', alvo, (rc * 0.8 - fc * 0.4 + uc * 0.1).normalized(), (fc * 0.6 - uc * 0.6).normalized(), True, cc,
                                  polo=S - uc * 0.3 + rc * 0.35 + fc * 0.1, so_palma=True)
        _ROU['A1'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos() if nm.startswith('Right')}
        for nm, q in sv.items(): P[nm].rotation_quaternion = q
        upd()
    if f <= 3: x = 0.0
    elif f >= 16: x = 1.0
    elif f <= RC: x = 0.5 * (f - 3) / (RC - 3)
    else: u_ = (f - RC) / (16 - RC); x = 0.5 + 0.5 * (1 - (1 - u_) ** 2)      # golpe desacelera até parar no q16
    if f >= 16:
        a = ss((f - 16) / 7.0)
        braco_defesa('Right', SEGUE[0] * (1 - a) + BASE[0] * a, SEGUE[1] * (1 - a) + BASE[1] * a, SEGUE[2] * (1 - a) + BASE[2] * a, fc * 0.6 + rc * 0.4 - uc * 0.3, fc * 0.7 - rc * 0.5)
    else:
        A0, A1, A2 = _ROU['A0'], _ROU['A1'], _ROU['A2']
        for nm in A0: P[nm].rotation_quaternion = A0[nm].slerp(A1[nm], x).slerp(A1[nm].slerp(A2[nm], x), x)   # Bézier (De Casteljau)
        upd(); e_m = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); mao_orientar('Right', e_m, (rot_w('RightHand') @ MAO['Right']['p']).normalized())
        dedos('Right', palma_atual('Right'), *CURL_BOLA, polegar=POLEGAR_BOLA)
    cont = {}
    if f == RC or 'Pc' not in _ROU:
        if f == RC:
            pc, pa = palma_centro('Right'); b = pc + pa * (R_B + 0.004)
            for _ in range(20):
                if contato_mao('Right', b) >= 0.0005: break
                b = b + pa * 0.002
            _ROU['Pc'] = b.copy(); cont['Right'] = contato_mao('Right', b)
    Pc = _ROU.get('Pc')
    if Pc is None:                                                   # ainda não conhecido (q0–7 da 1ª passada): calcula no quadro do toque
        pose_roubo(RC, N); Pc = _ROU['Pc']; _ROU.pop('Pc', None); _ROU['Pc'] = Pc
        return pose_roubo(f, N)
    Bxy = Vector((Pc.x, Pc.y, 0.0)); zc = Pc.z - CHAO; t4 = 4.0 / FPS
    vu = (zc - R_B + 0.5 * G * t4 * t4) / t4; vd = vu / 0.8
    if f <= 4: tau = (4 - f) / FPS; bola = Bxy + UP * (CHAO + R_B + vd * tau - 0.5 * G * tau * tau)
    elif f <= RC: t = (f - 4) / FPS; bola = Bxy + UP * (CHAO + R_B + vu * t - 0.5 * G * t * t)
    else:
        PL = mundo(1.5, -0.9, 0.0) + UP * R_B; T2 = 0.55; t = (f - RC) / FPS; bola = voo(Pc, PL, T2, min(t, T2))
    olhar(((Pc if Pc is not None else PH('Head') + FWD) - PH('Head')).normalized() * 0.6 + FWD * 0.4); return e, bola, cont


# ================================================================ 12) PASSE QUICADO (30 q), 13) RECEBER (24 q), 14) PEGAR DO CHÃO (36 q) — 15/10
# Pesquisa: biomecanica_basquete.md "Passe quicado, receber e pegar do chão".
def pose_passe_quicado(f, N):
    """Mesmo corpo do passe de peito APROVADO; a bola sai mais baixa e para baixo, quica a 2/3 do caminho; braços terminam baixos."""
    global PAS_QUICA
    PAS_QUICA = True
    try: return pose_passe_peito(f, N)
    finally: PAS_QUICA = False


_REC = {}; _PEG = {}


def maos_na_bola_2(bola, fc, rc, uc, S, SL, cont, nR, nL, poR, poL, dd=None):
    dd = dd or (uc * 0.5 + fc * 0.8).normalized()
    mao_bola_contato('Right', bola, nR, dd, True, cont, polo=poR, so_palma=True)
    mao_bola_contato('Left', bola, nL, dd, True, cont, polo=poL, so_palma=True)


def mistura_bracos(A0, A1, w):
    for nm in ossos_bracos(): P[nm].rotation_quaternion = A0[nm].slerp(A1[nm], w)
    upd()
    for l in ('Right', 'Left'):
        e_m = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); mao_orientar(l, e_m, (rot_w(l + 'Hand') @ MAO[l]['p']).normalized())
        dedos(l, palma_atual(l), *CURL_BOLA, polegar=POLEGAR_BOLA)


def pose_receber(f, N):
    """Mãos de alvo à frente do peito; a bola chega (q10) e é amortecida trazendo as mãos ao peito."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (6, 8, 4); POLEGAR_BOLA = (8, 2)
    CT = 10
    if 'A1' not in _REC and not _REC.get('cap'):
        _REC['cap'] = True; pose_receber(CT, N); _REC.pop('cap')
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(-0.02, -0.18, 0.0); gR = mundo(0.02, 0.18, 0.0)
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], k([(0, 28), (CT, 28), (15, 34), (23, 30)]), hips_xy=mundo(k([(0, -0.04), (CT, -0.04), (15, -0.07), (23, -0.05)]), 0.0, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', 0.0, k([(0, 10), (15, 12), (23, 10)]), 0.0)
    tronco(k([(0, 18), (CT, 18), (15, 15), (23, 17)]), 0.0, 0.0)
    e = max(pe_apoio('Left', gL, 6.0), pe_apoio('Right', gR, 6.0))
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    rel = lambda v: M + (fc * v[0] + rc * v[1] + uc * v[2]) * ESC
    nR = (rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(); nL = (-rc * 0.92 - fc * 0.35 - uc * 0.15).normalized()
    poR = S - uc * 0.40 + rc * 0.30 - fc * 0.10; poL = SL - uc * 0.40 - rc * 0.30 - fc * 0.10
    cont = {}
    if f >= CT:
        BK = [(CT, (0.56, 0.0, -0.05)), (16, (0.42, 0.0, -0.08)), (21, (0.37, 0.0, -0.10)), (23, (0.37, 0.0, -0.10))]
        bola = rel([cr([(q, v[i]) for q, v in BK], f) for i in range(3)])
        maos_na_bola_2(bola, fc, rc, uc, S, SL, cont, nR, nL, poR, poL)
        if f == CT: _REC['A1'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}; _REC['Pc'] = bola.copy()
        olhar((bola - PH('Head')).normalized() * 0.5 + FWD * 0.5); return e, bola, cont
    braco_defesa('Right', 55, 20, 75, uc * 0.7 + fc * 0.6, fc * 0.8 - rc * 0.3)              # mãos prontas à frente do peito
    braco_defesa('Left', 55, 20, 75, uc * 0.7 + fc * 0.6, fc * 0.8 + rc * 0.3)
    if f <= 2: _REC['A0'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
    else: x = (f - 2) / (CT - 2); mistura_bracos(_REC['A0'], _REC['A1'], x * x * (2 - x))      # mãos vão para o alvo e chegam junto com a bola
    Pc = _REC['Pc']; bola = voo(Pc + FWD * (2.2 * ESC) + UP * (0.10 * ESC), Pc, CT / FPS, f / FPS)
    olhar((bola - PH('Head')).normalized() * 0.5 + FWD * 0.5); return e, bola, cont


def pose_pegar_do_chao(f, N):
    """Agacha (calcanhar levemente erguido, tronco inclinado com as costas retas), pega a bola dos lados e sobe com ela ao peito."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (8, 10, 5); POLEGAR_BOLA = (8, 2)
    CT = 14
    if 'A1' not in _PEG and not _PEG.get('cap'):
        _PEG['cap'] = True; pose_pegar_do_chao(CT, N); _PEG.pop('cap')
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(-0.02, -0.24, 0.0); gR = mundo(0.02, 0.24, 0.0)          # pés fixos e abertos: os braços descem entre os joelhos
    calc = k([(0, 3), (CT, 22), (30, 4), (35, 3)]); sobe = PE0['Left'].length * math.sin(rad(calc))
    jq = quadril_de_apoio('Left', gL + UP * (ANK0['Left'] + sobe), k([(0, 18), (CT, 96), (30, 26), (35, 22)]),
                          hips_xy=mundo(k([(0, -0.03), (CT, -0.15), (30, -0.04), (35, -0.03)]), 0.0, 0.0) - RIGHT * HW)   # agacha fundo o bastante p/ a mão alcançar a bola
    pelve(jq, 'Left', 0.0, k([(0, 8), (CT, 40), (30, 10), (35, 8)]), 0.0)
    tronco(k([(0, 10), (CT, 58), (30, 14), (35, 12)]), 0.0, 0.0)
    e = max(pe_apoio('Left', gL, calc), pe_apoio('Right', gR, calc))
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    nR = (rc * 0.86 - fc * 0.10 + uc * 0.42).normalized(); nL = (-rc * 0.86 - fc * 0.10 + uc * 0.42).normalized()   # laterais de cima (polegares separados)
    nR2 = (rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(); nL2 = (-rc * 0.92 - fc * 0.35 - uc * 0.15).normalized()
    poR = S + rc * 0.35 + fc * 0.15 - uc * 0.20; poL = SL - rc * 0.35 + fc * 0.15 - uc * 0.20   # cotovelo p/ fora-frente-baixo (úmero medido 65–77°)
    poR2 = S - uc * 0.40 + rc * 0.30 - fc * 0.10; poL2 = SL - uc * 0.40 - rc * 0.30 - fc * 0.10
    CHAO_B = mundo(0.30, 0.0, 0.0) + UP * R_B
    cont = {}
    if f >= CT:
        if f == CT: bola = CHAO_B.copy()
        else:
            v0 = _PEG['Brel']; v1 = (0.36, 0.0, -0.12); u = ss((f - CT) / (30 - CT))
            bola = M + (fc * (v0[0] * (1 - u) + v1[0] * u) + rc * (v0[1] * (1 - u) + v1[1] * u) + uc * (v0[2] * (1 - u) + v1[2] * u)) * ESC
        s2 = ss((f - CT) / (30 - CT))
        maos_na_bola_2(bola, fc, rc, uc, S, SL, cont, nR.lerp(nR2, s2).normalized(), nL.lerp(nL2, s2).normalized(), poR.lerp(poR2, s2), poL.lerp(poL2, s2),
                       dd=((fc * 0.7 - uc * 0.5) * (1 - s2) + (uc * 0.5 + fc * 0.8) * s2).normalized())
        if f == CT:
            _PEG['A1'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
            d = (bola - M) / ESC; _PEG['Brel'] = (d.dot(fc), d.dot(rc), d.dot(uc))
        olhar((bola - PH('Head')).normalized() * (1 - s2) + FWD * s2); return e, bola, cont
    braco_defesa('Right', 50, 16, 60, fc * 0.7 - uc * 0.5, -rc * 0.8 + fc * 0.2)    # mãos à frente da barriga: descem até a bola por cima/dentro dos joelhos
    braco_defesa('Left', 50, 16, 60, fc * 0.7 - uc * 0.5, rc * 0.8 + fc * 0.2)
    if f <= 4: _PEG['A0'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
    else: x = (f - 4) / (CT - 4); mistura_bracos(_PEG['A0'], _PEG['A1'], x * x * (3 - 2 * x))
    olhar((CHAO_B - PH('Head')).normalized()); return e, CHAO_B.copy(), cont


# ================================================================ 15) CROSSOVER (laço 36 q) e 16) DRIBLE PROTEGIDO (laço 30 q) — 15/10
# Pesquisa: biomecanica_basquete.md "Crossover e drible protegido".
DRB_PADRAO = (0.6, 0.46, 0.40)                                     # ciclo (s), pegada e soltura (fração da altura) do drible aprovado


def drb_config(T, hp, hs):
    """Física do drible para outro ciclo/altura: acha a velocidade de soltura que faz a bola quicar (e = E_PISO) e voltar à mão
    subindo, no tempo exato do ciclo (mesma conta do drible parado aprovado)."""
    global DRB_T, H_PEGA, H_SOLTA, V_SOLTA, V_PEGA
    DRB_T = T; H_PEGA = hp * ALTURA; H_SOLTA = hs * ALTURA; Tf = 0.61 * T
    def tempo(v0):
        h1 = H_SOLTA - R_B; tq = (-v0 + math.sqrt(v0 * v0 + 2 * G * h1)) / G; vq = E_PISO * (v0 + G * tq); h2 = H_PEGA - R_B
        if vq * vq < 2 * G * h2: return 9.0, 0.0
        return tq + (vq - math.sqrt(vq * vq - 2 * G * h2)) / G, math.sqrt(vq * vq - 2 * G * h2)
    lo, hi = 0.5, 8.0
    for _ in range(60):
        m = (lo + hi) / 2
        if tempo(m)[0] > Tf: lo = m
        else: hi = m
    V_SOLTA = (lo + hi) / 2; V_PEGA = tempo(V_SOLTA)[1]


_CX = {}


def voo_quique(Pr, C, Tf, t):
    """Bola solta em Pr, quica uma vez (e = E_PISO) e chega a C exatamente em Tf (s), subindo. Horizontal reto; vertical pela física."""
    zr = Pr.z - CHAO - R_B; zc = C.z - CHAO - R_B
    def tempo(v0):
        tq = (-v0 + math.sqrt(v0 * v0 + 2 * G * max(zr, 1e-4))) / G; vq = E_PISO * (v0 + G * tq)
        if vq * vq < 2 * G * zc: return 9.0, tq, vq
        return tq + (vq - math.sqrt(vq * vq - 2 * G * zc)) / G, tq, vq
    lo, hi = 0.0, 12.0
    for _ in range(60):
        m = (lo + hi) / 2
        if tempo(m)[0] > Tf: lo = m
        else: hi = m
    v0 = (lo + hi) / 2; _, tq, vq = tempo(v0)
    xy = Pr.lerp(C, min(1.0, t / Tf)); xy.z = 0.0
    if t <= tq: z = zr - v0 * t - 0.5 * G * t * t
    else: t2 = t - tq; z = vq * t2 - 0.5 * G * t2 * t2
    return Vector((xy.x, xy.y, CHAO + R_B + max(0.0, z)))


def bola_na_palma(l):
    """Bola presa na palma (contato na malha, nunca dentro)."""
    pc, pa = palma_centro(l); b = pc + pa * (R_B + 0.003)
    for _ in range(25):
        if contato_mao(l, b) >= 0.0005: break
        b = b + pa * 0.002
    return b


def pose_crossover(f, N):
    """D→E (q0–17) e E→D (q18–35): no contato a bola fica PRESA NA PALMA (a mão segue uma curva suave); solta, a bola faz a física
    real (desce, quica entre os pés, sobe) e chega à outra mão exatamente no quadro da pegada."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    drb_config(0.6, 0.42, 0.36)
    try:
        zerar(); t = f / N; cs = math.cos(2 * math.pi * t)
        gL = mundo(0.0, -0.20, 0.0); gR = mundo(0.0, 0.20, 0.0)
        jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 42 + 3 * math.cos(4 * math.pi * t), hips_xy=mundo(-0.06, 0.035 * cs, 0.0) - RIGHT * HW)
        pelve(jq, 'Left', 5 * cs, 10, 3 * cs)
        tronco(24, 4 * cs, 6 * cs)
        e = max(pe_apoio('Left', gL, 5 + 4 * max(0.0, cs)), pe_apoio('Right', gR, 5 + 4 * max(0.0, -cs)))
        H2 = N // 2; meio = 0 if f < H2 else 1; q = f % H2; u = q / H2; s = 1.0 if meio == 0 else -1.0
        ativa = 'Right' if s > 0 else 'Left'; recebe = 'Left' if s > 0 else 'Right'
        xs, xm, xe = 0.30 * s, 0.20 * s, -0.30 * s
        guarda = lambda sg: pos_abs(0.36, 0.27 * sg, H_PEGA + 0.10 * ALTURA)
        lado = lambda l: RIGHT if l == 'Right' else -RIGHT
        n_at = (UP * 0.85 + lado(ativa) * 0.40 - FWD * 0.30).normalized(); n_rc = (UP * 0.85 + lado(recebe) * 0.40 - FWD * 0.30).normalized()
        AJ = 0.004; cont = {}
        zb, toca = bola_drible(u)
        Q_SOLTA = 7                                                     # último quadro com a mão na bola (u < 0,39)
        if q <= Q_SOLTA:                                                # contato: a mão segue a curva; a bola vai presa na palma
            x = xs + (xm - xs) * (u / 0.39); vc = pos_abs(0.40, x, zb)
            mao_bola_contato(ativa, vc, n_at, FWD - lado(ativa) * 0.3, False, cont, so_palma=True, aj_fixo=AJ)
            bola = bola_na_palma(ativa); cont[ativa] = contato_mao(ativa, bola)
            if q == Q_SOLTA: _CX[meio] = bola.copy()
        else:
            rel0 = pos_abs(0.40, xm, H_SOLTA)
            mao_bola_contato(ativa, rel0.lerp(guarda(s), ss((u - 0.39) / 0.35)), n_at, FWD - lado(ativa) * 0.3, False, cont, so_palma=True, aj_fixo=AJ)
            C = pos_abs(0.40, xe, H_PEGA); Pr = _CX.get(meio, pos_abs(0.40, xm, H_SOLTA))
            bola = voo_quique(Pr, C, (H2 - Q_SOLTA) / FPS, (q - Q_SOLTA) / FPS)
        mao_bola_contato(recebe, guarda(-s).lerp(pos_abs(0.40, xe, H_PEGA), ss(u)), n_rc, FWD - lado(recebe) * 0.3, False, cont, so_palma=True, aj_fixo=AJ)
        olhar(FWD + UP * 0.05 + RIGHT * 0.12 * cs); return e, bola, cont
    finally: drb_config(*DRB_PADRAO)


PRO_BXY = (0.28, 0.41)                                               # medido: cotovelo até 30°, bola ≥ 2 cm do corpo


def pose_drible_protegido(f, N):
    """Corpo de lado para o defensor (ombro esq. à frente), bola baixa do lado de trás, batida de 0,5 s, braço da frente protegendo.
    No contato a bola fica presa na palma; solta, faz a física real e volta à mesma mão no quadro da pegada."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    drb_config(16 / FPS, 0.38, 0.32)                                     # 0,53 s por quique (0,5 s dava tranco na inversão da mão)
    try:
        zerar(); t = f / N; sw = math.sin(2 * math.pi * t)
        gL = mundo(0.08, -0.20, 0.0); gR = mundo(-0.08, 0.22, 0.0)
        jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 50 + 2 * math.sin(4 * math.pi * t), hips_xy=mundo(-0.07, 0.02 * sw, 0.0) - RIGHT * HW)   # joelhos ~50° (mais fundo, a coxa bate na bola)
        pelve(jq, 'Left', -28, 12, 0.0)
        tronco(36, 0.0, -12)                                                # tronco inclinado abaixa o ombro: o braço do drible dobra
        e = max(pe_apoio('Left', gL, 6.0), pe_apoio('Right', gR, 24.0))
        Hq = 16; q = f % Hq; u = q / Hq; zb, toca = bola_drible(u)
        bxy = pos_abs(PRO_BXY[0], PRO_BXY[1], 0.0); bxy.z = 0.0              # ponto do quique fixo no chão, fora da perna (escolhido por medida)
        B = lambda z: Vector((bxy.x, bxy.y, CHAO + z))
        nR = (UP * 0.9 - FWD * 0.2 + RIGHT * 0.2).normalized(); AJ = 0.004; cont = {}
        Q_SOLTA = 6                                                      # u < 0,39 → q0–6
        if q <= Q_SOLTA:
            mao_bola_contato('Right', B(zb), nR, FWD * 0.6 + RIGHT * 0.4, False, cont, so_palma=True, aj_fixo=AJ)
            bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
            if q == Q_SOLTA: _CX['P'] = bola.copy()
        else:
            mao_bola_contato('Right', B(mao_espera(u)), nR, FWD * 0.6 + RIGHT * 0.4, False, cont, so_palma=True, aj_fixo=AJ)
            bola = voo_quique(_CX.get('P', B(H_SOLTA)), B(H_PEGA), (Hq - Q_SOLTA) / FPS, (q - Q_SOLTA) / FPS)
        fc, rc, uc = eixos_peito()
        braco_defesa('Left', 72, 18, 88, fc * 0.4 + uc * 0.6, fc * 0.8 - uc * 0.2)
        olhar(FWD + UP * 0.05); return e, bola, cont
    finally: drb_config(*DRB_PADRAO)


# ================================================================ 17) BASE DE ATAQUE (laço 36 q) e 18) PARADA BRUSCA (30 q) — 15/10
# Pesquisa: biomecanica_basquete.md "Base de ataque (ameaça tripla) e parada brusca".
def pose_base_atacante(f, N):
    """Ameaça tripla: pés na largura dos ombros, joelhos ~35°, bola baixa no quadril direito com as duas mãos, cabeça erguida."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (10, 12, 6); POLEGAR_BOLA = (10, 4)
    zerar(); t = f / N; sw = math.sin(2 * math.pi * t)
    gL = mundo(0.02, -0.19, 0.0); gR = mundo(-0.04, 0.19, 0.0)
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 35 + 2 * math.sin(4 * math.pi * t), hips_xy=mundo(-0.05, 0.02 * sw, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', -6 + 2 * sw, 10, 1.5 * sw)
    tronco(20 + 1.0 * math.sin(4 * math.pi * t + 0.5), -1.0 * sw, -8 + 2 * sw)
    e = max(pe_apoio('Left', gL, 6 + 2 * max(0.0, -sw)), pe_apoio('Right', gR, 6 + 2 * max(0.0, sw)))
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    bola = M + (fc * 0.38 + rc * 0.09 - uc * 0.34) * ESC + UP * (0.004 * ESC * math.sin(2 * math.pi * t + 1.0))   # na frente da cintura, puxada à direita (o braço esq. não cruza o corpo)
    cont = {}
    mao_bola_contato('Right', bola, (rc * 0.80 - fc * 0.45 + uc * 0.25).normalized(), (fc * 0.7 + uc * 0.6).normalized(), True, cont,
                     polo=S - uc * 0.40 + rc * 0.30 - fc * 0.10, so_palma=True)
    mao_bola_contato('Left', bola, (-rc * 0.85 + fc * 0.10 + uc * 0.25).normalized(), (fc * 0.7 + uc * 0.6).normalized(), True, cont,
                     polo=SL - uc * 0.40 - rc * 0.30 - fc * 0.10, so_palma=True)                 # mão esq. na lateral esquerda da bola
    olhar(FWD + UP * 0.10); return e, bola, cont


PAR_POUSA = 11; PAR_V = 0.05
_PAR = {}


def par_x(f):
    """Avanço do quadril (m de adulto): corre a 1,5 m/s, voa, pousa no q11 e para em 6 q SEM passar dos pés (que pousam à frente)."""
    v = PAR_V
    if f <= PAR_POUSA: return v * f
    u = min(1.0, (f - PAR_POUSA) / 6.0); return herm(v * PAR_POUSA, v * PAR_POUSA + 0.15, v * 6, 0.0, u)


def pose_parada_brusca(f, N):
    """Chega correndo com a bola no peito, salto curto, pousa com os DOIS pés juntos no q11 (joelho 38° → ~70°) e volta à base."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (6, 8, 4); POLEGAR_BOLA = (8, 2)
    zerar(); k = lambda ks: cr(ks, f); dt = 1.0 / FPS
    g0 = mundo(0.0, -0.18, 0.0) + UP * ANK0['Left']
    Z = {kk: quadril_de_apoio('Left', g0, v, hips_xy=mundo(0.0, 0.0, 0.0) - RIGHT * HW).z for kk, v in (('k30', 30), ('k38', 38), ('k70', 70), ('k40', 40))}
    xh = par_x(f); xp = PAR_V * PAR_POUSA + 0.08                       # pés pousam 8 cm à frente do quadril (freiam; mais longe a perna não alcança)
    if f <= 6: z = herm(Z['k30'], Z['k30'], 0.0, 0.0, f / 6.0)                                              # último apoio (sem subir: a perna alcança o pouso)
    elif f <= PAR_POUSA: x = (f - 6) / (PAR_POUSA - 6); z = herm(Z['k30'], Z['k38'], 0.0, -0.05 * ESC * 5 * 30 * dt, x)
    elif f <= PAR_POUSA + 6: x = (f - PAR_POUSA) / 6.0; z = herm(Z['k38'], Z['k70'], -0.05 * ESC * 6 * 30 * dt, 0.0, x)
    else: z = herm(Z['k70'], Z['k40'], 0.0, 0.0, min(1.0, (f - PAR_POUSA - 6) / (N - 1 - PAR_POUSA - 6)))
    jq = mundo(xh - 0.04, 0.0, 0.0) - RIGHT * HW; jq.z = z
    pelve(jq, 'Left', 0.0, k([(0, 10), (PAR_POUSA, 6), (PAR_POUSA + 6, 16), (N - 1, 12)]), 0.0)
    tronco(k([(0, 14), (PAR_POUSA, 10), (PAR_POUSA + 6, 26), (N - 1, 20)]), 0.0, 0.0)
    # pé direito: último apoio (q0–5) e salto até pousar ao lado do esquerdo; pé esquerdo: vem do balanço e pousa junto
    PR0 = mundo(0.10, 0.12, 0.0); PRL = mundo(xp, 0.18, 0.0); PL0 = mundo(-0.20, -0.12, 0.0); PLL = mundo(xp, -0.18, 0.0)
    if f <= 5: pr = PR0; cR = 25 * ss((f - 1) / 4.0)
    elif f < PAR_POUSA: x = (f - 5) / (PAR_POUSA - 5); pr = PR0.lerp(PRL, herm(0, 1, 0.8, 0.0, min(1.0, x / 0.85))) + UP * (0.16 * ESC * math.sin(math.pi * x) ** 2); cR = 25 * (1 - ss(x))      # arco alto: a ponta não raspa antes do pouso
    else: pr = PRL; cR = k([(PAR_POUSA, 10), (PAR_POUSA + 4, 24), (PAR_POUSA + 12, 20), (29, 9)])          # calcanhar sobe no amortecimento (tornozelo ≤ 20°)
    if f < PAR_POUSA: x = f / PAR_POUSA; pl = PL0.lerp(PLL, herm(0, 1, 1.2, 0.0, min(1.0, x / 0.9))) + UP * (0.20 * ESC * math.sin(math.pi * (0.40 + 0.60 * x)) ** 2); cL = 6.0   # arco alto: a ponta não toca o chão nem raspa antes do pouso   # o avanço termina 1 q antes: o pé pousa descendo, parado
    else: pl = PLL; cL = k([(PAR_POUSA, 10), (PAR_POUSA + 4, 24), (PAR_POUSA + 12, 20), (29, 9)])
    e = max(pe_apoio('Right', pr, cR), pe_apoio('Left', pl, cL))
    if 5 < f < PAR_POUSA: pe_segue_canela('Right', math.sin(math.pi * (f - 5) / (PAR_POUSA - 5)) * 0.5, 4)
    if f < PAR_POUSA: pe_segue_canela('Left', 0.9 * (1 - ss((f - 5) / 5.0)), 15)          # pé esq. no ar atrás: ponta para baixo, chapa só ao pousar
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    bola = M + (fc * 0.40 - uc * 0.10) * ESC
    cont = {}
    mao_bola_contato('Right', bola, (rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(), (uc * 0.5 + fc * 0.8).normalized(), True, cont,
                     polo=S - uc * 0.40 + rc * 0.30 - fc * 0.10, so_palma=True)
    mao_bola_contato('Left', bola, (-rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(), (uc * 0.5 + fc * 0.8).normalized(), True, cont,
                     polo=SL - uc * 0.40 - rc * 0.30 - fc * 0.10, so_palma=True)
    olhar(FWD + UP * 0.08); return e, bola, cont


# ================================================================ 19) CORRER NA QUADRA e 20) DRIBLE CORRENDO (laço 20 q = 2 passos, NO LUGAR / esteira) — 16/10
# Pesquisa (biomecanica_basquete.md "Correr"): joelho ~13° no contato, ~44° no pico do apoio; balanço com o joelho dobrado (~90°);
# fase de voo entre os passos; braços a 90° balançando ao contrário das pernas; tronco ~8–12° à frente.
# O quadril é balístico de verdade: no voo faz a parábola com g; no apoio desce e sobe com a MESMA velocidade de saída/chegada.
CORR_N = 20; CORR_APOIO = 0.34; CORR_L = 0.52                   # quadros do laço, fração de apoio de cada pé, quanto o pé anda no apoio (m adulto)
ESTEIRA.update({'bq_correr': CORR_L * ESC / (CORR_APOIO * CORR_N), 'bq_drible_correndo': CORR_L * ESC / (CORR_APOIO * CORR_N)})
_CORR_X = [(0, -0.26), (0.1, -0.361),            # sai com a velocidade do chão (−1,01/unid.)
            (0.3, -0.38), (0.5, -0.12), (0.7, 0.20), (0.9, 0.36), (1.0, 0.26)]   # pé no balanço (fwd)
_CORR_Z = [(0, 0.0), (0.1, 0.03), (0.3, 0.25), (0.5, 0.24), (0.7, 0.12), (0.9, 0.04), (1.0, 0.0)]       # pé no balanço (altura)


def corr_pe(p):
    """(fwd, alt, calcanhar, s_balanço) do pé na fase p do ciclo dele; s_balanço < 0 = apoio."""
    if p < CORR_APOIO:
        s_ = p / CORR_APOIO; return CORR_L / 2 - CORR_L * s_, 0.0, 10 + 25 * ss((s_ - 0.3) / 0.7), -1.0   # pisa com a frente do pé
    s_ = (p - CORR_APOIO) / (1 - CORR_APOIO)
    return cr(_CORR_X, s_), cr(_CORR_Z, s_), 35 - 25 * ss(s_ / 0.9), s_


def corr_quadril_z(t, Zc):
    """Altura do quadril: apoio = Zc − Dz·sin(πs); voo = parábola com g. Velocidades iguais nas emendas (sem tranco)."""
    Ts = CORR_APOIO * CORR_N / FPS; Tf = (0.5 - CORR_APOIO) * CORR_N / FPS
    v0 = G * Tf / 2; Dz = v0 * Ts / math.pi
    tau = (t % 0.5) * CORR_N / FPS
    if tau <= Ts: return Zc - Dz * math.sin(math.pi * tau / Ts)
    tv = tau - Ts; return Zc + v0 * tv - 0.5 * G * tv * tv


def corr_pernas(t, tronco_flex):
    """Pernas, pelve e tronco da corrida (pé esq. pousa em t = 0, o dir. em t = 0,5)."""
    Zc = quadril_de_apoio('Left', mundo(CORR_L / 2, -0.08, 0.0) + UP * ANK0['Left'], 18, hips_xy=mundo(0.0, 0.0, 0.0)).z
    sway = -0.012 * math.cos(2 * math.pi * (t - 0.17))
    jq = mundo(0.0, sway, 0.0); jq.z = corr_quadril_z(t, Zc)
    yaw = 7 * math.cos(2 * math.pi * t)
    pelve(jq, 'Left', yaw, 10, 2.0 * math.cos(2 * math.pi * (t - 0.17)))
    tronco(tronco_flex, -1.0 * math.cos(2 * math.pi * (t - 0.17)), -0.9 * yaw)
    e = 0.0
    for l, ph in (('Left', 0.0), ('Right', 0.5)):
        x, z, calc, sb = corr_pe((t + ph) % 1.0)
        e = max(e, pe_apoio(l, mundo(x, 0.08 if l == 'Right' else -0.08, z), calc))
        if sb >= 0: pe_segue_canela(l, 0.85 * ss(sb / 0.3) * (1 - ss((sb - 0.7) / 0.3)), 12)   # entra e sai suave (sem tranco)
    return e


def braco_corrida(l, t, fase):
    """Braço a ~90° balançando (para trás ~−35°, para a frente ~+45°)."""
    c = math.cos(2 * math.pi * (t - fase))
    braco_livre(l, 6 + 40 * c, 20, 85 + 10 * c, dedos_dir=FWD + UP * 0.4, palma=-(RIGHT if l == 'Right' else -RIGHT), curl=(40, 50, 30))


def pose_correr(f, N):
    """Correr na quadra sem bola."""
    zerar(); t = f / N
    e = corr_pernas(t, 10)
    braco_corrida('Right', t, 0.0); braco_corrida('Left', t, 0.5)     # braço dir. à frente quando o pé esq. pousa
    olhar(FWD + UP * 0.03); return e, BOLA_FORA.copy(), {}


def pose_drible_correndo(f, N):
    """Correndo e batendo a bola à frente, do lado direito: 1 quique por passada (a bola acompanha o corpo; quica e volta à mão).
    No contato a bola fica presa na palma; solta, faz a física real (desce, quica, sobe) até a mão no quadro da pegada."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    drb_config(N / FPS, 0.51, 0.46)
    try:
        zerar(); t = f / N
        e = corr_pernas(t, 14)
        braco_corrida('Left', t, 0.5)
        B = lambda z: pos_abs(0.44, 0.40, z)                              # perto do ombro: o braço não estica até o limite                              # à frente e por fora da coxa (braço longe do peito)
        u = f / N; zb, toca = bola_drible(u); Q_SOLTA = math.ceil(0.39 * N) - 1
        nR = (UP * 0.85 - FWD * 0.50).normalized(); AJ = 0.004; cont = {}
        if f <= Q_SOLTA:
            mao_bola_contato('Right', B(zb), nR, FWD + RIGHT * 0.15, False, cont, so_palma=True, aj_fixo=AJ)
            bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
            if f == Q_SOLTA: _CX['DC'] = bola.copy()
        else:
            zr = bola_drible(Q_SOLTA / N)[0]; vr = (zr - bola_drible((Q_SOLTA - 1) / N)[0]) * FPS; Td = (N - Q_SOLTA) / FPS
            tq = (Q_SOLTA / N) * DRB_T; xq = (Q_SOLTA / N) / 0.39; tc = 0.39 * DRB_T     # velocidade EXATA da mão na soltura (derivada da curva de contato)
            dz = ((6 * xq * xq - 6 * xq) * H_PEGA + (3 * xq * xq - 4 * xq + 1) * V_PEGA * tc + (-6 * xq * xq + 6 * xq) * H_SOLTA + (3 * xq * xq - 2 * xq) * (-V_SOLTA * tc)) / tc
            zm = herm(zr, H_PEGA, dz * Td, 0.5 * V_PEGA * Td, (f - Q_SOLTA) / (N - Q_SOLTA))   # mão sai com a velocidade da bola e freia suave
            mao_bola_contato('Right', B(zm), nR, FWD + RIGHT * 0.15, False, cont, so_palma=True, aj_fixo=AJ)
            bola = voo_quique(_CX.get('DC', B(H_SOLTA)), B(H_PEGA), (N - Q_SOLTA) / FPS, (f - Q_SOLTA) / FPS)
        olhar(FWD + UP * 0.03); return e, bola, cont
    finally: drb_config(*DRB_PADRAO)


# ================================================================ 21) RECUAR NA DEFESA (laço 20 q = 2 passos de costas, NO LUGAR / esteira) — 16/10
# Corrida de costas da defesa: base baixa (joelhos ~38°), na frente dos pés (calcanhar leve), passos curtos e rápidos sem fase de voo
# (sempre um pé no chão), tronco ~25° à frente, braços abertos de defesa, olhando o atacante à frente.
REC_N = 20; REC_D = 0.60; REC_L = 0.40                                  # quadros, fração de apoio, quanto o pé anda no apoio (m adulto)
ESTEIRA['bq_recuar_defesa'] = -REC_L * ESC / (REC_D * REC_N)           # o chão "anda" para a frente (ele vai para trás)


def rec_pe(p):
    """(fwd, alt, calcanhar, s_balanço) do pé na fase p: no apoio vai de trás para a frente (o corpo recua); no balanço volta para trás."""
    if p < REC_D: s_ = p / REC_D; return -REC_L / 2 + REC_L * s_, 0.0, 16.0, -1.0
    s_ = (p - REC_D) / (1 - REC_D); m = REC_L * (1 - REC_D) / REC_D
    return herm(REC_L / 2, -REC_L / 2, m, m, s_), 0.05 * math.sin(math.pi * s_) ** (1.4 if s_ < 0.5 else 0.8), 16.0 + 6 * math.sin(math.pi * s_) ** 2, s_


def pose_recuar_defesa(f, N):
    zerar(); t = f / N
    sway = 0.018 * math.cos(2 * math.pi * (t - 0.30))
    jq = quadril_de_apoio('Left', mundo(0.0, -0.17, 0.0) + UP * ANK0['Left'], 38, hips_xy=mundo(-0.05, sway, 0.0) - RIGHT * HW)
    jq = jq + UP * (0.006 * ESC * math.cos(4 * math.pi * (t - 0.30)))
    yaw = 4 * math.cos(2 * math.pi * t)
    pelve(jq, 'Left', yaw, 13, 2.0 * math.cos(2 * math.pi * (t - 0.30)))
    tronco(25, -1.0 * math.cos(2 * math.pi * (t - 0.30)), -0.7 * yaw)
    e = 0.0
    for l, ph in (('Left', 0.0), ('Right', 0.5)):
        x, z, calc, sb = rec_pe((t + ph) % 1.0)
        e = max(e, pe_apoio(l, mundo(x, 0.17 if l == 'Right' else -0.17, z), calc))
        if sb >= 0: pe_segue_canela(l, 0.5 * math.sin(math.pi * sb) ** 2, 10)
    fc, rc, uc = eixos_peito(); c = math.cos(2 * math.pi * t)
    braco_defesa('Right', 42 - 5 * c, 58, 45, fc * 0.55 + rc * 0.45 + uc * 0.35, fc * 0.85 + rc * 0.3)
    braco_defesa('Left', 42 + 5 * c, 58, 45, fc * 0.55 - rc * 0.45 + uc * 0.35, fc * 0.85 - rc * 0.3)
    olhar(FWD + UP * 0.08); return e, BOLA_FORA.copy(), {}


# ================================================================ 22) ENTRE AS PERNAS (laço 36 q) — 16/10
# Base escalonada (pé esq. à frente, joelhos ~48°). Ida (q0–17): a mão dir. empurra a bola por fora/à frente, ela quica ENTRE os pés
# e chega à mão esq. atrás à esquerda. Volta (q18–35): a esq. empurra para a frente entre as pernas até a dir. Mesma física do crossover.
ENT_P = {0: ((0.50, 0.20), (0.30, 0.10), (-0.18, -0.36)), 1: ((-0.18, -0.36), (-0.10, -0.16), (0.50, 0.20))}   # (início, soltura, pegada) — escolhidos por grade medida (bola ≥ 1 cm das pernas)
ENT_PE = (0.20, 0.27)
ENT_N = {'Right': (UP * 0.85 + RIGHT * 0.40 + FWD * 0.30), 'Left': (UP * 0.85 - RIGHT * 0.50 + FWD * 0.05)}       # palma em cima/por fora


def pose_entre_pernas(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    drb_config(0.6, 0.42, 0.36)
    try:
        zerar(); t = f / N; cs = math.cos(2 * math.pi * t)
        gL = mundo(ENT_PE[0], -ENT_PE[1], 0.0); gR = mundo(-ENT_PE[0], ENT_PE[1], 0.0)      # base larga e escalonada (a bola passa entre os pés)
        jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 48 + 2 * math.cos(4 * math.pi * t), hips_xy=mundo(-0.04, 0.025 * cs, 0.0) - RIGHT * HW)
        pelve(jq, 'Left', -12 + 3 * cs, 11, 2 * cs)
        tronco(28, 3 * cs, 4 * cs)
        e = max(pe_apoio('Left', gL, 6.0), pe_apoio('Right', gR, 34.0))   # pé de trás: calcanhar erguido (tornozelo ≤ 20°)
        H2 = N // 2; meio = 0 if f < H2 else 1; q = f % H2; u = q / H2
        ativa, recebe = ('Right', 'Left') if meio == 0 else ('Left', 'Right')
        (fs, ls), (fm, lm), (fe, le) = ENT_P[meio]
        P_ = lambda fw, la, z: pos_abs(fw, la, z)
        n_at = ENT_N[ativa].normalized(); n_rc = ENT_N[recebe].normalized(); dd = FWD + UP * 0.1
        espera = lambda fw, la: P_(fw, la, H_PEGA + 0.08 * ALTURA)
        AJ = 0.004; cont = {}
        zb, toca = bola_drible(u); Q_SOLTA = 7
        if q <= Q_SOLTA:
            k_ = (u / 0.39) ** 2; vc = P_(fs + (fm - fs) * k_, ls + (lm - ls) * k_, zb)     # sai da pegada parada e acelera até a soltura
            mao_bola_contato(ativa, vc, n_at, dd, False, cont, so_palma=True, aj_fixo=AJ)
            bola = bola_na_palma(ativa); cont[ativa] = contato_mao(ativa, bola)
            if q == Q_SOLTA: _CX[('E', meio)] = bola.copy()
        else:
            Tr = H2 - 1 - Q_SOLTA; vf = 2 * (fm - fs) / (0.39 * H2); vl = 2 * (lm - ls) / (0.39 * H2); x2 = (q - Q_SOLTA) / Tr
            hf = herm(fm, fs, 0.5 * vf * Tr, 0.0, x2); hl = herm(lm, ls, 0.5 * vl * Tr, 0.0, x2)        # freia e volta ao ponto onde recebe a próxima
            mao_bola_contato(ativa, P_(hf, hl, H_SOLTA).lerp(espera(hf, hl), ss((u - 0.39) / 0.35)), n_at, dd, False, cont, so_palma=True, aj_fixo=AJ)
            bola = voo_quique(_CX.get(('E', meio), P_(fm, lm, H_SOLTA)), P_(fe, le, H_PEGA), (H2 - Q_SOLTA) / FPS, (q - Q_SOLTA) / FPS)
        mao_bola_contato(recebe, espera(fe, le).lerp(P_(fe, le, H_PEGA), ss(u)), n_rc, dd, False, cont, so_palma=True, aj_fixo=AJ)
        olhar(FWD + UP * 0.05); return e, bola, cont
    finally: drb_config(*DRB_PADRAO)


# ================================================================ 23) PELAS COSTAS (laço 36 q) — 16/10
# Base paralela (joelhos ~45°). Ida (q0–17): a mão dir. pega a bola à direita, contorna o quadril POR TRÁS (curva contínua) e empurra
# para baixo e para a esquerda; a bola quica atrás dos pés e sobe à mão esq. à frente/esquerda. Volta (q18–35): espelhada.
POR_P = ((-0.06, 0.52), (-0.22, 0.44), (-0.38, 0.24), (-0.06, -0.52))   # escolhidos por grade medida (bola ≥ 2 cm do corpo)   # (pegada, lateral, soltura atrás, pegada da outra mão) — lado dir.


POR_DD = lambda l: -UP * 0.7 - (RIGHT if l == 'Right' else -RIGHT) * 0.3 - FWD * 0.2    # dedos atrás do corpo: para baixo (giro ~90°, não 180°)


def por_pts(meio):
    sg = 1.0 if meio == 0 else -1.0
    return [(a, b * sg) for a, b in POR_P]


def pose_por_tras(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    drb_config(0.6, 0.42, 0.36)
    try:
        zerar(); t = f / N; cs = math.cos(2 * math.pi * t)
        gL = mundo(0.0, -0.22, 0.0); gR = mundo(0.0, 0.22, 0.0)
        jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 45 + 2 * math.cos(4 * math.pi * t), hips_xy=mundo(-0.03, 0.03 * cs, 0.0) - RIGHT * HW)
        pelve(jq, 'Left', 6 * cs, 10, 2.5 * cs)                         # quadril gira para o lado da mão que leva a bola
        tronco(24, 3 * cs, 6 * cs)
        e = max(pe_apoio('Left', gL, 6 + 4 * max(0.0, cs)), pe_apoio('Right', gR, 6 + 4 * max(0.0, -cs)))
        H2 = N // 2; meio = 0 if f < H2 else 1; q = f % H2; u = q / H2
        ativa, recebe = ('Right', 'Left') if meio == 0 else ('Left', 'Right')
        (fs, ls), (fv, lv), (fm, lm), (fe, le) = por_pts(meio)
        lado = lambda l: RIGHT if l == 'Right' else -RIGHT
        espera = lambda fw, la: pos_abs(fw, la, H_PEGA + 0.08 * ALTURA)
        AJ = 0.004; cont = {}; Q_SOLTA = 7
        zb, toca = bola_drible(u)
        if q <= Q_SOLTA:
            k_ = (u / 0.39) ** 2
            hf = (1 - k_) ** 2 * fs + 2 * k_ * (1 - k_) * fv + k_ ** 2 * fm; hl = (1 - k_) ** 2 * ls + 2 * k_ * (1 - k_) * lv + k_ ** 2 * lm
            kl = ss(u / 0.39)                                                 # giro da mão espalhado pelo contato todo
            n_at = (UP * 0.75 + lado(ativa) * 0.55 + FWD * 0.25 * (1 - 2 * kl)).normalized()    # palma por fora/em cima; atrás empurra p/ o centro
            dd = (FWD * (1 - kl) + POR_DD(ativa) * kl + UP * 0.05).normalized()
            mao_bola_contato(ativa, pos_abs(hf, hl, zb), n_at, dd, False, cont, so_palma=True, aj_fixo=AJ)
            bola = bola_na_palma(ativa); cont[ativa] = contato_mao(ativa, bola)
            if q == Q_SOLTA: _CX[('P', meio)] = bola.copy()
        else:
            Tr = H2 - 1 - Q_SOLTA; x2 = (q - Q_SOLTA) / Tr; dq = 2.0 / (0.39 * H2)
            vf = 2 * (fm - fv) * dq; vl = 2 * (lm - lv) * dq                 # velocidade (m/q) na soltura (derivada da curva)
            hf = herm(fm, fs, 0.5 * vf * Tr, 0.0, x2); hl = herm(lm, ls, 0.5 * vl * Tr, 0.0, x2)
            n_at = (UP * 0.75 + lado(ativa) * 0.55 - FWD * 0.25 * (1 - 2 * ss(x2))).normalized()
            dd = (POR_DD(ativa) * (1 - ss(x2)) + FWD * ss(x2) + UP * 0.05).normalized()
            mao_bola_contato(ativa, pos_abs(hf, hl, H_SOLTA).lerp(espera(hf, hl), ss((u - 0.39) / 0.35)), n_at, dd, False, cont, so_palma=True, aj_fixo=AJ)
            bola = voo_quique(_CX.get(('P', meio), pos_abs(fm, lm, H_SOLTA)), pos_abs(fe, le, H_PEGA), (H2 - Q_SOLTA) / FPS, (q - Q_SOLTA) / FPS)
        n_rc = (UP * 0.75 + lado(recebe) * 0.55 + FWD * 0.25).normalized()
        mao_bola_contato(recebe, espera(fe, le).lerp(pos_abs(fe, le, H_PEGA), ss(u)), n_rc, (FWD + UP * 0.05).normalized(), False, cont, so_palma=True, aj_fixo=AJ)
        olhar(FWD + UP * 0.05); return e, bola, cont
    finally: drb_config(*DRB_PADRAO)


# ================================================================ 24) GIRO COM A BOLA / SPIN (37 q) — 16/10
# Pivô reverso no pé esquerdo (ponta no chão, calcanhar erguido): a mão dir. bate a bola forte para baixo; enquanto ela quica, o corpo
# INTEIRO gira 360° (rígido, em volta da ponta do pé esq.) no sentido horário visto de cima (a perna dir. vai para trás, recolhida);
# termina de frente e pega a bola de volta na mesma mão. A pose é montada de frente e depois girada (polos/eixos continuam certos);
# a bola no ar não gira com o corpo (física real).
GIRO_N = 37; GIRO_SOLTA = 10; GIRO_PEGA = 27; GIRO_T0, GIRO_T1 = 11, 24


def giro_ang(f):
    x = min(1.0, max(0.0, (f - GIRO_T0) / (GIRO_T1 - GIRO_T0)))
    return 360.0 * x * x * x * (x * (6 * x - 15) + 10)               # graus (horário visto de cima); aceleração zero nas pontas (sem tranco)


def girar_corpo(piv, ang):
    if abs(ang % 360.0) < 1e-6: return Matrix.Identity(4)
    Mw = Matrix.Translation(piv) @ Quaternion(UP, rad(-ang)).to_matrix().to_4x4() @ Matrix.Translation(-piv)
    P['Hips'].matrix = W.inverted() @ Mw @ W @ P['Hips'].matrix; upd(); return Mw


def pose_giro(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    drb_config(0.9, 0.45, 0.40)                                         # batida alta e forte (bola no ar ~0,55 s, o tempo do giro)
    try:
        zerar(); k = lambda ks: cr(ks, f); a = giro_ang(f); gw = ss((f - 9) / 3.0) * (1 - ss((f - GIRO_T1) / 3.0)); gz = ss((f - 8) / 3.0) * (1 - ss((f - GIRO_T1 - 1) / 3.0))   # pé sobe antes de recolher e só desce depois de voltar
        gL = mundo(0.06, -0.20, 0.0); gR0 = mundo(0.0, 0.22, 0.0)
        gR = gR0.lerp(mundo(-0.12, 0.08, 0.0), gw) + UP * (0.08 * ESC * gz)   # perna dir. recolhida e no ar durante o giro
        jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], k([(0, 42), (GIRO_SOLTA, 48), (GIRO_T0 + 3, 40), (GIRO_T1, 44), (N - 1, 42)]),
                              hips_xy=mundo(-0.04 + 0.04 * gw, -0.06 * gw, 0.0) - RIGHT * HW)   # peso vai para o pé de pivô
        pelve(jq, 'Left', 0.0, 10, -3 * gw)
        tronco(k([(0, 24), (GIRO_SOLTA, 28), (GIRO_T0 + 6, 18), (GIRO_T1, 24), (N - 1, 24)]), -3 * gw, 6 * gw)   # ombro dir. puxa o giro
        e = pe_apoio('Left', gL, 8 + 20 * gw)
        if gz > 0.02:
            pe_apoio('Right', gR, 10 + 20 * gw); pe_segue_canela('Right', 0.7 * gw, 15)
        else: e = max(e, pe_apoio('Right', gR, 8.0))
        braco_livre('Left', 40 + 10 * gw, 45 + 15 * gw, 70, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)   # braço esq. aberto (equilíbrio)
        B = lambda z: pos_abs(0.36, 0.40, z); nR = (UP * 0.92 - FWD * 0.35).normalized(); cont = {}; AJ = 0.004   # bola longe do círculo da perna recolhida
        if f <= GIRO_SOLTA or f >= GIRO_PEGA:                           # mão na bola (corpo de frente: giro 0 ou 360)
            u = (f / 27.0) if f <= GIRO_SOLTA else ((f - GIRO_PEGA) / 27.0); zb, _ = bola_drible(u)
            mao_bola_contato('Right', B(zb), nR, FWD + RIGHT * 0.15, False, cont, so_palma=True, aj_fixo=AJ)
            olhar(FWD + UP * 0.05)
            bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
            if f == GIRO_SOLTA: _CX['G'] = bola.copy()
            return e, bola, cont
        u = f / 27.0
        hw = ss((f - GIRO_SOLTA) / 4.0) * (1 - ss((f - GIRO_T1) / 3.0))   # mão recolhida junto ao corpo durante o giro
        xq = (GIRO_SOLTA / 27.0) / 0.39; tc = 0.39 * DRB_T; Td = (GIRO_PEGA - GIRO_SOLTA) / FPS          # velocidade EXATA da mão na soltura
        dz = ((6 * xq * xq - 6 * xq) * H_PEGA + (3 * xq * xq - 4 * xq + 1) * V_PEGA * tc + (-6 * xq * xq + 6 * xq) * H_SOLTA + (3 * xq * xq - 2 * xq) * (-V_SOLTA * tc)) / tc
        zm = herm(bola_drible(GIRO_SOLTA / 27.0)[0], H_PEGA, dz * Td, 0.5 * V_PEGA * Td, (f - GIRO_SOLTA) / (GIRO_PEGA - GIRO_SOLTA))
        mao_bola_contato('Right', B(zm).lerp(pos_abs(0.30, 0.30, H_PEGA + 0.10 * ALTURA), hw), nR, FWD + RIGHT * 0.15, False, cont, so_palma=True, aj_fixo=AJ)
        olhar(FWD + UP * 0.05 + RIGHT * 0.6 * gw)                       # a cabeça puxa o giro
        piv = PH('LeftToeBase').copy(); piv.z = CHAO
        girar_corpo(piv, a)
        bola = voo_quique(_CX.get('G', B(H_SOLTA)), B(H_PEGA), (GIRO_PEGA - GIRO_SOLTA) / FPS, (f - GIRO_SOLTA) / FPS)
        return e, bola, cont
    finally: drb_config(*DRB_PADRAO)


# ================================================================ 25) HESITAÇÃO (45 q, não laço; anda para a frente de verdade) — 16/10
# q0–17 drible normal na base; q18–29 HESITAÇÃO: ergue o corpo (tronco ~8°, joelhos ~22°), cabeça olhando a cesta, batida mais lenta
# e alta (finge parar); q29–44 ARRANCADA: abaixa, tronco ~30° à frente, pé dir. plantado empurra (calcanhar sobe), passo largo da perna
# esq.; a bola é empurrada para a frente (física real) e pega lá na frente no q42.
HES_N = 45; HES_C2 = 18; HES_SOLTA2 = 27; HES_PEGA2 = 42; HES_PASSO = (31, 39)
HES_P1 = (0.36, 0.40); HES_P2 = (0.64, 0.40)


def hes_hand_xy(f):
    if f <= HES_SOLTA2: return HES_P1
    x = ss((f - HES_SOLTA2) / (HES_PEGA2 - HES_SOLTA2)); return (HES_P1[0] + (HES_P2[0] - HES_P1[0]) * x, HES_P1[1] + (HES_P2[1] - HES_P1[1]) * x)


def voo_vel(zr_abs, zc_abs, Tf):
    """Mesma conta do voo_quique: velocidade de saída para baixo (v0) e de chegada para cima, para quicar uma vez e chegar em Tf."""
    zr = zr_abs - CHAO - R_B; zc = zc_abs - CHAO - R_B
    def tempo(v0):
        tq = (-v0 + math.sqrt(v0 * v0 + 2 * G * max(zr, 1e-4))) / G; vq = E_PISO * (v0 + G * tq)
        if vq * vq < 2 * G * zc: return 9.0, 0.0
        return tq + (vq - math.sqrt(vq * vq - 2 * G * zc)) / G, math.sqrt(vq * vq - 2 * G * zc)
    lo, hi = 0.0, 12.0
    for _ in range(60):
        m = (lo + hi) / 2
        if tempo(m)[0] > Tf: lo = m
        else: hi = m
    v0 = (lo + hi) / 2; return v0, tempo(v0)[1]


def pose_hesitacao(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    if f == 0: _CX.pop('HC', None)
    zerar(); k = lambda ks: cr(ks, f)
    gR = mundo(0.0, 0.20, 0.0); gL0 = mundo(0.04, -0.20, 0.0); gL1 = mundo(0.54, -0.18, 0.0)
    hx = k([(0, -0.06), (HES_C2, -0.06), (26, -0.09), (30, -0.06), (36, 0.12), (39, 0.20), (44, 0.28)])
    jq = quadril_de_apoio('Right', gR + UP * ANK0['Right'], k([(0, 42), (HES_C2, 40), (24, 22), (29, 24), (34, 50), (44, 42)]),
                          hips_xy=mundo(hx, 0.0, 0.0) + RIGHT * HW)
    pelve(jq, 'Right', k([(0, -6), (24, -2), (34, -10), (44, -6)]), k([(0, 9), (24, 4), (34, 14), (44, 12)]), 0.0)
    tronco(k([(0, 22), (HES_C2, 22), (24, 8), (29, 9), (35, 30), (44, 28)]), 0.0, k([(0, 4), (24, 0), (35, 8), (44, 6)]))
    e = pe_apoio('Right', gR, k([(0, 6), (29, 6), (34, 20), (40, 38), (44, 38)]))   # empurra na ponta (tornozelo ≤ 20°)
    a0, a1 = HES_PASSO
    if f <= a0: e = max(e, pe_apoio('Left', gL0, 6.0))
    elif f >= a1: e = max(e, pe_apoio('Left', gL1, k([(a1, 4), (44, 6)])))
    else:
        x = (f - a0) / (a1 - a0); xh = ss((x - 0.12) / 0.76)               # sobe primeiro, depois avança (não arrasta)
        pl = gL0.lerp(gL1, xh) + UP * (0.09 * ESC * math.sin(math.pi * x) ** 2)
        pe_apoio('Left', pl, 6 + 10 * math.sin(math.pi * x)); pe_segue_canela('Left', 0.6 * math.sin(math.pi * x) * ss((x - 0.12) / 0.25), 12)   # só depois de sair do chão
    braco_livre('Left', k([(0, 35), (24, 25), (35, 45), (44, 40)]), 28, 70, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    nR = (UP * 0.92 - FWD * 0.35).normalized(); dd = FWD + RIGHT * 0.15; AJ = 0.004; cont = {}
    H2s = 0.44 * ALTURA; Td = (HES_PEGA2 - HES_SOLTA2) / FPS; tc2 = (HES_SOLTA2 - HES_C2) / FPS
    v0, varr = voo_vel(H2s, H_PEGA, Td)
    if f < HES_C2:                                                       # 1ª batida: drible normal (0,6 s)
        u = f / 18.0; zb, toca = bola_drible(u); B = pos_abs(HES_P1[0], HES_P1[1], 0.0)
        if toca:
            mao_bola_contato('Right', Vector((B.x, B.y, zb)), nR, dd, False, cont, so_palma=True, aj_fixo=AJ)
            bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola); _CX['H1'] = bola.copy()
        else:
            mao_bola_contato('Right', Vector((B.x, B.y, mao_espera(u))), nR, dd, False, cont, so_palma=True, aj_fixo=AJ)
            r_ = _CX.get('H1', B); bola = Vector((r_.x, r_.y, zb))
    elif f <= HES_SOLTA2:                                                # hesitação: a mão segura a bola no alto mais tempo e empurra
        x = (f - HES_C2) / (HES_SOLTA2 - HES_C2); zb = herm(H_PEGA, H2s, V_PEGA * tc2, -v0 * tc2, x)
        mao_bola_contato('Right', pos_abs(HES_P1[0], HES_P1[1], zb), nR, dd, False, cont, so_palma=True, aj_fixo=AJ)
        bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
        if f == HES_SOLTA2: _CX['H2'] = bola.copy()
    elif f < HES_PEGA2:                                                  # bola no ar (física); a mão vai junto, POR CIMA, numa curva só
        x = (f - HES_SOLTA2) / (HES_PEGA2 - HES_SOLTA2)
        Pr = _CX.get('H2', pos_abs(HES_P1[0], HES_P1[1], H2s))
        if 'HC' not in _CX:                                              # onde a bola fica DE FATO na palma no quadro da pegada (calculado antes)
            _CX['HC'] = pose_hesitacao(HES_PEGA2, N)[1].copy(); return pose_hesitacao(f, N)
        bola = voo_quique(Pr, _CX['HC'], Td, (f - HES_SOLTA2) / FPS)        # chega exatamente na palma
        P1 = pos_abs(HES_P1[0], HES_P1[1], 0.0); P2 = pos_abs(HES_P2[0], HES_P2[1], 0.0); xs = ss(x)
        hz = herm(H2s, H_PEGA, -v0 * Td, 0.0, x) + 2.2 * R_B * math.sin(math.pi * x) ** 2   # sai com a bola, passa por cima do quique, chega parada
        mao_bola_contato('Right', Vector((P1.x + (P2.x - P1.x) * xs, P1.y + (P2.y - P1.y) * xs, hz)), nR, dd, False, cont, so_palma=True, aj_fixo=AJ)
    else:                                                                # pegou lá na frente subindo: acompanha a bola e freia
        zb = herm(H_PEGA, H_PEGA + varr * 6 / FPS / 2, varr * 6 / FPS, 0.0, (f - HES_PEGA2) / 6.0)
        mao_bola_contato('Right', pos_abs(HES_P2[0], HES_P2[1], zb), nR, dd, False, cont, so_palma=True, aj_fixo=AJ)
        bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
    olhar(FWD + UP * k([(0, 0.05), (22, 0.28), (29, 0.25), (34, 0.05), (44, 0.05)]))
    return e, bola, cont


# ================================================================ 26) GANCHO / HOOK (48 q, não laço) — 16/10
# De lado para a cesta (o aro fica 1,4 m à ESQUERDA do jogador): bola nas duas mãos no peito, abaixa, sai do chão com o pé ESQ.
# (o joelho dir. sobe), a mão dir. leva a bola num ARCO pelo lado direito até o alto da cabeça e solta perto do pico do salto;
# o braço esq. sobe protegendo; pousa com os dois pés amortecendo. Bola no voo = física real até o aro.
GAN_N = 48; GAN_SAI = 18; GAN_H = 0.20; GAN_SOLTA = 24; GAN_TV = 0.75; GAN_L = 0.62
_GAN = {}


def gan_dir(fc, rc, uc, phi):
    return -uc * math.cos(rad(phi)) + rc * math.sin(rad(phi))


def sst(x):
    x = min(1.0, max(0.0, x)); return x * x * x * (x * (6 * x - 15) + 10)


def pose_gancho(f, N):
    global ORIG, CURL_BOLA, POLEGAR_BOLA
    o = ORIG.copy(); ORIG = (ARO_W - UP * ARO_Z) + RIGHT * (1.4 * ESC)       # jogador 1,4 m à direita do aro, de frente para o fundo
    CURL_BOLA = (10, 12, 6); POLEGAR_BOLA = (14, 6)
    try:
        if f == 0: _GAN.clear()
        zerar(); k = lambda ks: cr(ks, f); dt = 1.0 / FPS
        H = GAN_H * ESC; V0 = math.sqrt(2 * G * H); TAR = 2 * V0 / G; POUSA = GAN_SAI + TAR * FPS
        gL = mundo(0.04, -0.16, 0.0); gR = mundo(-0.02, 0.18, 0.0); tL = gL + UP * ANK0['Left']
        sobe = PE0['Left'].length * math.sin(rad(30))
        Z = {'pe': quadril_de_apoio('Left', tL, 22, hips_xy=mundo(-0.03, 0, 0) - RIGHT * HW).z,
             'baixo': quadril_de_apoio('Left', tL, 48, hips_xy=mundo(-0.08, 0, 0) - RIGHT * HW).z,
             'ext': quadril_de_apoio('Left', (gL + UP * ANK0['Left'] + PE0['Left']) - Quaternion(RIGHT, rad(30) * SINAL_PLANTAR) @ PE0['Left'], 35, hips_xy=mundo(-0.01, 0, 0) - RIGHT * HW).z,
             'amort': quadril_de_apoio('Left', tL, 40, hips_xy=mundo(-0.06, 0, 0) - RIGHT * HW).z}
        if f <= 6: z = Z['pe']
        elif f <= 13: z = herm(Z['pe'], Z['baixo'], 0, 0, (f - 6) / 7.0)
        elif f <= GAN_SAI: z = herm(Z['baixo'], Z['ext'], 0, V0 * (GAN_SAI - 13) * dt, (f - 13) / (GAN_SAI - 13))
        elif f <= POUSA: t_ = (f - GAN_SAI) * dt; z = Z['ext'] + V0 * t_ - 0.5 * G * t_ * t_
        elif f <= POUSA + 7: z = herm(Z['ext'], Z['amort'], -V0 * 7 * dt, 0, (f - POUSA) / 7.0)
        else: z = herm(Z['amort'], Z['pe'], 0, 0, min(1.0, (f - POUSA - 7) / (N - 1 - POUSA - 7)))
        hx = k([(0, -0.03), (13, -0.08), (GAN_SAI, -0.02), (int(POUSA), -0.02), (int(POUSA) + 7, -0.06), (N - 1, -0.03)])
        jq = mundo(hx, 0, 0) - RIGHT * HW; jq.z = z
        pelve(jq, 'Left', k([(0, -8), (GAN_SAI, -18), (GAN_SOLTA, -20), (N - 1, -12)]), k([(0, 8), (13, 13), (GAN_SAI, 4), (int(POUSA) + 7, 10), (N - 1, 8)]),
              0.0)                                                    # sem inclinar a pelve (levantava o quadril esq. no salto)
        tronco(k([(0, 15), (13, 24), (GAN_SAI, 8), (GAN_SOLTA, 6), (int(POUSA) + 6, 16), (N - 1, 12)]),
               k([(0, 0), (GAN_SAI, -6), (GAN_SOLTA, -12), (int(POUSA), -4), (N - 1, 0)]), k([(0, -4), (GAN_SOLTA, -10), (N - 1, -4)]))
        # pés: esq. impulsiona (calcanhar sobe) e voa com o corpo; dir. sai antes (joelho sobe) e os dois pousam juntos
        if f <= GAN_SAI: hL = 0.0; cL = 30 * ss((f - 12) / (GAN_SAI - 12))
        elif f < POUSA: t_ = (f - GAN_SAI) * dt; hL = (V0 * t_ - 0.5 * G * t_ * t_) * ss(t_ / 0.06) + 0.05 * ESC * math.sin(math.pi * t_ / TAR) ** 2; cL = 30.0   # o pé encolhe no ar (folga na perna)
        else: hL = 0.0; cL = 30 * (1 - ss((f - POUSA) / 7.0))
        e = pe_apoio('Left', gL + UP * hL, cL)                              # hL já em metros do mundo
        if GAN_SAI < f < POUSA: pe_segue_canela('Left', 0.5 * math.sin(math.pi * (f - GAN_SAI) / (POUSA - GAN_SAI)), 10)
        if 14 <= f < POUSA:
            dr = cr([(14, 0.0), (20, 0.16), (24, 0.20), (POUSA, 0.0)], f); fx = cr([(14, -0.02), (16, -0.02), (22, 0.10), (POUSA - 1, -0.02), (POUSA, -0.02)], f)   # sobe antes de ir à frente   # termina NO pouso
            pe_apoio('Right', mundo(fx, 0.18, 0.0) + UP * (hL + dr * ESC), 16 + 9 * min(1.0, dr / 0.1))     # calcanhar contínuo com o apoio (16°)
            pe_segue_canela('Right', 0.9 * ss((dr - 0.03) / 0.09), 20)   # só alinha à canela depois de sair do chão
        else: e = max(e, pe_apoio('Right', gR, k([(0, 8), (13, 16)]) if f < 14 else 30 - 16 * ss((f - POUSA) / 7.0)))   # calcanhar um pouco erguido (tornozelo ≤ 20°)
        # bola e mãos (referencial do peito, recalculado a cada quadro)
        S = PH('RightArm'); SL = PH('LeftArm'); fc, rc, uc = eixos_peito(); cont = {}
        C0 = (S + SL) / 2 + (fc * 0.53 + rc * 0.07 - uc * 0.08) * ESC
        A0 = S + (gan_dir(fc, rc, uc, 65) * GAN_L + fc * 0.24) * ESC        # transfere a bola por FORA da barriga e do quadril
        nC = (-uc * 0.8 + rc * 0.4 - fc * 0.3).normalized(); dC = (fc * 0.8 + rc * 0.3).normalized()   # mão dir. por baixo/lado da bola
        nA = lambda dv: (-uc - dv * 0.5).normalized()                       # no arco: palma EMBAIXO da bola (giro da mão ~55°, não 120°)
        dA = lambda ph: (uc * math.sin(rad(ph)) + rc * math.cos(rad(ph)) + fc * 0.5).normalized()
        if f <= GAN_SOLTA:
            if f <= 6: bola = C0; nR = nC; dR = dC
            elif f <= 14:
                x = ss((f - 6) / 8.0); bola = C0.lerp(A0, x); nR = nC.lerp(nA(gan_dir(fc, rc, uc, 65)), x).normalized(); dR = dC.lerp(dA(65), x).normalized()
            else:
                phi = 65 + 100 * sst((f - 14) / (GAN_SOLTA - 14)); dv = gan_dir(fc, rc, uc, phi)        # solta a 165°: acima e AO LADO da cabeça
                bola = S + (dv * GAN_L + fc * (0.24 - 0.06 * sst((f - 14) / (GAN_SOLTA - 14)))) * ESC; nR = nA(dv); dR = dA(phi)
            mao_bola_contato('Right', bola, nR, dR, False, cont, polo=S - uc * 0.40 + rc * 0.30 - fc * 0.10, so_palma=True, aj_fixo=0.008)
            bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)          # bola presa na palma (sem busca)
            if f == GAN_SOLTA: _GAN['P0'] = bola.copy()
        else:                                                            # finalização: o punho dobra para a cesta e o braço desce no pouso
            x = sst((f - GAN_SOLTA) / 6.0); y = sst((f - GAN_SOLTA - 6) / 16.0)
            phi = 165 + 10 * x - 135 * y; dv = gan_dir(fc, rc, uc, phi)          # finaliza (punho à cesta) e desce pelo MESMO arco lateral
            alvo = S + (dv * GAN_L + fc * (0.18 + 0.06 * y)) * ESC
            mao_bola_contato('Right', alvo, nA(dv), dA(phi), False, cont, polo=S - uc * 0.40 + rc * 0.30 - fc * 0.10, so_palma=True, aj_fixo=0.008)
            bola = voo(_GAN.get('P0', alvo), ARO_W + UP * 0.02, GAN_TV, (f - GAN_SOLTA) / FPS)
        escudo = SL + (-rc * 0.30 + uc * 0.30 + fc * 0.20) * ESC; desce = SL + (-rc * 0.25 - uc * 0.45 + fc * 0.20) * ESC
        if f <= 6:
            mao_bola_contato('Left', bola, (-rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(), (uc * 0.5 + fc * 0.8).normalized(), True, cont,
                             polo=SL - uc * 0.40 - rc * 0.30 - fc * 0.10, so_palma=True)
        else:
            x = ss((f - 6) / 11.0); y = ss((f - POUSA) / 10.0)
            alvo = C0.lerp(escudo, x).lerp(desce, y)
            mao_bola_contato('Left', alvo, (-rc * 0.92 - fc * 0.35 - uc * 0.15).lerp(rc, x).normalized(), (uc * 0.5 + fc * 0.8).lerp(uc, x).normalized(), False, cont,
                             polo=SL - uc * 0.40 - rc * 0.30 - fc * 0.10, so_palma=True, aj_fixo=0.01)
        olhar((ARO_W - PH('Head')).normalized())
        return e, bola, cont
    finally: ORIG = o


# ================================================================ 28) STEP BACK (61 q, não laço) — 20/10
# q0–7 bate a bola à frente; q8–16 salta com os DOIS pés ~45 cm para trás (voo real, ~5 cm); q16–22 pousa amortecendo direto na
# preparação do arremesso; a bola quica e sobe às mãos no q22. Do q22 em diante = arremesso APROVADO a partir do quadro 9 (fundo da
# preparação). Nos q16–22 cada osso mistura (slerp) até a pose EXATA do arremesso q9 → emenda sem salto.
SB_N = 61; SB_J = 22; SB_A0 = 9; SB_D = 0.45; SB_SAI = 10; SB_POUSA = 16
_SB = {}


def pose_step_back(f, N):
    global CURL_BOLA, POLEGAR_BOLA
    if f == 0:
        _SB.clear(); _ARR.clear()
        pose_arremesso(SB_A0, 48)                                        # pose-alvo da emenda (arremesso q9) e a bola nela
        _SB['pose'] = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P}; _SB['G'] = pose_arremesso(SB_A0, 48)[1].copy()
        _ARR.clear()
    if f >= SB_J: return pose_arremesso(f - SB_J + SB_A0, 48)
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    zerar(); k = lambda ks: cr(ks, f); dt = 1.0 / FPS
    Tv = (SB_POUSA - SB_SAI) * dt; Vh = G * Tv / 2
    hop = 0.0 if not (SB_SAI < f < SB_POUSA) else Vh * (f - SB_SAI) * dt - 0.5 * G * ((f - SB_SAI) * dt) ** 2
    xs = sst((f - SB_SAI) / (SB_POUSA - SB_SAI))                          # pés: de onde estavam até a base do arremesso
    pL = mundo(-0.02 + SB_D * (1 - xs), -0.14, 0.0); pR = mundo(0.02 + SB_D * (1 - xs), 0.14, 0.0)
    arco = 0.05 * ESC * math.sin(math.pi * xs) if SB_SAI < f < SB_POUSA else 0.0
    hx = k([(0, SB_D - 0.06), (8, SB_D - 0.05), (SB_SAI, SB_D - 0.10), (SB_POUSA, -0.06), (SB_J, -0.10)])
    joel = k([(0, 36), (7, 44), (SB_SAI, 24), (SB_POUSA, 24), (SB_J, 46)])
    jq = quadril_de_apoio('Left', pL + UP * ANK0['Left'], joel, hips_xy=mundo(hx, 0, 0)); jq = jq + UP * (hop + arco * 0.5)
    pelve(jq, 'Left', k([(0, 4), (SB_J, 8)]), k([(0, 10), (SB_SAI, 6), (SB_J, 13)]), 0.0)
    tronco(k([(0, 22), (SB_SAI, 14), (SB_J, 12)]), 0.0, k([(0, 0), (SB_J, -6)]))
    cal = k([(0, 6), (5, 6), (SB_SAI, 24), (SB_POUSA, 20), (SB_POUSA + 4, 4), (SB_J, 0)])
    if SB_SAI < f < SB_POUSA:
        pe_apoio('Left', pL + UP * (hop + arco), cal); pe_apoio('Right', pR + UP * (hop + arco), cal); e = 0.0
    else: e = max(pe_apoio('Left', pL, cal), pe_apoio('Right', pR, cal))
    nR = (UP * 0.92 - FWD * 0.35).normalized(); dd = FWD + RIGHT * 0.15; cont = {}
    B = lambda z: pos_abs(0.37 + SB_D, 0.44, z)                         # à frente e por fora do joelho
    Q_SOLTA = 7
    if f <= Q_SOLTA:                                                     # bate a bola (contato: bola presa na palma)
        zb, _ = bola_drible(f / 18.0)
        mao_bola_contato('Right', B(zb), nR, dd, False, cont, so_palma=True, aj_fixo=0.004)
        bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
        if f == Q_SOLTA: _SB['Pr'] = bola.copy()
        braco_livre('Left', 35, 28, 70, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    else:                                                                # bola no ar: quica e sobe até a mão na emenda
        bola = voo_quique(_SB['Pr'], _SB['G'], (SB_J - Q_SOLTA) * dt, (f - Q_SOLTA) * dt)
        x = (f - Q_SOLTA) / (SB_J - Q_SOLTA); B0 = B(H_SOLTA)
        hz = herm(H_SOLTA, _SB['G'].z, -V_SOLTA * (SB_J - Q_SOLTA) * dt, 0.0, x) + 2.2 * R_B * math.sin(math.pi * x) ** 2   # sai com a velocidade da bola
        hxy = (B0 - FWD * (SB_D * ESC * xs)).lerp(_SB['G'], sst(x))       # o ponto de partida recua junto com o corpo (braço não estica) + (FWD * 0.30 + RIGHT * 0.12) * (ESC * math.sin(math.pi * x))     # volta por FORA do peito
        fc, rc, uc = eixos_peito(); xo = sst(x / 0.6)                        # gira cedo para a orientação EXATA do arremesso q9 (dedos para cima, não espetam a bola)
        nE = (rc * 0.45 - fc * 0.75 - uc * 0.45).normalized(); dE = (uc + fc * 0.25).normalized()
        mao_bola_contato('Right', Vector((hxy.x, hxy.y, hz)), nR.lerp(nE, xo).normalized(), dd.normalized().lerp(dE, xo).normalized(), False, cont,
                         so_palma=True, aj_fixo=0.004)
        braco_livre('Left', 35, 28, 70, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    olhar(FWD + UP * 0.08)
    if f > SB_POUSA:                                                     # mistura osso a osso até a pose exata do arremesso q9
        w = sst((f - SB_POUSA) / (SB_J - SB_POUSA))
        for pb in P:
            l0, r0 = _SB['pose'][pb.name]; pb.location = pb.location.lerp(l0, w); pb.rotation_quaternion = pb.rotation_quaternion.slerp(r0, w)
        upd()
        for l in ('Right', 'Left'):                                      # repassa no limitador do punho (a mistura pode sair do limite)
            e_m = (PH(l + 'HandMiddle1') - PH(l + 'Hand')).normalized(); pa_m = (rot_w(l + 'Hand') @ MAO[l]['p']).normalized()
            mao_orientar(l, e_m, pa_m)
    return e, bola, cont


# ================================================================ LOTE 20/10: FINTA, PASSE POR CIMA, PASSE DE UMA MÃO, PEDIR A BOLA
def pose_finta(f, N):
    """Finta de arremesso (pump fake): o arremesso APROVADO até o ponto de armar (q13, bola no alto, calcanhar começando a subir)
    e de volta pelo mesmo caminho até a base — o corpo vende o arremesso e não salta."""
    if f == 0:
        _ARR.clear(); pose_arremesso(0, 48); pose_arremesso(9, 48)       # guarda as poses da mistura do arremesso
    if f <= 1: t = 0.0
    elif f <= 11: t = 13.0 * sst((f - 1) / 10.0)
    elif f <= 15: t = 13.0
    elif f <= 27: t = 13.0 * (1 - sst((f - 15) / 12.0))
    else: t = 0.0
    return pose_arremesso(max(t, 1e-6), 48)                            # t = 0 exato apagaria a memória do arremesso


def _passe_pernas(f):
    """Pernas e tronco do passe de peito aprovado (passo do pé esq., calcanhar de trás sobe)."""
    k = lambda ks: cr(ks, f)
    gR = mundo(-0.06, 0.14, 0.0); gL0 = mundo(0.0, -0.16, 0.0); gL1 = mundo(0.22, -0.16, 0.0)
    ank = mundo(0.10, -0.16, 0.0) + UP * ANK0['Left']
    Z = {kk: quadril_de_apoio('Left', ank, v, hips_xy=mundo(0.10, 0, 0)).z for kk, v in (('k18', 18), ('k24', 24), ('k30', 30), ('k22', 22))}
    hx = cr([(0, -0.02), (9, 0.06), (PAS_SOLTA, 0.10), (20, 0.09), (29, 0.07)], f)
    jq = mundo(hx, 0, 0); jq.z = cr([(0, Z['k18']), (6, Z['k24']), (PAS_SOLTA, Z['k30']), (20, Z['k24']), (29, Z['k22'])], f)
    pelve(jq, 'Left', k([(0, 0), (PAS_SOLTA, 2), (29, 1)]), k([(0, 8), (PAS_SOLTA, 11), (29, 8)]), 0.0)
    tronco(k([(0, 8), (5, 9), (PAS_SOLTA, 14), (20, 11), (29, 8)]), 0.0, 0.0)
    cR = 18 * ss((f - 4) / 7.0) * (1 - 0.35 * ss((f - 20) / 9.0))
    if f <= 9:
        x = f / 9.0; u = herm(0.0, 1.0, 0.0, 0.0, x); pl = gL0.lerp(gL1, u) + UP * (0.06 * ESC * math.sin(math.pi * x)); cL = 0.0
    else: pl = gL1; cL = 0.0
    e = max(pe_apoio('Right', gR, cR), pe_apoio('Left', pl, cL))
    if 0 < f < 9: pe_segue_canela('Left', math.sin(math.pi * f / 9.0) * 0.6, 6)
    return e


PC_SOLTA = 13


def pose_passe_cima(f, N):
    """Passe por cima da cabeça: a bola sobe do peito até acima da testa (duas mãos), arma um pouco atrás e é lançada para a frente
    com o passo do pé esq.; solta na altura da testa com os braços estendidos à frente."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (6, 8, 4); POLEGAR_BOLA = (8, 2)
    zerar(); e = _passe_pernas(f)
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    rel = lambda a, c: M + (fc * a + uc * c) * ESC
    BK = [(0, 0.41, -0.10), (4, 0.40, 0.12), (8, 0.24, 0.48), (10, 0.20, 0.50), (PC_SOLTA, 0.48, 0.34)]
    cont = {}
    wp = ss((f - 2) / 5.0) * (1 - ss((f - PC_SOLTA) / 10.0))             # cotovelos: baixo/fora (peito) → frente/fora (bola no alto) → baixo
    poloR = (S - uc * 0.40 + rc * 0.30 - fc * 0.10).lerp(S + fc * 0.40 + rc * 0.35 + uc * 0.05, wp); poloL = (SL - uc * 0.40 - rc * 0.30 - fc * 0.10).lerp(SL + fc * 0.40 - rc * 0.35 + uc * 0.05, wp)
    if f <= PC_SOLTA:
        bola = rel(cr([(q, a) for q, a, c in BK], f), cr([(q, c) for q, a, c in BK], f))
        if f == PC_SOLTA: _PAS['P0'] = bola.copy()
        up = ss((f - 2) / 6.0)
        dR = ((uc * 0.5 + fc * 0.8) * (1 - up) + (uc * 0.9 + fc * 0.3) * up).normalized(); dL = dR
        mao_bola_contato('Right', bola, (rc * 0.88 - fc * 0.35 - uc * 0.15 * (1 - up)).normalized(), dR, False, cont, polo=poloR, so_palma=True, aj_fixo=0.004)
        bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)               # bola presa na palma dir. (sem busca)
        if f == PC_SOLTA: _PAS['P0'] = bola.copy()
        mao_bola_contato('Left', bola, (-rc * 0.88 - fc * 0.35 - uc * 0.15 * (1 - up)).normalized(), dL, True, cont, polo=poloL, so_palma=True, janela=(0.006, 0.03))
        if f >= PC_SOLTA - 1:
            _PAS['vR'] = (PH('RightHand') - S) - _PAS.get('pR', PH('RightHand') - S); _PAS['vL'] = (PH('LeftHand') - SL) - _PAS.get('pL', PH('LeftHand') - SL)
            _PAS['pR'] = PH('RightHand') - S; _PAS['pL'] = PH('LeftHand') - SL      # posição e velocidade (por quadro) das mãos na soltura
    else:
        t = (f - PC_SOLTA) / FPS; bola = _PAS['P0'] + FWD * (7.0 * ESC * t) + UP * (0.5 * ESC * t - 0.5 * G * t * t)
        a1 = ss((f - PC_SOLTA) / 4.0); a2 = ss((f - 20) / 9.0) if f > 20 else 0.0
        for l, S_, pol, sg in (('Right', S, poloR, 1.0), ('Left', SL, poloL, -1.0)):
            p0 = _PAS['pR' if l == 'Right' else 'pL']; v0 = _PAS['vR' if l == 'Right' else 'vL']
            p1 = (fc * 0.60 + rc * 0.08 * sg + uc * 0.10) * ESC; p2 = (fc * 0.22 + rc * 0.10 * sg - uc * 0.42) * ESC
            pa = herm(p0, p1, v0 * 6, Vector((0, 0, 0)), min(1.0, (f - PC_SOLTA) / 6.0))     # sai com a velocidade da soltura e freia suave
            braco_ik(l, S_ + ban_arco(pa, p2, a2), pol)
            mao_orientar(l, (fc * 0.8 - uc * 0.3) * (1 - a2) + (fc * 0.3 - uc) * a2, (rc * 0.5 * sg + fc * 0.3 - uc * 0.6) * (1 - a2) + (-rc * sg) * a2, so_palma=True)
            dedos(l, palma_atual(l), 6, 8, 4)
    olhar(FWD + UP * 0.08); return e, bola, cont


def pose_passe_uma_mao(f, N):
    """Passe de uma mão: bola no peito (duas mãos) → a mão dir. leva a bola para o lado direito do peito (a esq. solta no q5 e fica em
    guarda) → empurra só com a direita, braço estendido à frente, polegar desce no acompanhamento."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (8, 10, 5); POLEGAR_BOLA = (10, 3)
    zerar(); e = _passe_pernas(f)
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito()
    rel = lambda a, b, c: M + (fc * a + rc * b + uc * c) * ESC
    BK = [(0, 0.41, 0.0, -0.10), (5, 0.36, 0.14, -0.10), (8, 0.32, 0.24, -0.08), (PAS_SOLTA, 0.70, 0.18, -0.04)]
    cont = {}
    poloR = S - uc * 0.40 + rc * 0.30 - fc * 0.10; poloL = SL - uc * 0.40 - rc * 0.30 - fc * 0.10
    if f <= PAS_SOLTA:
        bola = rel(*[cr([(v[0], v[i]) for v in BK], f) for i in (1, 2, 3)])
        if f == PAS_SOLTA: _PAS['P0'] = bola.copy()
        x = ss((f - 2) / 6.0)                                            # a palma dir. vai para TRÁS da bola (empurra)
        mao_bola_contato('Right', bola, ((rc * 0.92 - fc * 0.35 - uc * 0.15) * (1 - x) + (-fc * 0.85 + rc * 0.35 - uc * 0.10) * x).normalized(),
                         (uc * 0.5 + fc * 0.8).normalized(), True, cont, polo=poloR, so_palma=True)
        if f == PAS_SOLTA: _PAS['pR'] = PH('RightHand') - S
    else:
        t = (f - PAS_SOLTA) / FPS; bola = _PAS['P0'] + (FWD * 7.0 + RIGHT * 0.8) * (ESC * t) + UP * (0.9 * ESC * t - 0.5 * G * t * t)
        a1 = ss((f - PAS_SOLTA) / 4.0); a2 = ss((f - 20) / 9.0) if f > 20 else 0.0
        p0 = _PAS['pR']; p1 = (fc * 0.60 + rc * 0.12 - uc * 0.08) * ESC; p2 = (fc * 0.22 + rc * 0.10 - uc * 0.42) * ESC
        braco_ik('Right', S + ban_arco(ban_arco(p0, p1, a1), p2, a2), poloR)
        mao_orientar('Right', (fc * 0.7 - uc * 0.5) * (1 - a2) + (fc * 0.3 - uc) * a2, (rc * 0.6 + fc * 0.3 - uc * 0.6) * (1 - a2) + (-rc) * a2, so_palma=True)
        dedos('Right', palma_atual('Right'), 6, 8, 4)
    if f <= 4:
        mao_bola_contato('Left', bola, (-rc * 0.92 - fc * 0.35 - uc * 0.15).normalized(), (uc * 0.5 + fc * 0.8).normalized(), True, cont, polo=poloL, so_palma=True)
        _PAS['vL'] = bola.copy()
    else:
        x = ss((f - 4) / 6.0); guarda = SL + (fc * 0.32 - rc * 0.18 - uc * 0.30) * ESC   # mão esq. sai da bola e fica em guarda
        mao_bola_contato('Left', _PAS['vL'].lerp(guarda, x) if f < 10 else guarda, (-rc * 0.92 - fc * 0.35 - uc * 0.15).lerp(-rc, x).normalized(),
                         (uc * 0.5 + fc * 0.8).normalized(), False, cont, polo=poloL, so_palma=True, aj_fixo=0.01)
    olhar(FWD + UP * 0.05); return e, bola, cont


def braco_livre_mao(l, dedos_dir=None, palma=None, curl=(10, 12, 6)):
    if dedos_dir is not None: mao_orientar(l, dedos_dir, palma if palma is not None else -(RIGHT if l == 'Right' else -RIGHT))
    dedos(l, palma_atual(l), *curl)


def pose_pedir_bola(f, N):
    """Pedir a bola: base de ataque sem bola; o braço dir. sobe com a mão aberta (palma para quem passa), acena de leve e desce."""
    zerar(); k = lambda ks: cr(ks, f); t = f / N
    gL = mundo(0.02, -0.19, 0.0); gR = mundo(-0.04, 0.19, 0.0)
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], k([(0, 26), (10, 22), (28, 22), (N - 1, 26)]), hips_xy=mundo(-0.03, 0.01 * math.sin(2 * math.pi * t), 0.0) - RIGHT * HW)
    pelve(jq, 'Left', -3, 8, 0.0)
    tronco(k([(0, 12), (10, 6), (28, 6), (N - 1, 12)]), k([(0, 0), (10, -3), (28, -3), (N - 1, 0)]), 0.0)
    e = max(pe_apoio('Left', gL, 6.0), pe_apoio('Right', gR, 6.0))
    sobe = sst(f / 10.0) * (1 - sst((f - 27) / 9.0)); aceno = 5 * math.sin(2 * math.pi * (f - 10) / 8.0) * ss((f - 10) / 3.0) * (1 - ss((f - 24) / 3.0))
    braco_fk('Right', 25 + 125 * sobe + aceno, 15 + 5 * sobe, 60 - 40 * sobe, 15 * sobe)                 # úmero gira um pouco para fora no alto (≤ limite)
    braco_livre_mao('Right', dedos_dir=(UP * sobe + FWD * (1 - sobe) * 0.6 + FWD * 0.2).normalized(),
                palma=(FWD * 0.6 * sobe - RIGHT * (0.4 * sobe + 0.6 * (1 - sobe))).normalized() if sobe > 0.05 else -RIGHT * 0.6 + FWD * 0.4, curl=(4, 4, 2))
    braco_livre('Left', 25, 20, 45, dedos_dir=FWD + UP * 0.2, palma=RIGHT * 0.6 + FWD * 0.4)
    olhar(FWD + UP * 0.06); return e, BOLA_FORA.copy(), {}


# ================================================================ LOTE 2 (20/10): CORTA-LUZ, BOX OUT, SOFRER CONTATO, PERDER A BOLA
def pose_corta_luz(f, N):
    """Corta-luz: abre a base com o pé dir. (q0–8), firma (joelhos ~34°), braços cruzados à frente do quadril; leva um tranco do
    defensor no q18 (quadril e tronco cedem ~3 cm) e volta."""
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(0.0, -0.20, 0.0); gR0 = mundo(0.0, 0.14, 0.0); gR1 = mundo(0.0, 0.26, 0.0)
    x = sst(f / 8.0); gR = gR0.lerp(gR1, sst((f / 8.0 - 0.15) / 0.7))   # o pé sobe antes de andar para o lado
    bump = 0.035 * ss((f - 18) / 3.0) * (1 - ss((f - 21) / 7.0))
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], k([(0, 22), (10, 34), (N - 1, 34)]), hips_xy=mundo(-0.04 - bump, -0.03 + 0.06 * x, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', 0.0, k([(0, 8), (10, 11), (N - 1, 11)]), 0.0)
    tronco(k([(0, 10), (10, 14), (N - 1, 14)]) - 60 * bump, 0.0, 0.0)
    e = pe_apoio('Left', gL, 6.0)
    if 0 < f < 8: pe_apoio('Right', gR + UP * (0.05 * ESC * math.sin(math.pi * f / 8.0) ** 0.7), 8.0); pe_segue_canela('Right', 0.5 * math.sin(math.pi * f / 8.0) * ss((f - 1) / 2.0), 6)
    else: e = max(e, pe_apoio('Right', gR, 6.0))
    a = sst((f - 4) / 8.0)                                               # braços cruzam à frente do quadril (dir. por cima)
    braco_livre('Right', 20 + 28 * a, 15 - 10 * a, 30 + 55 * a, dedos_dir=(FWD * (1 - a) - RIGHT * a + UP * 0.1).normalized(), palma=(-RIGHT * (1 - a) - FWD * a).normalized(), curl=(30, 40, 20))
    braco_livre('Left', 20 + 27 * a, 15 - 2 * a, 30 + 60 * a, dedos_dir=(FWD * (1 - a) + RIGHT * a - UP * 0.05).normalized(), palma=(RIGHT * (1 - a) - FWD * a).normalized(), curl=(30, 40, 20))
    olhar(FWD + UP * 0.05); return e, BOLA_FORA.copy(), {}


def pose_box_out(f, N):
    """Bloqueio de rebote (laço): base larga e baixa (joelhos ~50°), quadril para trás, braços abertos em 'trave' (cotovelos 90°),
    o peso balança de um lado para o outro sentindo o adversário atrás; olha a bola no alto."""
    zerar(); t = f / N; sw = math.sin(2 * math.pi * t)
    gL = mundo(0.0, -0.30, 0.0); gR = mundo(0.0, 0.30, 0.0)
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 50 + 2 * math.sin(4 * math.pi * t), hips_xy=mundo(-0.12, 0.035 * sw, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', 2 * sw, 16, 2 * sw)
    tronco(30, -2 * sw, 0.0)
    e = max(pe_apoio('Left', gL, 8 + 3 * max(0.0, -sw)), pe_apoio('Right', gR, 8 + 3 * max(0.0, sw)))
    for l, sg in (('Right', 1.0), ('Left', -1.0)):
        lado = RIGHT * sg
        braco_livre(l, 45 + 3 * sw * sg, 70, 95, dedos_dir=(UP * 0.9 + FWD * 0.3).normalized(), palma=(FWD * 0.7 + lado * 0.3).normalized(), curl=(8, 10, 5))
    olhar(FWD + UP * 0.40); return e, BOLA_FORA.copy(), {}


def pose_sofrer_contato(f, N):
    """Sofrer contato (tranco leve no ombro esq. no q6): o tronco inclina e gira para a direita, o quadril é empurrado ~7 cm, o pé dir.
    dá um passo de equilíbrio para o lado (q8–15), os braços abrem; recompõe-se até o q29."""
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(0.02, -0.19, 0.0); gR0 = mundo(-0.04, 0.19, 0.0); gR1 = mundo(-0.02, 0.32, 0.0)
    em = ss((f - 6) / 3.0)                                               # instante do tranco
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], k([(0, 28), (8, 34), (16, 32), (N - 1, 28)]),
                          hips_xy=mundo(-0.03, k([(0, 0.0), (6, 0.0), (10, 0.06), (16, 0.07), (N - 1, 0.065)]), 0.0) - RIGHT * HW)
    pelve(jq, 'Left', k([(0, -3), (6, -3), (9, 6), (18, 2), (N - 1, 0)]), 9, k([(0, 0), (6, 0), (9, -5), (18, -2), (N - 1, 0)]))
    tronco(12, k([(0, 0), (6, 0), (9, 9), (14, 5), (N - 1, 0)]), k([(0, 0), (6, 0), (9, 10), (16, 4), (N - 1, 0)]))
    e = pe_apoio('Left', gL, 6.0)
    if 8 < f < 15:
        x = (f - 8) / 7.0; pr = gR0.lerp(gR1, sst((x - 0.15) / 0.7)) + UP * (0.05 * ESC * math.sin(math.pi * x) ** 0.7)   # sobe antes, desce depois
        pe_apoio('Right', pr, 8.0); pe_segue_canela('Right', 0.5 * math.sin(math.pi * x) * ss((x - 0.12) / 0.2), 6)
    else: e = max(e, pe_apoio('Right', gR0 if f <= 8 else gR1, 6.0))
    abre = em * (1 - sst((f - 14) / 14.0))
    braco_livre('Right', 30 + 5 * abre, 20 + 35 * abre, 60 - 20 * abre, dedos_dir=FWD + UP * 0.2 + RIGHT * 0.3 * abre, palma=-RIGHT * 0.6 + FWD * 0.4)
    braco_livre('Left', 30 - 10 * abre, 20 + 25 * abre, 60 - 15 * abre, dedos_dir=FWD + UP * 0.2 - RIGHT * 0.3 * abre, palma=RIGHT * 0.6 + FWD * 0.4)
    olhar((FWD - RIGHT * 0.5 * em * (1 - sst((f - 12) / 10.0)) + UP * 0.05).normalized()); return e, BOLA_FORA.copy(), {}


PB_SOLTA = 7; PB_Q2 = 28
_PB = {}


def pose_perder_bola(f, N):
    """Perder a bola: drible normal; no q7 a bola sai torta (para a frente e à direita), quica longe (2º quique no q30) e rola;
    ele percebe (q12), dá um passo à frente/direita com o pé dir. e estica o braço, mas não alcança."""
    global CURL_BOLA, POLEGAR_BOLA
    CURL_BOLA = (14, 16, 8); POLEGAR_BOLA = (22, 10)
    if f == 0: _PB.clear()
    zerar(); k = lambda ks: cr(ks, f); dt = 1.0 / FPS
    gL = mundo(0.03, -0.17, 0.0); gR0 = mundo(0.04, 0.17, 0.0); gR1 = mundo(0.42, 0.30, 0.0)
    av = sst((f - 14) / 12.0)                                            # avanço (passo + estocada)
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], k([(0, 40), (12, 40), (24, 46), (N - 1, 44)]), hips_xy=mundo(-0.06 + 0.20 * av, 0.08 * av, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', -6 + 10 * av, 9 + 4 * av, 0.0)
    tronco(k([(0, 22), (12, 22), (26, 36), (N - 1, 34)]), 0.0, 6 * av)
    e = pe_apoio('Left', gL, 6 + 22 * av)
    if 14 < f < 24:
        x = (f - 14) / 10.0; pr = gR0.lerp(gR1, sst((x - 0.25) / 0.5)) + UP * (0.07 * ESC * math.sin(math.pi * x) ** 2)   # sobe/desce na vertical, anda no meio
        pe_apoio('Right', pr, 8.0); pe_segue_canela('Right', 0.5 * math.sin(math.pi * x) * ss((x - 0.1) / 0.2), 6)
    else: e = max(e, pe_apoio('Right', gR0 if f <= 14 else gR1, 6.0))
    braco_livre('Left', 35 - 25 * av, 28 + 10 * av, 70 - 30 * av, dedos_dir=FWD + UP * 0.2, palma=-RIGHT * 0.6 + FWD * 0.4)
    B = lambda z: pos_abs(0.38, 0.33, z); nR = (UP * 0.92 - FWD * 0.35).normalized(); dd = FWD + RIGHT * 0.15; cont = {}
    C1 = pos_abs(0.85, 0.48, 0.0); C1.z = CHAO + R_B; C2 = pos_abs(1.15, 0.58, 0.0); C2.z = CHAO + R_B
    if f <= PB_SOLTA:
        drb_config(0.6, 0.48, 0.44); zb, _ = bola_drible(f / 18.0); drb_config(*DRB_PADRAO)   # drible um pouco mais alto (braço não estica até o limite)
        mao_bola_contato('Right', B(zb), nR, dd, False, cont, so_palma=True, aj_fixo=0.004)
        bola = bola_na_palma('Right'); cont['Right'] = contato_mao('Right', bola)
        if f == PB_SOLTA: _PB['Pr'] = bola.copy()
    else:
        if f <= PB_Q2: bola = voo_quique(_PB['Pr'], C1, (PB_Q2 - PB_SOLTA) * dt, (f - PB_SOLTA) * dt)
        else: bola = C1.lerp(C2, sst((f - PB_Q2) / (N - 1 - PB_Q2)))      # rola e para
        # mão: sobe esperando a bola (que não volta) e depois estica em direção a ela, sempre por CIMA dela
        drb_config(0.6, 0.48, 0.44); espera = B(herm(bola_drible(PB_SOLTA / 18.0)[0], H_PEGA, 0.6 * 11 * dt, 0.0, min(1.0, (f - PB_SOLTA) / 11.0))); drb_config(*DRB_PADRAO)   # freia: a bola torta escapa
        alvo = bola + UP * (3.0 * R_B) - FWD * (0.12 * ESC)
        mao_bola_contato('Right', espera.lerp(alvo, sst((f - 14) / 12.0)), nR.lerp((UP * 0.6 - FWD * 0.2 + RIGHT * 0.1).normalized(), av).normalized(),
                         dd, False, cont, so_palma=True, aj_fixo=0.004)
    olhar(((C1 - PH('Head')).normalized() * ss((f - 9) / 7.0) + (FWD + UP * 0.05) * (1 - ss((f - 9) / 7.0))).normalized())   # olha onde a bola vai (sem tranco)
    return e, bola, cont


# ================================================================ LOTE 3 (20/10): CAIR COM FALTA, LEVANTAR, DISPUTA DE BOLA AO ALTO, COMEMORAR
SENT_Z = 0.1013          # altura (m de adulto) da articulação do quadril esq. acima do chão com ele sentado (ajustada pela malha × chão)
SENT_X = -0.38           # quadril sentado (m de adulto, para trás)
SENT_PL = (0.05, -0.30); SENT_PR = (0.04, 0.30)      # pés na pose sentada
SENT_MAO = (-0.42, 0.28)                             # mãos no chão: atrás do quadril, ± lado
MAO_Z = 0.081                                        # punho acima do chão (m de adulto; ajustado pela malha da mão × chão)


_SENT = {}


def maos_sentado():
    """Pontos FIXOS das mãos no chão (calculados na pose sentada final): atrás de cada ombro, à distância de 95 % do braço → braço quase
    esticado e inclinado (a palma assenta chata com o punho ≤ limite). Iguais no fim da queda e no começo do levantar."""
    if 'maos' in _SENT: return _SENT['maos']
    zerar(); sentado(); r = {}
    for l, sg in (('Right', 1.0), ('Left', -1.0)):
        S_ = PH(l + 'Arm'); L = (BRACO0[l]['la'] + BRACO0[l]['lb']) * 0.95; z = CHAO + MAO_Z * ESC
        dz = S_.z - z; dl = 0.06 * ESC; d = math.sqrt(max(0.0, L * L - dz * dz - dl * dl))
        P_ = S_ - FWD * d + RIGHT * (dl * sg); P_.z = z; r[l] = P_
    _SENT['maos'] = r; zerar(); return r


def mao_no_chao(l, x, lat, w=1.0, alvo_livre=None, polo_livre=None):
    """Mão apoiada no chão (palma para baixo, dedos para trás/fora) no ponto fixo de maos_sentado(); w < 1 mistura com um alvo livre."""
    sg = 1.0 if l == 'Right' else -1.0
    chao = maos_sentado()[l]
    alvo = chao if alvo_livre is None else alvo_livre.lerp(chao, w)
    S_ = PH(l + 'Arm'); polo = S_ - FWD * 0.5 + UP * 0.2 + RIGHT * (0.10 * sg)      # cotovelo aponta para TRÁS (apoio atrás do corpo)
    braco_ik(l, alvo, polo if polo_livre is None else polo_livre.lerp(polo, w))
    fa = PH(l + 'Hand') - PH(l + 'ForeArm'); hz = Vector((fa.x, fa.y, 0.0)).normalized()          # dedos na direção do antebraço (só estende o punho)
    mao_orientar(l, (hz * w + FWD * (1 - w)).normalized(), (-UP * w + (-RIGHT * sg) * (1 - w)).normalized(), so_palma=True)
    dedos(l, palma_atual(l), 6 * (1 - w), 6 * (1 - w), 3)


def mao_no_joelho(l, w, livre, polo_livre):
    """Mão apoiada em cima do joelho (palma para baixo, 1,5 cm acima da pele); w < 1 mistura com um alvo livre."""
    sg = 1.0 if l == 'Right' else -1.0
    jo = PH(l + 'Leg') + UP * (0.10 * ESC) + FWD * (0.05 * ESC) + RIGHT * (0.04 * ESC * sg)   # em cima/à frente/fora do joelho (mãos não se tocam)
    S_ = PH(l + 'Arm'); polo = S_ + RIGHT * (0.30 * sg) - FWD * 0.30 - UP * 0.15   # cotovelo para trás/fora (úmero ≤ limite)
    braco_ik(l, livre.lerp(jo, w) + UP * (0.12 * ESC * math.sin(math.pi * w)), polo_livre.lerp(polo, w))   # chega/sai em arco por cima da coxa
    mao_orientar(l, (FWD * 0.8 + RIGHT * (0.2 * sg)).normalized(), (-UP * w + (-RIGHT * sg) * (1 - w)).normalized(), so_palma=True)
    dedos(l, palma_atual(l), 10 + 15 * w, 12 + 15 * w, 6)


def pe_apoio_k(l, ponto, calcanhar=0.0):
    return pe_apoio(l, ponto, calcanhar, 0.0, 0.30)                     # joelhos para fora (coxas não se tocam)


def sentado(trunk=0.0):
    """Pose sentada (fim da queda / começo do levantar)."""
    jq = mundo(SENT_X, 0.0, 0.0) - RIGHT * HW; jq.z = CHAO + SENT_Z * ESC
    pelve(jq, 'Left', 0.0, -40, 0.0); tronco(30 + trunk, 0.0, 0.0)       # sentado, tronco quase reto, mãos nos joelhos
    pe_apoio_k('Left', mundo(SENT_PL[0], SENT_PL[1], 0.0), 0.0); pe_apoio_k('Right', mundo(SENT_PR[0], SENT_PR[1], 0.0), 0.0)


def pose_cair_falta(f, N):
    """Cair com falta (40 q): tranco no peito (q5) → passo dir. para trás (q6–14) → senta (q14–26): pés escorregam/levantam para a frente,
    mãos amparam no chão atrás → assentado, inclinado para trás sobre as mãos."""
    zerar(); k = lambda ks: cr(ks, f); dt = 1.0 / FPS
    gL0 = mundo(0.02, -0.16, 0.0); gR0 = mundo(0.0, 0.16, 0.0); gR1 = gR0                         # sem passo para trás
    gL1 = mundo(*SENT_PL, 0.0); gR2 = mundo(*SENT_PR, 0.0)
    if f <= 14:
        hx = k([(0, -0.02), (5, -0.02), (14, -0.20)])
        jq = quadril_de_apoio('Left', gL0 + UP * ANK0['Left'], k([(0, 20), (5, 22), (14, 55)]), hips_xy=mundo(hx, 0.0, 0.0) - RIGHT * HW)
        tilt = k([(0, 8), (5, 6), (14, 2)])
    else:
        x = sst((f - 14) / 12.0)
        z0 = quadril_de_apoio('Left', gL0 + UP * ANK0['Left'], 55, hips_xy=mundo(-0.20, 0.0, 0.0) - RIGHT * HW).z
        jq = mundo(-0.20 + (SENT_X + 0.20) * x, 0.0, 0.0) - RIGHT * HW; jq.z = z0 + (CHAO + SENT_Z * ESC - z0) * x
        tilt = 2 + (-40 - 2) * x
    pelve(jq, 'Left', 0.0, tilt, 0.0)
    tronco(k([(0, 8), (5, 8), (9, -4), (16, 10), (22, 20), (28, 30), (N - 1, 30)]), 0.0, 0.0)
    # pés
    if f <= 14:
        e = pe_apoio_k('Left', gL0, 4.0)
        if 6 < f < 14:
            u = (f - 6) / 8.0; pr = gR0.lerp(gR1, sst((u - 0.2) / 0.6)) + UP * (0.06 * ESC * math.sin(math.pi * u) ** 2)
            pe_apoio_k('Right', pr, 8.0); pe_segue_canela('Right', 0.4 * math.sin(math.pi * u), 6)
        else: e = max(e, pe_apoio_k('Right', gR0 if f <= 6 else gR1, 6.0))
    else:
        uL = (f - 12) / 7.0; uR = (f - 16) / 7.0                      # pés escorregam/levantam para a frente cedo (joelho ≤ 140°)
        if uL < 1: pl = gL0.lerp(gL1, sst((uL - 0.2) / 0.6)) + UP * (0.05 * ESC * math.sin(math.pi * uL) ** 2); pe_apoio_k('Left', pl, 4.0)
        else: pe_apoio_k('Left', gL1, 0.0)
        if 0 < uR < 1: pr = gR1.lerp(gR2, sst((uR - 0.2) / 0.6)) + UP * (0.05 * ESC * math.sin(math.pi * uR) ** 2); pe_apoio_k('Right', pr, 4.0)
        else: pe_apoio_k('Right', gR1 if uR <= 0 else gR2, 0.0 if uR >= 1 else 6.0)
        e = 0.0
    # braços: voam para a frente no tranco, depois vão para trás amparar no chão (q18–26)
    S = PH('RightArm'); SL = PH('LeftArm'); fc, rc, uc = eixos_peito()
    w = sst((f - 22) / 8.0); fl = math.sin(math.pi * min(1.0, max(0.0, (f - 4) / 12.0))) ** 2   # braços voam à frente (q4–16) e vão ao chão (q14–26)
    for l, S_, sg in (('Right', S, 1.0), ('Left', SL, -1.0)):
        livre = S_ + (fc * (0.30 * fl) + rc * (0.20 * sg) - uc * 0.45) * ESC
        mao_no_joelho(l, w, livre, S_ - uc * 0.4 - fc * 0.3 + rc * (0.1 * sg))
    olhar(FWD + UP * 0.05); return e, BOLA_FORA.copy(), {}


def pose_levantar(f, N):
    """Levantar (40 q): sentado → inclina para a frente empurrando o chão com as mãos → o peso passa para cima dos pés (agachado)
    → as mãos saem do chão (q16) → fica de pé na base sobre os pés (q39)."""
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(*SENT_PL, 0.0); gR = mundo(*SENT_PR, 0.0)
    xs = sst(f / 22.0)                                                   # sentado → agachado sobre os pés
    zs = CHAO + SENT_Z * ESC
    agach = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 100, hips_xy=mundo(SENT_PL[0] - 0.20, 0.0, 0.0) - RIGHT * HW)   # quadril atrás: canela mais em pé
    pe = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 20, hips_xy=mundo(SENT_PL[0] - 0.04, 0.0, 0.0) - RIGHT * HW)
    if f <= 22:
        jq = mundo(SENT_X + (SENT_PL[0] - 0.20 - SENT_X) * xs, 0.0, 0.0) - RIGHT * HW; jq.z = zs + (agach.z - zs) * sst((f - 4) / 18.0)
    else:
        y = sst((f - 22) / 17.0); jq = agach.lerp(pe, y)
    pelve(jq, 'Left', 0.0, k([(0, -40), (6, -40), (14, -5), (22, 25), (N - 1, 8)]), 0.0)
    tronco(k([(0, 30), (10, 34), (22, 38), (N - 1, 8)]), 0.0, 0.0)
    calc = k([(0, 0), (10, 0), (18, 8), (30, 8), (N - 1, 5)])       # calcanhar só sobe quando o quadril passa por cima dos pés
    e = max(pe_apoio_k('Left', gL, calc), pe_apoio_k('Right', gR, calc))
    S = PH('RightArm'); SL = PH('LeftArm'); fc, rc, uc = eixos_peito()
    w = 1 - sst((f - 2) / 8.0)                                           # mãos saem dos joelhos e vão à frente
    for l, S_, sg in (('Right', S, 1.0), ('Left', SL, -1.0)):
        livre = S_ + (fc * 0.28 + rc * (0.34 * sg) - uc * 0.24) * ESC          # à frente e por fora dos joelhos (equilíbrio)
        mao_no_joelho(l, w, livre, S_ - uc * 0.4 + rc * (0.3 * sg))
    olhar(FWD + UP * 0.05); return e, BOLA_FORA.copy(), {}


DS_SAI = 15; DS_H = 0.25; DS_TAP = 21
_DS = {}


def pose_disputa(f, N):
    """Disputa de bola ao alto (45 q): pernas e tronco do arremesso APROVADO com salto de 0,30 (pouso sem tranco); o árbitro solta a bola
    (q12); o braço dir. sobe esticado e a mão toca a bola no pico do salto (q21) mandando-a para a frente/direita."""
    global CURL_BOLA, POLEGAR_BOLA
    if f == 0:
        _DS.clear(); _ARR.clear(); _DS['cap'] = True
        for q in range(1, DS_TAP + 1): pose_disputa(q, N)                  # percorre o arremesso até o toque (guarda o ponto do toque)
        _DS.pop('cap'); _ARR.clear()
    arr_config(DS_H * ESC, 0.95)                                         # salto igual ao do arremesso aprovado
    try: e, _b, _c = pose_arremesso(max(f, 1e-6), 48)
    finally: arr_config(0.25 * ESC, 0.95)
    CURL_BOLA = (4, 4, 2); POLEGAR_BOLA = (6, 2); dt = 1.0 / FPS
    S = PH('RightArm'); SL = PH('LeftArm'); fc, rc, uc = eixos_peito(); cont = {}
    sobe = sst((f - 8) / (DS_TAP - 8)); desce = sst((f - DS_TAP - 4) / 14.0)
    alvoR = S + (fc * 0.15 + rc * (0.05 + 0.18 * (1 - sst((f - (DS_TAP - 5)) / 5.0))) + uc * 0.62) * ESC   # vem pelo lado; passa para cima da bola só no fim
    pR = (S - fc * 0.3 + rc * 0.2 - uc * 0.2).lerp(S + rc * 0.4 + fc * 0.1, sobe * (1 - desce))        # cotovelo: para trás (braço embaixo) → para fora (no alto)
    braco_ik('Right', (S + (fc * 0.15 + rc * 0.22 - uc * 0.48) * ESC).lerp(alvoR, sobe).lerp(S + (fc * 0.20 + rc * 0.22 - uc * 0.45) * ESC, desce)
             + rc * (0.30 * ESC * math.sin(math.pi * desce)), pR)                    # desce abrindo pelo lado (não passa pela cabeça)
    mao_orientar('Right', (uc * 0.9 + fc * 0.3).normalized(), (fc * 0.7 + uc * 0.2 - rc * 0.1).normalized(), so_palma=True); dedos('Right', palma_atual('Right'), 4, 4, 2)
    braco_livre('Left', 30 + 50 * sobe * (1 - desce), 30, 70, dedos_dir=FWD + UP * 0.2, palma=RIGHT * 0.6 + FWD * 0.4)
    if f == DS_TAP and _DS.get('cap'):
        _DS['T'] = bola_na_palma('Right').copy()                      # ponto do toque: a bola encostada na palma
        return e, _DS['T'], cont
    if _DS.get('cap'): return e, bola_na_palma('Right'), cont
    T = _DS['T']; R0 = 12
    if f < R0: bola = T - UP * (0.5 * G * ((DS_TAP - R0) * dt) ** 2)  # na mão do árbitro (parada)
    elif f <= DS_TAP: t_ = (DS_TAP - f) * dt; bola = T - UP * (0.5 * G * t_ * t_)      # sobe e chega parada ao ponto do toque
    else: t_ = (f - DS_TAP) * dt; bola = T + (FWD * 3.0 + RIGHT * 1.5) * (ESC * t_) + UP * (1.5 * ESC * t_ - 0.5 * G * t_ * t_)   # tocada para a frente/direita
    if f == DS_TAP: cont['Right'] = contato_mao('Right', bola)
    return e, bola, cont                                                 # o olhar é o do arremesso (para o alto/à frente)


def pose_comemorar(f, N):
    """Comemorar a cesta (40 q): dois socos no ar com o punho dir. ('é!'), braço esq. dobrado com o punho fechado, joelhos quicando,
    termina com o braço no alto e a cabeça erguida."""
    zerar(); k = lambda ks: cr(ks, f)
    gL = mundo(0.02, -0.17, 0.0); gR = mundo(-0.02, 0.17, 0.0)
    quica = 4 * math.sin(math.pi * min(1.0, f / 24.0) * 4) ** 2
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], 18 + quica, hips_xy=mundo(-0.02, 0.0, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', 0.0, 6, 0.0)
    tronco(k([(0, 6), (6, 2), (24, 0), (N - 1, -2)]), 0.0, k([(0, 0), (6, -6), (12, -2), (18, -6), (N - 1, -3)]))
    e = max(pe_apoio('Left', gL, 6.0), pe_apoio('Right', gR, 6.0))
    flex = k([(0, 20), (6, 150), (10, 115), (15, 155), (19, 120), (25, 165), (N - 1, 165)])
    cot = k([(0, 40), (6, 20), (10, 70), (15, 20), (19, 70), (25, 15), (N - 1, 15)])
    braco_fk('Right', flex, 18, cot, 10 + 22 * ss((f - 3) / 6.0))
    braco_livre_mao('Right', dedos_dir=(UP * 0.8 + FWD * 0.3).normalized(), palma=(FWD * 0.6 - RIGHT * 0.4).normalized(), curl=(85, 95, 70))
    braco_fk('Left', k([(0, 20), (6, 40), (12, 30), (18, 42), (N - 1, 35)]), 22, k([(0, 40), (6, 110), (N - 1, 105)]), 0)
    braco_livre_mao('Left', dedos_dir=(UP * 0.6 + FWD * 0.6).normalized(), palma=(RIGHT * 0.7 + FWD * 0.3).normalized(), curl=(85, 95, 70))
    olhar(FWD + UP * k([(0, 0.05), (6, 0.25), (N - 1, 0.30)])); return e, BOLA_FORA.copy(), {}


# ================================================================ LOTE 4 (20/10): LAMENTAR, BATE-MÃO, TORCER SENTADO, TORCER EM PÉ
def _base_em_pe(f, t, joelho=20, bounce=0.0):
    gL = mundo(0.02, -0.17, 0.0); gR = mundo(-0.02, 0.17, 0.0)
    jq = quadril_de_apoio('Left', gL + UP * ANK0['Left'], joelho + bounce, hips_xy=mundo(-0.02, 0.0, 0.0) - RIGHT * HW)
    pelve(jq, 'Left', 0.0, 6, 0.0)
    return max(pe_apoio('Left', gL, 6.0), pe_apoio('Right', gR, 6.0))


def pose_lamentar(f, N):
    """Lamentar (40 q): as duas mãos vão à cabeça (q6–14), a cabeça cai para trás, o corpo balança de leve, as mãos descem (q30–39)."""
    zerar(); k = lambda ks: cr(ks, f)
    e = _base_em_pe(f, f / N, k([(0, 18), (14, 24), (30, 24), (N - 1, 18)]))
    tronco(k([(0, 6), (14, -4), (22, -2), (30, -4), (N - 1, 6)]), k([(0, 0), (18, 3), (24, -3), (30, 2), (N - 1, 0)]), k([(0, 0), (18, 6), (24, -6), (30, 3), (N - 1, 0)]))
    fc, rc, uc = eixos_peito(); w = sst((f - 5) / 9.0) * (1 - sst((f - 30) / 9.0))
    for l, sg in (('Right', 1.0), ('Left', -1.0)):                      # por ângulos (grade medida: ombro/cotovelo/úmero dentro dos limites)
        braco_fk(l, 20 + 98 * w, 15 + 40 * w, 30 + 104 * w, 30 * w)
        braco_livre_mao(l, dedos_dir=(fc * (1 - w) + (uc * 0.6 - fc * 0.5) * w).normalized(),                    # dedos para cima/trás (não se tocam)
                        palma=((-rc * sg) * (1 - w) + (-rc * (0.9 * sg) - uc * 0.3) * w).normalized(), curl=(10, 12, 6))   # palmas nos lados da cabeça
    olhar((FWD * (1 - 0.5 * w) + UP * (0.05 + 0.45 * w)).normalized()); return e, BOLA_FORA.copy(), {}


def pose_bate_mao(f, N):
    """Bate-mão / high five (36 q): o braço dir. sobe à frente com a palma aberta (q0–12), bate no alto (q14, pequeno recuo do impacto),
    desce (q20–35); o corpo inclina para o colega e o pé esq. dá meio passo."""
    zerar(); k = lambda ks: cr(ks, f)
    gL0 = mundo(0.02, -0.17, 0.0); gL1 = mundo(0.14, -0.17, 0.0); gR = mundo(-0.02, 0.17, 0.0)
    x = sst((f - 2) / 8.0); pl = gL0.lerp(gL1, sst((x - 0.2) / 0.6)) + UP * (0.05 * ESC * math.sin(math.pi * x) ** 2) if 2 < f < 10 else (gL0 if f <= 2 else gL1)
    jq = quadril_de_apoio('Right', gR + UP * ANK0['Right'], k([(0, 18), (12, 22), (N - 1, 18)]), hips_xy=mundo(0.04 * x, 0.0, 0.0) + RIGHT * HW)
    pelve(jq, 'Right', 0.0, 6, 0.0)
    e = pe_apoio('Right', gR, 6.0)
    if 2 < f < 10: pe_apoio('Left', pl, 6.0); pe_segue_canela('Left', 0.4 * math.sin(math.pi * x), 6)
    else: e = max(e, pe_apoio('Left', pl, 6.0))
    tronco(k([(0, 6), (12, 10), (14, 8), (N - 1, 6)]), k([(0, 0), (12, -6), (N - 1, 0)]), 0.0)
    imp = math.exp(-((f - 14.5) / 1.2) ** 2)                            # recuo curto do impacto
    flex = k([(0, 20), (12, 155), (20, 150), (N - 1, 25)]) - 8 * imp; cot = k([(0, 35), (12, 15), (20, 20), (N - 1, 40)]) + 12 * imp
    braco_fk('Right', flex, 20, cot, 32 * ss((f - 2) / 6.0) * (1 - ss((f - 24) / 10.0)))
    braco_livre_mao('Right', dedos_dir=(UP * 0.8 + FWD * 0.4).normalized(), palma=(FWD * 0.9 - RIGHT * 0.2).normalized(), curl=(2, 2, 1))
    braco_livre('Left', 25, 22, 50, dedos_dir=FWD + UP * 0.2, palma=RIGHT * 0.6 + FWD * 0.4)
    olhar((FWD + UP * 0.25 * ss(f / 10.0)).normalized()); return e, BOLA_FORA.copy(), {}


BANCO = 0.42             # altura do assento da arquibancada (m de adulto)
BANCO_Z = 0.1048           # quadril esq. acima do assento (m de adulto; ajustado pela malha × assento)


def pose_torcer_sentado(f, N):
    """Torcer sentado (laço 48 q): sentado no banco (assento a 0,42 m de adulto), pés no chão, punhos alternando para cima, corpo quica."""
    zerar(); t = f / N; s2 = math.sin(4 * math.pi * t)
    gL = mundo(0.30, -0.16, 0.0); gR = mundo(0.30, 0.16, 0.0)
    jq = mundo(-0.05, 0.0, 0.0) - RIGHT * HW; jq.z = CHAO + (BANCO + BANCO_Z) * ESC + 0.006 * ESC * max(0.0, s2)
    pelve(jq, 'Left', 0.0, 4, 0.0); tronco(6 + 3 * max(0.0, s2), 0.0, 4 * math.sin(2 * math.pi * t))
    e = max(pe_apoio('Left', gL, 4.0), pe_apoio('Right', gR, 4.0))
    for l, fase in (('Right', 0.0), ('Left', 0.5)):
        sobe = 0.5 + 0.5 * math.sin(2 * math.pi * (t - fase))
        braco_fk(l, 40 + 110 * sobe, 35, 95 - 70 * sobe, 32 * sobe)                 # abre: o punho sobe ao lado da cabeça
        braco_livre_mao(l, dedos_dir=(UP * sobe + FWD * (1 - sobe)).normalized(), palma=(FWD * 0.6 - (RIGHT if l == 'Right' else -RIGHT) * 0.4).normalized(), curl=(85, 95, 70))
    olhar(FWD + UP * 0.12); return e, BOLA_FORA.copy(), {}


def pose_torcer_em_pe(f, N):
    """Torcer em pé (laço 36 q): braços abertos em 'V' acenando de um lado para o outro, joelhos quicando."""
    zerar(); t = f / N; sw = math.sin(2 * math.pi * t)
    e = _base_em_pe(f, t, 18, 6 * max(0.0, math.sin(4 * math.pi * t)))
    tronco(4, 3 * sw, 3 * sw)
    for l, sg in (('Right', 1.0), ('Left', -1.0)):
        braco_fk(l, 150 + 6 * sw * sg, 35 - 8 * sw * sg, 18, 34)
        braco_livre_mao(l, dedos_dir=(UP + (RIGHT * 0.3 * sw)).normalized(), palma=(FWD * 0.8 - RIGHT * (0.2 * sg)).normalized(), curl=(4, 4, 2))
    olhar(FWD + UP * 0.12); return e, BOLA_FORA.copy(), {}


# ================================================================ ENTERRADAS em CESTA BAIXA (20/10, decisão do Eduardo): uma e duas mãos
# Pernas, tronco e salto = arremesso APROVADO (0,25 × ESC, pouso sem tranco). No pico (q21) a bola está acima da cabeça; o aro baixo é
# posto logo à frente/abaixo dela (altura medida, não chutada). A bola é empurrada para baixo pelo aro (física), quica no chão.
ENT_TOPO = 21
_ENT = {}


def pose_enterrada(f, N, uma=False):
    global CURL_BOLA, POLEGAR_BOLA
    if f == 0:
        zs = []
        for m in (False, uma):                                           # o aro é UM só no jogo: a altura vem da enterrada de 2 mãos (a mais baixa) e vale para as duas
            _ENT.clear(); _ARR.clear(); _ENT['cap'] = True
            for q in range(1, ENT_TOPO + 1): pose_enterrada(q, N, m)     # percorre até o pico: guarda a bola no topo
            zs.append(_ENT['P0'].z)
        _ENT.pop('cap'); _ARR.clear()
        _ENT['ARO'] = _ENT['P0'] + FWD * (0.22 * ESC); _ENT['ARO'].z = zs[0] - 0.10 * ESC   # centro do aro baixo: à frente da bola no pico (a bola sai à frente dos braços)
    e, _b, _c = pose_arremesso(max(f, 1e-6), 48)                          # pernas/tronco/salto do arremesso aprovado
    for l in ('Right', 'Left'):                                         # dedos do pé dobram na ponta (calcanhar alto): a ponta fica no chão, não entra nele
        d = (PT(l + 'ToeBase') - PH(l + 'ToeBase')).normalized(); _ENT.setdefault('tp' + l, math.asin(d.z))
        h = PH(l + 'ToeBase').z - CHAO - 0.012 * ESC; w = max(0.0, min(1.0, 1.0 - h / 0.03))   # só com o pé no chão (no ar o pé fica como está)
        th = (_ENT['tp' + l] - math.asin(d.z)) * w; dh = Vector((d.x, d.y, 0.0)).normalized()
        if th > 0: girar_w(l + 'ToeBase', Quaternion(dh.cross(UP).normalized(), th)); upd()
    CURL_BOLA = (6, 8, 4); POLEGAR_BOLA = (8, 2); dt = 1.0 / FPS
    S = PH('RightArm'); SL = PH('LeftArm'); M = (S + SL) / 2; fc, rc, uc = eixos_peito(); cont = {}
    if uma: BK = [(0, 0.41, 0.0, -0.10), (9, 0.40, 0.04, -0.12), (12, 0.40, 0.10, 0.14), (15, 0.26, 0.16, 0.48), (ENT_TOPO, 0.28, 0.14, 0.62)]
    else: BK = [(0, 0.41, 0.0, -0.10), (9, 0.40, 0.0, -0.12), (15, 0.20, 0.0, 0.50), (ENT_TOPO, 0.30, 0.0, 0.58)]
    poloR = (S - uc * 0.40 + rc * 0.30 - fc * 0.10).lerp(S + fc * 0.40 + rc * 0.35, ss((f - 9) / 6.0))
    poloL = (SL - uc * 0.40 - rc * 0.30 - fc * 0.10).lerp(SL + fc * 0.40 - rc * 0.35, 0.0 if uma else ss((f - 9) / 6.0))   # 1 mão: a esq. nunca sobe → cotovelo p/ baixo/fora
    if f <= ENT_TOPO:
        alvo = M + (fc * cr([(v[0], v[1]) for v in BK], f) + rc * cr([(v[0], v[2]) for v in BK], f) + uc * cr([(v[0], v[3]) for v in BK], f)) * ESC
        up = ss((f - 6) / 8.0)
        nR = ((rc * 0.88 - fc * 0.35) * (1 - up) + ((rc * 0.75 - fc * 0.45 - uc * 0.25) if uma else (rc * 0.85 - fc * 0.35 + uc * 0.2)) * up).normalized()
        mao_bola_contato('Right', alvo, nR, ((uc * 0.5 + fc * 0.8) * (1 - up) + (uc * 0.9 + fc * 0.3) * up).normalized(), False, cont,
                         polo=poloR, so_palma=True, aj_fixo=0.004)
        bola = bola_na_palma('Right')
        cont['Right'] = contato_mao('Right', bola)
        if f == ENT_TOPO: _ENT['P0'] = bola.copy(); _ENT['pR'] = PH('RightHand') - S; _ENT['pL'] = PH('LeftHand') - SL; _ENT['A'] = alvo.copy(); _ENT['nR'] = nR.copy()
        if f == ENT_TOPO - 1: _ENT['pR1'] = PH('RightHand') - S; _ENT['pL1'] = PH('LeftHand') - SL; _ENT['A1'] = alvo.copy()
        if uma:                                                          # 1 mão: a esq. apoia com afastamento FIXO (medido 1 vez) e sai para a guarda (sem troca de método)
            dL = (uc * 0.5 + fc * 0.8).normalized()
            if 'ajL' not in _ENT:
                mao_bola_contato('Left', bola, (-rc * 0.88 - fc * 0.35).normalized(), dL, True, {}, polo=poloL, so_palma=True); _ENT['ajL'] = AJ_PREV['Left'] + 0.001
            x = sst((f - 7) / 10.0); guarda = SL + (fc * 0.30 - rc * 0.25 + uc * 0.10) * ESC
            if f <= 7: _ENT['b7'] = bola.copy()
            mao_bola_contato('Left', (bola if f <= 7 else _ENT['b7']).lerp(guarda, x), (-rc * 0.88 - fc * 0.35).lerp(fc, x).normalized(), dL.lerp((uc * 0.6 + fc * 0.6).normalized(), x).normalized(),
                             x < 0.01, cont, polo=poloL, so_palma=True, aj_fixo=_ENT['ajL'])
        else:
            mao_bola_contato('Left', bola, (-rc * 0.88 - fc * 0.35 + uc * 0.2 * up).normalized(), ((uc * 0.5 + fc * 0.8) * (1 - up) + (uc * 0.9 + fc * 0.3) * up).normalized(),
                             True, cont, polo=poloL, so_palma=True, janela=(0.006, 0.03))
        if f == ENT_TOPO:                                                # poses prontas para a descida: a do pico e a baixa (braços à frente, cotovelo dobrado)
            _ENT['Q0'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
            for l, sg in (('Right', 1.0), ('Left', -1.0)): braco_livre(l, 30, 14, 38, dedos_dir=(fc * 0.35 - uc).normalized(), palma=-rc * sg)
            _ENT['Q1'] = {nm: P[nm].rotation_quaternion.copy() for nm in ossos_bracos()}
            for nm, q in _ENT['Q0'].items(): P[nm].rotation_quaternion = q
            upd()
        if _ENT.get('cap'): return e, bola, cont
    else:                                                                # empurra para baixo pelo aro; os braços descem
        t = (f - ENT_TOPO) * dt; A = _ENT['ARO']; P0 = _ENT['P0']
        xy = P0.lerp(A, min(1.0, t / 0.10)); z = P0.z - 0.6 * t - 0.5 * G * t * t   # sai para a frente antes de cair (não cruza os braços) z = P0.z - 1.8 * t - 0.5 * G * t * t
        if z > CHAO + R_B: bola = Vector((xy.x, xy.y, z))
        else:                                                            # quica no chão (e = 0,8)
            tq = (-0.6 + math.sqrt(0.6 ** 2 + 2 * G * (P0.z - CHAO - R_B))) / G; vq = 0.8 * (0.6 + G * tq); t2 = t - tq
            bola = Vector((A.x, A.y, CHAO + R_B + max(0.0, vq * t2 - 0.5 * G * t2 * t2)))
        mistura_bracos(_ENT['Q0'], _ENT['Q1'], sst((f - ENT_TOPO) / 13.0))   # 16/10: mistura da pose do pico até a pose baixa (por ângulos): sem busca de IK → sem virar o cotovelo/tremor
    aro = bpy.data.objects.get('AroBaixo')                               # aro provisório (só para ver a altura no Blender)
    if aro is None:
        me = bpy.data.meshes.new('AroBaixo'); bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=False, segments=32, radius=1.0); bm.to_mesh(me); bm.free()
        aro = bpy.data.objects.new('AroBaixo', me); sc.collection.objects.link(aro)
        sk = aro.modifiers.new('esp', 'SKIN') if False else None
    aro.location = _ENT['ARO']; aro.scale = (ARO_R,) * 3
    return e, bola, cont


def pose_enterrada_1mao(f, N): return pose_enterrada(f, N, True)
def pose_enterrada_2maos(f, N): return pose_enterrada(f, N, False)


MOV = {'bq_drible_parado': (36, True, pose_drible_parado, (0, 4, 7, 11, 14, 18)), 'bq_drible_andando': (36, True, pose_drible_andando, (0, 6, 12, 18, 24, 30)),
       'bq_arremesso': (48, False, pose_arremesso, (0, 9, 15, 19, 22, 27, 33, 47)), 'bq_bandeja': (48, False, pose_bandeja, (0, 8, 13, 17, 21, 24, 30, 38)),
       'bq_passe_peito': (30, False, pose_passe_peito, (0, 5, 9, 12, 16, 22, 29)),
       'bq_base_defesa': (36, True, pose_base_defesa, (0, 9, 18, 27)), 'bq_deslize_lateral': (16, True, pose_deslize_lateral, (0, 4, 8, 12)),
       'bq_contestar': (30, False, pose_contestar, (0, 5, 10, 14, 18, 24, 29)), 'bq_toco': (40, False, pose_toco, (0, 7, 11, 14, 17, 20, 24, 30, 39)),
       'bq_rebote': (40, False, pose_rebote, (0, 10, 14, 17, 22, 28, 34, 39)), 'bq_roubo': (24, False, pose_roubo, (0, 4, 8, 11, 15, 23)),
       'bq_passe_quicado': (30, False, pose_passe_quicado, (0, 5, 9, 12, 16, 22, 29)), 'bq_receber': (24, False, pose_receber, (0, 5, 10, 14, 18, 23)),
       'bq_pegar_do_chao': (36, False, pose_pegar_do_chao, (0, 7, 14, 20, 26, 35)),
       'bq_lance_livre': (48, False, pose_lance_livre, (0, 9, 15, 19, 22, 27, 33, 47)), 'bq_arremesso_3': (48, False, pose_arremesso_3, (0, 9, 15, 19, 22, 27, 33, 47)),
       'bq_crossover': (36, True, pose_crossover, (0, 5, 9, 14, 18, 23, 27, 32)), 'bq_drible_protegido': (32, True, pose_drible_protegido, (0, 4, 8, 12, 16, 24)),
       'bq_base_atacante': (36, True, pose_base_atacante, (0, 9, 18, 27)), 'bq_parada_brusca': (30, False, pose_parada_brusca, (0, 5, 8, 11, 14, 17, 23, 29)),
       'bq_correr': (CORR_N, True, pose_correr, (0, 3, 7, 10, 13, 17)), 'bq_drible_correndo': (CORR_N, True, pose_drible_correndo, (0, 3, 7, 10, 13, 17)),
       'bq_recuar_defesa': (REC_N, True, pose_recuar_defesa, (0, 3, 7, 10, 13, 17)),
       'bq_entre_pernas': (36, True, pose_entre_pernas, (0, 5, 9, 14, 18, 23, 27, 32)),
       'bq_por_tras': (36, True, pose_por_tras, (0, 5, 9, 14, 18, 23, 27, 32)),
       'bq_giro_spin': (GIRO_N, False, pose_giro, (0, 8, 12, 15, 18, 21, 24, 30, 36)),
       'bq_hesitacao': (HES_N, False, pose_hesitacao, (0, 9, 18, 24, 29, 33, 37, 42, 44)),
       'bq_gancho': (GAN_N, False, pose_gancho, (0, 9, 14, 18, 21, 24, 28, 33, 40, 47)),
       'bq_fadeaway': (48, False, pose_fadeaway, (0, 9, 15, 19, 22, 27, 33, 47)),
       'bq_step_back': (SB_N, False, pose_step_back, (0, 7, 10, 13, 16, 19, 22, 28, 35, 45, 60)),
       'bq_euro_step': (48, False, pose_euro_step, (0, 4, 9, 13, 17, 21, 24, 29, 36, 47)),
       'bq_finta_arremesso': (30, False, pose_finta, (0, 6, 11, 15, 21, 29)), 'bq_passe_cima': (30, False, pose_passe_cima, (0, 4, 8, 12, 16, 22, 29)),
       'bq_passe_uma_mao': (30, False, pose_passe_uma_mao, (0, 5, 8, 12, 16, 22, 29)), 'bq_pedir_bola': (36, False, pose_pedir_bola, (0, 5, 10, 15, 20, 28, 35)),
       'bq_corta_luz': (36, False, pose_corta_luz, (0, 4, 8, 12, 18, 21, 26, 35)), 'bq_box_out': (36, True, pose_box_out, (0, 9, 18, 27)),
       'bq_sofrer_contato': (30, False, pose_sofrer_contato, (0, 6, 9, 12, 15, 20, 29)), 'bq_perder_bola': (40, False, pose_perder_bola, (0, 7, 12, 16, 20, 24, 30, 39)),
       'bq_cair_falta': (40, False, pose_cair_falta, (0, 5, 9, 14, 18, 22, 26, 39)), 'bq_levantar': (40, False, pose_levantar, (0, 6, 12, 18, 22, 28, 39)),
       'bq_disputa_salto': (45, False, pose_disputa, (0, 8, 12, 16, 20, 24, 30, 44)), 'bq_comemorar_cesta': (40, False, pose_comemorar, (0, 6, 10, 15, 19, 25, 39)),
       'bq_lamentar': (40, False, pose_lamentar, (0, 8, 14, 22, 30, 39)), 'bq_bate_mao': (36, False, pose_bate_mao, (0, 6, 12, 14, 20, 35)),
       'bq_torcer_sentado': (48, True, pose_torcer_sentado, (0, 6, 12, 24, 36)), 'bq_torcer_em_pe': (36, True, pose_torcer_em_pe, (0, 9, 18, 27)),
       'bq_enterrada_1mao': (48, False, pose_enterrada_1mao, (0, 9, 15, 21, 24, 28, 35, 47)), 'bq_enterrada_2maos': (48, False, pose_enterrada_2maos, (0, 9, 15, 21, 24, 28, 35, 47))}

# ================================================================ gera, confere, fotografa
bola = objetos(); RELATO = []; OK_TODAS = True
OS = ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot', 'LeftLeg', 'RightLeg')
DIRS = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
for ACAO in ACOES:
    N, laco, pose, FOTOS = MOV[ACAO]
    quadros = []; bolas = []; medidas = []; pos = {}; errmax = 0.0; cont_min = 9.0; cont_max = -9.0; cont_n = 0; AJ_PREV.clear()
    for f in range(N):
        e, bp, cont = pose(f, N); errmax = max(errmax, e)
        m = bio.medir(); fora = bio.fora(m)
        for l in ('Right', 'Left'):                       # 15/10: torção entre os pedaços do braço (≤ 36°) e úmero (≤ 70 int./90 ext.)
            for ta, tb in ((l + 'ArmTwist3Bind', l + 'ForeArmTwist1Bind'), (l + 'ForeArmTwist1Bind', l + 'ForeArmTwist2Bind'),
                           (l + 'ForeArmTwist2Bind', l + 'ForeArmTwist3Bind'), (l + 'ForeArmTwist3Bind', l + 'Hand')):
                tv = abs(torcao_par(ta, tb))
                if tv > 36: fora.append((l + '_torcao_' + tb.replace(l, '').replace('Bind', ''), round(tv, 1), (0, 36)))
            um = TORCAO.get(l, {}).get('umero', 0.0)
            if um < -70 or um > 90: fora.append((l + '_umero_rot', round(um, 1), (-70, 90)))
        for l in ('Right', 'Left'):
            tr = torn_real(l)
            if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
        medidas.append((f, m, fora)); bolas.append(bp.copy())
        for l, c in cont.items(): cont_min = min(cont_min, c); cont_max = max(cont_max, c); cont_n += 1
        quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P}); pos[f] = {b: PH(b) for b in OS + ('LeftToeBase', 'RightToeBase')}
    trem = []
    for b in OS:
        acc = [((pos[min(k2 + 1, N - 1)][b] - pos[k2][b]) - (pos[k2][b] - pos[max(k2 - 1, 0)][b])) for k2 in range(N)]
        for k2 in range(1, N - 1):
            if min(acc[k2].length, acc[k2 - 1].length, acc[k2 + 1].length) > 0.004 and acc[k2].dot(acc[k2 - 1]) < 0 and acc[k2].dot(acc[k2 + 1]) < 0: trem.append((b, k2))
    # apoio desliza: ponta do pé enquanto o pé está no chão (altura da ponta < 1 cm acima do mínimo) — maior desvio dentro de uma pisada
    desl = 0.0
    for l in ('Right', 'Left'):
        ref = None
        for f in range(N):
            tp = pos[f][l + 'ToeBase'] + FWD * (ESTEIRA.get(ACAO, 0.0) * f)          # esteira: desconta o chão andando
            tp = tp + RIGHT * (ESTEIRA_LAT.get(ACAO, 0.0) * f)                          # esteira de lado (deslize)
            if tp.z - CHAO < 0.012 * ESC + 0.008:            # 15/10: no chão = até 8 mm acima (lei de contato); antes 2,1 cm contava a saída do pé
                if ref is None: ref = tp
                else: desl = max(desl, (Vector((tp.x, tp.y, 0)) - Vector((ref.x, ref.y, 0))).length)
            else: ref = None
    old = bpy.data.actions.get(ACAO)
    if old: bpy.data.actions.remove(old)
    act = bpy.data.actions.new(ACAO); act.use_fake_user = True; arm.animation_data.action = act
    seq = quadros + ([quadros[0]] if laco else [])
    for f, q in enumerate(seq):
        for pb in P:
            if pb.name.endswith('Bind') and 'ForeArmTwist' not in pb.name: continue     # 15/10: os Twist do antebraço levam o giro
            pb.location, pb.rotation_quaternion = q[pb.name]; pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    bola.animation_data_create(); ab = bpy.data.actions.get('bola_' + ACAO)
    if ab: bpy.data.actions.remove(ab)
    bola.animation_data.action = bpy.data.actions.new('bola_' + ACAO); bola.animation_data.action.use_fake_user = True
    for f, p in enumerate(bolas + ([bolas[0]] if laco else [])):
        bola.location = p; bola.rotation_quaternion = Quaternion(RIGHT, f * 0.35 if not laco else 0.0)
        bola.keyframe_insert('location', frame=f); bola.keyframe_insert('rotation_quaternion', frame=f)
    sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = FPS; sc.frame_set(0); upd()
    pior_pen = 0.0; onde = ''
    for f in range(0, N, 3):
        sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world
        vs = [Mc @ v.co for v in me.vertices]; polys = [tuple(p.vertices) for p in me.polygons]; CORPO.evaluated_get(dg).to_mesh_clear()
        for l in ('Right', 'Left'):
            for partes, junta, raio in (((l + 'Foot', l + 'ToeBase', l + 'Leg', l + 'UpLeg'), l + 'UpLeg', 0.11), ((l + 'Hand', l + 'ForeArm', l + 'Arm'), l + 'Arm', 0.09)):
                jt = PH(junta); tris = [p for p in polys if not any(DONO[i].startswith(partes) or (vs[i] - jt).length < raio for i in p)]
                arv = BVHTree.FromPolygons(vs, tris)
                for i, dn in enumerate(DONO):
                    if not dn.startswith(partes) or (vs[i] - jt).length < raio + 0.01: continue
                    loc, nrm, idx, dist = arv.find_nearest(vs[i])
                    if loc is None or (vs[i] - loc).dot(nrm) >= 0 or dist <= pior_pen: continue
                    n = sum(1 for dd in DIRS if (h := arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
                    if n >= 5: pior_pen = dist; onde = f"q{f} {dn}>{DONO[tris[idx][0]]}"
    bola_corpo = 9.0; bc_onde = ''                                    # 15/10 (lei: objetos sólidos): bola × corpo inteiro, menos as mãos, em todo quadro
    for f in range(N):
        sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world; cb = bola.matrix_world.translation
        dmin = min(((Mc @ me.vertices[i].co - cb).length, i) for i in range(len(me.vertices)) if not DONO[i].startswith(('RightHand', 'LeftHand')))
        CORPO.evaluated_get(dg).to_mesh_clear()
        if dmin[0] - R_B < bola_corpo: bola_corpo = dmin[0] - R_B; bc_onde = f"q{f} {DONO[dmin[1]]}"
    w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
    sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 480, 600
    for fr in FOTOS:
        sc.frame_set(fr); upd(); c = PH('Hips'); c.z = CHAO + 0.65 * H0
        for nome, dv, dist in (('lado', RIGHT + UP * 0.12, 2.6), ('frente', FWD + UP * 0.1, 2.6), ('tres', (FWD + RIGHT * 0.9 + UP * 0.35), 2.8)):
            rv.view_location = c; rv.view_distance = dist; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
            bpy.data.images['Render Result'].save_render(os.path.join(PASTA, f"{ACAO}_{nome}_{fr:02d}.png"))
    sp.overlay.show_overlays = True; sc.frame_set(0)
    todas_fora = [(f, kk, v, lim) for f, m, fora in medidas for (kk, v, lim) in fora]
    pior = {}
    for f, m, _ in medidas:
        for kk, v in m.items():
            if kk not in pior or abs(v) > abs(pior[kk][0]): pior[kk] = (round(v, 1), f)
    chaves = ('Right_joelho_flex', 'Left_joelho_flex', 'Right_quadril_flex', 'Left_quadril_flex', 'Right_cotovelo_flex', 'Right_ombro_flex', 'Right_punho', 'Right_tornozelo', 'Left_tornozelo', 'coluna_flex')
    extremos = " ".join(f"{kk.replace('Right_', 'D.').replace('Left_', 'E.')} {pior[kk][0]:+.0f}°" for kk in chaves if kk in pior)
    ok = not todas_fora and pior_pen < 0.003 and not trem and desl < 0.006 and (cont_n == 0 or (cont_min > -0.0015 and cont_max < 0.008)) and bola_corpo > -0.001
    OK_TODAS = OK_TODAS and ok
    RELATO.append(f"{ACAO}: {N} q ({N/FPS:.2f} s) {'OK' if ok else 'PENDENTE'} | {Biomecanica.resumo(pior, todas_fora)} | extremos: {extremos}"
                  f" | IK apoio {errmax*1000:.1f} mm | apoio desliza {desl*1000:.1f} mm | mão–bola {cont_min*1000:+.1f}…{cont_max*1000:+.1f} mm em {cont_n} toques"
                  f" | tremor {len(trem)} {trem[:4]} | membro dentro do corpo {pior_pen*100:.1f} cm {onde} | bola×corpo {bola_corpo*1000:+.0f} mm {bc_onde}")
print("\n".join(RELATO)); print("TODAS OK" if OK_TODAS else "HÁ PENDÊNCIAS")

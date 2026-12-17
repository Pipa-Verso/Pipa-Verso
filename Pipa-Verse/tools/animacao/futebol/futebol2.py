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
ACAO = globals().get("ACAO", "fut_chute_forte")
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\fotos"; os.makedirs(PASTA, exist_ok=True)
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


def braco_fk(l, flex, abd, cot, pron=0.0):
    """Braço por ângulos: ombro flexão (+ à frente, 0 = ao lado do corpo), abdução (+ para fora), cotovelo flexão."""
    fp, rp, upp = eixos_pelve(); s = 1 if l == 'Right' else -1
    girar_em(P[l + 'Arm'], rp, rad(flex + 7.2))
    girar_em(P[l + 'Arm'], -fp * s, rad(abd - 59.9))
    eixo_b = (PH(l + 'ForeArm') - PH(l + 'Arm')).normalized()
    # cotovelo dobra para o lado da palma: eixo = (mão−antebraço)×(braço−antebraço) medido no repouso do braço girado
    ante = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized(); ax = ante.cross(-eixo_b)
    if ax.length < 1e-4: ax = rp
    girar_em(P[l + 'ForeArm'], ax.normalized(), rad(cot))
    fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized(); girar_seg(P[l + 'Hand'], l + 'HandMiddle1', fa)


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


# ================================================================ CHUTE DE PEITO DO PÉ (pelada, ~75 % do máximo)
# q0–3 base; q2–8 último passo do apoio (esq.) que planta ao lado da bola no q8; q8–13 backswing (MHE q13); q13–16 cocking (MKF);
# q16–19 aceleração (impacto q19); q19–26 acompanhamento; q26–37 pé de chute pousa à frente e o corpo volta à base.
CH = dict(
    N=38, impacto=19,
    hip_flex=[(0, -5), (4, 0), (8, -6), (13, -14), (16, 10), (19, 24), (23, 66), (26, 86), (31, 45), (37, -5)],
    knee=[(0, 10), (4, 25), (8, 50), (13, 72), (16, 112), (19, 44), (23, 32), (26, 27), (31, 18), (37, 10)],
    ankle=[(0, 0), (4, 8), (8, 10), (13, 18), (16, 26), (19, 28), (23, 22), (26, 15), (31, 4), (37, 0)],
    hip_abd=[(0, 4), (8, 6), (13, 8), (16, 5), (19, 1), (26, 4), (31, 5), (37, 4)],
    hip_rot=[(0, 0), (8, 10), (13, 18), (16, 16), (19, 10), (26, 4), (37, 0)],
    # perna de apoio (esq.): tornozelo (fwd, lat, alt) — do lugar da base até plantar ao lado da bola; joelho 26° ao pisar → 42° no impacto
    apoio=[(0, 0.00, -0.16, 0.0), (2, 0.04, -0.15, 0.05), (5, 0.20, -0.13, 0.08), (8, 0.34, -0.11, 0.0), (37, 0.34, -0.11, 0.0)],
    apoio_calc=[(0, 0), (8, 0), (19, 0), (23, 8), (26, 16), (31, 12), (37, 4)],
    joelho_apoio=[(0, 22), (4, 26), (8, 26), (13, 32), (19, 40), (23, 36), (26, 30), (31, 26), (37, 22)],
    # canela de apoio inclina para fora (quadril fica do lado do chute): ângulo do eixo tornozelo→quadril com a vertical, lateral (+ = p/ direita)
    apoio_lat=[(0, 8), (8, 8), (19, 6), (26, 8), (37, 8)], apoio_fwd=[(0, 4), (8, 2), (13, -2), (19, -4), (26, 6), (31, 6), (37, 4)],
    # pelve: giro (+ = lado direito para a FRENTE = protração), inclinação anterior (+), inclinação frontal (+ = lado direito sobe)
    pelve_yaw=[(0, 0), (5, -10), (8, -18), (13, -20), (16, -6), (19, 8), (26, 16), (31, 8), (37, 0)],
    pelve_tilt=[(0, 6), (8, 10), (13, 12), (19, 2), (26, -4), (37, 6)],
    pelve_lat=[(0, 0), (8, 10), (13, 12), (19, 2), (26, 0), (37, 0)],
    # tronco: flexão (+ frente), lateral (+ direita → para o apoio = esquerda é negativo), rotação (+ ombro dir. para trás)
    tronco_flex=[(0, 14), (8, 12), (13, 8), (19, -10), (23, -12), (26, -8), (31, 4), (37, 14)],
    tronco_lat=[(0, 0), (8, -6), (13, -10), (19, -12), (26, -8), (37, 0)],
    tronco_rot=[(0, 0), (8, 14), (13, 18), (16, 10), (19, -6), (26, -12), (31, -4), (37, 0)],
    # braços: (flex, abd, cotovelo) — esquerdo = lado oposto ao chute (arco de tensão), direito = lado do chute
    bL=[(0, 20, 20, 35), (8, -30, 48, 30), (13, -35, 50, 25), (19, 30, 32, 35), (26, 50, 25, 45), (37, 20, 20, 35)],
    bR=[(0, 20, 20, 35), (8, 10, 28, 40), (13, -10, 30, 35), (19, -35, 36, 20), (26, -40, 40, 20), (37, 20, 20, 35)],
    olhar=[(0, 0.9, 0.05, -0.55), (19, 0.9, 0.05, -0.5), (24, 1.0, 0.0, 0.1), (37, 1.0, 0.0, -0.1)],
    fotos=(0, 8, 13, 16, 19, 23, 26, 31, 37), laco=False, chuta='Right', apoio_l='Left',
    bola_v=(14.0, 12.0), bola_lat=-0.4,          # velocidade (m/s) e elevação (graus) da bola; desvio lateral (m/s)
)


def quadril_de_apoio(L, torn, joelho, hips_xy=None, lat=0.0, fwd=0.0):
    """Articulação do quadril do lado L a partir do tornozelo plantado e da flexão do joelho; ou por inclinação (lat/fwd, graus)
    ou pela posição horizontal desejada do quadril (hips_xy, mundo)."""
    dq = dist_joelho(L, joelho)
    if hips_xy is not None:
        h = hips_xy - torn; h.z = 0.0
        v = math.sqrt(max(0.0, dq * dq - h.length_squared)); return torn + h + UP * v
    dirq = (UP + RIGHT * math.tan(rad(lat)) + FWD * math.tan(rad(fwd))).normalized(); return torn + dirq * dq


def pousar(l, alvo, w, plano=True):
    """Mistura a perna livre (FK) para pousar o pé no chão em 'alvo' (mundo, tornozelo); plano=False mantém o ângulo do pé."""
    if w <= 0: return
    atual = PH(l + 'Foot'); fora = RIGHT if l == 'Right' else -RIGHT
    rot_antes = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
    ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', atual.lerp(alvo, w), PH(l + 'UpLeg') + FWD * 0.6 + fora * 0.08 + UP * 0.2)
    mF = P[l + 'Foot'].matrix.copy(); r = (RF[l] if plano else rot_antes).to_4x4(); r.translation = mF.translation
    rr = mF.to_quaternion().slerp(r.to_quaternion(), w).to_matrix().to_4x4(); rr.translation = mF.translation; P[l + 'Foot'].matrix = rr; upd()


def pelve(jq, L, yaw, tilt, plat):
    Rp = Quaternion(UP, rad(-yaw)) @ Quaternion(RIGHT, rad(-tilt)) @ Quaternion(FWD, rad(-plat))
    m = P['Hips'].matrix.copy(); m.translation = W.inverted() @ (jq - Rp @ JQ[L]); P['Hips'].matrix = m; upd()
    girar_em(P['Hips'], UP, rad(-yaw)); girar_em(P['Hips'], RIGHT, rad(-tilt)); girar_em(P['Hips'], FWD, rad(-plat))


def pose_chute(f, d, bola_pos=None):
    k = lambda keys, i=1: cr(keys, f, i)
    zerar()
    L, Rr = d['apoio_l'], d['chuta']; sL = -1 if L == 'Left' else 1
    # 1) pelve: posição a partir da perna de apoio (tornozelo plantado + flexão do joelho alvo + inclinações)
    apoio = mundo(k(d['apoio'], 1), k(d['apoio'], 2), k(d['apoio'], 3)); torn = apoio + UP * ANK0[L]
    dq = dist_joelho(L, k(d['joelho_apoio']))
    dirq = (UP + RIGHT * math.tan(rad(k(d['apoio_lat']))) + FWD * math.tan(rad(k(d['apoio_fwd'])))).normalized()
    jq = torn + dirq * dq                                           # articulação do quadril do apoio
    yaw, tilt, plat = k(d['pelve_yaw']), k(d['pelve_tilt']), k(d['pelve_lat'])
    Rp = Quaternion(UP, rad(-yaw)) @ Quaternion(RIGHT, rad(-tilt)) @ Quaternion(FWD, rad(-plat))
    m = P['Hips'].matrix.copy(); m.translation = W.inverted() @ (jq - Rp @ JQ[L]); P['Hips'].matrix = m; upd()
    girar_em(P['Hips'], UP, rad(-yaw)); girar_em(P['Hips'], RIGHT, rad(-tilt)); girar_em(P['Hips'], FWD, rad(-plat))
    # 2) tronco e braços
    tronco(k(d['tronco_flex']), k(d['tronco_lat']), k(d['tronco_rot']))
    for lado, chave in (('Left', 'bL'), ('Right', 'bR')):
        braco_fk(lado, k(d[chave], 1), k(d[chave], 2), k(d[chave], 3))
    dedos_relaxados()
    # 3) perna de chute por ângulos; perna de apoio por IK (joelho vem da geometria)
    perna_fk(Rr, k(d['hip_flex']), k(d['hip_abd']), k(d['hip_rot']), k(d['knee']), k(d['ankle']))
    e = pe_apoio(L, apoio, k(d['apoio_calc']))
    # 4) depois do acompanhamento o pé de chute pousa: mistura do FK para o chão (q31 → q37)
    w = ss((f - 25) / 10.0)
    if w > 0:
        alvo = mundo(0.46, 0.16, 0.0) + UP * ANK0[Rr]; atual = PH(Rr + 'Foot')
        fora = RIGHT if Rr == 'Right' else -RIGHT
        ik2(Rr + 'UpLeg', Rr + 'Leg', Rr + 'Foot', atual.lerp(alvo, w), PH(Rr + 'UpLeg') + FWD * 0.6 + fora * 0.08 + UP * 0.2)
        mF = P[Rr + 'Foot'].matrix.copy(); r = RF[Rr].to_4x4(); r.translation = mF.translation
        q0 = mF.to_quaternion(); q1 = r.to_quaternion(); rr = q0.slerp(q1, w).to_matrix().to_4x4(); rr.translation = mF.translation; P[Rr + 'Foot'].matrix = rr; upd()
    # 5) olhar
    o = (FWD * k(d['olhar'], 1) + RIGHT * k(d['olhar'], 2) + UP * k(d['olhar'], 3))
    if bola_pos is not None:
        ob = (bola_pos - PH('Head')).normalized(); o = ob.lerp(o.normalized(), ss((f - d['impacto']) / 8.0))
    olhar(o)
    return e



# ================================================================ PASSE DE LADO DO PÉ (30 q, impacto q14): quadril roda para fora
# (~45° no impacto), pé virado, joelho estende menos (~50°), tornozelo travado em leve dorsiflexão, perna termina baixa.
PA = dict(
    N=30, impacto=14, chuta='Right', apoio_l='Left', laco=False, fotos=(0, 6, 9, 11, 14, 18, 22, 29),
    hip_flex=[(0, -5), (3, 0), (6, -6), (9, -8), (11, 4), (14, 20), (18, 46), (22, 40), (26, 20), (29, -5)],
    knee=[(0, 10), (3, 20), (6, 45), (9, 62), (11, 66), (14, 52), (18, 36), (22, 30), (26, 20), (29, 10)],
    ankle=[(0, 0), (6, -3), (9, -6), (14, -8), (18, -4), (22, 0), (29, 0)],
    hip_abd=[(0, 4), (6, 6), (9, 8), (14, 6), (18, 6), (22, 5), (29, 4)],
    hip_rot=[(0, 0), (6, 25), (9, 38), (14, 45), (18, 35), (22, 18), (29, 0)],
    apoio=[(0, 0.00, -0.16, 0.0), (2, 0.04, -0.14, 0.05), (4, 0.16, -0.11, 0.07), (6, 0.26, -0.09, 0.0), (29, 0.26, -0.09, 0.0)],
    apoio_calc=[(0, 0), (14, 0), (18, 6), (22, 10), (29, 4)],
    joelho_apoio=[(0, 22), (3, 26), (6, 24), (11, 28), (14, 30), (18, 30), (22, 28), (29, 22)],
    apoio_lat=[(0, 8), (6, 8), (14, 6), (29, 8)], apoio_fwd=[(0, 4), (6, 2), (14, 0), (22, 6), (29, 4)],
    pelve_yaw=[(0, 0), (6, -10), (9, -12), (14, 6), (18, 10), (29, 0)], pelve_tilt=[(0, 6), (9, 8), (14, 4), (29, 6)], pelve_lat=[(0, 0), (6, 6), (14, 2), (29, 0)],
    tronco_flex=[(0, 12), (6, 10), (14, 6), (18, 2), (29, 12)], tronco_lat=[(0, 0), (9, -4), (14, -6), (22, -3), (29, 0)], tronco_rot=[(0, 0), (9, 8), (14, -4), (18, -8), (29, 0)],
    bL=[(0, 20, 20, 35), (9, 0, 35, 30), (14, 25, 28, 35), (22, 30, 22, 40), (29, 20, 20, 35)],
    bR=[(0, 20, 20, 35), (9, 15, 25, 40), (14, -15, 30, 25), (22, -20, 30, 25), (29, 20, 20, 35)],
    olhar=[(0, 0.9, 0.05, -0.55), (14, 0.9, 0.05, -0.5), (20, 1.0, 0.0, -0.2), (29, 1.0, 0.0, -0.15)],
    pouso=(20, 8, (0.34, 0.15)), bola_v=(7.0, 0.0), bola_lat=-0.3, contato='lado',
)


def pose_passe(f, d, bola_pos=None):
    k = lambda keys, i=1: cr(keys, f, i); zerar()
    L, Rr = d['apoio_l'], d['chuta']
    apoio = mundo(k(d['apoio'], 1), k(d['apoio'], 2), k(d['apoio'], 3)); torn = apoio + UP * ANK0[L]
    jq = quadril_de_apoio(L, torn, k(d['joelho_apoio']), lat=k(d['apoio_lat']), fwd=k(d['apoio_fwd']))
    pelve(jq, L, k(d['pelve_yaw']), k(d['pelve_tilt']), k(d['pelve_lat']))
    tronco(k(d['tronco_flex']), k(d['tronco_lat']), k(d['tronco_rot']))
    for lado, chave in (('Left', 'bL'), ('Right', 'bR')): braco_fk(lado, k(d[chave], 1), k(d[chave], 2), k(d[chave], 3))
    dedos_relaxados()
    perna_fk(Rr, k(d['hip_flex']), k(d['hip_abd']), k(d['hip_rot']), k(d['knee']), k(d['ankle']))
    e = pe_apoio(L, apoio, k(d['apoio_calc']))
    q0, dur, (pf, pl) = d['pouso']; pousar(Rr, mundo(pf, pl, 0.0) + UP * ANK0[Rr], ss((f - q0) / dur))
    o = (FWD * k(d['olhar'], 1) + RIGHT * k(d['olhar'], 2) + UP * k(d['olhar'], 3))
    if bola_pos is not None:
        ob = (bola_pos - PH('Head')).normalized(); o = ob.lerp(o.normalized(), ss((f - d['impacto']) / 8.0))
    olhar(o); return e


# ================================================================ DOMÍNIO RASTEIRO (26 q, contato q12): pé sobe cedo com a sola/lado
# de dentro de frente para a bola, recua no contato (amortece 12 cm), tronco ereto, braços abertos para equilibrar.
DO = dict(
    N=26, impacto=12, chuta='Right', apoio_l='Left', laco=False, fotos=(0, 5, 8, 12, 15, 19, 25),
    hip_flex=[(0, -4), (4, 8), (8, 22), (12, 24), (15, 12), (19, 6), (25, -4)],
    knee=[(0, 10), (4, 25), (8, 38), (12, 36), (15, 48), (19, 30), (25, 10)],
    ankle=[(0, 0), (4, -4), (8, -8), (12, -10), (15, -8), (19, -3), (25, 0)],
    hip_abd=[(0, 4), (8, 5), (12, 4), (15, 4), (19, 4), (25, 4)],
    hip_rot=[(0, 0), (4, 15), (8, 30), (12, 36), (15, 28), (19, 12), (25, 0)],
    apoio=[(0, 0.02, -0.16, 0.0), (25, 0.02, -0.16, 0.0)], apoio_calc=[(0, 0), (25, 0)],
    joelho_apoio=[(0, 22), (8, 26), (12, 28), (16, 30), (25, 22)],
    apoio_lat=[(0, 8), (8, 8), (12, 8), (19, 8), (25, 8)], apoio_fwd=[(0, 4), (8, 0), (12, -2), (16, 0), (25, 4)],
    pelve_yaw=[(0, 0), (8, -6), (12, -8), (19, -3), (25, 0)], pelve_tilt=[(0, 6), (12, 4), (25, 6)], pelve_lat=[(0, 0), (8, 6), (12, 6), (19, 2), (25, 0)],
    tronco_flex=[(0, 10), (8, 6), (12, 4), (16, 5), (25, 10)], tronco_lat=[(0, 0), (8, -4), (12, -5), (19, -2), (25, 0)], tronco_rot=[(0, 0), (8, 5), (12, 6), (19, 2), (25, 0)],
    bL=[(0, 20, 20, 35), (8, 15, 38, 30), (12, 12, 42, 28), (19, 18, 28, 35), (25, 20, 20, 35)],
    bR=[(0, 20, 20, 35), (8, 10, 40, 30), (12, 8, 44, 28), (19, 15, 28, 35), (25, 20, 20, 35)],
    olhar=[(0, 0.9, 0.05, -0.45), (12, 0.9, 0.08, -0.6), (19, 0.9, 0.05, -0.5), (25, 1.0, 0.0, -0.3)],
    pouso=(15, 10, (0.14, 0.16)), contato='sola',
)


def pose_dominio(f, d, bola_pos=None):
    return pose_passe(f, d, bola_pos)


# ================================================================ BASE ATENTA (laço 60 q): joelhos 22–28°, peso trocando de lado
# (2–3 cm), calcanhar leve no pé descarregado, tronco 15–20° à frente, braços um pouco afastados, cabeça acompanha a bola.
BA = dict(N=60, laco=True, fotos=(0, 15, 30, 45), apoio_l='Left', outro='Right')


def pose_base(f, d, bola_pos=None):
    zerar(); t = f / d['N']; sw = math.sin(2 * math.pi * t)              # sw > 0: peso no pé direito
    L, Rr = 'Left', 'Right'
    tL = mundo(0.03, -0.17, 0.0) + UP * ANK0[L]; tR = mundo(0.03, 0.17, 0.0) + UP * ANK0[Rr]
    hips_xy = mundo(0.0, 0.03 * sw, 0.0)
    jq = quadril_de_apoio(L, tL, 25 + 3 * math.cos(4 * math.pi * t), hips_xy=hips_xy)
    pelve(jq, L, 3 * sw, 6, 2 * sw)
    tronco(14 + 1.5 * math.sin(4 * math.pi * t + 1), 1.5 * sw, 3 * sw)
    braco_fk('Left', 12 + 3 * sw, 32, 32 + 3 * sw); braco_fk('Right', 12 - 3 * sw, 32, 32 - 3 * sw); dedos_relaxados()
    e = pe_apoio(L, tL - UP * ANK0[L], 5 * max(0.0, sw))                  # pé descarregado levanta o calcanhar (até 5°)
    e = max(e, pe_apoio(Rr, tR - UP * ANK0[Rr], 5 * max(0.0, -sw)))
    alvo_bola = mundo(2.6, 0.8 * math.sin(2 * math.pi * t + 0.7), 0.11)
    olhar(alvo_bola - PH('Head')); return e


# ================================================================ CONDUZIR ANDANDO (laço 48 q = 2 passos no lugar, 0,62 m/s, toque
# com o lado de dentro do pé direito a cada volta no q14). Apoio: pé desliza para trás (andar no lugar), joelho 8–20°;
# balanço por ângulos de marcha (quadril −12 → +26, joelho até 58, tornozelo 12 plantar na saída → 0); quadril em rotação externa
# e pé virado no toque.
CO = dict(N=48, laco=True, fotos=(0, 6, 10, 14, 18, 24, 30, 36, 42), contato=14, passo=0.50, v=0.62)


def pose_conduzir(f, d, bola_pos=None):
    zerar(); N = d['N']; fm = f % N
    # apoio: esquerdo q0–26, direito q24–50 (= q2); dupla apoio de 2 q na troca. Balanço: direito q2–24 (toque q14), esquerdo q26–48.
    APOIO = {'Left': (0, 26), 'Right': (24, 50)}
    def em_apoio(l):
        s0, s1 = APOIO[l]; u = ((fm - s0) % N) / float(s1 - s0); return u < 1.0, u
    def pe_plantado(l, u):
        lat = -0.11 if l == 'Left' else 0.11; return mundo(0.25 - 0.52 * u, lat, 0.0)
    def joelho_apoio(u): return 8 + 12 * math.sin(math.pi * u) ** 2 + 4 * ss((u - 0.75) / 0.25)
    sway = 0.02 * math.cos(2 * math.pi * (f - 13) / N)
    jqs = []
    for l in ('Left', 'Right'):
        ok, u = em_apoio(l)
        if ok:
            t_ = pe_plantado(l, u) + UP * ANK0[l]
            jqs.append((u, l, quadril_de_apoio(l, t_, joelho_apoio(u), hips_xy=mundo(0.0, sway, 0.0))))
    jqs.sort()                                          # o apoio mais novo (u menor) manda; na dupla apoio mistura em 3 q
    u_new, L, jq_new = jqs[0]
    if len(jqs) > 1:
        _, L2, jq_old = jqs[1]; w = ss(u_new * (APOIO[L][1] - APOIO[L][0]) / 3.0)
        jq = jq_old.lerp(jq_new + (JQ[L2] - JQ[L]) * 0, w); jq = jq_old + (jq_new - jq_old) * w
        # as duas articulações têm lados diferentes: converte para o osso Hips e mistura lá
        hips_old = jq_old - JQ[L2]; hips_new = jq_new - JQ[L]; hips = hips_old.lerp(hips_new, w); jq = hips + JQ[L]
    else: jq = jq_new
    yaw = 5 * math.cos(2 * math.pi * (f - 2) / N)
    pelve(jq, L, yaw, 7, 2 * math.cos(2 * math.pi * (f - 13) / N))
    tronco(8, -1.5 * math.cos(2 * math.pi * (f - 13) / N), -0.6 * yaw)
    braco_fk('Left', 18 + 14 * math.cos(2 * math.pi * (f - 2) / N), 20, 35); braco_fk('Right', 18 - 14 * math.cos(2 * math.pi * (f - 2) / N), 20, 35); dedos_relaxados()
    e = 0.0
    for l in ('Left', 'Right'):
        ok, u = em_apoio(l)
        if ok:
            e = max(e, pe_apoio(l, pe_plantado(l, u), 18 * ss((u - 0.7) / 0.3)))
        else:
            s0, s1 = APOIO[l]; u2 = ((fm - s1) % N) / float(N - (s1 - s0))      # 0 = saída do pé, 1 = pisada
            hip = cr([(0, -12), (0.25, 2), (0.6, 22), (0.85, 26), (1.0, 22)], u2)
            knee = cr([(0, 20), (0.3, 58), (0.6, 40), (0.85, 12), (1.0, 8)], u2)
            ank = cr([(0, 12), (0.3, 4), (0.6, -4), (1.0, 0)], u2)
            toque = (l == 'Right')
            rot = cr([(0, 4), (0.35, 20), (0.55, 36), (0.75, 18), (1.0, 4)], u2) if toque else 4
            abd = cr([(0, 4), (0.5, 8), (1.0, 5)], u2)
            perna_fk(l, hip, abd, rot, knee, ank)
            # saída do pé: mistura do lugar onde o apoio terminou para o balanço (sem salto); pouso: mistura para o chão à frente
            pousar(l, pe_plantado(l, 1.0) + UP * ANK0[l], 1.0 - ss(u2 / 0.2), plano=False)
            pousar(l, pe_plantado(l, 0.0) + UP * ANK0[l], ss((u2 - 0.55) / 0.45))
    olhar((bola_pos if bola_pos is not None else mundo(0.6, 0.08, 0.11)) - PH('Head')); return e


MOVS = {'fut_chute_forte': (CH, pose_chute), 'fut_passe_curto': (PA, pose_passe), 'fut_dominio_rasteiro': (DO, pose_dominio),
        'fut_base_atenta': (BA, pose_base), 'fut_conduzir_andando': (CO, pose_conduzir)}

# ================================================================ gera, confere, fotografa
d, pose = MOVS[ACAO]; N = d['N']
bola = bola_obj()
def bola_do_movimento(f):
    if ACAO == 'fut_base_atenta': return mundo(1.6, 0.5 * math.sin(2 * math.pi * f / N + 0.7), 0.11)
    if ACAO == 'fut_conduzir_andando':
        return mundo(cr([(0, 0.59), (14, 0.30), (20, 0.85), (28, 1.03), (48, 0.59)], f), 0.10 + 0.05 * ss((f - 14) / 6) * (1 - ss((f - 36) / 10)), 0.11)
    if ACAO == 'fut_dominio_rasteiro':
        if f <= d['impacto']: return BOLA0 + FWD * (1.3 * ESC) * (1 - f / d['impacto'])
        return BOLA0 - FWD * (0.12 * ESC) * ss((f - d['impacto']) / 4)
    if f <= d['impacto']: return BOLA0.copy()
    t = (f - d['impacto']) / 30.0; v, el = d['bola_v']; v *= ESC
    return BOLA0 + FWD * (v * math.cos(rad(el)) * t) + RIGHT * (d['bola_lat'] * ESC * t) + UP * (v * math.sin(rad(el)) * t - 4.9 * ESC * t * t)
BOLA0 = None
if 'impacto' in d:
    pose(d['impacto'], d); l_ = d['chuta']
    if d.get('contato', 'peito') == 'peito':
        pc_ = peito_do_pe(l_); BOLA0 = Vector((pc_.x, pc_.y, CHAO + R_BOLA)) + FWD * (R_BOLA * 0.5)
    else:   # lado de dentro / sola: meio do pé, para o lado medial (o lado que aponta para o outro pé)
        a_, b_ = PH(l_ + 'Foot'), PH(l_ + 'ToeBase'); n_ = (b_ - a_); n_.z = 0; n_.normalize()
        med = UP.cross(n_).normalized(); outro = PH(('Left' if l_ == 'Right' else 'Right') + 'Foot') - a_
        if med.dot(outro) < 0: med = -med
        pc_ = a_ + (b_ - a_) * 0.5; BOLA0 = Vector((pc_.x, pc_.y, CHAO + R_BOLA)) + med * (R_BOLA * 1.15)
    calc = PH(d['apoio_l'] + 'Foot') - PE0[d['apoio_l']] * 0.3
    rel = BOLA0 - calc
def _rel(p): v = p - ORIG; return f"({v.dot(FWD)/ESC*100:+.0f}, {v.dot(RIGHT)/ESC*100:+.0f}, {v.z/ESC*100:.0f})"
if 'chuta' in d: print("no impacto (cm adulto; fwd, lat, alt): tornozelo apoio", _rel(PH(d['apoio_l']+'Foot')), "quadril osso", _rel(PH('Hips')), "art. quadril chute", _rel(PH(d['chuta']+'UpLeg')), "joelho chute", _rel(PH(d['chuta']+'Leg')), "tornozelo chute", _rel(PH(d['chuta']+'Foot')), "ponta", _rel(PH(d['chuta']+'ToeBase')), "| JQ dir", _rel(ORIG + JQ['Right']), "esq", _rel(ORIG + JQ['Left']))
if BOLA0 is not None: print(f"bola no impacto: {rel.dot(FWD)/ESC*100:+.0f} cm à frente e {rel.dot(RIGHT)/ESC*100:+.0f} cm ao lado do calcanhar de apoio (ref. humana: +10 / +27…33)")
quadros = []; bolas = []; LOG = []; trem_pos = {}; medidas = []; extras = []
for f in range(N):
    e = pose(f, d, BOLA0 if BOLA0 is not None else bola_do_movimento(f))
    m = bio.medir(); fora = bio.fora(m)
    for l in ('Right', 'Left'):
        tr = torn_real(l)
        if abs(tr - m[l + '_tornozelo']) > 3: extras.append((f, l + '_tornozelo_meu', round(tr, 1), round(m[l + '_tornozelo'], 1)))
        if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
    medidas.append((f, m, fora))
    bolas.append(bola_do_movimento(f))
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})
    trem_pos[f] = {b: PH(b) for b in ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot', 'LeftLeg', 'RightLeg', 'LeftToeBase', 'RightToeBase')}
    if (f in d['fotos'] or fora) and 'chuta' in d:
        LOG.append(f"q{f:2d} chute: quadril {m[d['chuta']+'_quadril_flex']:+.0f}/{m[d['chuta']+'_quadril_abd']:+.0f}/{m[d['chuta']+'_quadril_rot']:+.0f} joelho {m[d['chuta']+'_joelho_flex']:.0f} torn {m[d['chuta']+'_tornozelo']:+.0f} | apoio joelho {m[d['apoio_l']+'_joelho_flex']:.0f} torn {m[d['apoio_l']+'_tornozelo']:+.0f} | coluna {m['coluna_flex']:+.0f}/{m['coluna_lat']:+.0f}/{m['coluna_rot']:+.0f} | IK apoio {e*1000:.0f} mm" + (f"  FORA: {fora}" if fora else ""))

# tremor
OS = [b for b in trem_pos[0] if 'Toe' not in b]; trem = []
for b in OS:
    acc = [((trem_pos[min(k + 1, N - 1)][b] - trem_pos[k][b]) - (trem_pos[k][b] - trem_pos[max(k - 1, 0)][b])) for k in range(N)]
    for k in range(1, N - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))
# apoio desliza (ponta do pé de apoio entre o plantar e o fim)
q_ap = {'fut_chute_forte': 8, 'fut_passe_curto': 6}.get(ACAO, 0)
toe = [trem_pos[f][d.get('apoio_l', 'Left') + 'ToeBase'] for f in range(q_ap, N)]; desliza = max((p - toe[0]).length for p in toe) if ACAO != 'fut_conduzir_andando' else 0.0
print('ponta do apoio (cm, rel. q8):', ' '.join(f"q{8+i}:{(p-toe[0]).dot(FWD)*100:+.1f}/{(p-toe[0]).dot(RIGHT)*100:+.1f}/{(p-toe[0]).z*100:+.1f}" for i, p in enumerate(toe) if i % 3 == 0))

old = bpy.data.actions.get(ACAO)
if old: bpy.data.actions.remove(old)
act = bpy.data.actions.new(ACAO); act.use_fake_user = True; arm.animation_data.action = act
seq = quadros + ([quadros[0]] if d.get('laco') else [])
for f, q in enumerate(seq):
    for pb in P:
        if pb.name.endswith('Bind'): continue
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
bola.animation_data_create(); ab = bpy.data.actions.get('bola_' + ACAO)
if ab: bpy.data.actions.remove(ab)
bola.animation_data.action = bpy.data.actions.new('bola_' + ACAO); bola.animation_data.action.use_fake_user = True
for f, p in enumerate(bolas + ([bolas[0]] if d.get('laco') else [])):
    bola.location = p; bola.rotation_quaternion = Quaternion(RIGHT, (f - d['impacto']) * 0.6 if ('impacto' in d and f > d['impacto']) else 0.0)
    bola.keyframe_insert('location', frame=f); bola.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = 30; sc.frame_set(0); upd()

# coxa/perna × corpo a cada 3 q
GRP = {gr.index: gr.name for gr in CORPO.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else '' for v in CORPO.data.vertices]
DIRS = [Vector(v) for v in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
pior_pen = 0.0; onde_pen = ''
for f in range(0, N, 3):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); me = CORPO.evaluated_get(dg).to_mesh(); Mc = CORPO.matrix_world
    vs = [Mc @ v.co for v in me.vertices]; polys = [tuple(p.vertices) for p in me.polygons]; CORPO.evaluated_get(dg).to_mesh_clear()
    for l in ('Right', 'Left'):
        partes = (l + 'Foot', l + 'ToeBase', l + 'Leg', l + 'UpLeg'); jt = PH(l + 'UpLeg')
        tris = [p for p in polys if not any(DONO[i].startswith(partes) or (vs[i] - jt).length < 0.11 for i in p)]
        arv = BVHTree.FromPolygons(vs, tris)
        for i, dn in enumerate(DONO):
            if not dn.startswith(partes) or (vs[i] - jt).length < 0.12: continue
            loc, nrm, idx, dist = arv.find_nearest(vs[i])
            if loc is None or (vs[i] - loc).dot(nrm) >= 0 or dist < pior_pen: continue
            n = sum(1 for dd in DIRS if (h := arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6))[0] is not None and h[1].dot(dd) > 0)
            if n >= 5: pior_pen = dist; onde_pen = f"q{f} {dn}>{DONO[tris[idx][0]]}"
sc.frame_set(0)

# fotos das fases
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 520, 620
for fr in d['fotos']:
    sc.frame_set(fr); upd(); c = PH('Hips'); c.z = CHAO + 0.6 * H0
    for nome, dv in (('lado', RIGHT + UP * 0.12), ('frente', FWD + UP * 0.1), ('tres', (FWD + RIGHT * 0.8 + UP * 0.3))):
        rv.view_location = c; rv.view_distance = 2.4; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(PASTA, f"{ACAO}_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True; sc.frame_set(0)

print("\n".join(LOG))
todas_fora = [(f, k, v, lim) for f, m, fora in medidas for (k, v, lim) in fora]
pior = {}
for f, m, _ in medidas:
    for k, v in m.items():
        if k not in pior or abs(v) > abs(pior[k][0]): pior[k] = (round(v, 1), f)
arm.animation_data.action = act; sc.frame_set(0); upd()
print(Biomecanica.resumo(pior, todas_fora))
if extras: print('AVISO medida própria do tornozelo difere do conferidor:', extras[:6])
print(f"tremor {len(trem)} {trem[:6]} | apoio desliza {desliza*1000:.1f} mm (ponta do pé, q8→fim) | membro dentro do corpo {pior_pen*100:.1f} cm {onde_pen}")
print('tornozelo (+ = ponta p/ baixo) dir', [round(m['Right_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| esq', [round(m['Left_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| joelhos máx', round(max(m['Right_joelho_flex'] for _, m, _ in medidas)), round(max(m['Left_joelho_flex'] for _, m, _ in medidas)), '| quadril ext mín', round(min(min(m['Right_quadril_flex'], m['Left_quadril_flex']) for _, m, _ in medidas)))

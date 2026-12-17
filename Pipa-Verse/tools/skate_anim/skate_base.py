# skate_base.py — helpers por ângulos copiados do futebol2.py (13/10, aprovado) para o skate: pernas FK/IK, braços, tronco, pelve, pouso.
# Gerado por sed em 14/10/2026 a partir de tools/animacao/futebol/futebol2.py (linhas 9–167 e 224–249).
import bpy, math, bmesh, os
from mathutils import Vector, Quaternion, Matrix
from mathutils.bvhtree import BVHTree
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos"; os.makedirs(PASTA, exist_ok=True)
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



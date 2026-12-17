# FUTEBOL de pelada (13/10/2026, plano "Esportes e rodas", bloco 6). Gerador paramétrico: UM script para toda a família;
# ACAO (global) escolhe o movimento. Esqueleto Genies (gestos_genies.blend), à mão, pés no chão por IK, bola de capotão
# Ø 22 cm num adulto de 1,70 m (escala ALTURA/1,70 aqui, como o celular). Conferências DENTRO do gerador (prazo: uma passada só):
# tornozelo (lei ≤20° cima / ≤35° baixo), pé de apoio sem deslizar, tremor, coxa×corpo a cada 3 q, fotos das fases.
# Grava só a ação ACAO (e "bola_<ACAO>" no objeto Bola). Não toca em nada aprovado.
import bpy, math, bmesh, os
from mathutils import Vector, Quaternion, Matrix
from mathutils.bvhtree import BVHTree
ACAO = globals().get("ACAO", "fut_chute_forte")
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\fotos"; os.makedirs(PASTA, exist_ok=True)
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones; CORPO = bpy.data.objects['Default']
W = arm.matrix_world


def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)
def upd(): bpy.context.view_layer.update()
def PH(b): return W @ P[b].head
def PT(b): return W @ P[b].tail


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
    """Catmull-Rom nas chaves (quadro, v1, v2, ...); patamar entre chaves iguais fica parado."""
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


# ---------------------------------------------------------------- repouso e referencial do corpo
if arm.animation_data is None: arm.animation_data_create()
arm.animation_data.action = None
for o in ("Celular", "Lata"):
    ob = bpy.data.objects.get(o)
    if ob: ob.hide_set(True)
zerar()
up0 = (PH('Neck') - PH('Hips')).normalized()
right0 = (PH('RightUpLeg') - PH('LeftUpLeg')); right0 = (right0 - up0 * right0.dot(up0)).normalized()
fwd0 = up0.cross(right0).normalized()
if (PH('RightToeBase') - PH('RightFoot')).dot(fwd0) < 0: fwd0 = -fwd0
UP, RIGHT, FWD = Vector((0, 0, 1)), right0, (fwd0 - Vector((0, 0, 1)) * fwd0.z).normalized()
ALTURA = (PT('Head') - PH('RightToeBase')).z + 0.02; ESC = ALTURA / 1.70
CHAO = min(PH('LeftToeBase').z, PH('RightToeBase').z) - 0.012 * ESC    # sola no chão (os dedos ficam ~1,2 cm acima do osso)
H0 = PH('Hips').z - CHAO
ORIG = Vector((PH('Hips').x, PH('Hips').y, CHAO))
PE0 = {l: (PH(l + 'ToeBase') - PH(l + 'Foot')) for l in ('Right', 'Left')}
RF = {l: P[l + 'Foot'].matrix.to_3x3().normalized() for l in ('Right', 'Left')}
SHIN0 = {l: (PH(l + 'Foot') - PH(l + 'Leg')).normalized() for l in ('Right', 'Left')}
TORN0 = {l: math.degrees((PH(l + 'Foot') - PH(l + 'Leg')).angle(PH(l + 'ToeBase') - PH(l + 'Foot'))) for l in ('Right', 'Left')}
LPERNA = {l: ((PH(l + 'Leg') - PH(l + 'UpLeg')).length, (PH(l + 'Foot') - PH(l + 'Leg')).length) for l in ('Right', 'Left')}
R_BOLA = 0.11 * ESC
print(f"altura {ALTURA:.2f} m (ESC {ESC:.3f}) | quadril {H0:.3f} | bola Ø{2*R_BOLA*100:.1f} cm | perna {sum(LPERNA['Right']):.3f}")


ANK0 = {l: PH(l + 'Foot').z - CHAO for l in ('Right', 'Left')}     # altura do tornozelo no repouso
LPE = {l: PE0[l].length for l in ('Right', 'Left')}
def no_mundo(fwd, lat, alt, abs_alt=False):
    """Medidas em metros de um ADULTO de 1,70 m (fwd à frente, lat à direita, alt acima do chão) → mundo, na escala do esqueleto."""
    return ORIG + FWD * (fwd * ESC) + RIGHT * (lat * ESC) + UP * (alt if abs_alt else alt * ESC)


def ik2(a, b, c, alvo, polo):
    """Duas juntas (a→b→c) até c chegar em alvo, joelho/cotovelo para o lado de polo. Devolve o erro (m)."""
    A, B, C = PH(a), PH(b), PH(c); la = (B - A).length; lb = (C - B).length
    d = alvo - A; dist = min(d.length, (la + lb) * 0.995); n = d.normalized()
    ca = max(-1.0, min(1.0, (la * la + dist * dist - lb * lb) / (2 * la * dist))); sa = math.sqrt(1 - ca * ca)
    pp = polo - A; pp = (pp - n * pp.dot(n)).normalized()
    girar_seg(P[a], b, n * la * ca + pp * la * sa)
    girar_seg(P[b], c, A + n * dist - PH(b))
    return (PH(c) - alvo).length


def pe(l, ponto, pitch, yaw_g=0.0, polo_fora=0.10, no_chao=False):
    """Pé do lado l: TORNOZELO em 'ponto' (altura = acima da altura de repouso do tornozelo), ponta inclinada 'pitch' graus
    (+ = para baixo), virado yaw_g. No chão com a ponta para baixo (peso na ponta), o calcanhar sobe e a ponta fica no chão."""
    fora = RIGHT if l == 'Right' else -RIGHT
    qy = Quaternion(UP, math.radians(-yaw_g)); qp = Quaternion(qy @ RIGHT, math.radians(-pitch))
    Rn = (qp @ qy).to_matrix() @ RF[l]
    tornozelo = ponto + UP * ANK0[l]
    if no_chao and pitch > 0: tornozelo = tornozelo + UP * (math.sin(math.radians(pitch)) * LPE[l])
    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', tornozelo, PH(l + 'UpLeg') + FWD * 0.6 + fora * polo_fora + UP * 0.2)
    if not no_chao:
        # pé no ar: o pé acompanha a canela e 'pitch' passa a ser o ÂNGULO DO TORNOZELO (+ = ponta para baixo, lei ≤35)
        S = (PH(l + 'Foot') - PH(l + 'Leg')).normalized(); S0 = SHIN0[l]
        th = math.atan2(S0.cross(S).dot(RIGHT), S0.dot(S))
        Rn = (Quaternion(RIGHT, th) @ qp @ qy).to_matrix() @ RF[l]
    m = P[l + 'Foot'].matrix.copy(); r = Rn.to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = r; upd()
    return e
def _pe_antigo(l, ponto, pitch, yaw_g=0.0, polo_fora=0.10, no_chao=False):
    fora = RIGHT if l == 'Right' else -RIGHT
    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', tornozelo, PH(l + 'UpLeg') + FWD * 0.6 + fora * polo_fora + UP * 0.2)
    m = P[l + 'Foot'].matrix.copy(); r = Rn.to_4x4(); r.translation = m.translation; P[l + 'Foot'].matrix = W.inverted() @ (W @ r); upd()
    return e


def tornozelo(l):
    return TORN0[l] - math.degrees((PH(l + 'Foot') - PH(l + 'Leg')).angle(PH(l + 'ToeBase') - PH(l + 'Foot')))   # − = ponta p/ cima


def braco(l, alvo_mao, polo_atras=0.25):
    fora = RIGHT if l == 'Right' else -RIGHT
    return ik2(l + 'Arm', l + 'ForeArm', l + 'Hand', alvo_mao, PH(l + 'Arm') - FWD * polo_atras + fora * 0.35 - UP * 0.1)


def dedos_relaxados():
    for pb in P:
        n = pb.name
        if n.endswith('Bind') or 'Hand' not in n or len(n) < 10: continue
        d = n[9:] if n.startswith('RightHand') else n[8:]
        if d[:-1] in ('Index', 'Middle', 'Ring', 'Pinky'):
            lado = 'Right' if n.startswith('Right') else 'Left'
            eixo = (PH(lado + 'HandMiddle1') - PH(lado + 'Hand')).normalized()
            larg = PH(lado + 'HandIndex1') - PH(lado + 'HandPinky1')
            palma = (-eixo.cross(larg) * (1 if lado == 'Right' else -1)).normalized()
            dd = (PT(n) - PH(n)).normalized(); ax = dd.cross(palma)
            if ax.length > 1e-4: girar_em(pb, ax, math.radians(14))


# ---------------------------------------------------------------- bola
def bola_obj():
    ob = bpy.data.objects.get('Bola')
    if ob is None:
        me = bpy.data.meshes.new('Bola'); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=1.0); bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new('Bola', me); sc.collection.objects.link(ob)
        mat = bpy.data.materials.new('Bola_capotao'); mat.diffuse_color = (0.9, 0.9, 0.88, 1); me.materials.append(mat)
    ob.hide_set(False); ob.hide_viewport = False; ob.scale = (R_BOLA,) * 3; ob.rotation_mode = 'QUATERNION'
    if ob.animation_data: ob.animation_data_clear()
    return ob


# ================================================================ MOVIMENTOS (roteiros por chaves; q = quadro, 30 q/s)
MOV = {}

# ---- base atenta (laço 60 q): joelhos dobrados, peso na ponta dos pés, balança de um lado para o outro, acompanha a bola
def base_atenta(f, N):
    t = f / N; sw = math.sin(2 * math.pi * t)            # troca de peso
    lat = 0.030 * sw; alt = (0.95 + 0.010 * math.sin(4 * math.pi * t)) * H0
    hips = no_mundo(0.0, lat, alt, abs_alt=True)
    yaw = 10.0 * math.sin(2 * math.pi * t + 0.7)
    return dict(hips=hips, hips_fwd=math.radians(-6), hips_roll=math.radians(-2.5 * sw), spine=(8, 6, 4), yaw=yaw,
                peR=(0.05, 0.16, 0.0, 5 - 3 * sw), peL=(0.05, -0.16, 0.0, 5 + 3 * sw),
                maoR=(0.22, 0.30, 0.55), maoL=(0.22, -0.30, 0.55), olhar=(0.9, 0.3 * math.sin(2 * math.pi * t + 0.7), -0.35),
                bola=(1.6, 0.4 * math.sin(2 * math.pi * t + 0.7), 0.11))
MOV['fut_base_atenta'] = dict(N=60, laco=True, f=base_atenta, fotos=(0, 15, 30, 45))

# ---- chute forte ao gol (36 q = 1,2 s): passo de apoio, perna de trás arma, peito do pé na bola no q18, perna termina alta
BOLA_CH = (0.30, 0.04)         # bola à frente e um pouco à direita da linha do quadril (fwd, lat)
def chute_forte(f, N):
    k = lambda keys, i=1: cr(keys, f, i)
    HIPS = [(0, 0.0, 0.0, 0.95), (10, 0.06, -0.03, 0.93), (18, 0.14, -0.02, 0.90), (23, 0.24, 0.0, 0.92), (35, 0.32, 0.0, 0.95)]
    PER = [(0, 0.04, 0.15, 0.0, 0), (3, -0.02, 0.155, 0.03, 8), (6, -0.10, 0.16, 0.08, 15), (10, -0.30, 0.17, 0.20, 25), (13, -0.40, 0.18, 0.32, 32),
           (18, BOLA_CH[0] - 0.10, 0.07, 0.12, 34), (23, 0.50, 0.06, 0.42, 30), (29, 0.42, 0.12, 0.10, 12), (35, 0.36, 0.14, 0.0, 0)]
    PEL = [(0, 0.04, -0.15, 0.0, 0), (5, 0.12, -0.17, 0.09, -5), (10, 0.22, -0.19, 0.0, 0), (18, 0.22, -0.19, 0.0, 2), (23, 0.22, -0.19, 0.0, 18), (29, 0.22, -0.19, 0.0, 14), (35, 0.22, -0.19, 0.0, 8)]
    YAW = [(0, 0), (10, 14), (13, 18), (18, -4), (23, -22), (29, -12), (35, 0)]           # + = quadril direito para trás (arma)
    INC = [(0, -6), (10, -10), (18, -6), (23, 6), (29, 2), (35, -4)]                       # tronco: + = para trás
    MAOR = [(0, 0.22, 0.30, 0.55), (13, 0.05, 0.42, 0.62), (18, -0.15, 0.40, 0.70), (23, -0.25, 0.38, 0.75), (35, 0.15, 0.30, 0.55)]
    MAOL = [(0, 0.22, -0.30, 0.55), (13, 0.40, -0.30, 0.75), (18, 0.42, -0.22, 0.95), (23, 0.30, -0.35, 1.00), (35, 0.22, -0.32, 0.62)]
    hips = no_mundo(k(HIPS, 1), k(HIPS, 2), k(HIPS, 3) * H0, abs_alt=True)
    olhar = (0.9, 0.05, -0.55) if f <= 18 else (0.95, 0.0, 0.05 + 0.1 * ss((f - 18) / 6))
    # bola: parada até o contato (q18); depois sai a ~16 m/s, 14° para cima, girando
    if f <= 18: bola = (BOLA_CH[0], BOLA_CH[1], 0.11)
    else:
        t = (f - 18) / 30.0; v = 16.0
        bola = (BOLA_CH[0] + v * math.cos(math.radians(14)) * t, BOLA_CH[1] - 0.6 * t, 0.11 + v * math.sin(math.radians(14)) * t - 4.9 * t * t)
    return dict(hips=hips, hips_fwd=math.radians(k(INC)), hips_roll=0.0, spine=(6 - 0.4 * k(INC), 4, 3), yaw=k(YAW),
                peR=(k(PER, 1), k(PER, 2), k(PER, 3), k(PER, 4)), peL=(k(PEL, 1), k(PEL, 2), k(PEL, 3), k(PEL, 4)),
                maoR=(k(MAOR, 1), k(MAOR, 2), k(MAOR, 3)), maoL=(k(MAOL, 1), k(MAOL, 2), k(MAOL, 3)), olhar=olhar, bola=bola)
MOV['fut_chute_forte'] = dict(N=36, laco=False, f=chute_forte, fotos=(0, 10, 13, 18, 23, 29, 35), contato=18)

# ---- passe curto (30 q): parte de dentro do pé, pé de apoio ao lado da bola, perna termina baixa
BOLA_PA = (0.26, 0.05)
def passe_curto(f, N):
    k = lambda keys, i=1: cr(keys, f, i)
    HIPS = [(0, 0.0, 0.0, 0.95), (8, 0.05, -0.03, 0.94), (15, 0.12, -0.02, 0.92), (22, 0.22, 0.0, 0.93), (29, 0.28, 0.0, 0.95)]
    PER = [(0, 0.04, 0.15, 0.0, 0), (8, -0.20, 0.17, 0.14, 10), (11, -0.28, 0.18, 0.18, 12), (15, BOLA_PA[0] - 0.08, 0.12, 0.05, 5),
           (20, 0.48, 0.10, 0.20, 5), (25, 0.42, 0.14, 0.06, 2), (29, 0.38, 0.15, 0.0, 0)]
    PEL = [(0, 0.04, -0.15, 0.0, 0), (4, 0.11, -0.17, 0.08, -5), (8, 0.18, -0.19, 0.0, 0), (15, 0.18, -0.19, 0.0, 2), (21, 0.18, -0.19, 0.0, 16), (29, 0.18, -0.19, 0.0, 8)]
    YAW = [(0, 0), (8, 10), (15, -2), (20, -14), (29, -4)]
    INC = [(0, -6), (8, -10), (15, -8), (22, -2), (29, -5)]
    MAOR = [(0, 0.22, 0.30, 0.55), (11, 0.08, 0.40, 0.58), (15, -0.05, 0.40, 0.62), (29, 0.18, 0.30, 0.55)]
    MAOL = [(0, 0.22, -0.30, 0.55), (11, 0.34, -0.32, 0.66), (15, 0.38, -0.28, 0.78), (29, 0.22, -0.32, 0.58)]
    hips = no_mundo(k(HIPS, 1), k(HIPS, 2), k(HIPS, 3) * H0, abs_alt=True)
    if f <= 15: bola = (BOLA_PA[0], BOLA_PA[1], 0.11)
    else:
        t = (f - 15) / 30.0; v = 7.0
        bola = (BOLA_PA[0] + v * t, BOLA_PA[1] - 0.3 * t, 0.11)
    olhar = (0.9, 0.05, -0.55) if f <= 15 else (0.95, 0.0, -0.2)
    # pé que passa: virado para fora (parte de dentro na bola)
    return dict(hips=hips, hips_fwd=math.radians(k(INC)), hips_roll=0.0, spine=(6, 4, 3), yaw=k(YAW),
                peR=(k(PER, 1), k(PER, 2), k(PER, 3), k(PER, 4)), peR_yaw=cr([(0, 0), (8, 40), (15, 55), (22, 25), (29, 0)], f),
                peL=(k(PEL, 1), k(PEL, 2), k(PEL, 3), k(PEL, 4)), maoR=(k(MAOR, 1), k(MAOR, 2), k(MAOR, 3)), maoL=(k(MAOL, 1), k(MAOL, 2), k(MAOL, 3)),
                olhar=olhar, bola=bola)
MOV['fut_passe_curto'] = dict(N=30, laco=False, f=passe_curto, fotos=(0, 8, 11, 15, 20, 29), contato=15)

# ---- conduzir andando (laço 48 q = 2 passos no lugar, 0,62 m/s): toque curto com a parte de dentro do pé direito a cada volta
def conduzir_andando(f, N):
    t = f / N; k = lambda keys, i=1: cr(keys, f, i)
    # pé direito: balanço q0–22 (toque no q14), apoio q22–47 (desliza para trás = andar no lugar); esquerdo em oposição
    PER = [(0, -0.25, 0.14, 0.0, 0), (6, -0.12, 0.15, 0.07, 12), (11, 0.12, 0.13, 0.08, 10), (14, 0.26, 0.11, 0.05, 6), (18, 0.30, 0.13, 0.03, 2),
           (22, 0.25, 0.14, 0.0, 0), (47, -0.25, 0.14, 0.0, 0)]
    PERY = [(0, 0), (8, 20), (14, 42), (18, 25), (22, 0), (47, 0)]
    PEL = [(0, 0.25, -0.14, 0.0, 0), (22, -0.25, -0.14, 0.0, 0), (28, -0.12, -0.15, 0.07, 12), (34, 0.10, -0.15, 0.08, 8), (40, 0.24, -0.14, 0.03, 2), (47, 0.25, -0.14, 0.0, 0)]
    sw = math.sin(2 * math.pi * t)                                      # + = peso no pé direito? (direito apoia na 2ª metade)
    hips = no_mundo(0.0, -0.02 * math.cos(2 * math.pi * t), (0.955 + 0.012 * math.cos(4 * math.pi * t)) * H0, abs_alt=True)
    yaw = 6 * math.cos(2 * math.pi * t)
    bola = (k([(0, 0.59), (14, 0.30), (20, 0.85), (28, 1.03), (47, 0.59)]), 0.10 + 0.04 * ss((f - 14) / 6) * (1 - ss((f - 36) / 10)), 0.11)
    return dict(hips=hips, hips_fwd=math.radians(-7), hips_roll=math.radians(2 * sw), spine=(5, 4, 3), yaw=yaw,
                peR=(k(PER, 1), k(PER, 2), k(PER, 3), k(PER, 4)), peR_yaw=k(PERY), peL=(k(PEL, 1), k(PEL, 2), k(PEL, 3), k(PEL, 4)),
                maoR=(0.10 - 0.16 * math.cos(2 * math.pi * t), 0.26, 0.50), maoL=(0.10 + 0.16 * math.cos(2 * math.pi * t), -0.26, 0.50),
                olhar=(0.9, 0.05, -0.5), bola=bola)
MOV['fut_conduzir_andando'] = dict(N=48, laco=True, andando=True, f=conduzir_andando, fotos=(0, 8, 14, 22, 34, 40), contato=14)

# ---- domínio rasteiro (24 q): bola vem rolando, o pé direito sobe e amortece com a sola/parte de dentro, a bola para
def dominio_rasteiro(f, N):
    k = lambda keys, i=1: cr(keys, f, i)
    PER = [(0, 0.04, 0.15, 0.0, 0), (6, 0.12, 0.14, 0.10, -6), (12, 0.30, 0.12, 0.07, -10), (16, 0.20, 0.12, 0.05, -8), (22, 0.12, 0.15, 0.0, 0), (23, 0.12, 0.15, 0.0, 0)]
    PEL = [(0, 0.04, -0.16, 0.0, 0), (23, 0.04, -0.16, 0.0, 0)]
    HIPS = [(0, 0.0, 0.0, 0.95), (12, -0.03, -0.04, 0.93), (18, -0.01, -0.03, 0.93), (23, 0.02, -0.01, 0.95)]
    hips = no_mundo(k(HIPS, 1), k(HIPS, 2), k(HIPS, 3) * H0, abs_alt=True)
    bola = (k([(0, 1.30), (12, 0.45), (16, 0.33), (23, 0.33)]), k([(0, 0.08), (12, 0.10), (23, 0.10)]), 0.11)
    return dict(hips=hips, hips_fwd=math.radians(-8), hips_roll=math.radians(k([(0, 0), (12, -4), (23, 0)])), spine=(6, 4, 3), yaw=k([(0, 0), (12, -8), (23, 0)]),
                peR=(k(PER, 1), k(PER, 2), k(PER, 3), k(PER, 4)), peR_yaw=k([(0, 0), (12, 25), (23, 0)]), peL=(k(PEL, 1), k(PEL, 2), k(PEL, 3), k(PEL, 4)),
                maoR=(k([(0, 0.22), (12, 0.05), (23, 0.20)]), 0.34, 0.60), maoL=(k([(0, 0.22), (12, 0.30), (23, 0.22)]), -0.34, 0.64),
                olhar=(0.9, 0.08, -0.6), bola=bola)
MOV['fut_dominio_rasteiro'] = dict(N=24, laco=False, f=dominio_rasteiro, fotos=(0, 6, 12, 16, 23), contato=12)

# ================================================================ aplica um quadro
def aplicar(d):
    zerar()
    m = P['Hips'].matrix.copy(); m.translation = W.inverted() @ d['hips']; P['Hips'].matrix = m; upd()
    girar_em(P['Hips'], UP, math.radians(d['yaw']))
    girar_em(P['Hips'], RIGHT, -d['hips_fwd'])                       # + = para trás
    girar_em(P['Hips'], FWD, d.get('hips_roll', 0.0))
    s1, s2, s3 = d['spine']
    girar_em(P['Spine'], RIGHT, math.radians(-s1)); girar_em(P['Spine1'], RIGHT, math.radians(-s2)); girar_em(P['Spine2'], RIGHT, math.radians(-s3))
    girar_em(P['Spine1'], UP, math.radians(-0.6 * d['yaw']))        # ombros desfazem parte do giro do quadril (torção do tronco)
    err = {}
    for l, chave in (('Right', 'peR'), ('Left', 'peL')):
        fw, lat, alt, pitch = d[chave]
        err[l] = pe(l, no_mundo(fw, lat, alt), pitch, d.get(chave + '_yaw', 0.0), no_chao=(alt <= 1e-6))
    for l, chave in (('Right', 'maoR'), ('Left', 'maoL')):
        fw, lat, alt = d[chave]
        braco(l, no_mundo(fw, lat, alt))
        # mão: continua o antebraço, palma para dentro
        pbh = P[l + 'Hand']; fa = (PH(l + 'Hand') - PH(l + 'ForeArm')).normalized()
        girar_seg(pbh, l + 'HandMiddle1', fa)
    dedos_relaxados()
    # olhar: pescoço 40 %, cabeça 60 %
    alvo = (FWD * d['olhar'][0] + RIGHT * d['olhar'][1] + UP * d['olhar'][2]).normalized()
    atual = (P['Head'].matrix.to_3x3() @ Vector((0, 0, 1))).normalized(); atual = (FWD + UP * 0.0).normalized() if atual.length < 0.5 else atual
    cab_fwd = (Quaternion(UP, math.radians(d['yaw'] * 0.4)) @ FWD)
    q = cab_fwd.rotation_difference(alvo)
    girar_em(P['Neck'], q.axis, q.angle * 0.4); girar_em(P['Head'], q.axis, q.angle * 0.6)
    return err


# ================================================================ gera + confere
mv = MOV[ACAO]; N = mv['N']; fn = mv['f']
bola = bola_obj()
quadros = []; bolas = []; med = {'torn': {}, 'err': 0.0, 'desliza': 0.0}
apoio_ref = {}
for f in range(N):
    d = fn(f, N); err = aplicar(d)
    med['err'] = max(med['err'], max(err.values()))
    for l in ('Right', 'Left'):
        a = tornozelo(l); med['torn'][(f, l)] = a
    # pé de apoio (altura 0 e mesma posição nas chaves) não desliza: compara com a 1ª vez que pisou nesse ponto
    for l, chave in (('Right', 'peR'), ('Left', 'peL')):
        fw, lat, alt, _ = d[chave]
        if alt <= 1e-6 and not mv.get('andando'):
            key = (l, round(fw, 2), round(lat, 2))
            pos = PH(l + 'ToeBase')
            if key in apoio_ref: med['desliza'] = max(med['desliza'], (pos - apoio_ref[key]).length)
            else: apoio_ref[key] = pos.copy()
    quadros.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P})
    bf, bl, ba = d['bola']; bolas.append(no_mundo(bf, bl, ba))   # unidades de adulto → escala

# tremor (inversão de aceleração em 3 quadros seguidos, > 4 mm/q²)
OS = ('Hips', 'Head', 'LeftHand', 'RightHand', 'LeftFoot', 'RightFoot', 'LeftLeg', 'RightLeg')
pos = {}
for f in range(N):
    for pb in P: pb.location, pb.rotation_quaternion = quadros[f][pb.name]
    upd(); pos[f] = {b: PH(b) for b in OS}
trem = []
for b in OS:
    acc = [((pos[min(k + 1, N - 1)][b] - pos[k][b]) - (pos[k][b] - pos[max(k - 1, 0)][b])) for k in range(N)]
    for k in range(1, N - 1):
        if min(acc[k].length, acc[k - 1].length, acc[k + 1].length) > 0.004 and acc[k].dot(acc[k - 1]) < 0 and acc[k].dot(acc[k + 1]) < 0: trem.append((b, k))

# grava a ação (laço: último quadro = primeiro)
old = bpy.data.actions.get(ACAO)
if old: bpy.data.actions.remove(old)
act = bpy.data.actions.new(ACAO); act.use_fake_user = True; arm.animation_data.action = act
seq = quadros + ([quadros[0]] if mv['laco'] else [])
for f, q in enumerate(seq):
    for pb in P:
        if pb.name.endswith('Bind'): continue
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
bola.animation_data_create()
ab = bpy.data.actions.get('bola_' + ACAO)
if ab: bpy.data.actions.remove(ab)
bola.animation_data.action = bpy.data.actions.new('bola_' + ACAO); bola.animation_data.action.use_fake_user = True
for f, p in enumerate(bolas + ([bolas[0]] if mv['laco'] else [])):
    bola.location = p; bola.rotation_quaternion = Quaternion(RIGHT, -p.x * 0 + (f / 2.0 if (not mv['laco'] and f > mv.get('contato', 999)) else 0.0))
    bola.keyframe_insert('location', frame=f); bola.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = 30; sc.frame_set(0); upd()

# coxa × corpo a cada 3 q (membro dentro da malha do resto do corpo: normal + paridade de raios)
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

# fotos das fases (lado, frente, 3/4)
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 520, 620
for fr in mv['fotos']:
    sc.frame_set(fr); upd(); c = PH('Hips'); c.z = CHAO + 0.6 * H0
    for nome, dv in (('lado', RIGHT + UP * 0.12), ('frente', FWD + UP * 0.1), ('tres', (FWD + RIGHT * 0.8 + UP * 0.3))):
        rv.view_location = c; rv.view_distance = 2.4; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(PASTA, f"{ACAO}_{nome}_{fr:02d}.png"))
sp.overlay.show_overlays = True; sc.frame_set(0)

tc = min(v for (f, l), v in med['torn'].items()); tb = max(v for (f, l), v in med['torn'].items())
fora = [(f, l[0], round(v)) for (f, l), v in med['torn'].items() if v < -20 or v > 35]
print(f"{ACAO}: {N} q | tornozelo {tc:+.0f}…{tb:+.0f}° (lei −20…+35) {'OK' if not fora else 'FORA: ' + str(fora[:8])}")
print(f"IK pé erro máx {med['err']*1000:.1f} mm | pé de apoio desliza {med['desliza']*1000:.1f} mm | tremor {len(trem)} {trem[:6]} | coxa dentro do corpo {pior_pen*100:.1f} cm {onde_pen}")

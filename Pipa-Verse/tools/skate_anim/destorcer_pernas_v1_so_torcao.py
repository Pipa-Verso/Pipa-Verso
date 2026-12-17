# 18/10/2026 — LEI: nunca membro torcido. A pele da coxa/canela do Genies está nos *TwistBind, que as ações nunca giravam: todo o
# giro do pé em volta da canela ia para o tornozelo (até 154°) e o joelho torcia (até 119°). Aqui, em cada quadro, sem mexer na
# posição nem na rotação do pé (o contato com o shape fica igual):
#  1. refaz coxa e canela: o joelho é uma dobradiça (canela sem giro em relação à coxa, dobrando no eixo do joelho); a direção do
#     joelho é escolhida (±70° em volta da linha quadril–tornozelo) para o giro do pé em volta da canela ficar o menor possível,
#     com a rotação do quadril ≤ 40°;
#  2. reparte o giro que sobra: tornozelo → LegTwist1/2/3Bind (¼ ½ ¾); quadril → UpLegTwist1/2/3Bind (desfaz ¾ ½ ¼).
# Mede antes/depois (giro em volta do eixo de cada junta) e grava as chaves de todos os ossos, inclusive os *Bind.
# Uso: ACOES_D = [...]; GRAVAR = True/False → exec
import bpy, math
from mathutils import Vector, Quaternion, Matrix
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; P = G.pose.bones; B = G.data.bones
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0)
def upd(): bpy.context.view_layer.update()
def rrel(c): return (B[c].parent.matrix_local.to_3x3().inverted() @ B[c].matrix_local.to_3x3()).normalized()
def rot(b): return P[b].matrix.to_3x3().normalized()
def por(b, R):
    m = P[b].matrix.copy(); r = R.normalized().to_4x4(); r.translation = m.translation; P[b].matrix = r; upd()
def giro(D, eixo):
    q = D.to_quaternion(); p = Vector((q.x, q.y, q.z)).dot(eixo.normalized()); t = math.degrees(2 * math.atan2(p, q.w))
    return (t + 180) % 360 - 180
def ang_em(a, b, eixo):
    eixo = eixo.normalized(); a = (a - eixo * a.dot(eixo)).normalized(); b = (b - eixo * b.dot(eixo)).normalized()
    return math.atan2(eixo.dot(a.cross(b)), a.dot(b))
Y = Vector((0, 1, 0))
LA = {l: (B[l + 'Leg'].head_local - B[l + 'UpLeg'].head_local).length for l in ('Left', 'Right')}
LB = {l: (B[l + 'Foot'].head_local - B[l + 'Leg'].head_local).length for l in ('Left', 'Right')}
# direção (no osso) até a junta filha: o osso não aponta exatamente para ela
def _ofs(a, b): return (B[a].matrix_local.to_3x3().inverted() @ (B[b].head_local - B[a].head_local)).normalized()
OU = {l: _ofs(l + 'UpLeg', l + 'Leg') for l in ('Left', 'Right')}; OL = {l: _ofs(l + 'Leg', l + 'Foot') for l in ('Left', 'Right')}


def juntas(l):
    """giro (graus) em volta do eixo: quadril (coxa × Hips), joelho (canela × coxa), tornozelo (pé × canela), já descontando os Twist."""
    up, lg, ft = rot(l + 'UpLeg'), rot(l + 'Leg'), rot(l + 'Foot'); coxa = up @ Y; can = lg @ Y
    t1 = rot(l + 'UpLegTwist1Bind'); quad = giro(t1 @ (rot('Hips') @ rrel(l + 'UpLeg') @ rrel(l + 'UpLegTwist1Bind')).inverted(), coxa)
    t3 = rot(l + 'UpLegTwist3Bind'); joe = giro(lg @ (t3 @ rrel(l + 'UpLegTwist3Bind').inverted() @ rrel(l + 'Leg')).inverted(), can)
    s3 = rot(l + 'LegTwist3Bind'); tor_ = giro(ft @ (s3 @ rrel(l + 'LegTwist3Bind').inverted() @ rrel(l + 'Foot')).inverted(), can)
    return quad, joe, tor_


# eixo do joelho (local da canela) pela geometria do repouso: dobrar o joelho leva a canela para trás
_fr = sum(((B[l + 'ToeBase'].head_local - B[l + 'Foot'].head_local) for l in ('Left', 'Right')), Vector()); _fr.z = 0; _fr.normalize()
_dn = Vector((0, 0, -1)); HJ = {l: (B[l + 'Leg'].matrix_local.to_3x3().inverted() @ _dn.cross(_dn - _fr * 0.2)).normalized() for l in ('Left', 'Right')}
print("eixo do joelho (local):", {l: tuple(round(v, 2) for v in HJ[l]) for l in HJ})
BINDS = [pb.name for pb in P if 'Twist' in pb.name and pb.name.endswith('Bind') and 'Leg' in pb.name]


def zerar_binds():
    for b in BINDS:
        P[b].rotation_mode = 'QUATERNION'; P[b].rotation_quaternion = (1, 0, 0, 0); P[b].location = (0, 0, 0)
    upd()


def refazer(l):
    H = P[l + 'UpLeg'].head.copy(); A = ALVO[l]; Rf = RF_[l]; Rft = RT_[l]
    K0 = P[l + 'Leg'].head.copy(); d = A - H; dist = min(d.length, (LA[l] + LB[l]) * 0.9995); n = d.normalized()
    ca = max(-1.0, min(1.0, (LA[l] ** 2 + dist ** 2 - LB[l] ** 2) / (2 * LA[l] * dist))); sa = math.sqrt(1 - ca * ca)
    u0 = (K0 - H) - n * (K0 - H).dot(n)
    if u0.length < 1e-6: u0 = (rot(l + 'UpLeg') @ Vector((0, 0, 1))); u0 = u0 - n * u0.dot(n)
    u0.normalize(); Rh = rot('Hips') @ rrel(l + 'UpLeg'); melhor = None
    for g in range(-70, 71, 5):
        u = Quaternion(n, math.radians(g)) @ u0; K = H + n * LA[l] * ca + u * LA[l] * sa
        coxa = (K - H).normalized(); can = (A - K).normalized()
        Ru = (Rh @ OU[l]).rotation_difference(coxa).to_matrix() @ Rh                          # coxa sem giro em relação ao quadril
        hreq = coxa.cross(can)
        if hreq.length < 1e-6: hreq = Ru @ rrel(l + 'Leg') @ HJ[l]
        tau = ang_em(Ru @ rrel(l + 'Leg') @ HJ[l], hreq, coxa); Ru = Quaternion(coxa, tau).to_matrix() @ Ru
        Rl0 = Ru @ rrel(l + 'Leg'); Rl = (Rl0 @ OL[l]).rotation_difference(can).to_matrix() @ Rl0
        t_ = giro(Rf @ (Rl @ rrel(l + 'Foot')).inverted(), can); q_ = math.degrees(tau)
        custo = abs(t_) + 4 * max(0.0, abs(q_) - 40) + 0.15 * abs(g)
        if melhor is None or custo < melhor[0]: melhor = (custo, Ru, Rl, t_, q_)
    _, Ru, Rl, t_, q_ = melhor
    for b in ('Leg', 'Foot'): P[l + b].location = (0, 0, 0)
    upd(); por(l + 'UpLeg', Ru); por(l + 'Leg', Rl); por(l + 'Foot', Rf); por(l + 'ToeBase', Rft)
    coxa = Ru @ Y; can = Rl @ Y
    for k, b in ((0.75, 'UpLegTwist1Bind'), (0.5, 'UpLegTwist2Bind'), (0.25, 'UpLegTwist3Bind')):
        por(l + b, Quaternion(coxa, -math.radians(q_) * k).to_matrix() @ Ru @ rrel(l + b))
    for k, b in ((0.25, 'LegTwist1Bind'), (0.5, 'LegTwist2Bind'), (0.75, 'LegTwist3Bind')):
        por(l + b, Quaternion(can, math.radians(t_) * k).to_matrix() @ Rl @ rrel(l + b))
    por(l + 'Foot', Rf); por(l + 'ToeBase', Rft)
    return (A - P[l + 'Foot'].head).length


GRAVAR = globals().get('GRAVAR', False)
TODOS = [pb.name for pb in P]
for acao in ACOES_D:
    a = bpy.data.actions[acao]; G.animation_data.action = a; n = int(a.frame_range[1]) + 1
    antes = {}; depois = {}; erro = 0.0; poses = []; desceu = 0.0; canela = []
    for f in range(n):
        sc.frame_set(f); upd(); zerar_binds()
        canela.append(min((P[l + 'Foot'].head - P[l + 'Leg'].head).length / LB[l] for l in ('Left', 'Right')))
        for l in ('Left', 'Right'):
            for k, v in zip(('quad', 'joel', 'torn'), juntas(l)):
                kk = l[0] + k; antes[kk] = max(antes.get(kk, 0), round(abs(v)))
        zerar_binds()
        ALVO = {l: P[l + 'Foot'].head.copy() for l in ('Left', 'Right')}; RF_ = {l: rot(l + 'Foot') for l in ('Left', 'Right')}
        RT_ = {l: rot(l + 'ToeBase') for l in ('Left', 'Right')}
        # perna que não alcança o pé com o comprimento real: o quadril desce o que falta
        dz = 0.0
        for l in ('Left', 'Right'):
            H = P[l + 'UpLeg'].head; v = ALVO[l] - H; alc = (LA[l] + LB[l]) * 0.985; hz = Vector((v.x, v.y, 0)).length
            if v.length > alc: dz = max(dz, -v.z - math.sqrt(max(0.0, alc * alc - hz * hz)))
        if dz > 0:
            mh = P['Hips'].matrix.copy(); mh.translation.z -= dz; P['Hips'].matrix = mh; upd(); desceu = max(desceu, dz)
        for l in ('Left', 'Right'): erro = max(erro, refazer(l))
        for l in ('Left', 'Right'):
            for k, v in zip(('quad', 'joel', 'torn'), juntas(l)):
                kk = l[0] + k; depois[kk] = max(depois.get(kk, 0), round(abs(v)))
        if GRAVAR: poses.append({b: (P[b].location.copy(), P[b].rotation_quaternion.copy()) for b in TODOS})
    if GRAVAR:
        for f, pose in enumerate(poses):
            for b in TODOS:
                P[b].rotation_mode = 'QUATERNION'; P[b].location, P[b].rotation_quaternion = pose[b]
                P[b].keyframe_insert('location', frame=f); P[b].keyframe_insert('rotation_quaternion', frame=f)
    print(f"DESTORCER {acao}: antes {antes} | depois {depois} | pé saiu do lugar {erro * 1000:.2f} mm | canela antes (menor) {min(canela):.2f}× | quadril desceu {desceu * 100:.1f} cm")
if GRAVAR: bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

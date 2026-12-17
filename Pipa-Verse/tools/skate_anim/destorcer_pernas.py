# 18/10/2026 (v2) — LEI: nunca membro torcido/distorcido. Dois defeitos nas pernas de todas as ações do skate:
#  (a) o osso do pé estava DESLOCADO da ponta da canela (canela encolhida até 0,36× do tamanho → perna amassada);
#  (b) a pele da coxa/canela está nos *TwistBind, que nunca giravam (todo o giro do pé ia para o tornozelo, até 154°).
# Aqui, em cada quadro, SEM mexer na posição nem na rotação do pé (o contato com o shape fica igual):
#  1. canela e coxa com o comprimento real; joelho = dobradiça; a direção do joelho e um deslocamento pequeno do quadril são
#     escolhidos para todas as juntas da perna ficarem dentro da biomecânica (tornozelo −18…33°, joelho_rot, quadril, inversão do
#     pé ≤ 27°) com o menor giro possível; o deslocamento do quadril é suavizado no tempo (sem tremor) e a direção do joelho tem
#     custo de mudança entre quadros;
#  2. reparte o giro que sobra: tornozelo → LegTwist1/2/3Bind (¼ ½ ¾); quadril → UpLegTwist1/2/3Bind (desfaz ¾ ½ ¼).
# Uso: ACOES_D = [...]; GRAVAR = True/False → exec
import bpy, math
from mathutils import Vector, Quaternion, Matrix
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
import sys as _s
_t = _s.modules.get("_skate_player")
if _t:
    _t.acao = "parado"
    if getattr(_t, "tick", None):
        try: bpy.app.timers.unregister(_t.tick)
        except Exception: pass
G = bpy.data.objects["Genies"]; B = G.data.bones
G.location = Vector((4.0, 48.09960174560547, 0.0)); G.rotation_euler = (0, 0, 0); upd()
W = G.matrix_world.copy(); Wi = W.inverted(); W3 = W.to_3x3().normalized(); W3i = W3.inverted()
LADOS = ('Left', 'Right')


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
def asg(x): return math.degrees(math.asin(max(-1.0, min(1.0, x))))


Y = Vector((0, 1, 0))
LA = {l: (B[l + 'Leg'].head_local - B[l + 'UpLeg'].head_local).length for l in LADOS}
LB = {l: (B[l + 'Foot'].head_local - B[l + 'Leg'].head_local).length for l in LADOS}
def _ofs(a, b): return (B[a].matrix_local.to_3x3().inverted() @ (B[b].head_local - B[a].head_local)).normalized()
OU = {l: _ofs(l + 'UpLeg', l + 'Leg') for l in LADOS}; OL = {l: _ofs(l + 'Leg', l + 'Foot') for l in LADOS}
_fr = sum(((B[l + 'ToeBase'].head_local - B[l + 'Foot'].head_local) for l in LADOS), Vector()); _fr.z = 0; _fr.normalize()
_dn = Vector((0, 0, -1)); HJ = {l: (B[l + 'Leg'].matrix_local.to_3x3().inverted() @ _dn.cross(_dn - _fr * 0.2)).normalized() for l in LADOS}
# perna do pé no repouso (para a inversão do pé, como em colar_pes.inversao)
REP = {l: (B[l + 'Foot'].matrix_local.to_3x3().normalized().inverted() @ (B[l + 'Leg'].head_local - B[l + 'Foot'].head_local).normalized()) for l in LADOS}
BINDS = [pb.name for pb in P if 'Twist' in pb.name and pb.name.endswith('Bind') and 'Leg' in pb.name]
RB = bio.rest


def zerar_binds():
    for b in BINDS:
        P[b].rotation_mode = 'QUATERNION'; P[b].rotation_quaternion = (1, 0, 0, 0); P[b].location = (0, 0, 0)
    upd()


def avaliar(l, H, A, T, Rf, Rh, K0, quad, g):
    """Perna com o quadril em H (armadura), pé fixo (A, T, Rf). Devolve (custo, Ru, Rl, giro_torn, giro_quadril) ou None."""
    d = A - H; dist = d.length
    if dist > (LA[l] + LB[l]) * 0.999: return None
    n = d.normalized(); ca = max(-1.0, min(1.0, (LA[l] ** 2 + dist ** 2 - LB[l] ** 2) / (2 * LA[l] * dist))); sa = math.sqrt(1 - ca * ca)
    u0 = (K0 - H) - n * (K0 - H).dot(n)
    if u0.length < 1e-6: u0 = quad[0] - n * quad[0].dot(n)
    u0.normalize(); u = Quaternion(n, math.radians(g)) @ u0; K = H + n * LA[l] * ca + u * LA[l] * sa
    coxa = (K - H).normalized(); can = (A - K).normalized()
    Ru = (Rh @ OU[l]).rotation_difference(coxa).to_matrix() @ Rh
    hreq = coxa.cross(can)
    if hreq.length < 1e-6: hreq = Ru @ rrel(l + 'Leg') @ HJ[l]
    tau = ang_em(Ru @ rrel(l + 'Leg') @ HJ[l], hreq, coxa); Ru = Quaternion(coxa, tau).to_matrix() @ Ru
    Rl0 = Ru @ rrel(l + 'Leg'); Rl = (Rl0 @ OL[l]).rotation_difference(can).to_matrix() @ Rl0
    t_ = giro(Rf @ (Rl @ rrel(l + 'Foot')).inverted(), can); q_ = math.degrees(tau)
    # biomecânica da perna (mesma geometria do Biomecanica, no mundo)
    fp, rp, upp = quad; out = rp if l == 'Right' else -rp; sg = 1 if l == 'Right' else -1
    t = (W3 @ coxa).normalized(); s = (W3 @ can).normalized(); f = (W3 @ (T - A)).normalized()
    hf = math.atan2(t.dot(fp), -t.dot(upp)); qf = math.degrees(hf); qa = asg(t.dot(out)); ang = math.degrees(t.angle(s))
    nl = t.cross(s) if ang > 15 else t.cross(f)
    if nl.length < 1e-6: nl = out.copy()
    nl.normalize()
    if nl.dot(out) < 0: nl = -nl
    qr = Biomecanica._signed(out, nl, t) * sg
    jr = asg(f.dot(nl)) * sg - RB[l + '_joelho_rot']
    tor = -(math.degrees(s.angle(f)) - RB[l + '_tornozelo'])
    jf = max(0.0, ang - RB[l + '_joelho_flex'])
    s0 = (W3 @ Rf @ REP[l]).normalized(); lat = f.cross(s0)
    inv = asg((-s).dot(lat.normalized())) if lat.length > 1e-6 else 0.0
    # o joelho fica para onde o clipe do jogo apontava (g pesa); o giro do pé que sobra vai para a canela (≤ 40°, ¼ ½ ¾ nos Twist)
    c = 0.1 * abs(t_) + 3 * max(0.0, abs(t_) - 40) + 4 * max(0.0, abs(q_) - 40) + 0.8 * abs(g)
    c += 80 * (max(0.0, -18 - tor) + max(0.0, tor - 33)) + 40 * max(0.0, abs(jr) - 40) + 40 * max(0.0, abs(qr) - 55)
    c += 40 * (max(0.0, -18 - qf) + max(0.0, qf - 120) + max(0.0, -22 - qa) + max(0.0, qa - 55) + max(0.0, jf - 135))
    c += 40 * max(0.0, abs(inv) - 27)
    # o joelho não cruza para o lado da outra perna (linha do meio da pelve): joelho do lado dele, ≥ 4 cm para fora do meio
    xk = (W3 @ (K - MEIO_Q)).dot(out); c += 400 * max(0.0, 0.04 - xk)
    return (c, Ru, Rl, t_, q_)


RFR = {l: B[l + 'Foot'].matrix_local.to_3x3().normalized() for l in LADOS}; ZA = (W3i @ Vector((0, 0, 1))).normalized()


SK = bpy.data.objects['Skate']; M0 = Matrix(SK['SK_M0'])


def sola(l, Rf):
    """eixo do giro do pé = normal do SHAPE: girar em volta dela mantém a distância de cada ponto do pé ao shape."""
    return (W3i @ ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1)))).normalized()


MEIO_Q = Vector()


def melhor_perna(l, H, ctx, gs, gprev=None, ys=(0.0,), yprev=None):
    """Melhor joelho (g) e giro do pé em volta da normal da sola (yaw, pivô no tornozelo: a sola fica no mesmo plano)."""
    A, T, Rf, Rh, K0, quad = ctx[l]; best = None; ns = sola(l, Rf)
    for y in ys:
        Q = Quaternion(ns, math.radians(y)).to_matrix(); Rf2 = Q @ Rf; T2 = A + Q @ (T - A)
        for g in gs:
            r = avaliar(l, H, A, T2, Rf2, Rh, K0, quad, g)
            if r is None: continue
            c = r[0] + 0.6 * abs(y) + (0.4 * abs(g - gprev) if gprev is not None else 0.0)
            if best is None or c < best[0]: best = (c, g) + r[1:] + (y, Q)
    return best


def contexto():
    quad = bio._frame('Hips'); Rh0 = rot('Hips'); ctx = {}
    for l in LADOS:
        ctx[l] = (P[l + 'Foot'].head.copy(), P[l + 'ToeBase'].head.copy(), rot(l + 'Foot'), Rh0 @ rrel(l + 'UpLeg'), P[l + 'Leg'].head.copy(), quad)
    return ctx


OFS = [Vector((x, y, z)) for x in (-0.09, -0.06, -0.03, 0.0, 0.03, 0.06, 0.09) for y in (-0.09, -0.06, -0.03, 0.0, 0.03, 0.06, 0.09) for z in (-0.04, -0.02, 0.0, 0.02, 0.04, 0.06, 0.08, 0.10, 0.12, 0.14, 0.16, 0.18, 0.20)]
G1 = list(range(-70, 71, 10)); YS = (-24.0, -16.0, -8.0, 8.0, 16.0, 24.0); G2 = list(range(-70, 71, 2))


def aplicar(l, Ru, Rl, t_, q_, Rf, Rft):
    for b in ('Leg', 'Foot'): P[l + b].location = (0, 0, 0)
    upd(); por(l + 'UpLeg', Ru); por(l + 'Leg', Rl); por(l + 'Foot', Rf); por(l + 'ToeBase', Rft)
    coxa = Ru @ Y; can = Rl @ Y
    for k, b in ((0.75, 'UpLegTwist1Bind'), (0.5, 'UpLegTwist2Bind'), (0.25, 'UpLegTwist3Bind')):
        por(l + b, Quaternion(coxa, -math.radians(q_) * k).to_matrix() @ Ru @ rrel(l + b))
    for k, b in ((0.25, 'LegTwist1Bind'), (0.5, 'LegTwist2Bind'), (0.75, 'LegTwist3Bind')):
        por(l + b, Quaternion(can, math.radians(t_) * k).to_matrix() @ Rl @ rrel(l + b))
    por(l + 'Foot', Rf); por(l + 'ToeBase', Rft)


GRAVAR = globals().get('GRAVAR', False)
TODOS = [pb.name for pb in P]
for acao in ACOES_D:
    a = bpy.data.actions[acao]; G.animation_data.action = a; n = int(a.frame_range[1]) + 1
    TRAVA = globals().get('SEM_GIRO_PE', {}).get(acao, [])                    # pé que não pode girar na sola (casper: segura o nose por baixo)
    SK.animation_data.action = bpy.data.actions.get(acao + '_skate')
    # passo 1: melhor deslocamento do quadril por quadro
    oq = []; oy = {l: [] for l in LADOS}
    for f in range(n):
        sc.frame_set(f); upd(); zerar_binds(); ctx = contexto(); best = None; op = oq[-1] if oq else None
        for o in OFS:
            MEIO_Q = (P['LeftUpLeg'].head + P['RightUpLeg'].head) / 2 + o
            c = 400 * o.length + (600 * (o - op).length if op is not None else 0.0); ok = True; yy = {}
            for l in LADOS:
                r = melhor_perna(l, P[l + 'UpLeg'].head + o, ctx, G1)
                if r is not None and r[0] - 0.8 * abs(r[1]) > 15 and l not in TRAVA: r = min([r] + [x for x in [melhor_perna(l, P[l + 'UpLeg'].head + o, ctx, G1, ys=YS)] if x], key=lambda x: x[0])
                if r is None: ok = False; break
                c += r[0]; yy[l] = r[-2]
                if f and oy[l]: c += 0.5 * abs(yy[l] - oy[l][-1])
            if ok and (best is None or c < best[0]): best = (c, o, yy)
        oq.append(best[1] if best else Vector((0, 0, 0)))
        for l in LADOS: oy[l].append(best[2][l] if best else 0.0)
    # suavização (média móvel de 9 quadros, 2 vezes)
    oq = [sum((oq[max(0, min(n - 1, f + k))] for k in range(-2, 3)), Vector()) / 5 for f in range(n)]
    for l in LADOS: oy[l] = [sum(oy[l][max(0, min(n - 1, f + k))] for k in range(-2, 3)) / 5 for f in range(n)]
    # refino local (±1,5 cm, ±6°) onde a suavização deixou alguma junta fora; depois suaviza de novo
    for f in range(n):
        sc.frame_set(f); upd(); zerar_binds(); ctx = contexto()
        def total(o, yy):
            global MEIO_Q
            MEIO_Q = (P['LeftUpLeg'].head + P['RightUpLeg'].head) / 2 + o; c = 0.0
            for l in LADOS:
                r = melhor_perna(l, P[l + 'UpLeg'].head + o, ctx, G1, ys=(yy[l],))
                if r is None: return 1e9
                c += r[0] - 0.6 * abs(yy[l])
            return c
        y0 = {l: oy[l][f] for l in LADOS}; c0 = total(oq[f], y0)
        if c0 <= 60 + 1.6 * 70: continue
        melhor = (c0, oq[f], y0)
        for dx in (-0.015, 0, 0.015):
            for dy in (-0.015, 0, 0.015):
                for dz in (-0.015, 0, 0.015, 0.03):
                    for dyl in ((0,) if 'Left' in TRAVA else (-6, 0, 6)):
                        for dyr in ((0,) if 'Right' in TRAVA else (-6, 0, 6)):
                            o = oq[f] + Vector((dx, dy, dz)); yy = {'Left': y0['Left'] + dyl, 'Right': y0['Right'] + dyr}
                            c = total(o, yy) + 100 * Vector((dx, dy, dz)).length
                            if c < melhor[0]: melhor = (c, o, yy)
        oq[f] = melhor[1]
        for l in LADOS: oy[l][f] = melhor[2][l]
    oq = [sum((oq[max(0, min(n - 1, f + k))] for k in range(-1, 2)), Vector()) / 3 for f in range(n)]
    for l in LADOS: oy[l] = [sum(oy[l][max(0, min(n - 1, f + k))] for k in range(-1, 2)) / 3 for f in range(n)]
    for l in TRAVA: oy[l] = [0.0] * n
    # passo 2: aplica
    poses = []; ruins = []; ymax = {l: 0.0 for l in LADOS}; gp = {l: None for l in LADOS}; erro = 0.0; custo_max = 0.0; giros = {}
    for f in range(n):
        sc.frame_set(f); upd(); zerar_binds()
        alvo = {l: P[l + 'Foot'].head.copy() for l in LADOS}; RT = {l: rot(l + 'ToeBase') for l in LADOS}; ctx0 = contexto()
        mh = P['Hips'].matrix.copy(); mh.translation += oq[f]; P['Hips'].matrix = mh; upd()
        ctx = contexto()
        ctx = {l: ctx0[l][:4] + (ctx[l][4],) + ctx0[l][5:] for l in LADOS}   # pé (A, T, Rf) de ANTES de mover o quadril
        MEIO_Q = (P['LeftUpLeg'].head + P['RightUpLeg'].head) / 2
        for l in LADOS:
            r = melhor_perna(l, P[l + 'UpLeg'].head.copy(), ctx, G2, gp[l], ys=(oy[l][f],))
            if r is None:                                                       # não alcança: usa o quadro como está
                continue
            c, g, Ru, Rl, t_, q_, y, Q = r; gp[l] = g; custo_max = max(custo_max, c - 0.1 * abs(t_) - 0.6 * abs(y) - 0.8 * abs(g))
            if c - 0.1 * abs(t_) - 0.6 * abs(y) - 0.8 * abs(g) > 60: ruins.append((f, l[0], round(c)))
            aplicar(l, Ru, Rl, t_, q_, Q @ ctx[l][2], Q @ RT[l]); ymax[l] = max(ymax[l], abs(y))
            erro = max(erro, (alvo[l] - P[l + 'Foot'].head).length)
            giros[l[0] + 'torn'] = max(giros.get(l[0] + 'torn', 0), round(abs(t_))); giros[l[0] + 'quad'] = max(giros.get(l[0] + 'quad', 0), round(abs(q_)))
        if GRAVAR: poses.append({b: (P[b].location.copy(), P[b].rotation_quaternion.copy()) for b in TODOS})
    if GRAVAR:
        for f, pose in enumerate(poses):
            for b in TODOS:
                P[b].rotation_mode = 'QUATERNION'; P[b].location, P[b].rotation_quaternion = pose[b]
                P[b].keyframe_insert('location', frame=f); P[b].keyframe_insert('rotation_quaternion', frame=f)
    om = max(o.length for o in oq)
    print(f"DESTORCER {acao}: giro (graus) {giros} | pé saiu do lugar {erro * 1000:.2f} mm | quadril deslocado até {om * 100:.1f} cm | pé girado na sola até {max(ymax.values()):.0f}° | pior penalidade {custo_max:.1f} | quadros ruins {len(ruins)} {ruins[:6]}")
if GRAVAR: bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)

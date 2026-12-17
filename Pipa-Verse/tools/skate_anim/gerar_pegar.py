# 15/10/2026 — Pegar, carregar e largar o skate (o Skater XL não tem essas animações: feitas à mão, por física e medidas).
# PEGAR (sk_pegar, 46 q): parado atrás do tail → pé direito sobe no tail → aperta (o shape gira nas rodas de trás até o tail
#   tocar o chão, 26,5°) → pop (gira na ponta do tail até ~80°, nose em pé) → a mão direita pega o truck da frente → leva o
#   shape para o lado do corpo (em pé, nose para cima, lixa virada para a perna, tail ~8 cm do chão).
# CARREGAR (sk_carregar, 1 q): a pose do braço/tronco segurando; no jogo as pernas seguem o andar.
# LARGAR (sk_largar, 34 q): do carregar, abaixa e põe o shape no chão à frente-direita (4 rodas no chão) e solta.
# Geometria do shape (espaço do modelo em SK_M0, medida em medir_shape.py): x centro −0,0792; tail y 0,3827 (fundo da ponta
# z 0,0731); nose y −0,429; topo plano 0,0586; rodas: dianteira y −0,2297, traseira y 0,2137, chão z −0,011.
# Conferências em TODOS os quadros: Biomecanica, colisão de membros (colisao.py), corpo × shape (interseção da malha),
# pé × shape, shape × chão (rodas/shape nunca abaixo de z = 0), mão no truck (pulso a ≤ 3 cm do alvo).
import bpy, math
from mathutils import Matrix, Vector, Quaternion
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/skate_base.py", encoding="utf-8").read())
from mathutils.bvhtree import BVHTree
exec(open('D:/Pipa Verse/Pipa-Verse/tools/animacao/colisao.py', encoding='utf-8').read())
SK = bpy.data.objects['Skate']; DECK = bpy.data.objects['Skating_Board']; M0 = Matrix(SK['SK_M0']); Minv = W.inverted()
for _n in ('Bola', 'Celular', 'Lata', '_Nome_Anim'):
    if bpy.data.objects.get(_n): bpy.data.objects[_n].hide_set(True)
XC = -0.0792
P_RW = Vector((XC, 0.2137, -0.011))          # contato das rodas de trás
P_TT = Vector((XC, 0.3827, 0.0731))          # fundo da ponta do tail
P_GRIP = Vector((XC + 0.0877, -0.15, 0.048))      # BORDA DA FRENTE, 8 cm antes do truck (longe das rodas), face das rodas: palma ali, dedos fecham na borda
P_PE = Vector((XC, 0.3327, 0.0760))          # topo do tail a 5 cm da ponta (bola do pé)
TH_A = math.atan2(P_TT.z - P_RW.z, P_TT.y - P_RW.y)   # 26,5°: o tail encosta no chão
CH = 0.0                                     # chão real
G0 = Vector((ORIG.x, ORIG.y, CH))
LT = 0.27; FB = 0.06                         # ponta do tail 27 cm à direita do centro (5 cm além do pé direito), linha do shape 6 cm à frente
W_RW = G0 + RIGHT * (LT + 0.169) + FWD * FB; W_RW.z = CH   # rodas de trás (o shape fica atravessado, nose para a direita)
OSSO_SOLA = 0.0135


def rot_board(nose_w, top_w):
    """Rotação ref→mundo com o nose (−Y do modelo) em nose_w e o topo (+Z) em top_w."""
    n = nose_w.normalized(); t = (top_w - n * top_w.dot(n)).normalized(); x = (-n).cross(t)
    return Matrix((x, -n, t)).transposed()


R_FLAT = rot_board(RIGHT, UP)                 # nose para a direita
AX = -FWD                                      # eixo em que o nose sobe (AX × nose = cima)


def board_theta(th):
    """Shape apertado no tail: gira th (rad, nose para cima) nas rodas de trás até o tail tocar o chão, depois na ponta do tail."""
    Rq = Quaternion(AX, th).to_matrix() @ R_FLAT
    if th <= TH_A: t = W_RW - Rq @ P_RW
    else:
        Ra = Quaternion(AX, TH_A).to_matrix() @ R_FLAT; w_tt = W_RW - Ra @ P_RW + Ra @ P_TT
        t = w_tt - Rq @ P_TT
    return Rq, t


def msk(R, t): return Matrix.Translation(t) @ R.to_4x4() @ M0


# pose de carregar: truck na mão ao lado do corpo, shape em pé (nose para cima, 12° para a frente), lixa virada para a perna
R_CARRY = rot_board(UP * math.cos(rad(5)) + RIGHT * math.sin(rad(5)), -RIGHT)      # em pé ao lado da perna: lixa para a perna, rodas para fora
GRIP_CARRY = G0 + RIGHT * 0.215 + FWD * 0.06 + UP * 0.66   # braço caído ao lado do corpo, mão neutra na borda da frente (tail ~13 cm do chão)
T_CARRY = GRIP_CARRY - R_CARRY @ P_GRIP
# largar: shape deitado no chão à frente-direita
T_CHAO_FIM = (G0 + RIGHT * LT + FWD * 0.62) - R_FLAT @ Vector((XC, -0.023, -0.011)); T_CHAO_FIM.z = CH - (R_FLAT @ Vector((XC, -0.023, -0.011))).z


def pulso_para(grip, R):
    """Alvo do pulso para a palma ficar no truck: a mão vem pelo lado de baixo do shape (lado das rodas), 6 cm antes do truck."""
    lixa = R @ Vector((0, 0, 1))                              # lado da lixa (do corpo): o braço nunca atravessa o shape
    return grip + lixa * 0.055 + UP * 0.045


def dedos(fecha):
    for d in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
        for k in (1, 2, 3):
            pb = P[f'RightHand{d}{k}']; eixo = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); larg = PH('RightHandIndex1') - PH('RightHandPinky1')
            palma = (-eixo.cross(larg)).normalized(); dd = (PT(pb.name) - PH(pb.name)).normalized(); ax = dd.cross(palma)
            if ax.length > 1e-4: girar_em(pb, ax, rad(fecha * (0.6 if d == 'Thumb' else 1.0)))


BRACO_E = [(6, 14, 18)]; OLHAR = [None, 0.0]                  # braço esquerdo (flex, abd, cot) e (ponto, peso) do olhar no quadro


def corpo_base(hips_desl, flex, rot_t, pes, pe_dir_alvo=None, pe_dir_rot=None):
    zerar()
    m = P['Hips'].matrix.copy(); m.translation += Minv.to_3x3() @ hips_desl; P['Hips'].matrix = m; upd()
    tronco(flex, 0.0, rot_t)
    def apoio(l, ponto):                                      # pé no chão: o calcanhar sobe o necessário para o tornozelo ficar ≤ 18°
        for c_ in range(0, 40, 3):
            pe_apoio(l, ponto, calcanhar=c_)
            if torn_real(l) >= -18.0: break
        if c_ > 0:                                            # calcanhar subiu: os dedos dobram na base e ficam no chão
            lat_p = (PH(l + 'ToeBase') - PH(l + 'Foot')).cross(UP).normalized()
            for sgn in (1, -1):
                antes_z = PT(l + 'ToeBase').z; girar_em(P[l + 'ToeBase'], lat_p, rad(c_ * sgn))
                if PT(l + 'ToeBase').z >= antes_z: break
                girar_em(P[l + 'ToeBase'], lat_p, rad(-c_ * sgn))
        for _ in range(6):                                    # nada abaixo do chão real (malha)
            pc_ = pe_no_shape(DECK, UP, CH)[l][1]
            if pc_ <= 0.0008: break
            rot_pe = (W @ P[l + 'Foot'].matrix).to_3x3().normalized()
            ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', PH(l + 'Foot') + UP * (pc_ + 0.001), PH(l + 'UpLeg') + FWD * 0.6 + UP * 0.2)
            mm = P[l + 'Foot'].matrix.copy(); r_ = (Minv.to_3x3() @ rot_pe).to_4x4(); r_.translation = mm.translation; P[l + 'Foot'].matrix = r_; upd()
    apoio('Left', pes['Left'])
    if pe_dir_alvo is None: apoio('Right', pes['Right'])
    else:
        ik2('RightUpLeg', 'RightLeg', 'RightFoot', pe_dir_alvo, PH('RightUpLeg') + FWD * 0.6 + RIGHT * 0.08 + UP * 0.2)
        mm = P['RightFoot'].matrix.copy(); r = (Minv.to_3x3() @ pe_dir_rot @ RF['Right']).to_4x4(); r.translation = mm.translation; P['RightFoot'].matrix = r; upd()
        for _ in range(12):                                   # pé no tail: a ponta desce mais até o tornozelo ficar ≤ 18°
            if torn_real('Right') >= -18.0: break
            eixo = (PH('RightLeg') - PH('RightFoot')).cross(PH('RightToeBase') - PH('RightFoot')).normalized()
            fp = (W @ P['RightFoot'].matrix).to_3x3().normalized(); antes_t = torn_real('Right')
            for sgn in (1, -1):
                mm = P['RightFoot'].matrix.copy(); r = (Minv.to_3x3() @ Quaternion(eixo, rad(2 * sgn)).to_matrix() @ fp).to_4x4(); r.translation = mm.translation; P['RightFoot'].matrix = r; upd()
                if torn_real('Right') > antes_t: break
                r = (Minv.to_3x3() @ fp).to_4x4(); r.translation = mm.translation; P['RightFoot'].matrix = r; upd()
    braco_fk('Left', *BRACO_E[0]); braco_fk('Right', 6, 19, 18)
    if OLHAR[0] is not None and OLHAR[1] > 0.01:              # a cabeça acompanha o shape
        d_ = (OLHAR[0] - PH('Head')).normalized(); olhar((FWD * (1 - OLHAR[1]) + d_ * OLHAR[1]).normalized())


PE_E = ORIG + RIGHT * -0.085 + FWD * -0.03
PE_D0 = ORIG + RIGHT * 0.17 + FWD * 0.0
PE_D1 = ORIG + RIGHT * 0.12 + FWD * 0.0


def quadro_pegar(f):
    SEGURANDO[0] = True
    """Devolve (Msk, w_mao, grip, R) do quadro f do PEGAR e posa o corpo."""
    th = cr([(0, 0), (12, 0), (16, TH_A), (18, rad(66)), (20, rad(80))], f)                 # pop: em pé no q20
    hd = Vector((0, 0, 0)) + RIGHT * cr([(0, 0), (6, -0.025), (12, 0.0), (16, 0.01), (24, 0.0), (46, 0.0)], f) \
        - UP * cr([(0, 0), (12, 0.0), (16, 0.04), (26, 0.10), (34, 0.06), (43, 0.01), (46, 0.0)], f) + FWD * cr([(0, 0), (8, 0.03), (14, 0.06), (18, 0.07), (26, 0.08), (34, 0.04), (43, 0.0)], f)
    flex = cr([(0, 0), (14, 6), (26, 24), (35, 12), (43, 5), (46, 4)], f)
    if f < 26:
        R, t = board_theta(th)
    else:                                                       # na mão: do shape apanhado (80°) até a pose de carregar
        R80, t80 = board_theta(rad(80)); u = ss((f - 26) / 16.0)
        g80 = R80 @ P_GRIP + t80; grip = g80.lerp(GRIP_CARRY, u) + UP * 0.04 * math.sin(math.pi * u)
        grip = grip - UP * 0.02 * math.sin(math.pi * max(0.0, min(1.0, (f - 30) / 6.0)))   # peso do shape (já fora do chão): cede e volta
        R = (R80.to_quaternion().slerp(R_CARRY.to_quaternion(), u)).to_matrix(); t = grip - R @ P_GRIP
    grip = R @ P_GRIP + t
    # pé direito: chão → tail (q6–12) → no tail até q18 → volta ao chão (q18–28)
    pe_alvo = pe_rot = None
    if 4 <= f <= 16:
        Rq = (Quaternion(AX, th) @ Quaternion(RIGHT, -rad(25))).to_matrix(); bola = R @ P_PE + t
        no_tail = bola - Rq @ PE0['Right'] + (Rq @ UP) * OSSO_SOLA
        sobe = G0 + (PE_D0 - G0) + UP * (ANK0['Right'] + 0.10 * ESC)
        if f < 12:
            u = ss((f - 4) / 8.0); a = (PE_D0 + UP * ANK0['Right']); pe_alvo = a.lerp(no_tail, u) + UP * 0.07 * math.sin(math.pi * u); pe_rot = Quaternion().slerp(Quaternion(AX, th) @ Quaternion(RIGHT, -rad(25)), u).to_matrix()
        else: pe_alvo = no_tail; pe_rot = Rq
    elif 16 < f < 27:
        u = ss((f - 16) / 10.0); q16 = Quaternion(AX, TH_A) @ Quaternion(RIGHT, -rad(25)); Rq = q16.to_matrix(); R16, t16 = board_theta(TH_A)
        a = R16 @ P_PE + t16 - Rq @ PE0['Right'] + (Rq @ UP) * OSSO_SOLA; b = PE_D1 + UP * ANK0['Right']
        pe_alvo = a.lerp(b, u) + (UP * 0.08 - RIGHT * 0.08) * math.sin(math.pi * u); pe_rot = q16.slerp(Quaternion(), u).to_matrix()
    pes = {'Left': PE_E, 'Right': PE_D0 if f < 4 else PE_D1}
    BRACO_E[0] = (cr([(0, 6), (12, 8), (18, 16), (26, 12), (38, 6)], f), cr([(0, 14), (12, 18), (18, 28), (26, 20), (38, 14)], f), cr([(0, 18), (18, 30), (38, 18)], f))
    OLHAR[0] = (R @ P_PE + t) if f < 18 else (R @ P_GRIP + t); OLHAR[1] = cr([(0, 0), (4, 0.5), (16, 0.7), (26, 0.6), (40, 0.0)], f)
    corpo_base(hd, flex, cr([(0, 0), (22, -8), (40, 0)], f), pes, pe_alvo, pe_rot)
    if f >= 26:
        S = PH('RightArm'); g_ = R @ P_GRIP + t; n_ = R @ Vector((0, 0, 1)); b_ = R @ Vector((1, 0, 0))
        pul = g_ - n_ * 0.015 - b_ * 0.035 - b_ * 0.55 * D_WM; d_ = (pul - S).length
        if d_ > ALCANCE: t = t + (S - pul).normalized() * (d_ - ALCANCE)
        grip = R @ P_GRIP + t
    SK.matrix_world = msk(R, t); upd()
    def _afasta():
        for _ in range(15):
            xs = corpo_x_obj(DECK); nrm = (R @ Vector((0, 0, 1))).normalized(); pp = pe_no_shape(DECK, nrm, CH)
            if 'perna_Right' not in xs and max(pp['Right']) <= 0.001: break
            rot_pe = (W @ P['RightFoot'].matrix).to_3x3().normalized(); d_ = UP if pp['Right'][1] > pp['Right'][0] and 'perna_Right' not in xs else ((nrm * 0.6 - RIGHT * 0.4).normalized() if f <= 16 else (UP * 0.5 - RIGHT).normalized())
            ik2('RightUpLeg', 'RightLeg', 'RightFoot', PH('RightFoot') + d_ * 0.01, PH('RightUpLeg') + FWD * 0.6 + RIGHT * 0.08 + UP * 0.2)
            mm = P['RightFoot'].matrix.copy(); r_ = (Minv.to_3x3() @ rot_pe).to_4x4(); r_.translation = mm.translation; P['RightFoot'].matrix = r_; upd()
    for _rep in (range(4) if 4 <= f < 27 else ()):
        _afasta()
        if torn_real('Right') >= -18.0: break
        for _ in range(12):                                   # pé no ar: ponta desce até o tornozelo ficar ≤ 18°
            if torn_real('Right') >= -18.0: break
            eixo = (PH('RightLeg') - PH('RightFoot')).cross(PH('RightToeBase') - PH('RightFoot')).normalized()
            fp = (W @ P['RightFoot'].matrix).to_3x3().normalized(); antes_t = torn_real('Right')
            for sgn in (1, -1):
                mm = P['RightFoot'].matrix.copy(); r = (Minv.to_3x3() @ Quaternion(eixo, rad(2 * sgn)).to_matrix() @ fp).to_4x4(); r.translation = mm.translation; P['RightFoot'].matrix = r; upd()
                if torn_real('Right') > antes_t: break
                r = (Minv.to_3x3() @ fp).to_4x4(); r.translation = mm.translation; P['RightFoot'].matrix = r; upd()
    if 4 <= f < 27: _afasta()
    w = cr([(0, 0), (18, 0), (26, 1), (46, 1)], f)                # a mão chega quando o shape já parou em pé (q20)
    if f < 26:                                                  # a mão vai para onde o nose VAI parar (q24); o nose sobe até ela
        R24, t24 = board_theta(rad(80)); return msk(R, t), w, R24 @ P_GRIP + t24, R24
    return msk(R, t), w, grip, R


def quadro_largar(f):
    """Abaixa até o tail tocar o chão (q0–10), inclina o shape para fora girando na ponta do tail (q10–18, até 45°), solta
    (q18) e o shape termina de cair sozinho e pousa nas 4 rodas (q18–27). A mão nunca fica embaixo do shape."""
    t_alt = (R_CARRY @ P_TT + T_CARRY).z - CH
    T_BAIXO = T_CARRY - UP * t_alt + RIGHT * 0.07                  # abaixa e afasta 7 cm da perna (cai longe do pé)
    piv = R_CARRY @ P_TT + T_BAIXO
    def pose_inclinada(a):
        Rq = Quaternion(FWD, a).to_matrix() @ R_CARRY; return Rq, piv - Rq @ P_TT        # nose tomba para fora
    R90, t90 = pose_inclinada(rad(90))
    dz_fim = CH - min((R90 @ Vector((x, y, -0.011)) + t90).z for x in (XC - 0.07, XC + 0.07) for y in (-0.2297, 0.2137))
    if f <= 10:
        u = ss(f / 10.0); R = R_CARRY; t = T_CARRY.lerp(T_BAIXO, u)
    elif f <= 18:
        R, t = pose_inclinada(rad(12) * ss((f - 10) / 8.0))
    else:
        v = min(1.0, (f - 18) / 12.0); R, t = pose_inclinada(rad(12) + rad(78) * (0.45 * v + 0.55 * v * v)); t = t + UP * dz_fim * v * v
    grip = R @ P_GRIP + t
    SEGURANDO[0] = f <= 18
    if f > 18:                                                # soltou: a mão sobe e volta para o lado do corpo
        R18, t18 = pose_inclinada(rad(12)); g18 = R18 @ P_GRIP + t18; grip = g18 + (UP * 0.06 - RIGHT * 0.05) * ss(max(0.0, f - 20) / 7.0); R = R18   # mão espera 2 quadros: o shape já se afasta
    hd = -UP * cr([(0, 0), (10, 0.07), (18, 0.08), (26, 0.03), (34, 0.0)], f) + FWD * cr([(0, 0), (18, 0.03), (34, 0)], f)
    flex = cr([(0, 6), (10, 12), (18, 16), (26, 8), (34, 4)], f)
    BRACO_E[0] = (cr([(0, 6), (10, 10), (18, 14), (28, 6)], f), cr([(0, 14), (10, 20), (18, 24), (28, 14)], f), cr([(0, 18), (18, 26), (28, 18)], f))
    OLHAR[0] = R @ P_GRIP + t; OLHAR[1] = cr([(0, 0), (6, 0.6), (20, 0.7), (30, 0.0)], f)
    corpo_base(hd, flex, 0.0, {'Left': PE_E, 'Right': PE_D1})
    w = cr([(0, 1), (20, 1), (28, 0), (34, 0)], f)
    if f > 18:
        R_, t_ = pose_inclinada(rad(12) + rad(78) * (0.45 * min(1.0, (f - 18) / 12.0) + 0.55 * min(1.0, (f - 18) / 12.0) ** 2)); t_ = t_ + UP * dz_fim * min(1.0, (f - 18) / 12.0) ** 2
        return msk(R_, t_), w, grip, R
    return msk(R, t), w, grip, R


IDX_MAO = [k for k, d_ in enumerate(_DONO) if d_.replace('Bind', '').startswith('RightHand')]
IDX_MAO_SET = None
IDX_PALMA = [k for k, d_ in enumerate(_DONO) if d_.replace('Bind', '') == 'RightHand']
D_WM = (PH('RightHandMiddle1') - PH('RightHand')).length


def palma_atual():
    eixo = (PH('RightHandMiddle1') - PH('RightHand')).normalized(); larg = PH('RightHandIndex1') - PH('RightHandPinky1')
    return eixo, (-eixo.cross(larg)).normalized()


def orientar_mao(eixo_alvo, palma_alvo):
    girar_seg(P['RightHand'], 'RightHandMiddle1', eixo_alvo.normalized())
    eixo, palma = palma_atual(); alvo = (palma_alvo - eixo * palma_alvo.dot(eixo)).normalized()
    ang = palma.angle(alvo); sgn = 1.0 if palma.cross(alvo).dot(eixo) >= 0 else -1.0
    girar_em(P['RightHand'], eixo, sgn * ang)


def curvar_dedos(graus):
    eixo, palma = palma_atual()
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        for k, fr in ((1, 0.9), (2, 1.1), (3, 0.8)):
            pb = P[f'RightHand{d}{k}']; dd = (PT(pb.name) - PH(pb.name)).normalized(); ax = dd.cross(palma)
            if ax.length > 1e-4: girar_em(pb, ax, rad(graus * fr))


def folga_mao(idx=None):
    """(cruza o shape?, menor distância mão→shape em m) pela malha."""
    vs = _malha(); arv = _bvh_tudo(); dmin = 9.0
    for k in (idx or IDX_MAO):
        loc, n_, i_, d = arv.find_nearest(vs[k], 0.05)
        if loc is not None: dmin = min(dmin, d)
    a = BVHTree.FromPolygons(vs, _POLYS)
    return any(_PARTE[_POLYS[ia][0]] == 'braco_Right' for ia, ib in a.overlap(arv)), dmin


# ---- TORÇÃO DO ANTEBRAÇO (16/10, lei dos membros): a pele do antebraço segue SÓ os ForeArmTwistNBind; o giro da mão em volta
# do antebraço é repartido neles (1/4, 1/2, 3/4), limitado a −75…+80°, e cada junta torce no máximo 36° (igual ao basquete.py)
TWB = ('RightForeArmTwist1Bind', 'RightForeArmTwist2Bind', 'RightForeArmTwist3Bind'); TWF = (0.25, 0.5, 0.75)
def rot_w(b): return (W @ P[b].matrix).to_3x3().normalized()
def girar_w(b, q):
    mm = W @ P[b].matrix; M = (q.to_matrix() @ rot_w(b)).to_4x4(); M.translation = mm.translation; P[b].matrix = W.inverted() @ M; upd()
def torcao_par(a, b):
    ra = arm.data.bones[a].matrix_local.to_3x3().normalized(); rb = arm.data.bones[b].matrix_local.to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ rot_w(a).inverted() @ rot_w(b)).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
PARES_T = (('RightForeArm', TWB[0]), (TWB[0], TWB[1]), (TWB[1], TWB[2]), (TWB[2], 'RightHand'))
def distribuir_torcao():
    for b in TWB: P[b].rotation_quaternion = (1, 0, 0, 0); P[b].location = (0, 0, 0)
    upd(); t = torcao_par('RightForeArm', 'RightHand'); fa = (PH('RightHand') - PH('RightForeArm')).normalized(); melhor = None
    for sg in (1, -1):
        for b in TWB: P[b].rotation_quaternion = (1, 0, 0, 0)
        upd()
        for b, fr in zip(TWB, TWF): girar_w(b, Quaternion(fa, rad(t * fr * sg)))
        pior = max(abs(torcao_par(a, b)) for a, b in PARES_T)
        if melhor is None or pior < melhor[0]: melhor = (pior, sg)
    for b in TWB: P[b].rotation_quaternion = (1, 0, 0, 0)
    upd()
    for b, fr in zip(TWB, TWF): girar_w(b, Quaternion(fa, rad(t * fr * melhor[1])))
    return t, melhor[0]


# ---- BUSCA RÁPIDA (16/10): na escolha de cotovelo/pegada/dedos usa formas simples (cilindros nos ossos, caixas no shape),
# em milésimos de segundo; a conferência pela MALHA continua uma vez por quadro no relatório final.
CX_DECK = (Vector((XC - 0.0877, -0.429, 0.046)), Vector((XC + 0.0877, 0.3827, 0.0600)))
CX_TRUCKS = [(Vector((XC - 0.085, y - 0.03, -0.012)), Vector((XC + 0.085, y + 0.03, 0.048))) for y in (-0.2297, 0.2137)]
def _dist_caixa(pl, cx):
    a, b = cx; d = Vector((max(a.x - pl.x, 0, pl.x - b.x), max(a.y - pl.y, 0, pl.y - b.y), max(a.z - pl.z, 0, pl.z - b.z)))
    if d.length > 0: return d.length
    return -min(pl.x - a.x, b.x - pl.x, pl.y - a.y, b.y - pl.y, pl.z - a.z, b.z - pl.z)
def dist_shape(pw):
    Ti = (MSK_ATUAL[0] @ M0.inverted()).inverted(); pl = Ti @ pw
    return min(_dist_caixa(pl, cx) for cx in [CX_DECK] + CX_TRUCKS)
SEG_BRACO = (('RightArm', 'RightForeArm', 0.032), ('RightForeArm', 'RightHand', 0.027))
SEG_MAO = (('RightHand', 'RightHandMiddle1', 0.011),)
def cruza_rapido(segs, folga=0.001):
    for a, b, r in segs:
        A, B = PH(a), PH(b)
        for k in range(9):
            if dist_shape(A.lerp(B, k / 8.0)) < r - folga: return True
    return False
def ponta(d): return PT(f'RightHand{d}3')
CORPO_CAPS = (('Hips', 'Spine2', 0.105), ('RightUpLeg', 'RightLeg', 0.062), ('LeftUpLeg', 'LeftLeg', 0.062))
def braco_no_corpo_rapido():
    for a, b, r in CORPO_CAPS:
        A, B = PH(a), PH(b); ab = B - A
        for s_, (c, d, rr) in ((0, ('RightArm', 'RightForeArm', 0.03)), (1, ('RightForeArm', 'RightHand', 0.026))):
            C, D = PH(c), PH(d)
            for k in range(1, 9):
                q = C.lerp(D, k / 8.0); t_ = max(0.0, min(1.0, (q - A).dot(ab) / max(1e-6, ab.length_squared)))
                if (q - (A + ab * t_)).length < r + rr - 0.002: return True
    return False


IDX_BRACO = {k for k, p_ in enumerate(_PARTE) if p_ == 'braco_Right' and not _DONO[k].replace('Bind', '').startswith('RightHand')}   # braço e antebraço (a mão tem conferência própria)
SWIVEL = [0.0]
A_PREV = [0]


def clavicula(alvo):
    """A clavícula acompanha o alcance: até 14° para a frente e 8° para baixo (o ombro não fica parado)."""
    P['RightShoulder'].rotation_quaternion = (1, 0, 0, 0); upd()
    S = PH('RightArm'); d_ = alvo - S
    frente = max(0.0, min(1.0, d_.dot(FWD) / 0.35)); baixo = max(0.0, min(1.0, -d_.dot(UP) / 0.45))
    for eixo, ang in ((UP, frente * 14), (FWD, baixo * 8)):
        if ang < 0.5: continue
        antes = PH('RightArm')
        girar_em(P['RightShoulder'], eixo, rad(ang))
        movido = PH('RightArm') - antes; quer = FWD if eixo == UP else -UP
        if movido.dot(quer) < 0: girar_em(P['RightShoulder'], eixo, rad(-2 * ang))


def braco_ate(alvo, eixo_m, n_w, w_or, ante0):
    """IK do braço com o cotovelo girando em volta da linha ombro–pulso (de 20 em 20°, a partir do ângulo do quadro anterior):
    o primeiro sem o braço cruzar o shape e com o cotovelo dentro do limite. Devolve True se achou."""
    clavicula(alvo)
    S = PH('RightArm'); ax = (alvo - S).normalized(); r0 = -UP - FWD * 0.3 + RIGHT * 0.15; ref = (r0 - ax * ax.dot(r0)).normalized()   # cotovelo para baixo e um pouco para trás
    ordem = [SWIVEL[0] + d for k in range(0, 19) for d in ((k * 10,) if k == 0 else (k * 10, -k * 10))]
    for ang in ordem:
        pd = Quaternion(ax, rad(ang)) @ ref; polo = S + (alvo - S) * 0.5 + pd * 0.3
        ik2('RightArm', 'RightForeArm', 'RightHand', alvo, polo)
        orientar_mao(ante0.lerp(eixo_m, w_or).normalized() if w_or < 1 else eixo_m, n_w)
        mb = bio.medir()
        if any(k_.startswith('Right_') and not k_.startswith('Right_quadril') and not k_.startswith('Right_joelho') and not k_.startswith('Right_torn') for k_, v_, l_ in bio.fora(mb)): continue
        if abs(torcao_par('RightForeArm', 'RightHand')) > 75: continue        # giro do antebraço humano (16/10)
        if cruza_rapido(SEG_BRACO): continue
        if braco_no_corpo_rapido(): continue                                    # braço × corpo (forma simples)
        SWIVEL[0] = ang
        if globals().get('DBG_MAO'): print('DBG3 swivel', ang, 'torcao', round(torcao_par('RightForeArm', 'RightHand')))
        return True
    return False


def mao(w, grip, R, fecha):
    """Pegada de verdade: a PALMA apoiada na borda do shape (perto do truck da frente), dedos passando a borda e dobrando
    para o lado das rodas, polegar no lado da lixa. Contato pela malha: encosta (≤ 5 mm) e não entra."""
    if w <= 0.001: return 0.0
    n_w = (R @ Vector((0, 0, 1))).normalized()                 # palma na face das rodas, virada para o shape (mão neutra, polegar para cima)
    base = (R @ Vector((1, 0, 0))).normalized()                # dedos para a frente, passando a borda e fechando do lado da lixa
    palma_c = grip - n_w * 0.015 - base * 0.035                # palma 3,5 cm antes da borda
    ante0 = (PH('RightHand') - PH('RightForeArm')).normalized(); relax = PH('RightHand')
    melhor = None
    for a_ in [A_PREV[0] + s_ * k * 15 for k in range(0, 13) for s_ in ((1,) if k == 0 else (1, -1))]:   # começa pela pegada do quadro anterior (sem pular)
        eixo_m = (Quaternion(n_w, rad(a_)) @ base).normalized()
        pulso = palma_c - eixo_m * 0.55 * D_WM
        topo = max(relax.z, pulso.z) + 0.10                          # arco cúbico: sobe acima do nose, passa por cima e desce sobre a ponta
        c1 = Vector((relax.x, relax.y, topo)); c2 = pulso - n_w * 0.12; c2.z = max(c2.z, topo)
        a1, a2, a3 = relax.lerp(c1, w), c1.lerp(c2, w), c2.lerp(pulso, w)
        alvo = a1.lerp(a2, w).lerp(a2.lerp(a3, w), w) if SEGURANDO[0] else relax.lerp(pulso, w)
        ik2('RightArm', 'RightForeArm', 'RightHand', alvo, PH('RightForeArm') + RIGHT * 0.25 + FWD * 0.25)
        orientar_mao(ante0.lerp(eixo_m, w * w).normalized() if w < 1 else eixo_m, n_w)   # o pulso acompanha atrasado
        mb = bio.medir(); exc = max(0.0, abs(mb['Right_punho_lat']) - 29) + max(0.0, abs(mb['Right_punho']) - 79) + max(0.0, abs(torcao_par('RightForeArm', 'RightHand')) - 75)
        if melhor is None or exc < melhor[0]: melhor = (exc, a_, eixo_m, alvo)
        if exc == 0: break
    _, a_, eixo_m, alvo = melhor
    A_PREV[0] = a_
    if globals().get('DBG_MAO'): print('DBG2 w', round(w, 2), 'pegada', a_, 'exc', round(melhor[0], 1))
    SK.matrix_world = MSK_ATUAL[0]; upd()
    if not braco_ate(alvo, eixo_m, n_w, w, ante0):
        SEM_SAIDA.append(round(w, 2))
        ik2('RightArm', 'RightForeArm', 'RightHand', alvo, PH('RightForeArm') + RIGHT * 0.25 + FWD * 0.25)
        orientar_mao(ante0.lerp(eixo_m, w * w).normalized() if w < 1 else eixo_m, n_w)   # o pulso acompanha atrasado
    if w < 0.99:
        SK.matrix_world = MSK_ATUAL[0]; upd(); recuo = 0.0
        for _ in range(12):                                   # chegando: se a mão cruza o shape, recua para o lado das rodas
            if not cruza_rapido(SEG_BRACO + SEG_MAO): break
            recuo += 0.01; braco_ate(alvo - n_w * recuo, eixo_m, n_w, w, ante0)
        if globals().get('DBG_MAO'): print('DBG w', round(w, 2), 'recuo', round(recuo, 3), 'swivel', SWIVEL[0], 'alvo', tuple(round(x, 3) for x in alvo), 'mão', tuple(round(x, 3) for x in PH('RightHand')))
        curvar_dedos(fecha * w * 0.5)
        for d in ('Index', 'Middle', 'Ring', 'Pinky'):
            for _ in range(6):
                if dist_shape(ponta(d)) > 0.002: break
                curvar_um(d, -6)
        return 0.0
    SK.matrix_world = MSK_ATUAL[0]; upd()
    # encosta: a mão anda na direção da borda até tocar (≤ 4 mm) sem entrar
    for _ in range(12):
        dmin = dist_shape(PH('RightHand') + n_w * 0.012) - 0.012; cruza = dmin < -0.001
        if cruza: passo = -0.002
        elif dmin > 0.004: passo = min(0.004, dmin - 0.002)
        else: break
        alvo = PH('RightHand') + n_w * passo
        braco_ate(alvo, eixo_m, n_w, 1.0, ante0)
    # 1) polegar: abre de 6 em 6° (lado da lixa) enquanto atravessar a borda
    for _ in range(12):
        if dist_shape(PT('RightHandThumb3')) > 0.004: break
        t1 = (PT('RightHandThumb1') - PH('RightHandThumb1')).normalized(); ax = t1.cross(-n_w)
        if ax.length < 1e-4: ax = eixo_m.cross(n_w)
        girar_em(P['RightHandThumb1'], ax.normalized(), rad(6))
    # 2) cada dedo fecha em volta da borda de 6 em 6° até ELE encostar (volta um passo); se já começa tocando, abre antes
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        idx_d = IDX_DEDO[d]
        for _ in range(5):
            if dist_shape(ponta(d)) > 0.003: break
            curvar_um(d, -6)
        for _ in range(16):
            curvar_um(d, 6)
            if dist_shape(ponta(d)) < 0.003: curvar_um(d, -6); break
    # 3) segurança final: nada da mão dentro do shape (recua a mão de 2 em 2 mm e abre o dedo que ainda cruzar)
    for _ in range(10):
        if not cruza_rapido(SEG_BRACO + SEG_MAO): break
        for d in ('Index', 'Middle', 'Ring', 'Pinky'):
            if dist_shape(ponta(d)) < 0.002: curvar_um(d, -6)
        if cruza_rapido(SEG_BRACO + SEG_MAO): braco_ate(PH('RightHand') - n_w * 0.002, eixo_m, n_w, 1.0, ante0)
    return max(0.0, dist_shape(PH('RightHand') + n_w * 0.012) - 0.012) if SEGURANDO[0] else 0.0


SEGURANDO = [True]
IDX_MAO_SET = set(IDX_MAO)
ALCANCE = 0.40                               # ombro→pulso máximo (braço 41 cm, cotovelo levemente dobrado)
SEM_SAIDA = []
IDX_POL = {k for k, d_ in enumerate(_DONO) if 'Thumb' in d_ and d_.startswith('RightHand')}


RODAS = [bpy.data.objects[n_] for n_ in ('Wheels2', 'Wheels4', 'Wheels5', 'Wheels6')]


def _bvh_tudo():
    vs, ps = [], []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in [DECK] + RODAS:
        ev = o.evaluated_get(dg); me = ev.to_mesh(); b0 = len(vs); M = o.matrix_world
        vs += [M @ v.co for v in me.vertices]; ps += [tuple(b0 + i for i in p.vertices) for p in me.polygons]; ev.to_mesh_clear()
    return BVHTree.FromPolygons(vs, ps)


IDX_DEDO = {d: {k for k, d_ in enumerate(_DONO) if d_.startswith('RightHand' + d)} for d in ('Index', 'Middle', 'Ring', 'Pinky')}


def curvar_um(d, graus):
    eixo, palma = palma_atual()
    for k, fr in ((1, 0.9), (2, 1.1), (3, 0.8)):
        pb = P[f'RightHand{d}{k}']; dd = (PT(pb.name) - PH(pb.name)).normalized(); ax = dd.cross(palma)
        if ax.length > 1e-4: girar_em(pb, ax, rad(graus * fr))


IDX_DEDOS = {k for k, d_ in enumerate(_DONO) if d_.startswith('RightHand') and any(x in d_ for x in ('Index', 'Middle', 'Ring', 'Pinky'))}


def cruza_parte(idx):
    vs = _malha(); a = BVHTree.FromPolygons(vs, _POLYS); b = _bvh_tudo()
    return any(_POLYS[ia][0] in idx for ia, ib in a.overlap(b))


MSK_ATUAL = [Matrix()]



def gravar(nome, n, fn, fecha=70, solta=None):
    for x in (nome, nome + '_skate'):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    a = bpy.data.actions.new(nome); a.use_fake_user = True; arm.animation_data.action = a
    if SK.animation_data is None: SK.animation_data_create()
    b = bpy.data.actions.new(nome + '_skate'); b.use_fake_user = True; SK.animation_data.action = b; SK.rotation_mode = 'QUATERNION'
    rel = {'bio': [], 'col': [], 'x': [], 'pe': [], 'chao': [], 'mao': []}
    QF, MS, HOLD = [], [], []
    for f in range(n):
        Msk, w, grip, R = fn(f); MSK_ATUAL[0] = Msk
        err = mao(w, grip, R, fecha)
        SK.matrix_world = Msk; upd()
        m = bio.medir(); fora = bio.fora(m)
        for l in ('Right', 'Left'):
            tr = torn_real(l)
            if tr < -20 or tr > 35: fora.append((l + '_tornozelo', round(tr, 1), (-20, 35)))
        if fora: rel['bio'].append((f, fora))
        c = colisoes(); cm = max(v[0] for v in c.values())
        if cm > 0.002: rel['col'].append((f, round(cm * 1000)))
        xs = corpo_x_obj(DECK)
        for o_ in RODAS:
            for k_, v_ in corpo_x_obj(o_).items(): xs[k_ + '_roda'] = v_
        if xs: rel['x'].append((f, xs))
        nrm = ((Msk @ M0.inverted()).to_3x3() @ UP).normalized(); pp = pe_no_shape(DECK, nrm, CH)
        pm = max(max(v) for v in pp.values())
        if pm > 0.001: rel['pe'].append((f, round(pm * 1000)))
        T = Msk @ M0.inverted(); zmin = min((T @ Vector((x, y, -0.011))).z for x in (XC - 0.07, XC + 0.07) for y in (-0.2297, 0.2137)); zmin = min(zmin, (T @ P_TT).z)
        if zmin < CH - 0.002: rel['chao'].append((f, round((CH - zmin) * 1000)))
        if err > 0.005: rel['mao'].append((f, round(err * 1000)))
        for pb in P:
            if pb.name.endswith('Bind'): continue
            pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
        SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f); SK.keyframe_insert('scale', frame=f)
        QF.append({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P}); MS.append(Msk.copy()); HOLD.append(w > 0.99 and SEGURANDO[0])
    # SUAVIZAÇÃO do braço (cotovelo não salta entre quadros): média de 5 quadros; quadro que piorar qualquer conferência volta
    BR = ('RightShoulder', 'RightArm', 'RightForeArm', 'RightHand'); suav = 0
    for _passe in range(3):
        for f in range(n):
            cand = {}
            for b_ in BR:
                ref = QF[f][b_][1]; soma = Quaternion((0, 0, 0, 0))
                for k, wq in ((-3, 0.15), (-2, 0.35), (-1, 0.7), (0, 1.0), (1, 0.7), (2, 0.35), (3, 0.15)):
                    qq = QF[min(max(f + k, 0), n - 1)][b_][1].copy()
                    if qq.dot(ref) < 0: qq.negate()
                    soma = Quaternion((soma.w + qq.w * wq, soma.x + qq.x * wq, soma.y + qq.y * wq, soma.z + qq.z * wq))
                soma.normalize(); cand[b_] = soma
            for frac in (1.0, 0.75, 0.5, 0.25):
                for pb in P:
                    if pb.name in QF[f]: pb.location, pb.rotation_quaternion = QF[f][pb.name]
                for b_ in BR: P[b_].rotation_quaternion = QF[f][b_][1].slerp(cand[b_], frac)
                SK.matrix_world = MS[f]; upd()
                ok = not cruza_rapido(SEG_BRACO + SEG_MAO) and not braco_no_corpo_rapido()
                ok = ok and not any(k_.startswith('Right_') and not k_.startswith(('Right_quadril', 'Right_joelho', 'Right_torn')) for k_, v_, l_ in bio.fora(bio.medir()))
                if ok and HOLD[f]: ok = dist_shape(PH('RightHand') + (MS[f] @ M0.inverted()).to_3x3() @ Vector((0, 0, 1)) * 0.012) < 0.022
                if ok:
                    QF[f] = dict(QF[f]); QF[f].update({b_: (QF[f][b_][0], P[b_].rotation_quaternion.copy()) for b_ in BR}); suav += 1; break
    # mesma suavização para a perna direita (passo para o tail), com as conferências da perna
    BL = ('RightUpLeg', 'RightLeg', 'RightFoot')
    for _passe in range(3):
        for f in range(1, n - 1):
            cand = {}
            for b_ in BL:
                ref = QF[f][b_][1]; soma = Quaternion((0, 0, 0, 0))
                for k, wq in ((-2, 0.3), (-1, 0.7), (0, 1.0), (1, 0.7), (2, 0.3)):
                    qq = QF[min(max(f + k, 0), n - 1)][b_][1].copy()
                    if qq.dot(ref) < 0: qq.negate()
                    soma = Quaternion((soma.w + qq.w * wq, soma.x + qq.x * wq, soma.y + qq.y * wq, soma.z + qq.z * wq))
                soma.normalize(); cand[b_] = soma
            for frac in (1.0, 0.6, 0.3):
                for pb in P:
                    if pb.name in QF[f]: pb.location, pb.rotation_quaternion = QF[f][pb.name]
                for b_ in BL: P[b_].rotation_quaternion = QF[f][b_][1].slerp(cand[b_], frac)
                SK.matrix_world = MS[f]; upd()
                nrm_ = ((MS[f] @ M0.inverted()).to_3x3() @ UP).normalized()
                ok = 'perna_Right' not in corpo_x_obj(DECK) and max(pe_no_shape(DECK, nrm_, CH)['Right']) <= 0.001
                ok = ok and not any(k_.startswith(('Right_quadril', 'Right_joelho', 'Right_torn')) for k_, v_, l_ in bio.fora(bio.medir())) and torn_real('Right') >= -20.0
                if ok:
                    QF[f] = dict(QF[f]); QF[f].update({b_: (QF[f][b_][0], P[b_].rotation_quaternion.copy()) for b_ in BL}); break
    if solta:                                                 # soltar: braço e dedos vão da pose segurando à pose solta, suave
        a_, b_f = solta; DED = [pb.name for pb in P if pb.name.startswith('RightHand') and pb.name != 'RightHand' and not pb.name.endswith('Bind')]
        for f in range(a_ + 1, b_f):
            u = ss((f - a_) / float(b_f - a_)); QF[f] = dict(QF[f])
            for bb in BR + tuple(DED):
                qa, qb = QF[a_][bb][1], QF[b_f][bb][1]
                QF[f][bb] = (QF[f][bb][0], qa.slerp(qb if qa.dot(qb) >= 0 else -qb, u))
            for pb in P:
                if pb.name in QF[f]: pb.location, pb.rotation_quaternion = QF[f][pb.name]
            SK.matrix_world = MS[f]; upd()
            if cruza_parte(IDX_MAO_SET | IDX_BRACO) or colisoes(('braco_Right',))['braco_Right'][0] > 0.002: rel['x'].append((f, 'soltar'))
        for f in range(n):
            for bb in DED:
                P[bb].rotation_quaternion = QF[f][bb][1]; P[bb].keyframe_insert('rotation_quaternion', frame=f)
    for f in range(n):
        for b_ in BR + BL:
            P[b_].rotation_quaternion = QF[f][b_][1]; P[b_].keyframe_insert('rotation_quaternion', frame=f)
    TORC = []
    for f in range(n):
        for pb in P:
            if pb.name in QF[f]: pb.location, pb.rotation_quaternion = QF[f][pb.name]
        upd(); t_, pior_ = distribuir_torcao(); TORC.append((f, round(t_), round(pior_)))
        for b_ in TWB:
            P[b_].keyframe_insert('location', frame=f); P[b_].keyframe_insert('rotation_quaternion', frame=f)
    rel['torc'] = [x for x in TORC if abs(x[1]) > 80 or x[2] > 36]
    rel['torc_max'] = (max(abs(x[1]) for x in TORC), max(x[2] for x in TORC))
    print(f"== {nome}: {n} q  (braço suavizado em {suav} quadros)")
    print("  BIOMECÂNICA:", "OK" if not rel['bio'] else rel['bio'][:6])
    print("  colisão membros >2 mm:", rel['col'][:10] or "0")
    print("  corpo × shape (malha):", rel['x'][:8] or "0")
    print("  pé × shape/chão >1 mm:", rel['pe'][:10] or "0")
    print("  shape × chão:", rel['chao'][:10] or "0")
    print("  mão sem encostar no shape (>5 mm):", rel['mao'][:10] or "0")
    print("  TORÇÃO antebraço: giro máx", rel['torc_max'][0], "° (limite 80) | maior torção por junta", rel['torc_max'][1], "° (limite 36) | fora:", rel['torc'][:8] or "0")
    print("  quadros sem posição de braço livre:", len(SEM_SAIDA)); SEM_SAIDA.clear(); SWIVEL[0] = 0.0; A_PREV[0] = 0


gravar('sk_pegar', 46, quadro_pegar)
gravar('sk_largar', 35, quadro_largar, solta=(20, 28))
gravar('sk_carregar', 2, lambda f: quadro_pegar(45))
sc.frame_start, sc.frame_end = 0, 45; sc.render.fps = 30
arm.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']; sc.frame_set(0)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("salvo")

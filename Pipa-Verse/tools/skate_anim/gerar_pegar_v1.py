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
P_GRIP = Vector((XC, -0.2297, 0.030))             # EIXO (hanger) do truck da frente, entre a base e o eixo das rodas: a mão engancha aqui
P_PE = Vector((XC, 0.3327, 0.0760))          # topo do tail a 5 cm da ponta (bola do pé)
TH_A = math.atan2(P_TT.z - P_RW.z, P_TT.y - P_RW.y)   # 26,5°: o tail encosta no chão
CH = 0.0                                     # chão real
G0 = Vector((ORIG.x, ORIG.y, CH))
LB = 0.11                                    # linha do shape: 11 cm à direita do centro do corpo
W_RW = G0 + RIGHT * LB + FWD * 0.37; W_RW.z = CH           # ponta do tail 20 cm à frente do tornozelo (não cobre o pé)
OSSO_SOLA = 0.0135


def rot_board(nose_w, top_w):
    """Rotação ref→mundo com o nose (−Y do modelo) em nose_w e o topo (+Z) em top_w."""
    n = nose_w.normalized(); t = (top_w - n * top_w.dot(n)).normalized(); x = (-n).cross(t)
    return Matrix((x, -n, t)).transposed()


R_FLAT = rot_board(FWD, UP)


def board_theta(th):
    """Shape apertado no tail: gira th (rad, nose para cima) nas rodas de trás até o tail tocar o chão, depois na ponta do tail."""
    Rq = Quaternion(RIGHT, th).to_matrix() @ R_FLAT
    if th <= TH_A: t = W_RW - Rq @ P_RW
    else:
        Ra = Quaternion(RIGHT, TH_A).to_matrix() @ R_FLAT; w_tt = W_RW - Ra @ P_RW + Ra @ P_TT
        t = w_tt - Rq @ P_TT
    return Rq, t


def msk(R, t): return Matrix.Translation(t) @ R.to_4x4() @ M0


# pose de carregar: truck na mão ao lado do corpo, shape em pé (nose para cima, 12° para a frente), lixa virada para a perna
R_CARRY = rot_board(UP * math.cos(rad(12)) + FWD * math.sin(rad(12)), -RIGHT)
GRIP_CARRY = G0 + RIGHT * 0.20 + FWD * 0.03 + UP * 0.685   # shape entre a perna e o braço
T_CARRY = GRIP_CARRY - R_CARRY @ P_GRIP
# largar: shape deitado no chão à frente-direita
T_CHAO_FIM = (G0 + RIGHT * LB + FWD * 0.62) - R_FLAT @ Vector((XC, -0.023, -0.011)); T_CHAO_FIM.z = CH - (R_FLAT @ Vector((XC, -0.023, -0.011))).z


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
    braco_fk('Left', 6, 14, 18); braco_fk('Right', 6, 19, 18)


PE_E = ORIG + RIGHT * -0.085 + FWD * -0.03
PE_D0 = ORIG + RIGHT * 0.095 + FWD * -0.06
PE_D1 = ORIG + RIGHT * 0.10 + FWD * 0.0


def quadro_pegar(f):
    SEGURANDO[0] = True
    """Devolve (Msk, w_mao, grip, R) do quadro f do PEGAR e posa o corpo."""
    th = cr([(0, 0), (12, 0), (16, TH_A), (19, rad(62)), (22, rad(78)), (24, rad(80))], f)
    hd = Vector((0, 0, 0)) + RIGHT * cr([(0, 0), (6, -0.025), (12, 0.0), (16, 0.01), (24, 0.0), (46, 0.0)], f) \
        - UP * cr([(0, 0), (12, 0.0), (16, 0.03), (22, 0.07), (28, 0.05), (40, 0.01), (46, 0.0)], f) + FWD * cr([(0, 0), (8, 0.03), (14, 0.06), (18, 0.05), (22, 0.04), (40, 0.0)], f)
    flex = cr([(0, 0), (14, 4), (22, 26), (30, 16), (40, 6), (46, 4)], f)
    if f < 21:
        R, t = board_theta(th)
    else:                                                       # na mão: do shape apanhado (80°) até a pose de carregar
        R80, t80 = board_theta(rad(80)); u = ss((f - 21) / 19.0)
        g80 = R80 @ P_GRIP + t80; grip = g80.lerp(GRIP_CARRY, u) + (UP * 0.06 + RIGHT * 0.16 + FWD * 0.06) * math.sin(math.pi * u)
        R = (R80.to_quaternion().slerp(R_CARRY.to_quaternion(), u)).to_matrix(); t = grip - R @ P_GRIP
    grip = R @ P_GRIP + t
    # pé direito: chão → tail (q6–12) → no tail até q18 → volta ao chão (q18–28)
    pe_alvo = pe_rot = None
    if 6 <= f <= 16:
        Rq = Quaternion(RIGHT, th - rad(25)).to_matrix(); bola = R @ P_PE + t
        no_tail = bola - Rq @ PE0['Right'] + (Rq @ UP) * OSSO_SOLA
        sobe = G0 + (PE_D0 - G0) + UP * (ANK0['Right'] + 0.10 * ESC)
        if f < 12:
            u = ss((f - 6) / 6.0); a = (PE_D0 + UP * ANK0['Right']); pe_alvo = a.lerp(no_tail, u) + UP * 0.07 * math.sin(math.pi * u); pe_rot = Quaternion(RIGHT, (th - rad(25)) * u).to_matrix()
        else: pe_alvo = no_tail; pe_rot = Rq
    elif 16 < f < 27:
        u = ss((f - 16) / 10.0); Rq = Quaternion(RIGHT, TH_A - rad(25)).to_matrix(); R16, t16 = board_theta(TH_A)
        a = R16 @ P_PE + t16 - Rq @ PE0['Right'] + (Rq @ UP) * OSSO_SOLA; b = PE_D1 + UP * ANK0['Right']
        pe_alvo = a.lerp(b, u) + (UP * 0.08 - FWD * 0.10) * math.sin(math.pi * u); pe_rot = Quaternion(RIGHT, (TH_A - rad(25)) * (1 - u)).to_matrix()
    pes = {'Left': PE_E, 'Right': PE_D0 if f < 6 else PE_D1}
    corpo_base(hd, flex, cr([(0, 0), (22, -8), (40, 0)], f), pes, pe_alvo, pe_rot)
    SK.matrix_world = msk(R, t); upd()
    def _afasta():
        for _ in range(15):
            xs = corpo_x_obj(DECK); nrm = (R @ Vector((0, 0, 1))).normalized(); pp = pe_no_shape(DECK, nrm, CH)
            if 'perna_Right' not in xs and max(pp['Right']) <= 0.001: break
            rot_pe = (W @ P['RightFoot'].matrix).to_3x3().normalized(); d_ = UP if pp['Right'][1] > pp['Right'][0] and 'perna_Right' not in xs else ((nrm * 0.6 - FWD * 0.4).normalized() if f <= 16 else (UP * 0.5 - FWD).normalized())
            ik2('RightUpLeg', 'RightLeg', 'RightFoot', PH('RightFoot') + d_ * 0.01, PH('RightUpLeg') + FWD * 0.6 + RIGHT * 0.08 + UP * 0.2)
            mm = P['RightFoot'].matrix.copy(); r_ = (Minv.to_3x3() @ rot_pe).to_4x4(); r_.translation = mm.translation; P['RightFoot'].matrix = r_; upd()
    for _rep in (range(4) if 6 <= f < 27 else ()):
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
    if 6 <= f < 27: _afasta()
    w = cr([(0, 0), (15, 0), (21, 1), (46, 1)], f)
    return msk(R, t), w, grip, R


def quadro_largar(f):
    """Abaixa girando o shape até deitado (q0–14), solta a ~35 cm do chão (q14) e o shape cai e pousa nas 4 rodas (q14–21)."""
    R_LADO = rot_board(-FWD, UP)
    c_lado = G0 + RIGHT * 0.33 + FWD * 0.06
    T_SOLTA = (c_lado + UP * 0.40) - R_LADO @ Vector((XC, -0.023, -0.011)); T_FIM = c_lado - R_LADO @ Vector((XC, -0.023, -0.011))
    if f <= 14:
        u = ss(f / 14.0); R = (R_CARRY.to_quaternion().slerp(R_LADO.to_quaternion(), u)).to_matrix(); t = T_CARRY.lerp(T_SOLTA, u)
        t = t + RIGHT * 0.05 * math.sin(math.pi * u)
    else:
        R = R_LADO; tq = min(1.0, (f - 14) / 30.0 / math.sqrt(2 * 0.40 / 9.81))       # queda livre de 40 cm (0,29 s)
        t = T_SOLTA.lerp(T_FIM, tq * tq)
    grip = R @ P_GRIP + t
    R_mao = R
    SEGURANDO[0] = f <= 14
    if f > 14:                                                # soltou: a mão sobe e recua (o shape cai sem passar por ela)
        g14 = R_LADO @ P_GRIP + T_SOLTA; grip = g14 + (RIGHT * 0.13 + UP * 0.03) * ss((f - 14) / 3.0)   # mão sai de lado antes do shape cair
    hd = -UP * cr([(0, 0), (10, 0.13), (14, 0.16), (20, 0.08), (34, 0.0)], f) + RIGHT * cr([(0, 0), (14, 0.07), (34, 0)], f)
    flex = cr([(0, 6), (14, 26), (22, 12), (34, 4)], f)
    corpo_base(hd, flex, cr([(0, 0), (14, -6), (34, 0)], f), {'Left': PE_E, 'Right': PE_D1})
    tronco(0, cr([(0, 0), (14, 16), (34, 0)], f), 0)
    w = cr([(0, 1), (19, 1), (25, 0), (34, 0)], f)
    return msk(R, t), w, grip, (R_LADO if f > 14 else R_mao)


IDX_MAO = [k for k, d_ in enumerate(_DONO) if d_.replace('Bind', '').startswith('RightHand')]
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


def mao(w, grip, R, fecha):
    """Pegada de verdade: a PALMA apoiada na borda do shape (perto do truck da frente), dedos passando a borda e dobrando
    para o lado das rodas, polegar no lado da lixa. Contato pela malha: encosta (≤ 5 mm) e não entra."""
    if w <= 0.001: return 0.0
    n_w = (R @ Vector((0, 0, 1))).normalized()                 # palma virada para o shape (do lado das rodas)
    base = (R @ Vector((0, 1, 0))).normalized()                # dedos atravessando o eixo do truck (para o lado do tail)
    palma_c = grip - n_w * 0.024 - base * 0.012               # palma na face de fora do eixo, nós dos dedos logo depois dele
    ante0 = (PH('RightHand') - PH('RightForeArm')).normalized(); relax = PH('RightHand')
    melhor = None
    for a_ in (0, 15, -15, 30, -30, 45, -45, 60, -60, 75, -75):  # gira a pegada em volta do eixo do truck até o punho ficar dentro do limite
        eixo_m = (Quaternion(n_w, rad(a_)) @ base).normalized()
        pulso = palma_c - eixo_m * 0.55 * D_WM
        way = pulso + RIGHT * 0.10 - n_w * 0.08                    # chega contornando a borda direita, pelo lado das rodas
        alvo = relax.lerp(way, w).lerp(way.lerp(pulso, w), w)
        ik2('RightArm', 'RightForeArm', 'RightHand', alvo, PH('RightForeArm') + RIGHT * 0.3 - FWD * 0.2)
        orientar_mao(ante0.lerp(eixo_m, w).normalized() if w < 1 else eixo_m, n_w)
        mb = bio.medir(); exc = max(0.0, abs(mb['Right_punho_lat']) - 29) + max(0.0, abs(mb['Right_punho']) - 79)
        if melhor is None or exc < melhor[0]: melhor = (exc, a_, eixo_m, alvo)
        if exc == 0: break
    _, a_, eixo_m, alvo = melhor
    ik2('RightArm', 'RightForeArm', 'RightHand', alvo, PH('RightForeArm') + RIGHT * 0.3 - FWD * 0.2)
    orientar_mao(ante0.lerp(eixo_m, w).normalized() if w < 1 else eixo_m, n_w)
    if w < 0.99: curvar_dedos(fecha * w * 0.5); return 0.0
    SK.matrix_world = MSK_ATUAL[0]; upd()
    # encosta: a mão anda na direção da borda até tocar (≤ 4 mm) sem entrar
    for _ in range(12):
        cruza, dmin = folga_mao(IDX_PALMA)
        if cruza: passo = -0.002
        elif dmin > 0.004: passo = min(0.004, dmin - 0.002)
        else: break
        mm = P['RightHand'].matrix.copy(); alvo = PH('RightHand') + n_w * passo
        ik2('RightArm', 'RightForeArm', 'RightHand', alvo, PH('RightForeArm') + RIGHT * 0.3 - FWD * 0.2); orientar_mao(eixo_m, n_w)
    # 1) polegar: abre de 6 em 6° (lado da lixa) enquanto atravessar a borda
    for _ in range(12):
        if not cruza_parte(IDX_POL): break
        t1 = (PT('RightHandThumb1') - PH('RightHandThumb1')).normalized(); ax = t1.cross(-n_w)
        if ax.length < 1e-4: ax = eixo_m.cross(n_w)
        girar_em(P['RightHandThumb1'], ax.normalized(), rad(6))
    # 2) cada dedo fecha em volta da borda de 6 em 6° até ELE encostar (volta um passo); se já começa tocando, abre antes
    for d in ('Index', 'Middle', 'Ring', 'Pinky'):
        idx_d = IDX_DEDO[d]
        for _ in range(5):
            if not cruza_parte(idx_d): break
            curvar_um(d, -6)
        for _ in range(16):
            curvar_um(d, 6)
            if cruza_parte(idx_d): curvar_um(d, -6); break
    return folga_mao()[1] if SEGURANDO[0] else 0.0


SEGURANDO = [True]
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


def gravar(nome, n, fn, fecha=70):
    for x in (nome, nome + '_skate'):
        if bpy.data.actions.get(x): bpy.data.actions.remove(bpy.data.actions[x])
    a = bpy.data.actions.new(nome); a.use_fake_user = True; arm.animation_data.action = a
    if SK.animation_data is None: SK.animation_data_create()
    b = bpy.data.actions.new(nome + '_skate'); b.use_fake_user = True; SK.animation_data.action = b; SK.rotation_mode = 'QUATERNION'
    rel = {'bio': [], 'col': [], 'x': [], 'pe': [], 'chao': [], 'mao': []}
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
    print(f"== {nome}: {n} q")
    print("  BIOMECÂNICA:", "OK" if not rel['bio'] else rel['bio'][:6])
    print("  colisão membros >2 mm:", rel['col'][:10] or "0")
    print("  corpo × shape (malha):", rel['x'][:8] or "0")
    print("  pé × shape/chão >1 mm:", rel['pe'][:10] or "0")
    print("  shape × chão:", rel['chao'][:10] or "0")
    print("  mão sem encostar no shape (>5 mm):", rel['mao'][:10] or "0")


gravar('sk_pegar', 46, quadro_pegar)
gravar('sk_largar', 35, quadro_largar)
gravar('sk_carregar', 2, lambda f: quadro_pegar(45))
sc.frame_start, sc.frame_end = 0, 45; sc.render.fps = 30
arm.animation_data.action = bpy.data.actions['sk_pegar']; SK.animation_data.action = bpy.data.actions['sk_pegar_skate']; sc.frame_set(0)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("salvo")

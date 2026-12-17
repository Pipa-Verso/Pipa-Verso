# P01c 23/11/2026 — Remada do skate v2: a perna que empurra (direita) passa POR FORA do pé de apoio, com folga na MALHA.
# Parte da ação APROVADA (cópia; a original não é tocada) e muda só o que mede errado:
#   1. perna direita abre pelo QUADRIL (abdução, a perna inteira gira em volta da cabeça do fêmur; joelho e ritmo iguais) o
#      necessário para a malha do pé/canela ficar a ≥ ALVO da malha da outra perna; a abertura é uma curva suave no tempo
#      (envelope dilatado + média móvel), nunca um quadro isolado;
#   2. (só no laço) trecho CAMINHO=(q_a, q_b): o conversor de 15/10 deixava o pé pular de um lado para o outro do pé de apoio em 1
#      quadro (10 cm) — o caminho lateral do tornozelo nesses quadros vira a linha contínua entre q_a e q_b (avanço e altura iguais);
#   3. pé de apoio (esquerdo) encosta no shape (folga da malha ≤ 1 mm) nos quadros em que flutuava; pé direito nunca entra no
#      shape nem no chão z=0;
#   4. o pé mantém a orientação que tinha no mundo (o tornozelo absorve os poucos graus).
# Uso: ACAO_ORIG="xl_remar_APROVADA"; ACAO_NOVA="xl_remar_v2"; EH_LACO=True; CAMINHO=(32, 39)  → exec
#      MODO="giro": o pé direito está APOIADO no shape (saída da remada) e quem encosta é o joelho → em vez de abrir a perna (o pé
#      escorregaria), o joelho gira para fora em volta do eixo quadril→tornozelo; o pé não sai do lugar.
#      RAMPA=(q_ini, q_fim, metros): piso da abertura que cresce de 0 em q_ini até "metros" em q_fim (entrada da remada: o último
#      quadro tem de entregar o pé do lado de fora, onde o laço v2 começa — antes entregava o pé na frente do pé de apoio).
#      ZERO=[quadros]: quadros em que o pé direito está apoiado e nada precisa mudar (abertura 0).  ENCOSTAR=False: não baixa o pé
#      esquerdo (clipe em que ele está no ar se reposicionando).
_cfg = {k: globals().get(k) for k in ("ACAO_ORIG", "ACAO_NOVA", "EH_LACO", "CAMINHO", "ALVO", "MODO", "ZERO", "ENCOSTAR", "RAMPA", "ASSENTAR", "EMENDA", "TOR_MAX", "RECUO", "LACO_SIMPLES", "GIRO_E", "ACAO_FONTE", "SKATE_FONTE", "BEIRA")}
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
globals().update({k: v for k, v in _cfg.items() if v is not None})
ACAO_ORIG = globals().get("ACAO_ORIG", "xl_remar_APROVADA"); ACAO_NOVA = globals().get("ACAO_NOVA", "xl_remar_v2"); EH_LACO = globals().get("EH_LACO", True)
CAMINHO = globals().get("CAMINHO", None); ALVO = globals().get("ALVO", 0.022); MINIMO = 0.018
PASSO = 0.004; E_MAX = 0.18
MODO = globals().get("MODO") or "abrir"; ZERO = globals().get("ZERO") or []; ENCOSTAR = globals().get("ENCOSTAR", True)
if ENCOSTAR is None: ENCOSTAR = True
RAMPA = globals().get("RAMPA")
# ASSENTAR={'Left': [quadros], 'Right': [quadros]}: quadros em que o pé é APOIO e tem de encostar no shape (≤ 1 mm). Padrão: pé
# esquerdo em todos os quadros (ENCOSTAR). EMENDA=(ação, quadro): o último quadro entrega o joelho direito onde essa ação começa
# (giro do joelho em rampa nos quadros da RAMPA). TOR_MAX: torção máxima (°) no joelho; o que passa vai para o tornozelo (a canela
# gira no próprio eixo, o pé não se mexe).
# RECUO=([quadros], [quadros de rampa]): pé direito APOIADO no shape com o tênis dentro do outro tênis (início da entrada): o pé
# recua ao longo do shape (para o tail, onde o clipe de andar o deixa) o necessário; some em rampa quando o pé levanta.
RECUO = globals().get("RECUO")
ASSENTAR = globals().get("ASSENTAR"); EMENDA = globals().get("EMENDA"); TOR_MAX = globals().get("TOR_MAX") or 31.0
Wi3 = W.inverted().to_3x3(); FORA = {'Right': (Wi3 @ RIGHT).normalized(), 'Left': (Wi3 @ -RIGHT).normalized()}
OSSOS_K = ['RightUpLeg', 'RightLeg', 'RightFoot', 'LeftUpLeg', 'LeftLeg', 'LeftFoot']

# ---------------------------------------------------------------- ação nova (cópia)
for nome in (ACAO_NOVA, ACAO_NOVA + "_skate"):
    velha = bpy.data.actions.get(nome)
    if velha: bpy.data.actions.remove(velha)
# ACAO_FONTE / SKATE_FONTE (emendas, 23/11): pose de partida já misturada com o clipe vizinho perto das emendas e trilha do shape já
# ancorada no pé de apoio (emendas_fazer.py). Padrão: a própria ação aprovada e o shape dela.
# BEIRA=True: na fase em que o pé que empurra está no CHÃO ele fica AO LADO do shape (≥ 15 mm, nunca em cima da quina/tail).
ACAO_FONTE = globals().get("ACAO_FONTE") or ACAO_ORIG; SKATE_FONTE = globals().get("SKATE_FONTE") or (ACAO_ORIG + "_skate"); BEIRA = bool(globals().get("BEIRA"))
a0 = bpy.data.actions[ACAO_FONTE]; an = a0.copy(); an.name = ACAO_NOVA; an.use_fake_user = True
s0 = bpy.data.actions[SKATE_FONTE]; sn = s0.copy(); sn.name = ACAO_NOVA + "_skate"; sn.use_fake_user = True
N = int(a0.frame_range[1]) + 1
LACO_SIMPLES = bool(globals().get("LACO_SIMPLES"))       # laço em que só o último quadro repete o primeiro (andar)
DUP = EH_LACO and not LACO_SIMPLES
UNICOS = (list(range(N - 1)) if LACO_SIMPLES else list(range(N - 2))) if EH_LACO else list(range(N))          # laço: q(N-2) = q(N-3) e q(N-1) = q0 (como o clipe original)


def usar(acao, sk):
    G.animation_data.action = acao
    if G.animation_data.action_slot is None and acao.slots: G.animation_data.action_slot = acao.slots[0]
    SK.animation_data.action = sk
    if SK.animation_data.action_slot is None and sk.slots: SK.animation_data.action_slot = sk.slots[0]


# ---------------------------------------------------------------- ferramentas de pose
def abduzir(l, D):
    """Gira a perna inteira em volta do quadril para o tornozelo sair D metros para FORA (D < 0 = para dentro)."""
    if abs(D) < 1e-6: return 0.0
    H = P[l + 'UpLeg'].head.copy(); v = P[l + 'Foot'].head - H; d = FORA[l] * (1 if D > 0 else -1); eixo = v.cross(d)
    if eixo.length < 1e-6: return 0.0
    eixo.normalize(); lo, hi = 0.0, 0.6
    for _ in range(40):
        t = (lo + hi) / 2; v2 = Quaternion(eixo, t) @ v
        if (v2 - v).dot(d) < abs(D): lo = t
        else: hi = t
    girar_em(P[l + 'UpLeg'], eixo, lo); return math.degrees(lo)


def pe_igual(l, m_orig):
    """O pé volta à orientação que tinha (espaço da armadura), no lugar onde o tornozelo está agora."""
    m = m_orig.copy(); m.translation = P[l + 'Foot'].matrix.translation; P[l + 'Foot'].matrix = m; upd()


def mover_tornozelo(l, delta):
    """IK de 2 ossos: leva o tornozelo para (posição atual + delta, espaço da armadura), joelho no mesmo plano de dobra."""
    H = P[l + 'UpLeg'].head.copy(); K = P[l + 'Leg'].head.copy(); A = P[l + 'Foot'].head.copy(); A2 = A + delta
    L1 = (K - H).length; L2 = (A - K).length; u = (A - H).normalized(); u2 = A2 - H; d = min(u2.length, (L1 + L2) * 0.9995); u2.normalize()
    polo = (K - H) - u * (K - H).dot(u)
    if polo.length < 1e-5: return False
    polo = (u.rotation_difference(u2) @ polo).normalized()
    a = (L1 * L1 - L2 * L2 + d * d) / (2 * d); h = math.sqrt(max(0.0, L1 * L1 - a * a)); K2 = H + u2 * a + polo * h
    girar_seg(P[l + 'UpLeg'], l + 'Leg', K2 - H); girar_seg(P[l + 'Leg'], l + 'Foot', (H + u2 * d) - P[l + 'Leg'].head); return True


def folga_shape(l, vs, arv, nrm):
    menor = None; sobre = 0
    for i in _PE[l]:
        h = arv.ray_cast(vs[i] + nrm * 0.002, -nrm, 0.25)
        if h[0] is None: continue
        sobre += 1; d = (vs[i] - h[0]).dot(nrm)
        if menor is None or d < menor: menor = d
    return (menor if sobre >= 10 else None)


def folga_pernas():
    """(menor folga pé×pé / canela×canela, vértices dentro: abaixo do joelho + coxa×outra perna do colisao.py)."""
    vs = _malha(); pp, ppd, pl, pld, onde = medir_pes(vs)
    coxa = sum(medir_membro(mb, vs)['membro'][2] for mb in ('perna_Left', 'perna_Right'))
    return min(pp, pl), ppd + pld + coxa


CHAO_Q = set(); CHAO_APOIO = set()


def ao_lado_do_shape():
    """Pé direito na fase de chão: True se o tênis está fora do shape com folga (nenhum vértice sobre o tampo e ≥ 15 mm da malha)."""
    vs = _malha(); arv = _bvh_obj(DECK); nz = Vector((0, 0, 1))
    for i in _PE['Right'][::4]:
        if arv.ray_cast(vs[i] + nz * 0.30, -nz, 0.60)[0] is not None: return False
    return dist_real('Right', vs) >= 0.015


def braco_dentro(l):
    r = medir_membro('braco_' + l)['corpo']; return r[2], r[1], r[3]


# ---------------------------------------------------------------- 1) lê a ação original
usar(a0, s0); orig = []
for f in range(N):
    sc.frame_set(f); upd()
    orig.append({b: P[b].matrix.copy() for b in OSSOS_K})
X = [o['RightFoot'].translation.dot(FORA['Right']) for o in orig]          # posição lateral do tornozelo direito (+ = fora)
D0 = [0.0] * N
if CAMINHO:
    qa, qb = CAMINHO
    for f in range(qa + 1, qb):
        t = (f - qa) / (qb - qa); D0[f] = (X[qa] * (1 - t) + X[qb] * t) - X[f]


def giro_joelho(l):
    """Ângulo do joelho em volta do eixo quadril→tornozelo (para que lado o joelho aponta), medido a partir do lado de fora."""
    H = P[l + 'UpLeg'].head; K = P[l + 'Leg'].head; A = P[l + 'Foot'].head; u = (A - H).normalized()
    k = (K - H) - u * (K - H).dot(u); r = FORA[l] - u * FORA[l].dot(u)
    return math.atan2(r.cross(k).dot(u), r.dot(k)), u


GIRO = None


def posar(f, e):
    """Quadro f da ação original + abertura lateral D0[f] + e na perna direita; pé com a orientação original.
    No trecho CAMINHO o joelho aponta para o lado interpolado entre q_a e q_b (sem pulo do joelho nas emendas)."""
    sc.frame_set(f); upd()
    if MODO == "giro":
        g, u = giro_joelho('Right'); H = P['RightUpLeg'].head; K = P['RightLeg'].head; h = ((K - H) - u * (K - H).dot(u)).length
        d = -math.copysign(min(abs(g), e / max(h, 0.05)), g); girar_em(P['RightUpLeg'], u, d); ang = math.degrees(abs(d))
    else:
        ang = abduzir('Right', D0[f] + e)
        if GIRO and CAMINHO[0] < f < CAMINHO[1]:
            t = (f - CAMINHO[0]) / (CAMINHO[1] - CAMINHO[0]); alvo = GIRO[0] * (1 - t) + GIRO[1] * t
            g, u = giro_joelho('Right'); d = (alvo - g + math.pi) % (2 * math.pi) - math.pi
            girar_em(P['RightUpLeg'], u, d)
        if (GIRO_FIM or FLEX_FIM) and RAMPA and f > RAMPA[0]:
            w_ = ss((f - RAMPA[0]) / (RAMPA[1] - RAMPA[0]))
            girar_em(P['RightUpLeg'], FORA['Right'], FLEX_FIM * w_)                 # coxa para a frente/trás (flexão do quadril)
            g, u = giro_joelho('Right'); girar_em(P['RightUpLeg'], u, GIRO_FIM * w_)
    if T_REC[f] > 1e-5: mover_tornozelo('Right', TRAS_A * T_REC[f])
    pe_igual('Right', orig[f]['RightFoot'])
    if SOLA > 1e-5:                      # avatar calçado: os dois tornozelos sobem a espessura da sola em TODOS os quadros
        for l in ('Left', 'Right'): mover_tornozelo(l, CIMA_A * SOLA); pe_igual(l, orig[f][l + 'Foot'])
    if GIRO_E_ANG and GIRO_E[0] < f < GIRO_E[1]:          # joelho ESQUERDO: pulo de direção do clipe original alisado entre q_a e q_b
        t = (f - GIRO_E[0]) / (GIRO_E[1] - GIRO_E[0]); alvo = GIRO_E_ANG[0] * (1 - t) + GIRO_E_ANG[1] * t
        g, u = giro_joelho('Left'); girar_em(P['LeftUpLeg'], u, (alvo - g + math.pi) % (2 * math.pi) - math.pi); pe_igual('Left', orig[f]['LeftFoot'])
    return ang


T_REC = [0.0] * N; TRAS_A = (Wi3 @ -FWD).normalized(); CIMA_A = (Wi3 @ Vector((0, 0, 1))).normalized()
# espessura da sola = quanto o tênis desce abaixo da sola do pé descalço, medido nas malhas em repouso (0 se o avatar está descalço)
SOLA = SOLA_TENIS if TENIS else 0.0
print("sola do tênis:", round(SOLA * 1000, 1), "mm")
GIRO_FIM = 0.0; FLEX_FIM = 0.0


ALVO_PE = {}; LIM_FEITO = set(); DESC = {}


def limitar_tornozelo(l):
    """Tornozelo além de 19° de dorsiflexão (canela muito deitada sobre o pé): o calcanhar sobe o que falta (o pé gira para a ponta
    em volta do tornozelo); a ponta volta a encostar pelo ajuste de contato. Devolve True se mexeu."""
    m = bio.medir()[l + '_tornozelo']
    # curva CONTÍNUA (sem degrau: um limiar seco fazia o pé pular 3–5 mm entre quadros vizinhos): até −17° nada; daí em diante o
    # tornozelo tende a −19° (m' = −17 − 2·(1 − e^(−x/2)), x = quanto passou de −17). Uma vez por quadro; −19,8° é o freio final.
    if l in LIM_FEITO:
        if m >= -19.8: return False
        exc = math.radians(-19.4 - m)
    else:
        LIM_FEITO.add(l)
        if m >= -17.0: return False
        x_ = -17.0 - m; exc = math.radians((-17.0 - 2.0 * (1.0 - math.exp(-x_ / 2.0))) - m)
    toe = (P[l + 'ToeBase'].head - P[l + 'Foot'].head).normalized()
    eixo = (P[l + 'Foot'].head - P[l + 'Leg'].head).normalized().cross(toe)          # eixo da dobradiça do tornozelo (canela × pé)
    if eixo.length < 1e-6: return False
    eixo.normalize(); m0 = P[l + 'Foot'].matrix.copy()
    for s in (1, -1):
        P[l + 'Foot'].matrix = m0; upd(); girar_em(P[l + 'Foot'], eixo, s * exc)
        if bio.medir()[l + '_tornozelo'] > m: break
    ALVO_PE[l] = P[l + 'Foot'].matrix.copy(); return True


def destorcer(l, f):
    """Torção do joelho acima de TOR_MAX passa para o tornozelo: a canela gira no próprio eixo; o pé fica onde e como estava."""
    tj = _tor(l + "UpLegTwist3Bind", l + "Leg")
    if abs(tj) <= TOR_MAX: return 0.0
    d = math.radians((abs(tj) - TOR_MAX) * 0.85); eixo = (P[l + 'Foot'].head - P[l + 'Leg'].head).normalized(); m0 = P[l + 'Leg'].matrix.copy()
    for s in (1, -1):
        P[l + 'Leg'].matrix = m0; upd(); girar_em(P[l + 'Leg'], eixo, s * d)
        if abs(_tor(l + "UpLegTwist3Bind", l + "Leg")) < abs(tj): break
    pe_igual(l, ALVO_PE.get(l, orig[f][l + 'Foot'])); return math.degrees(d)


GIRO_E = globals().get("GIRO_E"); GIRO_E_ANG = None
if GIRO_E:
    usar(a0, s0); gs = []
    for q in GIRO_E: posar(q, 0.0); gs.append(giro_joelho('Left')[0])
    gs[1] = gs[0] + ((gs[1] - gs[0] + math.pi) % (2 * math.pi) - math.pi); GIRO_E_ANG = tuple(gs)
    print("joelho esquerdo: direção em", GIRO_E, "(°):", [round(math.degrees(g), 1) for g in GIRO_E_ANG])
if CAMINHO:
    usar(a0, s0); gs = []
    for q in CAMINHO: posar(q, 0.03); gs.append(giro_joelho('Right')[0])
    gs[1] = gs[0] + ((gs[1] - gs[0] + math.pi) % (2 * math.pi) - math.pi); GIRO = tuple(gs)
    print("giro do joelho nas emendas (°):", [round(math.degrees(g), 1) for g in GIRO])


if RECUO:
    usar(a0, s0); t0 = 0.0
    for f in RECUO[0]:
        T_REC[f] = t0
        while True:
            posar(f, 0.0); fg, dentro = folga_pernas()
            if (fg >= ALVO and dentro == 0) or T_REC[f] >= 0.16: break
            T_REC[f] += 0.004
        t0 = max(t0, T_REC[f])
    for f in RECUO[0]: T_REC[f] = t0
    for k, f in enumerate(RECUO[1]): T_REC[f] = t0 * (1 - ss((k + 1) / (len(RECUO[1]) + 1)))
    print("recuo do pé direito apoiado (mm):", [round(x * 1000) for x in T_REC])

# ---------------------------------------------------------------- 2) abertura necessária por quadro
usar(a0, s0); nec = [0.0] * N; folga0 = [0.0] * N
for f in UNICOS:
    e = 0.0
    while True:
        posar(f, e); fg, dentro = folga_pernas()
        if e == 0.0: folga0[f] = fg
        if e == 0.0 and BEIRA:
            vs_ = _malha(); zm_ = min(vs_[i].z for i in _PE['Right'])
            if zm_ < 0.030: CHAO_Q.add(f)
            if zm_ < 0.003: CHAO_APOIO.add(f)
        if ((fg >= ALVO and dentro == 0) and (f not in CHAO_Q or ao_lado_do_shape())) or e >= E_MAX: break
        e += PASSO
    nec[f] = e
print("abertura necessária (mm) por quadro:", [round(v * 1000) for v in nec[:len(UNICOS)]])

# ---------------------------------------------------------------- 2b) braço × tronco: ângulo mínimo no ombro para sair do corpo
necB = {l: [0.0] * N for l in ('Left', 'Right')}; eixoB = {l: [None] * N for l in ('Left', 'Right')}
for f in []:                                    # (desligado: ver passo 5)
    sc.frame_set(f); upd()
    for l in ('Left', 'Right'):
        cont, nfora, fundo = braco_dentro(l)
        if not cont: continue
        om = P[l + 'Arm'].head.copy(); eixo = ((W.inverted() @ fundo) - om).cross(Wi3 @ nfora)
        if eixo.length < 1e-6: continue
        eixo.normalize(); m0 = P[l + 'Arm'].matrix.copy(); t = 0.0
        while cont and t < 10.0:
            t += 0.5; P[l + 'Arm'].matrix = m0; upd(); girar_em(P[l + 'Arm'], eixo, math.radians(t)); cont = braco_dentro(l)[0]
        P[l + 'Arm'].matrix = m0; upd(); necB[l][f] = t + 1.0; eixoB[l][f] = eixo
        print("  braço", l, "q", f, "precisa abrir", t, "° no ombro (+1° de folga)")

# ---------------------------------------------------------------- 3) curva suave no tempo (envelope que nunca fica abaixo do necessário)
n = len(UNICOS)
def viz(f, k): return (f + k) % n if EH_LACO else min(max(f + k, 0), n - 1)
env = [max(nec[viz(f, k)] for k in range(-3, 4)) for f in range(n)]
for _ in range(3): env = [sum(env[viz(f, k)] for k in range(-2, 3)) / 5 for f in range(n)]
env = [max(env[f], nec[f]) for f in range(n)]
for _ in range(4):                                   # o pico do necessário vira um morro suave (sem bico no quadro do pico)
    env = [max(nec[f], sum(env[viz(f, k)] for k in range(-2, 3)) / 5) for f in range(n)]
if RAMPA:
    for f in range(n): env[f] = max(env[f], RAMPA[2] * ss((f - RAMPA[0]) / (RAMPA[1] - RAMPA[0])))
for f in ZERO: env[f] = 0.0
for f in range(n):
    if f not in ZERO and any(viz(f, k) in ZERO for k in (-1, 1)): env[f] = max(nec[f], env[f] * 0.5)
E = [0.0] * N
for f in range(n): E[f] = env[f]
if EMENDA:
    usar(bpy.data.actions[EMENDA[0]], s0); sc.frame_set(EMENDA[1]); upd()
    alvoK = P['RightLeg'].head - P['Hips'].head; alvoA = P['RightFoot'].head - P['Hips'].head
    usar(a0, s0); melhor = (9.0, 0.0, E[N - 1], 0.0)
    for am in [E[N - 1] + 0.010 * k for k in range(-2, 4)]:
        for fx in range(-10, 11, 2):
            for gr in range(-27, 28, 3):
                GIRO_FIM = 0.0; FLEX_FIM = 0.0; posar(N - 1, am)
                girar_em(P['RightUpLeg'], FORA['Right'], math.radians(fx)); g, u = giro_joelho('Right'); girar_em(P['RightUpLeg'], u, math.radians(gr)); pe_igual('Right', orig[N - 1]['RightFoot'])
                dk = ((P['RightLeg'].head - P['Hips'].head) - alvoK).length; da = ((P['RightFoot'].head - P['Hips'].head) - alvoA).length
                tr = max(abs(_tor(x, y)) for x, y, k in _pares('Right'))
                custo = max(dk, da) + 0.002 * abs(fx) + 0.0005 * abs(gr)            # perto do laço, mexendo o mínimo
                if tr <= 29.0 and dk <= 0.055 and da <= 0.055 and custo < melhor[0]: melhor = (custo, math.radians(gr), am, math.radians(fx)); achou = (dk, da, tr)
    GIRO_FIM = melhor[1]; FLEX_FIM = melhor[3]
    print("emenda: joelho a", round(achou[0] * 1000), "mm, tornozelo a", round(achou[1] * 1000), "mm, torção", round(achou[2], 1), "°, flexão do quadril", round(math.degrees(FLEX_FIM)), "°")
    for f in range(n): E[f] = max(nec[f], E[f] + (melhor[2] - E[N - 1]) * ss((f - RAMPA[0]) / (RAMPA[1] - RAMPA[0]))) if f > RAMPA[0] else E[f]
    print("emenda com", EMENDA, ": abertura final", round(melhor[2] * 1000), "mm, giro do joelho", round(math.degrees(GIRO_FIM)), "° → joelho a", round(melhor[0] * 1000), "mm")
if DUP: E[N - 2] = E[N - 3]
if EH_LACO: E[N - 1] = E[0]
print("abertura aplicada (mm):", [round(v * 1000, 1) for v in E])
EB = {}
for l in ('Left', 'Right'):
    if not any(necB[l]): continue
    envb = [max(necB[l][viz(f, k)] for k in range(-3, 4)) for f in range(n)]
    for _ in range(3): envb = [sum(envb[viz(f, k)] for k in range(-2, 3)) / 5 for f in range(n)]
    envb = [max(envb[f], necB[l][f]) for f in range(n)]
    com = [f for f in range(n) if eixoB[l][f] is not None]
    def dist(a, b): return min(abs(a - b), n - abs(a - b)) if EH_LACO else abs(a - b)
    EB[l] = [(0.0, None)] * N
    for f in range(n): EB[l][f] = (envb[f], eixoB[l][min(com, key=lambda c: dist(c, f))])
    if DUP: EB[l][N - 2] = EB[l][N - 3]
    if EH_LACO: EB[l][N - 1] = EB[l][0]
    print("braço", l, "abertura aplicada no ombro (°):", [round(v[0], 2) for v in EB[l]])

# ---------------------------------------------------------------- 4) aplica, encosta os pés, confere e grava as chaves
usar(an, sn); rel = []; nao_assenta = set()
nrm = ((SK.matrix_world @ M0.inverted()).to_3x3() @ Vector((0, 0, 1))).normalized(); nrmA = (Wi3 @ nrm).normalized(); cimaA = (Wi3 @ Vector((0, 0, 1))).normalized()
for f in range(N):
    fo = f
    if EH_LACO and f == N - 1: fo = 0
    if DUP and f == N - 2: fo = N - 3
    e = E[f]
    for tent in range(8):
        ang = posar(f, e); LIM_FEITO.clear(); ALVO_PE.clear(); ALVO_PE.update({l: orig[f][l + 'Foot'] for l in ('Left', 'Right')})
        for l in EB:
            if EB[l][f][0] > 0.01: girar_em(P[l + 'Arm'], EB[l][f][1], math.radians(EB[l][f][0]))
        # pé × shape / chão
        for volta in range(7):
            vs = _malha(); arv = _bvh_obj(DECK); pen = pe_no_shape(DECK, nrm, 0.0); mexeu = False
            for l in ('Left', 'Right'):
                if ASSENTAR is not None:
                    if f not in ASSENTAR.get(l, ()): continue
                elif not (ENCOSTAR and l == 'Left'): continue
                # folga = a menor entre a vertical sobre o tampo e a distância real malha×malha (pé apoiado na borda do shape)
                for passo_a in range(8):
                    vs = _malha(); fgv = folga_shape(l, vs, arv, nrm); fgr = dist_real(l, vs)
                    fgL = min(x for x in (fgv, fgr) if x is not None)
                    if fgL <= 0.0009 or fgL > 0.05 or pe_no_shape(DECK, nrm, 0.0)[l][0] > 0: break
                    guarda = {b: P[b].matrix.copy() for b in (l + 'UpLeg', l + 'Leg', l + 'Foot')}
                    mover_tornozelo(l, -nrmA * (fgL - 0.0006)); pe_igual(l, ALVO_PE[l]); mexeu = True
                    if corpo_x_obj(DECK).get('perna_' + l) or pe_no_shape(DECK, nrm, 0.0)[l][0] > 0:      # passou: volta e desce a metade
                        for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].matrix = guarda[b]; upd()
                        ok = False
                        for fr_ in (0.6, 0.35, 0.2, 0.1):
                            mover_tornozelo(l, -nrmA * (fgL - 0.0005) * fr_); pe_igual(l, ALVO_PE[l])
                            if not (corpo_x_obj(DECK).get('perna_' + l) or pe_no_shape(DECK, nrm, 0.0)[l][0] > 0): ok = True; break
                            for b in (l + 'UpLeg', l + 'Leg', l + 'Foot'): P[b].matrix = guarda[b]; upd()
                        if not ok: break
            for l in ('Left', 'Right'):
                sobe = 0.0
                if pen[l][0] > 0: sobe = pen[l][0] + 0.0008
                if pen[l][1] > 0: sobe = max(sobe, pen[l][1] + 0.0005)
                if sobe > 0: mover_tornozelo(l, (nrmA if pen[l][0] > 0 else cimaA) * sobe); pe_igual(l, ALVO_PE[l]); mexeu = True
            for l in ('Left', 'Right'):
                if limitar_tornozelo(l): mexeu = True
            if not mexeu: break
        for l in ('Left', 'Right'):                      # quina do shape: sobe até nenhum triângulo do tênis cruzar o shape
            for sub in range(120):
                if not corpo_x_obj(DECK).get('perna_' + l): break
                mover_tornozelo(l, nrmA * 0.0004); pe_igual(l, ALVO_PE[l])
            if l == 'Right' and fo in DESC:              # descida até o chão: o pé já está ao lado do shape, não precisa mais passar por cima do tail
                vs = _malha(); zm = min(vs[i].z for i in _PE[l])
                if zm > DESC[fo]: mover_tornozelo(l, cimaA * (DESC[fo] - zm)); pe_igual(l, ALVO_PE[l])
            if l == 'Right' and fo in CHAO_APOIO:        # fase de empurrar: a sola encosta no chão (a abertura lateral levanta o pé em arco)
                vs = _malha(); zm = min(vs[i].z for i in _PE[l])
                if zm > 0.0008: mover_tornozelo(l, cimaA * (0.0005 - zm)); pe_igual(l, ALVO_PE[l])
            for sub in range(6):                         # chão real z=0: a sola nunca fica abaixo (nem por arredondamento)
                vs = _malha(); zm = min(vs[i].z for i in _PE[l])
                if zm >= 0.0002: break
                mover_tornozelo(l, cimaA * (0.0004 - zm)); pe_igual(l, ALVO_PE[l])
            if (f in ASSENTAR.get(l, ())) if ASSENTAR is not None else (ENCOSTAR and l == 'Left'):
                for sub in range(4):                     # apoio nunca a 0,0 mm (encostado sem folga vira cruzamento por arredondamento)
                    if dist_real(l) >= 0.0003: break
                    mover_tornozelo(l, nrmA * 0.0003); pe_igual(l, ALVO_PE[l])
        dt = [destorcer(l, f) for l in ('Left', 'Right')]
        if any(dt): print("  q", f, "torção do joelho repartida com o tornozelo (E, D °):", [round(x, 1) for x in dt])
        fg, dentro = folga_pernas()
        if fg >= MINIMO and dentro == 0: break
        e += 0.002
    for b in OSSOS_K + [l + 'Arm' for l in EB]:
        P[b].keyframe_insert("rotation_quaternion", frame=f)
    if CHAO_APOIO and (fo + 3) in CHAO_APOIO and (fo + 2) not in CHAO_APOIO and (fo + 1) not in CHAO_APOIO and fo not in CHAO_APOIO:
        vs = _malha(); z3 = min(vs[i].z for i in _PE['Right']); DESC[fo + 1] = z3 * 2 / 3; DESC[fo + 2] = z3 / 3      # 3 quadros antes do chão
    rel.append((f, round((D0[f] + e) * 1000, 1), round(ang, 2), round(folga0[fo] * 1000, 1), round(fg * 1000, 1), dentro))
    if e != E[f]: print("  q", f, "abertura subiu para", round(e * 1000, 1), "mm")

# ---------------------------------------------------------------- 5) braço/mão × pernas E × tronco (LEI: nenhum membro entra no corpo)
# O clipe aprovado tinha as mãos dentro das coxas (até 40 mm) e, em alguns quadros, dentro do tronco. Em cada quadro o braço gira no
# ombro o mínimo para a malha sair com FOLGA_B; a rotação (vetor eixo×ângulo) é suavizada no tempo e reconferida; onde a suavização
# tirou folga, o pedido daquele quadro cresce e a curva é suavizada de novo (nunca um quadro mexido sozinho → sem tremor).
FOLGA_B = 0.004; BR = ['Left', 'Right']


def braco_livre(l, vs=None):
    """(menor distância — negativa = dentro, nº de vértices dentro, vértice, normal para fora) do braço/mão contra pernas + tronco."""
    vs = vs or _malha(); raiz = PH(_RAIZ['braco_' + l])
    tronco = [p for p in _ALVOS['braco_' + l]['corpo'] if not any((vs[i] - raiz).length < 0.10 for i in p)]
    arv = BVHTree.FromPolygons(vs, _POL_PERNAS + tronco); menor = 9.0; dentro = 0; pv = None; pn = None
    for i in _BRACO[l]:
        if (vs[i] - raiz).length < 0.12: continue
        loc, nrm, k, d = arv.find_nearest(vs[i], 0.12)
        if loc is None: continue
        if (vs[i] - loc).dot(nrm) < 0:
            c = 0
            for dd in _DIRS:
                h = arv.ray_cast(vs[i] + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: c += 1
            if c >= 5: dentro += 1; d = -d
        if d < menor: menor = d; pv = vs[i].copy(); pn = nrm.copy()
    return menor, dentro, pv, pn


def livrar_braco(l):
    for it in range(16):
        d, den, pv, pn = braco_livre(l)
        if (den == 0 and d >= FOLGA_B) or pv is None: break
        om = P[l + 'Arm'].head.copy(); v = (W.inverted() @ pv) - om; nA = (Wi3 @ pn).normalized(); eixo = v.cross(nA)
        if eixo.length < 1e-6: break
        falta = (FOLGA_B - d) + 0.002; girar_em(P[l + 'Arm'], eixo.normalized(), min(0.12, falta / max(0.08, v.length)))
    return d, den


def _rv(q):
    eixo, ang = q.to_axis_angle(); return Vector(eixo) * ang
def _qd(r):
    return Quaternion(r.normalized(), r.length) if r.length > 1e-9 else Quaternion()


req = {l: [Vector((0, 0, 0))] * N for l in BR}
for f in UNICOS:
    sc.frame_set(f); upd()
    for l in BR:
        R0 = P[l + 'Arm'].matrix.to_3x3().normalized(); livrar_braco(l)
        req[l][f] = _rv((P[l + 'Arm'].matrix.to_3x3().normalized() @ R0.inverted()).to_quaternion())
PESOS = ((-4, 1), (-3, 2), (-2, 3), (-1, 4), (0, 5), (1, 4), (2, 3), (3, 2), (4, 1)) if n > 60 else ((-2, 1), (-1, 2), (0, 3), (1, 2), (2, 1))
def suavizar(rs):
    for _ in range(3):
        rs = [sum((rs[viz(f, k)] * w_ for k, w_ in PESOS), Vector((0, 0, 0))) / sum(w_ for _, w_ in PESOS) for f in range(n)]
    return rs
apl = {}
for l in BR:
    pedido = [req[l][f].copy() for f in range(n)]
    for rodada in range(24):
        s = suavizar(pedido); ruins = []
        for f in range(n):
            sc.frame_set(f); upd(); R0 = P[l + 'Arm'].matrix.to_3x3().normalized()
            m = (_qd(s[f]).to_matrix() @ R0).to_4x4(); m.translation = P[l + 'Arm'].matrix.translation; P[l + 'Arm'].matrix = m; upd()
            d, den, pv, pn = braco_livre(l)
            if den or d < FOLGA_B * 0.5:
                ruins.append(f); livrar_braco(l)                          # o que falta, a partir da curva suave
                pedido[f] = _rv((P[l + 'Arm'].matrix.to_3x3().normalized() @ R0.inverted()).to_quaternion()) * 1.3
                for k in (-3, -2, -1, 1, 2, 3):                                   # os vizinhos acompanham (o pico não some na média)
                    g = viz(f, k)
                    if pedido[g].length < pedido[f].length * 0.9: pedido[g] = pedido[g].lerp(pedido[f], 0.6)
        if not ruins: break
    apl[l] = s; print("braço", l, ": rodadas de suavização", rodada + 1, "| quadros ainda sem folga", ruins)
pior_b = 9.0
for f in range(N):
    fu = f
    if EH_LACO and f == N - 1: fu = 0
    if DUP and f == N - 2: fu = N - 3
    sc.frame_set(f); upd()
    for l in BR:
        R0 = P[l + 'Arm'].matrix.to_3x3().normalized()
        m = (_qd(apl[l][fu]).to_matrix() @ R0).to_4x4(); m.translation = P[l + 'Arm'].matrix.translation; P[l + 'Arm'].matrix = m; upd()
        d, den, pv, pn = braco_livre(l); pior_b = min(pior_b, d if den == 0 else -abs(d))
        P[l + 'Arm'].keyframe_insert("rotation_quaternion", frame=f)
print("braço × pernas/tronco: pior distância depois", round(pior_b * 1000, 1), "mm; giro máx no ombro (°):", {l: round(max(math.degrees(r.length) for r in apl[l]), 1) for l in BR})
EB = {l: True for l in BR}

# continuidade de sinal dos quatérnions (sem pulo de interpolação)
cb = an.layers[0].strips[0].channelbag(an.slots[0])
for b in OSSOS_K + [l + 'Arm' for l in EB]:
    fcs = [cb.fcurves.find(f'pose.bones["{b}"].rotation_quaternion', index=i) for i in range(4)]
    ant = None
    for k in range(len(fcs[0].keyframe_points)):
        q = [fc.keyframe_points[k].co[1] for fc in fcs]
        if ant is not None and sum(x * y for x, y in zip(q, ant)) < 0:
            for fc in fcs:
                kp = fc.keyframe_points[k]; kp.co[1] = -kp.co[1]; kp.handle_left[1] = -kp.handle_left[1]; kp.handle_right[1] = -kp.handle_right[1]
            q = [-x for x in q]
        ant = q
    for fc in fcs: fc.update()
an["p01c"] = "P01c 23/11/2026: copia de %s; perna direita abre pelo quadril (pes nunca se tocam); alvo %d mm" % (ACAO_ORIG, round(ALVO * 1000))
sc.frame_set(0); upd()
print("q | abertura lateral mm | abdução ° | folga antes mm | folga depois mm | vértices dentro")
for r in rel: print(" | ".join(str(x) for x in r))
print("GERADO", ACAO_NOVA, N, "q; pior folga depois", min(r[4] for r in rel), "mm; abdução máx", max(r[2] for r in rel), "°")

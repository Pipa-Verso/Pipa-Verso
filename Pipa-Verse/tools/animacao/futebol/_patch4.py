import re
p = 'futebol2.py'; s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert a in s, a[:70]; s = s.replace(a, b)


novo = '''
# ================================================================ PASSE DE LADO DO PÉ (30 q, impacto q14): quadril roda para fora
# (~45° no impacto), pé virado, joelho estende menos (~50°), tornozelo travado em leve dorsiflexão, perna termina baixa.
PA = dict(
    N=30, impacto=14, chuta='Right', apoio_l='Left', laco=False, fotos=(0, 6, 9, 11, 14, 18, 22, 29),
    hip_flex=[(0, -5), (3, 0), (6, -6), (9, -8), (11, 4), (14, 20), (18, 46), (22, 40), (26, 20), (29, -5)],
    knee=[(0, 10), (3, 20), (6, 45), (9, 62), (11, 66), (14, 52), (18, 36), (22, 30), (26, 20), (29, 10)],
    ankle=[(0, 0), (6, -3), (9, -6), (14, -8), (18, -4), (22, 0), (29, 0)],
    hip_abd=[(0, 4), (6, 8), (9, 12), (14, 14), (18, 10), (22, 6), (29, 4)],
    hip_rot=[(0, 0), (6, 25), (9, 38), (14, 45), (18, 35), (22, 18), (29, 0)],
    apoio=[(0, 0.00, -0.16, 0.0), (2, 0.04, -0.15, 0.05), (4, 0.16, -0.13, 0.07), (6, 0.26, -0.12, 0.0), (29, 0.26, -0.12, 0.0)],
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
    if bola_pos is not None and f <= d['impacto']: o = bola_pos - PH('Head')
    olhar(o); return e


# ================================================================ DOMÍNIO RASTEIRO (26 q, contato q12): pé sobe cedo com a sola/lado
# de dentro de frente para a bola, recua no contato (amortece 12 cm), tronco ereto, braços abertos para equilibrar.
DO = dict(
    N=26, impacto=12, chuta='Right', apoio_l='Left', laco=False, fotos=(0, 5, 8, 12, 15, 19, 25),
    hip_flex=[(0, -4), (4, 8), (8, 22), (12, 24), (15, 12), (19, 6), (25, -4)],
    knee=[(0, 10), (4, 25), (8, 38), (12, 36), (15, 48), (19, 30), (25, 10)],
    ankle=[(0, 0), (4, -4), (8, -8), (12, -10), (15, -8), (19, -3), (25, 0)],
    hip_abd=[(0, 4), (8, 10), (12, 10), (15, 9), (19, 6), (25, 4)],
    hip_rot=[(0, 0), (4, 15), (8, 30), (12, 36), (15, 28), (19, 12), (25, 0)],
    apoio=[(0, 0.02, -0.16, 0.0), (25, 0.02, -0.16, 0.0)], apoio_calc=[(0, 0), (25, 0)],
    joelho_apoio=[(0, 22), (8, 26), (12, 28), (16, 30), (25, 22)],
    apoio_lat=[(0, 8), (8, 12), (12, 13), (19, 10), (25, 8)], apoio_fwd=[(0, 4), (8, 0), (12, -2), (16, 0), (25, 4)],
    pelve_yaw=[(0, 0), (8, -6), (12, -8), (19, -3), (25, 0)], pelve_tilt=[(0, 6), (12, 4), (25, 6)], pelve_lat=[(0, 0), (8, 6), (12, 6), (19, 2), (25, 0)],
    tronco_flex=[(0, 10), (8, 6), (12, 4), (16, 5), (25, 10)], tronco_lat=[(0, 0), (8, -4), (12, -5), (19, -2), (25, 0)], tronco_rot=[(0, 0), (8, 5), (12, 6), (19, 2), (25, 0)],
    bL=[(0, 20, 20, 35), (8, 15, 38, 30), (12, 12, 42, 28), (19, 18, 28, 35), (25, 20, 20, 35)],
    bR=[(0, 20, 20, 35), (8, 10, 40, 30), (12, 8, 44, 28), (19, 15, 28, 35), (25, 20, 20, 35)],
    olhar=[(0, 0.9, 0.05, -0.45), (12, 0.9, 0.08, -0.6), (19, 0.9, 0.05, -0.5), (25, 1.0, 0.0, -0.3)],
    pouso=(17, 8, (0.14, 0.16)), contato='sola',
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
    pelve(jq, L, 3 * sw, 8, 2 * sw)
    tronco(17 + 1.5 * math.sin(4 * math.pi * t + 1), 1.5 * sw, 3 * sw)
    braco_fk('Left', 22 + 3 * sw, 24, 42 + 3 * sw); braco_fk('Right', 22 - 3 * sw, 24, 42 - 3 * sw); dedos_relaxados()
    e = pe_apoio(L, tL - UP * ANK0[L], 5 * max(0.0, sw))                  # pé descarregado levanta o calcanhar (até 5°)
    e = max(e, pe_apoio(Rr, tR - UP * ANK0[Rr], 5 * max(0.0, -sw)))
    alvo_bola = mundo(1.6, 0.5 * math.sin(2 * math.pi * t + 0.7), 0.11)
    olhar(alvo_bola - PH('Head')); return e


# ================================================================ CONDUZIR ANDANDO (laço 48 q = 2 passos no lugar, 0,62 m/s, toque
# com o lado de dentro do pé direito a cada volta no q14). Apoio: pé desliza para trás (andar no lugar), joelho 8–20°;
# balanço por ângulos de marcha (quadril −12 → +26, joelho até 58, tornozelo 12 plantar na saída → 0); quadril em rotação externa
# e pé virado no toque.
CO = dict(N=48, laco=True, fotos=(0, 6, 10, 14, 18, 24, 30, 36, 42), contato=14, passo=0.50, v=0.62)


def pose_conduzir(f, d, bola_pos=None):
    zerar(); N = d['N']; fm = f % N
    def apoio_fwd(fa, f0, f1): return 0.25 - 0.52 * (((fa - f0) % N) / (f1 - f0))
    estE = fm <= 26
    sway = 0.02 * math.cos(2 * math.pi * (f - 13) / N)
    if estE:
        tE = mundo(apoio_fwd(fm, 0, 26), -0.11, 0.0) + UP * ANK0['Left']; u = fm / 26.0
        joelho = 8 + 12 * math.sin(math.pi * u) ** 2 + 4 * ss((u - 0.75) / 0.25)
        jq = quadril_de_apoio('Left', tE, joelho, hips_xy=mundo(0.0, sway, 0.0)); L = 'Left'
    else:
        tD = mundo(apoio_fwd(fm, 24, 50), 0.11, 0.0) + UP * ANK0['Right']; u = ((fm - 24) % N) / 26.0
        joelho = 8 + 12 * math.sin(math.pi * u) ** 2 + 4 * ss((u - 0.75) / 0.25)
        jq = quadril_de_apoio('Right', tD, joelho, hips_xy=mundo(0.0, sway, 0.0)); L = 'Right'
    yaw = 5 * math.cos(2 * math.pi * (f - 2) / N)
    pelve(jq, L, yaw, 7, 2 * math.cos(2 * math.pi * (f - 13) / N))
    tronco(8, -1.5 * math.cos(2 * math.pi * (f - 13) / N), -0.6 * yaw)
    braco_fk('Left', 18 + 14 * math.cos(2 * math.pi * (f - 2) / N), 20, 35); braco_fk('Right', 18 - 14 * math.cos(2 * math.pi * (f - 2) / N), 20, 35); dedos_relaxados()
    def balanco(l, fi, fl, toque=False):
        u2 = ((fm - fi) % N) / float(fl - fi)                   # 0 = saída do pé, 1 = pisada
        hip = cr([(0, -12), (0.25, 2), (0.6, 22), (0.85, 26), (1.0, 22)], u2)
        knee = cr([(0, 20), (0.3, 58), (0.6, 40), (0.85, 12), (1.0, 8)], u2)
        ank = cr([(0, 12), (0.3, 4), (0.6, -4), (1.0, 0)], u2)
        rot = cr([(0, 4), (0.35, 20), (0.55, 36), (0.75, 18), (1.0, 4)], u2) if toque else 4
        abd = cr([(0, 4), (0.5, 8), (1.0, 5)], u2)
        perna_fk(l, hip, abd, rot, knee, ank)
        pousar(l, mundo(0.25, 0.11 if l == 'Right' else -0.11, 0.0) + UP * ANK0[l], ss((u2 - 0.7) / 0.3))
    if estE:
        e = pe_apoio('Left', tE - UP * ANK0['Left'], 14 * ss((u - 0.8) / 0.2)); balanco('Right', 2, 24, toque=True)
    else:
        e = pe_apoio('Right', tD - UP * ANK0['Right'], 14 * ss((u - 0.8) / 0.2)); balanco('Left', 26, 48)
    olhar((bola_pos if bola_pos is not None else mundo(0.6, 0.08, 0.11)) - PH('Head')); return e


MOVS = {'fut_chute_forte': (CH, pose_chute), 'fut_passe_curto': (PA, pose_passe), 'fut_dominio_rasteiro': (DO, pose_dominio),
        'fut_base_atenta': (BA, pose_base), 'fut_conduzir_andando': (CO, pose_conduzir)}
'''
rep("# ================================================================ gera, confere, fotografa\nMOVS = {'fut_chute_forte': (CH, pose_chute)}", novo + "\n# ================================================================ gera, confere, fotografa")
rep("""d, pose = MOVS[ACAO]; N = d['N']
bola = bola_obj()
# bola nasce no peito do pé no impacto (pé de apoio já plantado ao lado)
pose(d['impacto'], d); pb_ = peito_do_pe(d['chuta']); BOLA0 = Vector((pb_.x, pb_.y, CHAO + R_BOLA)) + FWD * (R_BOLA * 0.5)
calc = PH(d['apoio_l'] + 'Foot') - PE0[d['apoio_l']] * 0.3
rel = BOLA0 - calc""", """d, pose = MOVS[ACAO]; N = d['N']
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
    rel = BOLA0 - calc""")
rep("""print(f"bola no impacto:""", """if BOLA0 is not None: print(f"bola no impacto:""")
rep("""    if f <= d['impacto']: bp = BOLA0.copy()
    else:
        t = (f - d['impacto']) / 30.0; v, el = d['bola_v']; v *= ESC
        bp = BOLA0 + FWD * (v * math.cos(rad(el)) * t) + RIGHT * (d['bola_lat'] * ESC * t) + UP * (v * math.sin(rad(el)) * t - 4.9 * ESC * t * t)
    bolas.append(bp)""", """    bolas.append(bola_do_movimento(f))""")
rep("""    e = pose(f, d, BOLA0)""", """    e = pose(f, d, BOLA0 if BOLA0 is not None else bola_do_movimento(f))""")
rep("""    if f in d['fotos'] or fora:
        LOG.append(f"q{f:2d} chute:""", """    if (f in d['fotos'] or fora) and 'chuta' in d:
        LOG.append(f"q{f:2d} chute:""")
rep("""toe = [trem_pos[f][d['apoio_l'] + 'ToeBase'] for f in range(8, N)]; desliza = max((p - toe[0]).length for p in toe)""",
    """q_ap = {'fut_chute_forte': 8, 'fut_passe_curto': 6}.get(ACAO, 0)
toe = [trem_pos[f][d['apoio_l'] + 'ToeBase'] for f in range(q_ap, N)]; desliza = max((p - toe[0]).length for p in toe) if ACAO != 'fut_conduzir_andando' else 0.0""")
rep("""for f, q in enumerate(quadros):
    for pb in P:""", """seq = quadros + ([quadros[0]] if d.get('laco') else [])
for f, q in enumerate(seq):
    for pb in P:""")
rep("""for f, p in enumerate(bolas):
    bola.location = p; bola.rotation_quaternion = Quaternion(RIGHT, (f - d['impacto']) * 0.6 if f > d['impacto'] else 0.0)""",
    """for f, p in enumerate(bolas + ([bolas[0]] if d.get('laco') else [])):
    bola.location = p; bola.rotation_quaternion = Quaternion(RIGHT, (f - d['impacto']) * 0.6 if ('impacto' in d and f > d['impacto']) else 0.0)""")
rep("""sc.frame_start, sc.frame_end = 0, N - 1; sc.render.fps = 30; sc.frame_set(0); upd()""", """sc.frame_start, sc.frame_end = 0, len(seq) - 1; sc.render.fps = 30; sc.frame_set(0); upd()""")
rep("""print('tornozelo (+ = ponta p/ baixo): chute', [round(m[d['chuta']+'_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| apoio', [round(m[d['apoio_l']+'_tornozelo']) for f, m, _ in medidas if f in d['fotos']])""",
    """print('tornozelo (+ = ponta p/ baixo) dir', [round(m['Right_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| esq', [round(m['Left_tornozelo']) for f, m, _ in medidas if f in d['fotos']], '| joelhos máx', round(max(m['Right_joelho_flex'] for _, m, _ in medidas)), round(max(m['Left_joelho_flex'] for _, m, _ in medidas)), '| quadril ext mín', round(min(min(m['Right_quadril_flex'], m['Left_quadril_flex']) for _, m, _ in medidas)))""")
open(p, 'w', encoding='utf-8').write(s); print("patch ok")

p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)


# (a) mão no banco: lateral da TRASEIRA do selim (atrás do quadril, livre), caminho por fora do corpo
rep('''SEAT_NOSE = Vector((SEAT_TOP.x, min(v.y for v in _sb) + 0.035, max(v.z for v in _sb) - 0.012))''',
    '''SEAT_NOSE = Vector((SEAT_TOP.x, max(v.y for v in _sb) - 0.035, max(v.z for v in _sb) - 0.012))   # traseira do selim''')
rep('''            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ U) * 0.12 * math.sin(math.pi * w)''',
    '''            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ fora) * 0.16 * math.sin(math.pi * w)   # passa por fora do corpo''')
# (b) mão no banco quase aberta, apoiada de lado
rep('''            k = 1.0 - (0.4 if RT.get("MAO_ALVO", {}).get(l) == "banco" else 1.0) * msol[l]   # no banco: meio fechada''',
    '''            k = 1.0 - (0.85 if RT.get("MAO_ALVO", {}).get(l) == "banco" else 1.0) * msol[l]   # no banco: quase aberta, de lado''')
rep('''no_b = B @ (SEAT_NOSE + fora * RT.get("PALMA_BANCO", 0.048))''', '''no_b = B @ (SEAT_NOSE + fora * RT.get("PALMA_BANCO", 0.056))''')
# (c) guidão muito virado: a mão gira em volta da manopla (a pegada continua fechada) até o punho ficar mais neutro
rep('''        c = B @ (RS @ (O + MANOPLA[l]))
        y_t = (Rb_ @ RS3 @ (F - U * 0.35)).normalized(); p_t = Rb_ @ RS3 @ (-U)
        Rm = quadro_mao(l, y_t, p_t)''', '''        c = B @ (RS @ (O + MANOPLA[l]))
        y_t = (Rb_ @ RS3 @ (F - U * 0.35)).normalized(); p_t = Rb_ @ RS3 @ (-U)
        rg = GIRO_MAO.get((f, l), 0.0)
        if rg:
            eixo_g = (Rb_ @ RS3 @ L).normalized(); qg = Quaternion(eixo_g, math.radians(rg)); y_t = qg @ y_t; p_t = qg @ p_t
        Rm = quadro_mao(l, y_t, p_t)''')
rep('''DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}; SOBE = {}''', '''DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}; SOBE = {}; GIRO_MAO = {}''')
# busca do giro da mão (só onde o guidão vira mais de 20°), antes do alcance
rep('''if globals().get("TESTE_G"):''', '''if any(abs(chave("STEER", i)) > 20 for i in range(N)):
    for i in range(N):
        if abs(chave("STEER", i)) <= 20: continue
        colocar_bike(i)
        for l in ("Left", "Right"):
            if peso("MAO", l, i) > 0.5: continue
            melhor = None
            for a in range(-80, 81, 10):
                GIRO_MAO[(i, l)] = float(a); pose(i); m_ = bio.medir()
                cst = abs(m_[l + "_punho"]) + 2 * abs(m_[l + "_punho_lat"])
                if melhor is None or cst < melhor[0]: melhor = (cst, a)
            GIRO_MAO[(i, l)] = float(melhor[1])
    # suaviza no tempo (gaussiana σ 1,5 q)
    _g = dict(GIRO_MAO)
    for (i, l) in list(_g):
        acc = ws = 0.0
        for j in range(N):
            if (j, l) not in _g: continue
            w_ = math.exp(-((i - j) ** 2) / (2 * 1.5 ** 2)); acc += _g[(j, l)] * w_; ws += w_
        GIRO_MAO[(i, l)] = acc / ws
    LOG.append("giro da mão na manopla (°): " + " ".join(f"q{i}{l[0]}:{v:.0f}" for (i, l), v in sorted(GIRO_MAO.items())))

if globals().get("TESTE_G"):''')
# (d) polo do joelho do pé solto e joelho que abre
rep('''        polo = P(l + "UpLeg") + Rb_ @ (F * 0.6 + fora * ((0.16 if l == "Right" else 0.10) + 0.06 * w) + U * 0.25)''',
    '''        pp = RT.get("PE_POLO", {}).get(l)
        jf = chave("JOELHO_FORA_" + l, f)
        polo = P(l + "UpLeg") + Rb_ @ (F * 0.6 + fora * ((0.16 if l == "Right" else 0.10) + 0.06 * w + jf) + U * 0.25)
        if pp: polo = polo.lerp(P(l + "UpLeg") + Rb_ @ (F * pp[0] + fora * pp[1] + U * pp[2]), w)''')
# roteiros
rep('''R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, INC=_INC_CC,''',
    '''R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, INC=_INC_CC, PE_POLO={"Left": (0.5, -0.30, 0.6)},
                    JOELHO_FORA_Right=[(0, 0.0), (17, 0.0), (22, 0.18), (27, 0.18), (32, 0.0), (41, 0.0)],''')
rep('''STEER=[(0, 0.0), (17, 0.0), (22, 100.0), (25, 100.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.15)''',
    '''STEER=[(0, 0.0), (17, 0.0), (22, 90.0), (25, 90.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.15)''')
rep('''ROLL=[(0, 0.0), (17, 0.0), (23, -35.0), (27, -36.0), (32, 0.0), (_tt["N"] - 1, 0.0)],''',
    '''ROLL=[(0, 0.0), (17, 0.0), (23, -30.0), (27, -31.0), (32, 0.0), (_tt["N"] - 1, 0.0)],''')
rep('''R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.70, SEGUE_ROLL=0.55,''', '''R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.70, SEGUE_ROLL=0.65,''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

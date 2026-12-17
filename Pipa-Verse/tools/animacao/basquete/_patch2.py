p = r'D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\basquete.py'
s = open(p, encoding='utf-8').read()


def rep(a, b, n=1):
    global s
    assert s.count(a) >= 1, a[:80]; s = s.replace(a, b) if n != 1 else s.replace(a, b, 1)


# ---- pé: pitch relativo à canela (rel=True) — no ar e no balanço o pé acompanha a canela (tornozelo humano)
rep('''def pe(l, ponto, pitch, yaw_g=0.0, polo_fora=0.10):''', '''def pe(l, ponto, pitch, yaw_g=0.0, polo_fora=0.10, rel=False):''')
rep('''    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', tornozelo, PH(l + 'UpLeg') + FWD * 0.6 + fora * polo_fora + UP * 0.2)
    m = P[l + 'Foot'].matrix.copy(); r = Rn.to_4x4(); r.translation = (W @ m).translation; P[l + 'Foot'].matrix = Wi @ r; upd()
    return e''', '''    e = ik2(l + 'UpLeg', l + 'Leg', l + 'Foot', tornozelo, PH(l + 'UpLeg') + FWD * 0.6 + fora * polo_fora + UP * 0.2)
    if rel:
        # ângulo do tornozelo RELATIVO à canela: desconta a inclinação da canela (joelho à frente = dorsiflexão) e aplica o pitch
        c = (PH(l + 'Foot') - PH(l + 'Leg')).normalized(); dorsi = math.atan2(-c.dot(FWD), -c.dot(UP))
        Rn = (Quaternion(qy @ RIGHT, -(dorsi + math.radians(pitch))) @ qy).to_matrix() @ RF[l]
    m = P[l + 'Foot'].matrix.copy(); r = Rn.to_4x4(); r.translation = (W @ m).translation; P[l + 'Foot'].matrix = Wi @ r; upd()
    return e''')
rep('''        pk = d[chave]
        if pk[0] == 'abs': err[l] = pe(l, pk[1] - UP * TORN_Z, pk[2])
        else: fw, lat, alt, pitch = pk; err[l] = pe(l, no_mundo(fw, lat, alt), pitch)''',
    '''        pk = d[chave]
        if pk[0] == 'abs': err[l] = pe(l, pk[1] - UP * TORN_Z, pk[2], rel=True)
        else:
            fw, lat, alt, pitch = pk[:4]; err[l] = pe(l, no_mundo(fw, lat, alt), pitch, rel=(alt > 1e-6 or len(pk) > 4))''')
# ---- deslize medido no DEDO do pé (calcanhar pode subir)
rep('''                key = (l, round(fw, 2), round(lat, 2)); p = PH(l + 'Foot')''', '''                key = (l, round(fw, 2), round(lat, 2)); p = PH(l + 'ToeBase')''')
# ---- mão: centro virtual (bola_mao) para continuidade quando solta; contato só se toca; loop com erro de IK
rep('''        h = d[chave]
        if h[0] == 'bola':
            aj = 0.0
            for _ in range(5):
                mao_na_bola(l, d['bola'], h[1], h[2], aj); c = contato_mao(l, d['bola'])
                if -0.0005 <= c <= 0.006: break
                aj += 0.002 - c
            cont[l] = c''', '''        h = d[chave]
        if h[0] == 'bola':
            centro = h[3] if len(h) > 3 else d['bola']; toca = l in d.get('toca', ())
            aj = 0.0; e_ik = mao_na_bola(l, centro, h[1], h[2], aj)
            if toca:
                for _ in range(5):
                    c = contato_mao(l, centro)
                    if -0.0005 <= c <= 0.006 or (c > 0.006 and e_ik > 0.004): break
                    aj += 0.002 - c; e_ik = mao_na_bola(l, centro, h[1], h[2], aj)
                cont[l] = c''')
# ---- drible: a mão "espera" seguindo um centro virtual (continuidade), tremor zero nas trocas
rep('''    if toca: maoR = ('bola', (UP * 0.92 - FWD * 0.35).normalized(), FWD + RIGHT * 0.15)
    else: maoR = ('pos', no_mundo(0.10, LAT_B - 0.02, mao_espera(u) + R_B + 0.02), -UP)
    maoL = ('pos', no_mundo(0.20, -0.24, 0.74 * H0 + 0.02 * sw), -RIGHT * 0.3 + FWD * 0.2 - UP * 0.3)''',
    '''    nR = (UP * 0.92 - FWD * 0.35).normalized()
    maoR = ('bola', nR, FWD + RIGHT * 0.15) if toca else ('bola', nR, FWD + RIGHT * 0.15, no_mundo(0.10, LAT_B, mao_espera(u)))
    maoL = ('pos', no_mundo(0.20, -0.24, 0.74 * H0 + 0.02 * sw), -RIGHT * 0.3 + FWD * 0.2 - UP * 0.3)''')
rep('''    if toca: maoR = ('bola', (UP * 0.88 - FWD * 0.45).normalized(), FWD + RIGHT * 0.15)
    else: maoR = ('pos', no_mundo(0.14, LAT_B - 0.02, mao_espera(uu) + R_B + 0.02), -UP)''',
    '''    nR = (UP * 0.88 - FWD * 0.45).normalized()
    maoR = ('bola', nR, FWD + RIGHT * 0.15) if toca else ('bola', nR, FWD + RIGHT * 0.15, no_mundo(0.14, LAT_B, mao_espera(uu)))''')
rep('''    prog = (u - 0.39) / 0.61
    return H_SOLTA + 0.05 + ((H_PEGA - H_SOLTA - 0.02) * ss((prog - 0.45) / 0.55) if prog > 0.45 else 0.03 * math.sin(math.pi * max(0.0, prog) / 0.45))''',
    '''    prog = (u - 0.39) / 0.61          # centro VIRTUAL da bola sob a mão: começa onde soltou, desce um pouco e sobe até a pegada
    return H_SOLTA + ((H_PEGA - H_SOLTA) * ss((prog - 0.45) / 0.55) if prog > 0.45 else -0.03 * math.sin(math.pi * max(0.0, prog) / 0.45))''')
# ---- arremesso: braço não passa da vertical (soltura mais à frente), tronco reto no pico
rep('''    BOLA = [(0, 0.26, 0.05, PEITO_Z - 0.02), (9, 0.26, 0.05, PEITO_Z - 0.10), (15, 0.24, 0.05, omb + 0.12), (SOLTA, 0.22, 0.05, omb + 0.42 * LBRACO / 0.409 + R_B)]
    omb_s = (1.0 + SALTO / H0) * H0 + OMB
    P0 = no_mundo(0.22, 0.05, omb_s + 0.42 * LBRACO / 0.409 + R_B); ALVO = no_mundo(ARO_FWD, 0.0, ARO_Z); TV = 0.80''',
    '''    BOLA = [(0, 0.26, 0.05, PEITO_Z - 0.02), (9, 0.26, 0.05, PEITO_Z - 0.10), (15, 0.26, 0.05, omb + 0.12), (SOLTA, 0.34, 0.05, omb + 0.38 * LBRACO / 0.409 + R_B)]
    omb_s = (1.0 + SALTO / H0) * H0 + OMB
    P0 = no_mundo(0.34, 0.05, omb_s + 0.38 * LBRACO / 0.409 + R_B); ALVO = no_mundo(ARO_FWD, 0.0, ARO_Z); TV = 0.80''')
rep('''    inc = cr([(0, -6), (9, -8), (15, 0), (21, 2), (28, 0), (31, -4), (47, -4)], f)''', '''    inc = cr([(0, -6), (9, -8), (15, -2), (21, -2), (28, -2), (31, -4), (47, -4)], f)''')
rep('''        maoR = ('pos', no_mundo(0.30 - 0.12 * s2, 0.06 + 0.12 * s2, omb + (0.47 - 0.02 * sg) * (1 - s2) - 0.25 * s2), (FWD * 0.3 - UP) if s2 < 0.5 else -RIGHT)''',
    '''        maoR = ('pos', no_mundo(0.40 - 0.2 * s2, 0.06 + 0.12 * s2, omb + (0.43 - 0.02 * sg) * (1 - s2) - 0.25 * s2), (FWD * 0.3 - UP) if s2 < 0.5 else -RIGHT)''')
# ---- bandeja: apoio direito mais curto, perna de trás quase vertical no ar, para depois de pousar
rep('''    HX = [(0, 0.0), (17, 17 * VEL), (18, 18 * VEL), (33, XV), (47, XV + 0.45)]''', '''    HX = [(0, 0.0), (17, 17 * VEL), (18, 18 * VEL), (33, XV), (37, XV + 0.06), (47, XV + 0.08)]''')
rep('''    if f <= 6: peR = (0.05, 0.13, 0.0, 0)
    elif f < 33:
        sg = ss((f - 6) / 12.0)
        anc = hips + FWD * (0.08 + 0.26 * sg) - UP * (0.60 - 0.30 * sg) * (LPERNA / 0.668) + RIGHT * 0.13
        peR = ('abs', anc, 22 * sg)
    else: peR = (XV + 0.08, 0.13, 0.0, 0)''',
    '''    if f <= 4: peR = (0.05, 0.13, 0.0, 0)
    elif f < 33:
        sg = ss((f - 4) / 14.0)
        anc = hips + FWD * (0.06 + 0.28 * sg) - UP * (0.58 - 0.28 * sg) * (LPERNA / 0.668) + RIGHT * 0.13
        peR = ('abs', anc, 22 * sg)
    else: peR = (XV + 0.08, 0.13, 0.0, 0)''')
rep('''        sg = ss((f - 18) / 7.0); anc = hips - FWD * (0.10 + 0.12 * sg) - UP * (0.52 + 0.05 * sg) * (LPERNA / 0.668) - RIGHT * 0.13
        peL = ('abs', anc, 25)''', '''        sg = ss((f - 18) / 7.0); anc = hips - FWD * (0.02 + 0.03 * sg) - UP * (0.56 - 0.06 * sg) * (LPERNA / 0.668) - RIGHT * 0.13
        peL = ('abs', anc, 25)''')
# ---- passe de peito: lunge curto, pé de trás fica plano e vem um pouco à frente depois
rep('''    HIPS = [(0, -0.02, 0.0, 0.95), (6, 0.02, 0.0, 0.93), (12, 0.10, 0.0, 0.91), (20, 0.14, 0.0, 0.92), (29, 0.14, 0.0, 0.95)]''',
    '''    HIPS = [(0, -0.02, 0.0, 0.95), (6, 0.02, 0.0, 0.93), (12, 0.08, 0.0, 0.91), (20, 0.08, 0.0, 0.92), (29, 0.06, 0.0, 0.95)]''')
rep('''    PER = [(0, -0.04, 0.14, 0.0, 0), (12, -0.04, 0.14, 0.0, 0), (15, -0.04, 0.14, 0.0, 20), (19, 0.04, 0.14, 0.05, 15), (24, 0.10, 0.14, 0.0, 0), (29, 0.10, 0.14, 0.0, 0)]''',
    '''    PER = [(0, -0.06, 0.14, 0.0, 0), (29, -0.06, 0.14, 0.0, 0)]''')
rep("""    PEL = [(0, 0.0, -0.14, 0.0, 0), (4, 0.12, -0.15, 0.07, 8), (9, 0.26, -0.16, 0.0, 0), (29, 0.26, -0.16, 0.0, 0)]""",
    """    PEL = [(0, 0.0, -0.14, 0.0, 0), (4, 0.10, -0.15, 0.06, 8), (9, 0.22, -0.16, 0.0, 0), (29, 0.22, -0.16, 0.0, 0)]""")
open(p, 'w', encoding='utf-8').write(s); print('ok')

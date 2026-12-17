# ================================================================ MOVIMENTOS (dict por quadro; chaves dos pés = TORNOZELO)
MOV = {}
H_PEGA = 0.43 * ALTURA; H_SOLTA = 0.35 * ALTURA          # drible: centro da bola na pegada / soltura (hábeis: 40 % / 32 %; +3 % p/ alcance do braço curto)
LAT_B = 0.20 * ESC / 0.76
OMB = OMBRO_Z - H0                                        # ombro acima do quadril (em pé)


def bola_drible(u):
    """Ciclo de 18 q (0,6 s): pega em u=0, acompanha 4 cm para cima, empurra até soltar em u=0,39 (−1,75 m/s), queda, quique (e=0,8),
    sobe até a mão. Devolve (z do centro, mão na bola?)."""
    T = 0.6; t = u * T
    if u < 0.12: return H_PEGA + 0.04 * ESC * ss(u / 0.12), True
    if u < 0.39:
        sg = (u - 0.12) / 0.27; return (H_PEGA + 0.04 * ESC) + (H_SOLTA - H_PEGA - 0.04 * ESC) * (ss(sg) * 0.6 + sg * 0.4), True
    t2 = t - 0.39 * T; v0 = 1.75
    z = H_SOLTA - v0 * t2 - 0.5 * G * t2 * t2
    if z > R_B: return z, False
    tq = (-v0 + math.sqrt(v0 * v0 + 2 * G * (H_SOLTA - R_B))) / G
    vq = 0.8 * (v0 + G * tq); t3 = t2 - tq
    return min(R_B + vq * t3 - 0.5 * G * t3 * t3, H_PEGA), False


def mao_espera(u):
    prog = (u - 0.39) / 0.61
    return H_SOLTA + 0.05 + ((H_PEGA - H_SOLTA - 0.02) * ss((prog - 0.45) / 0.55) if prog > 0.45 else 0.03 * math.sin(math.pi * max(0.0, prog) / 0.45))


def mov_drible_parado(f, N):
    T = N / 2; u = (f % T) / T; t = f / N; sw = math.sin(2 * math.pi * t)
    hz = 0.92 * H0; hips = no_mundo(-0.08, 0.03 * sw, hz + 0.008 * math.sin(4 * math.pi * t))      # joelhos ≈ 45°, quadril atrás (tornozelo ≤ 20°)
    zb, toca = bola_drible(u); bola = no_mundo(0.10, LAT_B, zb)
    if toca: maoR = ('bola', (UP * 0.92 - FWD * 0.35).normalized(), FWD + RIGHT * 0.15)
    else: maoR = ('pos', no_mundo(0.10, LAT_B - 0.02, mao_espera(u) + R_B + 0.02), -UP)
    maoL = ('pos', no_mundo(0.20, -0.24, 0.74 * H0 + 0.02 * sw), -RIGHT * 0.3 + FWD * 0.2 - UP * 0.3)
    return dict(hips=hips, yaw=-10 + 4 * sw, inc=-6, spine=(10, 8, 6), roll=-3 * sw, olhar=FWD + UP * 0.05 + RIGHT * 0.2 * sw,
                peR=(0.0, 0.16, 0.0, 0), peL=(0.05, -0.17, 0.0, 0), maoR=maoR, maoL=maoL, bola=bola, toca=('Right',) if toca else ())
MOV['bq_drible_parado'] = dict(N=36, laco=True, f=mov_drible_parado, fotos=(0, 4, 7, 11, 14, 18))


def mov_drible_andando(f, N):
    T = N / 2; u = (f % T) / T; t = f / N
    hz = 0.93 * H0; R = LPERNA_H(hz) * 0.9
    def passo(fase, lat):                     # passada no lugar: apoio desliza para trás (o jogo leva a raiz), balanço vai à frente
        if fase < 0.58: return (R - 2 * R * (fase / 0.58), lat, 0.0, 0)
        sg = (fase - 0.58) / 0.42; return (-R + 2 * R * ss(sg), lat, 0.06 * math.sin(math.pi * sg), 8 * math.sin(math.pi * sg))
    peR = passo(t % 1.0, 0.13); peL = passo((t + 0.5) % 1.0, -0.13)
    hips = no_mundo(-0.03, 0.02 * math.sin(2 * math.pi * t), hz + 0.012 * math.cos(4 * math.pi * t))
    uu = (u + 0.25) % 1.0; zb, toca = bola_drible(uu); bola = no_mundo(0.14, LAT_B, zb)
    if toca: maoR = ('bola', (UP * 0.88 - FWD * 0.45).normalized(), FWD + RIGHT * 0.15)
    else: maoR = ('pos', no_mundo(0.14, LAT_B - 0.02, mao_espera(uu) + R_B + 0.02), -UP)
    maoL = ('pos', no_mundo(0.18, -0.24, 0.72 * H0 + 0.03 * math.sin(2 * math.pi * t)), -RIGHT * 0.3 + FWD * 0.2 - UP * 0.3)
    return dict(hips=hips, yaw=-10 + 5 * math.sin(2 * math.pi * t), inc=-5, spine=(9, 7, 5), roll=-2 * math.sin(2 * math.pi * t), olhar=FWD + UP * 0.05,
                peR=peR, peL=peL, maoR=maoR, maoL=maoL, bola=bola, toca=('Right',) if toca else ())
MOV['bq_drible_andando'] = dict(N=36, laco=True, f=mov_drible_andando, fotos=(0, 6, 12, 18, 24, 30))


def mov_arremesso(f, N):
    k = lambda ks, i=1: cr(ks, f, i)
    SOLTA = 23; SALTO = 0.25
    # preparação 0,30 s (joelho ~65°: quadril 0,88 H0 e para TRÁS, tornozelo ≤ 20°), propulsão 0,20 s, ar q15–28, pouso amortecido
    HIPS = [(0, -0.02, 0.0, 0.97), (9, -0.12, 0.0, 0.88), (13, -0.04, 0.0, 0.98), (15, 0.0, 0.0, 1.0), (21, 0.01, 0.0, 1.0 + SALTO / H0),
            (28, 0.02, 0.0, 1.0), (31, -0.04, 0.0, 0.93), (38, -0.02, 0.0, 0.95), (47, -0.02, 0.0, 0.97)]
    hz = k(HIPS, 3) * H0; hips = no_mundo(k(HIPS, 1), k(HIPS, 2), hz)
    no_ar = 15 < f < 28; alt_pe = max(0.0, hz - 1.0 * H0 - 0.03) if no_ar else 0.0
    pitch = cr([(0, 0), (11, 0), (14, 20), (15, 30), (27, 30), (30, 0), (47, 0)], f)
    peR = (0.02, 0.13, alt_pe, pitch); peL = (-0.02, -0.14, alt_pe, pitch)
    omb = hz + OMB                                                   # altura do ombro neste quadro
    # bola: bolso (peito) → testa → soltura com o braço esticado para cima (cotovelo 164°), logo após o pico
    BOLA = [(0, 0.26, 0.05, PEITO_Z - 0.02), (9, 0.26, 0.05, PEITO_Z - 0.10), (15, 0.24, 0.05, omb + 0.12), (SOLTA, 0.22, 0.05, omb + 0.42 * LBRACO / 0.409 + R_B)]
    omb_s = (1.0 + SALTO / H0) * H0 + OMB
    P0 = no_mundo(0.22, 0.05, omb_s + 0.42 * LBRACO / 0.409 + R_B); ALVO = no_mundo(ARO_FWD, 0.0, ARO_Z); TV = 0.80
    bola = no_mundo(k(BOLA, 1), k(BOLA, 2), k(BOLA, 3)) if f <= SOLTA else voo(P0, ALVO, TV, (f - SOLTA) / FPS)
    if f <= SOLTA - 1:
        sg = ss((f - 9) / 8.0)
        n_r = ((-FWD * 0.6 - UP * 0.75) * (1 - sg) + (-FWD * 0.3 - UP * 0.95) * sg).normalized()
        maoR = ('bola', n_r, (UP + FWD * 0.6).normalized())
        if f <= SOLTA - 3: maoL = ('bola', (-RIGHT * 0.9 - FWD * 0.2 - UP * 0.25).normalized(), UP + FWD * 0.3); toca = ('Right', 'Left')
        else: maoL = ('pos', no_mundo(0.18, -0.17, omb + 0.30), -RIGHT); toca = ('Right',)
    else:
        sg = ss((f - SOLTA) / 5.0); s2 = ss((f - 31) / 12.0) if f > 31 else 0.0
        maoR = ('pos', no_mundo(0.30 - 0.12 * s2, 0.06 + 0.12 * s2, omb + (0.47 - 0.02 * sg) * (1 - s2) - 0.25 * s2), (FWD * 0.3 - UP) if s2 < 0.5 else -RIGHT)
        maoL = ('pos', no_mundo(0.18 - 0.05 * s2, -0.17 - 0.08 * s2, omb + 0.25 - 0.5 * s2), -RIGHT); toca = ()
    olhar = (ALVO - (hips + UP * 0.45)).normalized()
    inc = cr([(0, -6), (9, -8), (15, 0), (21, 2), (28, 0), (31, -4), (47, -4)], f)
    return dict(hips=hips, yaw=cr([(0, 14), (15, 8), (SOLTA, 3), (47, 3)], f), inc=inc, spine=(5, 4, 3), roll=0.0, olhar=olhar,
                peR=peR, peL=peL, maoR=maoR, maoL=maoL, bola=bola, toca=toca, dedos_pos=f >= SOLTA)
MOV['bq_arremesso'] = dict(N=48, laco=False, f=mov_arremesso, fotos=(0, 9, 15, 21, 23, 28, 33, 47))


def mov_bandeja(f, N):
    k = lambda ks, i=1: cr(ks, f, i)
    SOLTA = 26; SALTO = 0.29; VEL = 1.6 / FPS                      # corrida 1,6 m/s (0,053 m/q)
    # quadril: corrida baixa (0,90 H0), mergulho no apoio esquerdo (q17), saída q18 (2,4 m/s vertical = 29 cm), pico q25, pouso q33
    XV = 18 * VEL + 1.4 * 0.5
    HX = [(0, 0.0), (17, 17 * VEL), (18, 18 * VEL), (33, XV), (47, XV + 0.45)]
    HZ = [(0, 0.90), (8, 0.90), (16, 0.89), (17, 0.86), (18, 0.97), (25, 0.97 + SALTO / H0), (33, 0.95), (37, 0.88), (42, 0.92), (47, 0.93)]
    hx = cr(HX, f); hz = cr(HZ, f) * H0; hips = no_mundo(hx, 0.0, hz)
    # pé direito: apoiado q0–6 (fica no lugar), depois balança e vira o JOELHO que sobe (quadril 90°, joelho 90°) no pico, pousa q33
    if f <= 6: peR = (0.05, 0.13, 0.0, 0)
    elif f < 33:
        sg = ss((f - 6) / 12.0)
        anc = hips + FWD * (0.08 + 0.26 * sg) - UP * (0.60 - 0.30 * sg) * (LPERNA / 0.668) + RIGHT * 0.13
        peR = ('abs', anc, 22 * sg)
    else: peR = (XV + 0.08, 0.13, 0.0, 0)
    # pé esquerdo: balança q0–8 até o apoio de impulsão (q8–18), lança atrás no ar, pousa q33 ao lado
    xl_plant = 8 * VEL + 0.26
    if f < 8: sg = ss(f / 8.0); peL = (-0.20 + (xl_plant + 0.20) * sg, -0.13, 0.07 * math.sin(math.pi * sg), 10 * math.sin(math.pi * sg))
    elif f <= 18: peL = (xl_plant, -0.13, 0.0, 0 if f < 16 else 12 * (f - 16) / 2)
    elif f < 33:
        sg = ss((f - 18) / 7.0); anc = hips - FWD * (0.10 + 0.12 * sg) - UP * (0.52 + 0.05 * sg) * (LPERNA / 0.668) - RIGHT * 0.13
        peL = ('abs', anc, 25)
    else: peL = (XV - 0.05, -0.13, 0.0, 0)
    omb = hz + OMB; omb_s = (0.97 + SALTO / H0) * H0 + OMB
    BOLA = [(0, 0.26, 0.18, PEITO_Z - 0.05), (8, cr(HX, 8) + 0.28, 0.20, PEITO_Z), (16, cr(HX, 16) + 0.26, 0.20, PEITO_Z + 0.10),
            (21, cr(HX, 21) + 0.22, 0.12, cr(HZ, 21) * H0 + OMB + 0.15), (SOLTA, cr(HX, SOLTA) + 0.22, 0.10, omb_s + 0.40 * LBRACO / 0.409 + R_B)]
    P0 = no_mundo(cr(HX, SOLTA) + 0.22, 0.10, omb_s + 0.40 * LBRACO / 0.409 + R_B); ALVO = no_mundo(ARO_FWD + 0.33 * ESC, 0.10 * ESC, ARO_Z + 0.35 * ESC); TV = 0.40
    if f <= SOLTA: bola = no_mundo(k(BOLA, 1), k(BOLA, 2), k(BOLA, 3))
    else:
        t = (f - SOLTA) / FPS
        if t <= TV: bola = voo(P0, ALVO, TV, t)
        else: t2 = t - TV; bola = ALVO + (-FWD * 0.6 - RIGHT * 0.25) * t2 + UP * (0.5 * t2 - G * t2 * t2 / 2)
    if f <= SOLTA - 1:
        if f < 16:
            maoR = ('bola', (RIGHT * 0.6 - UP * 0.4 - FWD * 0.35).normalized(), FWD + UP * 0.3)
            maoL = ('bola', (-RIGHT * 0.8 - UP * 0.3 - FWD * 0.25).normalized(), FWD + UP * 0.3); toca = ('Right', 'Left')
        else:
            sg = ss((f - 16) / 6.0)
            maoR = ('bola', ((RIGHT * 0.5 - UP * 0.5) * (1 - sg) + (RIGHT * 0.15 - UP * 0.95) * sg).normalized(), (FWD + UP * 0.4).normalized())
            if f < 21: maoL = ('bola', (-RIGHT * 0.9 - UP * 0.2).normalized(), UP); toca = ('Right', 'Left')
            else: maoL = ('pos', no_mundo(hx + 0.12, -0.22, omb + 0.10 - 0.1 * sg), -RIGHT); toca = ('Right',)
    else:
        sg = ss((f - SOLTA) / 5.0); s2 = ss((f - 33) / 10.0) if f > 33 else 0.0
        maoR = ('pos', no_mundo(hx + 0.28 - 0.1 * s2, 0.12 + 0.1 * s2, omb + (0.46 - 0.03 * sg) * (1 - s2) - 0.25 * s2), (FWD * 0.4 - UP) if s2 < 0.5 else -RIGHT)
        maoL = ('pos', no_mundo(hx + 0.10, -0.24, omb + 0.05 - 0.3 * s2), -RIGHT); toca = ()
    olhar = (ALVO - (hips + UP * 0.45)).normalized()
    return dict(hips=hips, yaw=cr([(0, 6), (16, 12), (26, -4), (47, 0)], f), inc=cr([(0, -8), (16, -6), (22, 0), (26, 2), (37, -5), (47, -5)], f),
                spine=(5, 4, 3), roll=0.0, olhar=olhar, peR=peR, peL=peL, maoR=maoR, maoL=maoL, bola=bola, toca=toca, dedos_pos=f >= SOLTA)
MOV['bq_bandeja'] = dict(N=48, laco=False, f=mov_bandeja, fotos=(0, 8, 16, 20, 25, 30, 33, 47))


def mov_passe_peito(f, N):
    k = lambda ks, i=1: cr(ks, f, i)
    SOLTA = 12
    HIPS = [(0, -0.02, 0.0, 0.95), (6, 0.02, 0.0, 0.93), (12, 0.10, 0.0, 0.91), (20, 0.14, 0.0, 0.92), (29, 0.14, 0.0, 0.95)]
    hz = k(HIPS, 3) * H0; hips = no_mundo(k(HIPS, 1), k(HIPS, 2), hz)
    PEL = [(0, 0.0, -0.14, 0.0, 0), (4, 0.12, -0.15, 0.07, 8), (9, 0.26, -0.16, 0.0, 0), (29, 0.26, -0.16, 0.0, 0)]
    PER = [(0, -0.04, 0.14, 0.0, 0), (12, -0.04, 0.14, 0.0, 0), (15, -0.04, 0.14, 0.0, 20), (19, 0.04, 0.14, 0.05, 15), (24, 0.10, 0.14, 0.0, 0), (29, 0.10, 0.14, 0.0, 0)]
    peR = (k(PER, 1), k(PER, 2), k(PER, 3), k(PER, 4)); peL = (k(PEL, 1), k(PEL, 2), k(PEL, 3), k(PEL, 4))
    BOLA = [(0, 0.26, 0.0, PEITO_Z - 0.04), (5, 0.23, 0.0, PEITO_Z - 0.05), (SOLTA, 0.52, 0.0, PEITO_Z)]
    if f <= SOLTA: bola = no_mundo(k(BOLA, 1), k(BOLA, 2), k(BOLA, 3))
    else: t = (f - SOLTA) / FPS; bola = no_mundo(0.52 + 7.5 * ESC * t, 0.0, PEITO_Z + 0.9 * t - G * t * t / 2)
    if f <= SOLTA - 1:
        maoR = ('bola', (RIGHT * 0.8 - FWD * 0.55 - UP * 0.1).normalized(), (FWD + UP * 0.25).normalized())
        maoL = ('bola', (-RIGHT * 0.8 - FWD * 0.55 - UP * 0.1).normalized(), (FWD + UP * 0.25).normalized()); toca = ('Right', 'Left')
    else:
        sg = ss((f - SOLTA) / 4.0); s2 = ss((f - 20) / 9.0) if f > 20 else 0.0
        maoR = ('pos', no_mundo(0.56 - 0.28 * s2, 0.17 + 0.07 * sg, PEITO_Z - 0.03 - 0.2 * s2), (RIGHT * 0.7 - UP * 0.7))
        maoL = ('pos', no_mundo(0.56 - 0.28 * s2, -0.17 - 0.07 * sg, PEITO_Z - 0.03 - 0.2 * s2), (-RIGHT * 0.7 - UP * 0.7)); toca = ()
    return dict(hips=hips, yaw=0.0, inc=cr([(0, -6), (12, -10), (20, -8), (29, -6)], f), spine=(5, 5, 3), roll=0.0, olhar=FWD + UP * 0.05,
                peR=peR, peL=peL, maoR=maoR, maoL=maoL, bola=bola, toca=toca, dedos_pos=f >= SOLTA)
MOV['bq_passe_peito'] = dict(N=30, laco=False, f=mov_passe_peito, fotos=(0, 6, 10, 12, 15, 20, 29))

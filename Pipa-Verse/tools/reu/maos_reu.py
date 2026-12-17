# 2B-reu: pega da LINHA na mão fechada (pega de força). A linha passa por dentro da mão fechada, num "canal" entre a
# palma e os dedos dobrados (eixo do lado do indicador para o do mindinho, como quem segura um cabo fino); entra pelo
# buraco do mindinho e sai pelo vão polegar–indicador. Os dedos dobram até a PELE encostar na linha (medido na malha).
# Precisa de lib_reu.py carregada.
# a cauda dos ossos da 3ª falange no rig Genies tem comprimento ~0: a PONTA do dedo vem da MALHA (vértice da pele mais
# distante ao longo do dedo, medido no repouso, guardado no espaço do osso da 3ª falange)
def _pontas():
    zerar(); mods_medida(False); mav = malha_av(); mods_medida(True); out = {}
    for l in ("Left", "Right"):
        for d in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
            b3 = f"{l}Hand{d}3"; b2 = f"{l}Hand{d}2"; eixo = (P(b3) - P(b2)).normalized()
            best = None
            for o in AV:
                vs, ps = mav[o.name]; dn = DONO[o.name]
                for v, n in zip(vs, dn):
                    if n == b3:
                        s_ = (v - P(b3)).dot(eixo)
                        if best is None or s_ > best[0]: best = (s_, v)
            # ponta interna: recua 6 mm da pele da ponta (eixo do dedo)
            p = best[1] - eixo * 0.006
            out[(l, d)] = Wm(b3).inverted() @ p
    return out
_PONTAS = None
def PONTA(l, d):
    return Wm(f"{l}Hand{d}3") @ _PONTAS[(l, d)]
RC = 0.0045            # raio do canal (linha 1 mm + folga): os dedos fecham até aqui
def _canal_local(l):
    """centro e eixo do canal no espaço da mão (com a pose zerada nos dedos)"""
    Mh = Wm(l + "Hand"); inv = Mh.inverted(); R3 = Mh.to_3x3().normalized()
    ki, kp, km = P(l + "HandIndex1"), P(l + "HandPinky1"), P(l + "HandMiddle1")
    a = (kp - ki).normalized()
    y = R3 @ Vector((0, 1, 0)); pn = (R3 @ PALMA[l]).normalized()
    c = km + pn * PROF + y * AVANCO
    return inv @ c, (R3.inverted() @ a).normalized()
PROF, AVANCO = 0.016, 0.014
FIST0 = {"Index": (0, 0, 0), "Middle": (0, 0, 0), "Ring": (0, 0, 0), "Pinky": (0, 0, 0), "Thumb": ((0, 0, 0), (0, 0, 0), (0, 0, 0))}
POLEGAR = {"Right": ((20, 0, 30), (30, 0, 0), (24, 0, 0)), "Left": ((20, 0, -30), (30, 0, 0), (24, 0, 0))}   # punho_novo aprovado (luta)
def _dist_eixo(p, c, a):
    v = p - c; return (v - a * v.dot(a)).length
def fechar_no_canal(l, folga_pele=0.0095, lim=(0, 95, 100, 80)):
    """dobra cada dedo, junta por junta, até a próxima junta chegar a (RC + folga_pele) do eixo do canal.
    Devolve o dicionário de dedos (graus) — chamar com a mão em qualquer pose (ângulos são locais)."""
    D = {k: v for k, v in FIST0.items()}; D["Thumb"] = POLEGAR[l]
    dedos(l, D)
    cl_, al_ = CANAL[l]; Mh = Wm(l + "Hand"); c = Mh @ cl_; a = (Mh.to_3x3().normalized() @ al_).normalized()
    out = {"Thumb": POLEGAR[l]}
    for d in ("Index", "Middle", "Ring", "Pinky"):
        angs = [0.0, 0.0, 0.0]
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]
            # sem upd a cada grau: o ponto seguinte gira em volta do X LOCAL do osso (dobra do dedo)
            M = Wm(f"{l}Hand{d}{k}"); inv = M.inverted()
            pts = [P(f"{l}Hand{d}{j}") for j in range(k + 1, 4)] + [PONTA(l, d)]
            locs = [inv @ p for p in pts]
            ang = 0.0
            while ang < lim[k]:
                Rx = Matrix.Rotation(math.radians(ang), 4, 'X')
                if min(_dist_eixo(M @ (Rx @ v), c, a) for v in locs) <= RC + folga_pele: break
                ang += 1.0
            angs[k - 1] = ang; pb.matrix_basis = Euler((math.radians(ang), 0, 0)).to_matrix().to_4x4(); upd()
        out[d] = tuple(angs)
    return out
def canal_mundo(l):
    Mh = Wm(l + "Hand"); cl_, al_ = CANAL[l]
    return Mh @ cl_, (Mh.to_3x3().normalized() @ al_).normalized()

def mao_canal(l, C, e_t, polo, flex=0.0, desvio=0.0, iters=4):
    """põe a mão de modo que o CENTRO do canal fique em C e a SAÍDA do canal (lado do polegar/indicador, −eixo) aponte
    para e_t, com o pulso reto (dedos/metacarpo na direção do antebraço) + flexão/desvio pedidos (graus).
    Devolve a torção do antebraço (graus)."""
    cl_, al_ = CANAL[l]
    tw = 0.0
    zerar_braco(l)
    R3 = Wm(l + "Hand").to_3x3().normalized()
    pos = C - R3 @ cl_
    for _ in range(iters):
        for k in (1, 2, 3):
            b = G.pose.bones.get(f"{l}ForeArmTwist{k}Bind")
            if b: b.matrix_basis.identity()
        ik2(l + "Arm", l + "ForeArm", l + "Hand", pos, polo)
        y = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        # saída do canal (no espaço da mão) = −al_; quero R @ (−al_) ≈ e_t (perpendicular a y)
        e = (e_t - y * e_t.dot(y)).normalized()
        yl = Vector((0, 1, 0)); el = -al_; el = (el - yl * el.dot(yl)).normalized()
        Bl = Matrix((yl, el, yl.cross(el))).transposed(); Bt = Matrix((y, e, y.cross(e))).transposed()
        R3 = Bt @ Bl.inverted()
        if flex: R3 = Quaternion(e, math.radians(flex)).to_matrix() @ R3
        if desvio: R3 = Quaternion(y.cross(e).normalized(), math.radians(desvio)).to_matrix() @ R3
        Mh = Wm(l + "Hand"); Rn = R3.to_4x4(); Rn.translation = Mh.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh.to_scale().to_4d()))
        tw = repartir_torcao(l)
        c_now = Wm(l + "Hand") @ cl_
        pos = pos + (C - c_now)
    return tw
zerar()
_PONTAS = _pontas()
CANAL = {l: _canal_local(l) for l in ("Left", "Right")}

def folga_linha_mao(l, pts, raio=0.0005, mav=None):
    """menor distância da linha (eixo, pontos) à pele da mão l e quantos pontos ficam DENTRO da mão (≤ 0 = atravessa)"""
    bvh, _ = mao_bvh(l, mav)
    md = 9.0; dentro = 0
    for p in pts:
        loc, nrm, idx, dist = bvh.find_nearest(p, 0.2)
        if loc is None: continue
        s = (p - loc).dot(nrm)
        dd = dist if s >= 0 else -dist
        if dd - raio < 0: dentro += 1
        md = min(md, dd - raio)
    return md, dentro

# ---- canal medido na malha: com a mão fechada (dedos do punho aprovado da luta, um pouco abertos), procura no corte
# transversal do dedo médio o ponto ENVOLVIDO pela mão (raios em 4 direções batem na pele) com a maior folga da pele, e
# a direção da linha ao longo da largura da mão (indicador -> mindinho).
PUNHO_LINHA = {"Index": (80, 90, 60), "Middle": (82, 92, 60), "Ring": (84, 92, 60), "Pinky": (86, 92, 60)}
def achar_canal(l, D=None, passo=0.0008):
    zerar()
    D = D or dict(PUNHO_LINHA, Thumb=POLEGAR[l]); dedos(l, D)
    mods_medida(False); bvh, _ = mao_bvh(l); mods_medida(True)
    Mh = Wm(l + "Hand"); R3 = Mh.to_3x3().normalized()
    y = R3 @ Vector((0, 1, 0)); pn = (R3 @ PALMA[l]).normalized()
    ki, kp = P(l + "HandIndex1"), P(l + "HandPinky1"); a = (kp - ki); a = (a - y * a.dot(y)).normalized()
    km = P(l + "HandMiddle1"); b2 = a.cross(y).normalized()
    melhor = None
    for i in range(-10, 40):
        for j in range(-5, 40):
            q = km + y * (i * passo * 1.5) + pn * (j * passo * 1.5)
            if pn.dot(q - km) < 0: continue
            ok = True
            for dv in (y, -y, pn, -pn):
                h = bvh.ray_cast(q, dv, 0.06)
                if h[0] is None: ok = False; break
            if not ok: continue
            folga = 9.0
            for t in range(-12, 13):
                p = q + a * (t * 0.0025)
                loc, nrm, idx, dist = bvh.find_nearest(p, 0.05)
                if loc is None: continue
                if (p - loc).dot(nrm) < 0: dist = -dist
                folga = min(folga, dist)
            if melhor is None or folga > melhor[0]: melhor = (folga, q.copy())
    inv = Mh.inverted()
    folga, q = melhor
    return dict(D=D, c=list(inv @ q), a=list((R3.inverted() @ a).normalized()), folga_mm=folga * 1000)

# ---- presets dos dedos
ABERTA = {"Index": (6, 8, 5), "Middle": (8, 10, 6), "Ring": (10, 12, 7), "Pinky": (12, 14, 8), "Thumb": ((8, 0, 0), (8, 0, 0), (6, 0, 0))}
def _pele_dist(bvh, p):
    loc, nrm, idx, dist = bvh.find_nearest(p, 0.2)
    if loc is None: return 9.0
    return dist if (p - loc).dot(nrm) >= 0 else -dist

def achar_bola(l, R, iters=4):
    """mão l segura uma bola de raio R na palma: devolve dedos e centro da bola no espaço da mão.
    Dedos dobram junta a junta até a próxima junta chegar a R+8,5 mm do centro; o centro sobe/desce até a pele encostar."""
    zerar(); dedos(l, ABERTA)
    Mh = Wm(l + "Hand"); R3 = Mh.to_3x3().normalized(); y = R3 @ Vector((0, 1, 0)); pn = (R3 @ PALMA[l]).normalized()
    c = P(l + "Hand").lerp(P(l + "HandMiddle1"), 0.75) + pn * (R + 0.010)
    D = None
    for _ in range(iters):
        D = {"Thumb": ((25, 0, 25 if l == "Right" else -25), (25, 0, 0), (20, 0, 0))}
        dedos(l, dict(ABERTA, Thumb=D["Thumb"]))
        for d in ("Index", "Middle", "Ring", "Pinky"):
            angs = []
            for k in (1, 2, 3):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]
                M = Wm(f"{l}Hand{d}{k}"); inv = M.inverted()
                locs = [inv @ p for p in ([P(f"{l}Hand{d}{j}") for j in range(k + 1, 4)] + [PONTA(l, d)])]
                ang = 0.0
                while ang < 100:
                    Rx = Matrix.Rotation(math.radians(ang), 4, 'X')
                    if min((M @ (Rx @ v) - c).length for v in locs) <= R + 0.0085: break
                    ang += 1.0
                angs.append(ang); pb.matrix_basis = Euler((math.radians(ang), 0, 0)).to_matrix().to_4x4(); upd()
            D[d] = tuple(angs)
        mods_medida(False); bvh, _ = mao_bvh(l); mods_medida(True)
        # menor distância da superfície da bola à pele (amostras na esfera)
        dmin = 9.0
        for i in range(200):
            z = 1 - 2 * (i + 0.5) / 200; r = math.sqrt(1 - z * z); a = i * 2.39996
            p = c + Vector((r * math.cos(a), r * math.sin(a), z)) * R
            dmin = min(dmin, _pele_dist(bvh, p))
        c = c + pn * (0.0004 - dmin) * 0.9
    inv = Wm(l + "Hand").inverted()
    return dict(D=D, c=list(inv @ c), folga_mm=dmin * 1000)

def _cadeia_polegar(l, e1, e2, e3):
    """ponta do polegar (cauda do Thumb3) para os ângulos dados, sem atualizar a cena"""
    n1, n2, n3 = (f"{l}HandThumb{k}" for k in (1, 2, 3))
    M1r, M2r, M3r = TH_R[l]
    R = lambda e: Euler(tuple(math.radians(v) for v in e)).to_matrix().to_4x4()
    M1 = M1r @ R(e1); M2 = M1 @ (M1r.inverted() @ M2r) @ R(e2); M3 = M2 @ (M2r.inverted() @ M3r) @ R(e3)
    return M3 @ TH_T[l], M3
def achar_pinca(l="Right"):
    """pinça para girar o réu: médio/anelar/mínimo fechados, indicador meio dobrado, a POLPA do polegar contra a polpa do
    indicador com o vão da linha (1–1,5 mm). Busca em grade do polegar (pela cadeia de ossos) e afina na malha."""
    global TH_R, TH_T
    zerar()
    base = {"Index": (38, 42, 22), "Middle": (78, 88, 58), "Ring": (80, 88, 58), "Pinky": (82, 88, 58), "Thumb": ((0, 0, 0),) * 3}
    dedos(l, base)
    TH_R = {l: tuple(Wm(f"{l}HandThumb{k}").copy() for k in (1, 2, 3))}
    TH_T = {l: TH_R[l][2].inverted() @ PONTA(l, "Thumb")}
    Mi3 = Wm(f"{l}HandIndex3"); pi3 = Mi3.translation.lerp(T(f"{l}HandIndex3"), 0.45)
    pn = (Wm(l + "Hand").to_3x3().normalized() @ PALMA[l]).normalized()
    alvo = pi3 + pn * 0.012                                    # polpa do indicador, do lado da palma
    s = 1 if l == "Right" else -1
    melhor = None
    for x1 in range(-30, 61, 10):
        for z1 in range(-40, 71, 10):
            for y1 in (-30, -15, 0, 15, 30):
                for x2 in range(0, 51, 10):
                    x3 = x2 * 0.8
                    p, M3 = _cadeia_polegar(l, (x1, y1, z1 * s), (x2, 0, 0), (x3, 0, 0))
                    d = (p - alvo).length + 0.002 * (abs(y1) / 10 + abs(x2) / 20)
                    if melhor is None or d < melhor[0]: melhor = (d, (x1, y1, z1 * s), (x2, 0, 0), (x3, 0, 0))
    D = dict(base); D["Thumb"] = melhor[1:]
    # afina na malha: recua a ponta do polegar (dobra do Thumb2/3) até o vão polegar–indicador ficar 1,2 mm
    def vao(D):
        dedos(l, D); mods_medida(False); mav = malha_av(); mods_medida(True)
        bt, vt = mao_bvh(l, mav, (l + "HandThumb2", l + "HandThumb3")); bi, vi = mao_bvh(l, mav, (l + "HandIndex2", l + "HandIndex3"))
        md = 9.0; par = None
        for p in vt:
            loc, nrm, idx, dist = bi.find_nearest(p, 0.05)
            if loc is None: continue
            dd = dist if (p - loc).dot(nrm) >= 0 else -dist
            if dd < md: md = dd; par = (p, loc)
        return md, par
    escala = 1.0
    for _ in range(14):
        md, par = vao(D)
        if 0.0020 <= md <= 0.0025: break
        escala *= (0.95 if md < 0.0020 else 1.03)
        t = melhor[1:]
        D["Thumb"] = ((t[0][0] * escala, t[0][1], t[0][2]), (t[1][0] * escala, 0, 0), (t[2][0] * escala, 0, 0))
    md, par = vao(D)
    inv = Wm(l + "Hand").inverted()
    pinca = (par[0] + par[1]) / 2 if par else alvo
    return dict(D=D, p=list(inv @ pinca), vao_mm=md * 1000, dist_busca_mm=melhor[0] * 1000)

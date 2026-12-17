def predio_comum(q, x0, x1, y0, y1, andares, lados, cor, colecao):
    """Prédio comum (2–10 andares): corpo, janelas, térreo comercial, sacadas, cobertura, escada de agarrar e interior (se sorteado)."""
    PRED_N[0] += 1; nome = f"Predio_Q{q}_{PRED_N[0]:03d}"
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    X0, X1, Y0, Y1 = x0 - cx, x1 - cx, y0 - cy, y1 - cy
    e = empty(nome, (cx, cy, ALT_CALCADA), colecao)
    H = H_TERREO + H_PISO * (andares - 1)
    telha = andares <= 3 and random.random() < 0.45
    pm = M[cor]
    interior = slot_interior(cx, cy, x0, x1, y0, y1, lados, andares)      # (nome, lado_frente) ou None
    if interior: telha = False
    def centro_lado(l):
        Lw = (X1 - X0) if l in "SN" else (Y1 - Y0); u0_ = X0 if l in "SN" else Y0
        return [u0_ + Lw / 2] if l in lados else []
    esc = None
    if not telha and (andares >= 4 or random.random() < 0.5):
        esc = escolhe_escada(lados, X0, X1, Y0, Y1, cx, cy, 0.0, centro_lado, evitar_lado=(interior[1] if interior else None))
    def perto(l, u, d=1.1): return bool(esc) and esc[0] == l and abs(u - esc[1]) < d
    # ---- corpo
    m = Malha()
    if interior:
        m.box(X0, X1, Y0, Y1, H_TERREO, H, 0, topo=False, fundo=True)            # andares de cima; teto da loja embaixo
        terreo_com_vaos(m, interior[1], X0, X1, Y0, Y1, 0)
    else:
        m.box(X0, X1, Y0, Y1, 0, H, 0, topo=telha)
    if not telha:
        m.quad_z(X0, X1, Y0, Y1, H + 0.001, 1)
        platibanda(m, X0, X1, Y0, Y1, H, H_PLATIBANDA, 0, esc)
    m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
    if esc: poe_escada(esc, X0, X1, Y0, Y1, H, colecao, e, 0.0)
    # ---- fachadas
    mj = Malha(); comercio = Malha(); told = Malha(); sac = Malha()
    tem_sacada = andares >= 4 and random.random() < 0.45
    mi_esq = 0 if random.random() < 0.7 else 2
    for lado in "SNOL":
        L = (X1 - X0) if lado in "SN" else (Y1 - Y0)
        u0 = X0 if lado in "SN" else Y0
        n = max(1, int((L - 1.2) / 2.3)); passo = L / n
        rua = lado in lados
        for a in range(andares):
            if a == 0:
                if interior and lado == interior[1]:
                    continue                                   # frente da loja com interior: vãos reais (terreo_com_vaos)
                if rua:
                    nv = max(1, int(L / 4.5)); pv = L / nv
                    um = u0 + L / 2
                    for k in range(nv):
                        u = u0 + pv * (k + 0.5); w = pv - 0.8
                        if perto(lado, u, w / 2 + 0.8): continue
                        if abs(u - um) < (w / 2 + 0.9):
                            for uu, ww in ((um - 0.9 - (um - 0.9 - (u - w / 2)) / 2, um - 0.9 - (u - w / 2)), (um + 0.9 + ((u + w / 2) - um - 0.9) / 2, (u + w / 2) - um - 0.9)):
                                if ww > 0.8: janela(comercio, lado, uu, 0.5, ww, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                            continue
                        janela(comercio, lado, u, 0.5, w, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                        if random.random() < 0.6: toldo(told, lado, u, w, X0, X1, Y0, Y1)
                    nome_p = "AbGLB_porta_predio" if andares >= 4 else "AbGLB_porta_loja"
                    if ref_mesh(nome_p):
                        px_, py_ = ponto_lado(lado, um, X0, X1, Y0, Y1, 0.06)
                        instancia("Porta", ref_mesh(nome_p), colecao, (px_, py_, 0.0), ROT[lado], 1.0, e)
                        for sgn in (-1, 1):
                            pl = ref_mesh(random.choice(["PlantaGLB_dypsis", "PlantaGLB_strelitzia_lite", "PlantaGLB_yucca_lite"]))
                            if pl and random.random() < 0.5 and not perto(lado, um + sgn * 1.3, 0.9):
                                vx, vy = ponto_lado(lado, um + sgn * 1.3, X0, X1, Y0, Y1, 0.55)
                                instancia("Vaso", pl, colecao, (vx, vy, 0.0), random.uniform(0, 6.28), 0.9, e)
                else:
                    for k in range(n):
                        u = u0 + passo * (k + 0.5)
                        if perto(lado, u): continue
                        if interior: continue                          # paredes laterais da loja: cegas por dentro
                        janela(mj, lado, u, 1.3, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)
            else:
                z = H_TERREO + H_PISO * (a - 1)
                for k in range(n):
                    u = u0 + passo * (k + 0.5)
                    if perto(lado, u, 1.1 if not tem_sacada else 1.9): continue
                    if tem_sacada and rua and k % 2 == 0 and passo > 2.6:
                        janela(mj, lado, u, z + 0.05, 1.4, 2.2, X0, X1, Y0, Y1, mi_esq, 1, peit=False)
                        sacada(sac, lado, u, z, min(2.4, passo - 0.3), X0, X1, Y0, Y1)
                    else:
                        janela(mj, lado, u, z + 1.0, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)
    mj.objeto("Janelas", [M["esquadria"], M["vidro"], M["esquadria_escura"]], colecao, pai=e)
    comercio.objeto("Terreo_lojas", [M["esquadria"], M["vidro_claro"], M["esquadria_escura"], M["porta"]], colecao, pai=e)
    told.objeto("Toldos", [M[f"toldo{random.randrange(6)}"]], colecao, pai=e)
    sac.objeto("Sacadas", [M["concreto"], M["metal"]], colecao, pai=e)
    if interior: monta_interior(interior[0], interior[1], X0, X1, Y0, Y1, colecao, e, pm)
    # ---- cobertura
    if telha:
        telhado(X0, X1, Y0, Y1, H, colecao, e)
    else:
        mk = Malha(); w = min(3.5, (X1 - X0) * 0.35); d = min(3.5, (Y1 - Y0) * 0.35)
        ocupados = []
        if esc:
            gx, gy = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, -1.2); ocupados.append((gx - 1.3, gx + 1.3, gy - 1.3, gy + 1.3))
        for _ in range(30):
            kx = random.uniform(X0 + 1.0, X1 - 1.0 - w); ky = random.uniform(Y0 + 1.0, Y1 - 1.0 - d)
            if all(not (a_ - w < kx < b_ and c_ - d < ky < d_) for a_, b_, c_, d_ in ocupados): break
        mk.box(kx, kx + w, ky, ky + d, H, H + 2.6, 0)
        mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
        ocupados.append((kx, kx + w, ky, ky + d))
        caixa_glb(colecao, e, H, ocupados, X0, X1, Y0, Y1)
    marca(ocup, x0, x1, y0, y1)
    e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
    if interior: e["interior"] = interior[0]
    return e

# ---------------------------------------------------------------- peças comuns de fachada
def toldo(told, lado, u, w, X0, X1, Y0, Y1):
    zt0, zt1 = 3.55, 3.95; sai = 1.1; mi = 0
    if lado == "S": told.quad((u - w / 2, Y0 - sai, zt0), (u + w / 2, Y0 - sai, zt0), (u + w / 2, Y0, zt1), (u - w / 2, Y0, zt1), mi)
    elif lado == "N": told.quad((u + w / 2, Y1 + sai, zt0), (u - w / 2, Y1 + sai, zt0), (u - w / 2, Y1, zt1), (u + w / 2, Y1, zt1), mi)
    elif lado == "O": told.quad((X0 - sai, u + w / 2, zt0), (X0 - sai, u - w / 2, zt0), (X0, u - w / 2, zt1), (X0, u + w / 2, zt1), mi)
    else: told.quad((X1 + sai, u - w / 2, zt0), (X1 + sai, u + w / 2, zt0), (X1, u + w / 2, zt1), (X1, u - w / 2, zt1), mi)

def sacada(sac, lado, u, z, ws, X0, X1, Y0, Y1):
    d = 1.2
    if lado == "S": sac.box(u - ws / 2, u + ws / 2, Y0 - d, Y0, z - 0.15, z, 0); sac.box(u - ws / 2, u + ws / 2, Y0 - d, Y0 - d + 0.05, z, z + 1.05, 1); sac.box(u - ws / 2, u - ws / 2 + 0.05, Y0 - d, Y0, z, z + 1.05, 1); sac.box(u + ws / 2 - 0.05, u + ws / 2, Y0 - d, Y0, z, z + 1.05, 1)
    elif lado == "N": sac.box(u - ws / 2, u + ws / 2, Y1, Y1 + d, z - 0.15, z, 0); sac.box(u - ws / 2, u + ws / 2, Y1 + d - 0.05, Y1 + d, z, z + 1.05, 1); sac.box(u - ws / 2, u - ws / 2 + 0.05, Y1, Y1 + d, z, z + 1.05, 1); sac.box(u + ws / 2 - 0.05, u + ws / 2, Y1, Y1 + d, z, z + 1.05, 1)
    elif lado == "O": sac.box(X0 - d, X0, u - ws / 2, u + ws / 2, z - 0.15, z, 0); sac.box(X0 - d, X0 - d + 0.05, u - ws / 2, u + ws / 2, z, z + 1.05, 1); sac.box(X0 - d, X0, u - ws / 2, u - ws / 2 + 0.05, z, z + 1.05, 1); sac.box(X0 - d, X0, u + ws / 2 - 0.05, u + ws / 2, z, z + 1.05, 1)
    else: sac.box(X1, X1 + d, u - ws / 2, u + ws / 2, z - 0.15, z, 0); sac.box(X1 + d - 0.05, X1 + d, u - ws / 2, u + ws / 2, z, z + 1.05, 1); sac.box(X1, X1 + d, u - ws / 2, u - ws / 2 + 0.05, z, z + 1.05, 1); sac.box(X1, X1 + d, u + ws / 2 - 0.05, u + ws / 2, z, z + 1.05, 1)

def telhado(X0, X1, Y0, Y1, H, colecao, e):
    mt = Malha(); b = 0.6; zr = H; L_, W_ = (X1 - X0), (Y1 - Y0)
    hr = min(L_, W_) * 0.32
    A, B, C, D = (X0 - b, Y0 - b, zr), (X1 + b, Y0 - b, zr), (X1 + b, Y1 + b, zr), (X0 - b, Y1 + b, zr)
    if L_ >= W_:
        R0, R1 = (X0 + W_ / 2, (Y0 + Y1) / 2, zr + hr), (X1 - W_ / 2, (Y0 + Y1) / 2, zr + hr)
        mt.quad(A, B, R1, R0, 0); mt.quad(C, D, R0, R1, 0); mt.tri(B, C, R1, 0); mt.tri(D, A, R0, 0)
    else:
        R0, R1 = ((X0 + X1) / 2, Y0 + L_ / 2, zr + hr), ((X0 + X1) / 2, Y1 - L_ / 2, zr + hr)
        mt.quad(B, C, R1, R0, 0); mt.quad(D, A, R0, R1, 0); mt.tri(A, B, R0, 0); mt.tri(C, D, R1, 0)
    mt.quad(D, C, B, A, 1)
    mt.objeto("Telhado", [M["telha"], M["concreto"]], colecao, pai=e)

def platibanda(m, X0, X1, Y0, Y1, H, hp, mi, esc, t_=0.2):
    """Mureta da cobertura; com escada de agarrar, vão de 0,62 m no eixo da escada."""
    for lado in "SNOL":
        if lado in "SN":
            ya, yb = (Y0, Y0 + t_) if lado == "S" else (Y1 - t_, Y1); pecas = [(X0, X1)]
        else:
            xa, xb = (X0, X0 + t_) if lado == "O" else (X1 - t_, X1); pecas = [(Y0 + t_, Y1 - t_)]
        if esc and esc[0] == lado:
            a, b = pecas[0]; pecas = [(a, esc[1] - 0.31), (esc[1] + 0.31, b)]
        for a, b in pecas:
            if b - a < 0.05: continue
            if lado in "SN": m.box(a, b, ya, yb, H, H + hp, mi)
            else: m.box(xa, xb, a, b, H, H + hp, mi)

# ---------------------------------------------------------------- escadas de agarrar
def escolhe_escada(lados, X0, X1, Y0, Y1, cx, cy, fora, evitar_u=None, evitar_lado=None, larg_livre=0.7):
    """Lado + posição da escada com 2 m livres na frente (cai para 1,2 m). Prefere lado sem rua."""
    for prof in (2.0, 1.2):
        for lado in sorted("SNOL", key=lambda l: (l == evitar_lado, l in lados, random.random())):
            if lado == evitar_lado: continue
            Lw = (X1 - X0) if lado in "SN" else (Y1 - Y0)
            if Lw < 4: continue
            u0 = X0 if lado in "SN" else Y0
            for frac in random.sample([0.2, 0.8, 0.33, 0.67, 0.12, 0.88], 6):
                u = u0 + Lw * frac
                if u - u0 < 1.2 or u0 + Lw - u < 1.2: continue
                if evitar_u and any(abs(u - v) < 1.3 for v in evitar_u(lado)): continue
                ax, ay = ponto_lado(lado, u, X0, X1, Y0, Y1, fora + 0.3); bx, by = ponto_lado(lado, u, X0, X1, Y0, Y1, fora + prof)
                if lado in "SN": zx0, zx1, zy0, zy1 = cx + u - larg_livre, cx + u + larg_livre, cy + min(ay, by), cy + max(ay, by)
                else: zx0, zx1, zy0, zy1 = cx + min(ax, bx), cx + max(ax, bx), cy + u - larg_livre, cy + u + larg_livre
                if vazio(rua_mask, zx0, zx1, zy0, zy1) and vazio(ocup, zx0, zx1, zy0, zy1):
                    marca(ocup, zx0, zx1, zy0, zy1)
                    return (lado, u)
    ESC_FALHAS.append((round(cx, 1), round(cy, 1)))
    return None
ESC_FALHAS = []

def poe_escada(esc, X0, X1, Y0, Y1, H, colecao, e, fora):
    me_e = malha_escada_mao(H)
    if not me_e: return None
    ex, ey = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, fora)
    ob = instancia("EscadaMao", me_e, colecao, (ex, ey, 0.0), ROT[esc[0]], 1.0, e)
    ob["escada_mao"] = json.dumps(dict(lado=esc[0], topo=round(H + ALT_CALCADA, 3), chao=ALT_CALCADA, passo=0.25, afasta=0.18, meia_largura=0.22, vao_mureta=0.62))
    return ob

ESC_MAO = {}
def malha_escada_mao(H):
    """Escada de agarrar de altura H feita da malha de referência EscadaMao_4089 (8,58 m): montantes esticados,
    pé no chão, topo rente à laje, e o trecho de degraus+suportes repetido a cada 7,5 m (degrau 0,25 m, suporte 1,5 m)."""
    k = round(H, 2)
    if k in ESC_MAO: return ESC_MAO[k]
    src = bpy.data.meshes.get("EscadaMao_ref")
    if src is None: return None
    TOP, BASE, PX, PAREDE, P = 17.58, 9.0, -11.3851786, -52.391, 7.5
    V0 = [(v.co.x - PX, v.co.y - PAREDE, v.co.z) for v in src.vertices]
    V, F, MI = [], [], []
    def add(poly, fz):
        idx = []
        for i in poly.vertices:
            x, y, z = V0[i]; V.append((x, y, fz(z))); idx.append(len(V) - 1)
        F.append(tuple(idx)); MI.append(poly.material_index)
    for p in src.polygons:
        zs = [V0[i][2] for i in p.vertices]; c = sum(zs) / len(zs)
        if max(zs) - min(zs) > 2:                                   # montantes: pé no chão, topo na laje
            add(p, lambda z: (z - BASE) if z < BASE + 0.05 else (z - TOP + H))
        elif c < BASE + 0.2:                                        # sapata do pé
            add(p, lambda z: z - BASE)
        elif c > TOP - 0.2:                                         # arremate do topo
            add(p, lambda z: z - TOP + H)
        elif c > TOP - 0.2 - P:                                     # trecho periódico
            for j in range(int(H / P) + 2):
                dz = -TOP + H - j * P
                if min(zs) + dz < 0.2: continue
                add(p, lambda z, dz=dz: z + dz)
    me = bpy.data.meshes.new(f"EscadaMao_H{k:.2f}"); me.from_pydata(V, [], F)
    for m_ in src.materials: me.materials.append(m_)
    me.polygons.foreach_set("material_index", MI); me.validate(); me.update()
    ESC_MAO[k] = me; return me

# ---------------------------------------------------------------- torres
def torre(t, q, colecao):
    PRED_N[0] += 1
    x0, x1, y0, y1 = t["x0"], t["x1"], t["y0"], t["y1"]; andares = t["andares"]; est = t["estilo"]
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2; X0, X1, Y0, Y1 = x0 - cx, x1 - cx, y0 - cy, y1 - cy
    e = empty(f"Torre_{t['nome']}", (cx, cy, ALT_CALCADA), colecao)
    hp = 3.3; H = H_TERREO + hp * (andares - 1); HP = 1.2
    lados = lados_rua(x0, x1, y0, y1)
    FAIXA = 0.15                                   # faixa de parede lisa atrás da escada (cobre vidros e montantes)
    if est == "redonda":
        torre_redonda(t, X0, X1, Y0, Y1, cx, cy, H, hp, andares, lados, colecao, e)
        marca(ocup, x0, x1, y0, y1)
        e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares, redonda=True))
        return e
    # posições a evitar: pilastras (a cada 6 m) e meio da fachada (porta)
    def evitar(l):
        L = (X1 - X0) if l in "SN" else (Y1 - Y0); u0 = X0 if l in "SN" else Y0
        r = [u0 + L / 2]
        if est in ("bege_bandas", "vidro_cinza"):
            n = max(1, int(L / 6.0)); r += [u0 + L * k / n for k in range(1, n)]
        return r
    esc = escolhe_escada(lados, X0, X1, Y0, Y1, cx, cy, FAIXA + 1.5, evitar)    # 1,5 m = marquise
    def perto(l, u, d=0.95): return bool(esc) and esc[0] == l and abs(u - esc[1]) < d
    if est == "vidro_escuro":
        pm = M["cinza_torre"]
        m = Malha(); m.box(X0, X1, Y0, Y1, 0, H, 1, topo=False); m.quad_z(X0, X1, Y0, Y1, H, 0)
        platibanda(m, X0, X1, Y0, Y1, H, HP, 2, esc)
        m.objeto("Corpo", [M["laje"], M["vidro_escuro"], pm], colecao, pai=e)
        mg = Malha()
        for a in range(andares + 1):
            z = H_TERREO + hp * (a - 1) if a >= 1 else 0
            mg.box(X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, z - 0.02, z + 0.12, 0, fundo=True)
        for lado in "SNOL":
            L = (X1 - X0) if lado in "SN" else (Y1 - Y0); n = max(2, int(L / 2.4))
            for k in range(1, n):
                u = (X0 if lado in "SN" else Y0) + L * k / n
                if lado == "S": mg.box(u - 0.05, u + 0.05, Y0 - 0.06, Y0, 0, H, 0)
                elif lado == "N": mg.box(u - 0.05, u + 0.05, Y1, Y1 + 0.06, 0, H, 0)
                elif lado == "O": mg.box(X0 - 0.06, X0, u - 0.05, u + 0.05, 0, H, 0)
                else: mg.box(X1, X1 + 0.06, u - 0.05, u + 0.05, 0, H, 0)
        mg.objeto("Montantes", [M["esquadria"]], colecao, pai=e)
    else:
        pm = {"bege_bandas": M["bege_torre"], "vidro_cinza": M["cinza_torre"], "cinza_janelas": M["cinza_torre"]}[est]
        m = Malha(); m.box(X0, X1, Y0, Y1, 0, H, 0, topo=False); m.quad_z(X0, X1, Y0, Y1, H, 1)
        platibanda(m, X0, X1, Y0, Y1, H, HP, 0, esc)
        m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
        mj = Malha()
        for lado in "SNOL":
            L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0
            if est == "cinza_janelas":
                n = max(1, int((L - 1.0) / 2.0)); passo = L / n
                for a in range(1, andares):
                    z = H_TERREO + hp * (a - 1) + 0.9
                    for k in range(n):
                        u = u0 + passo * (k + 0.5)
                        if not perto(lado, u, 1.4): janela(mj, lado, u, z, 1.3, 1.6, X0, X1, Y0, Y1, 0, 1)
            else:
                for a in range(1, andares):
                    z = H_TERREO + hp * (a - 1) + 0.9; h = 1.7
                    ya, yb = Y0 - 0.02, Y1 + 0.02; xa, xb = X0 - 0.02, X1 + 0.02
                    if lado == "S": mj.quad((X0 + 0.5, ya, z), (X1 - 0.5, ya, z), (X1 - 0.5, ya, z + h), (X0 + 0.5, ya, z + h), 1)
                    elif lado == "N": mj.quad((X1 - 0.5, yb, z), (X0 + 0.5, yb, z), (X0 + 0.5, yb, z + h), (X1 - 0.5, yb, z + h), 1)
                    elif lado == "O": mj.quad((xa, Y1 - 0.5, z), (xa, Y0 + 0.5, z), (xa, Y0 + 0.5, z + h), (xa, Y1 - 0.5, z + h), 1)
                    else: mj.quad((xb, Y0 + 0.5, z), (xb, Y1 - 0.5, z), (xb, Y1 - 0.5, z + h), (xb, Y0 + 0.5, z + h), 1)
                n = max(1, int(L / 6.0))
                for k in range(1, n):
                    u = u0 + L * k / n
                    if lado == "S": mj.box(u - 0.25, u + 0.25, Y0 - 0.3, Y0, 0, H + HP, 0)
                    elif lado == "N": mj.box(u - 0.25, u + 0.25, Y1, Y1 + 0.3, 0, H + HP, 0)
                    elif lado == "O": mj.box(X0 - 0.3, X0, u - 0.25, u + 0.25, 0, H + HP, 0)
                    else: mj.box(X1, X1 + 0.3, u - 0.25, u + 0.25, 0, H + HP, 0)
        mj.objeto("Janelas", [pm, M["vidro"], M["esquadria"]], colecao, pai=e)
    # térreo comercial
    com = Malha()
    for lado in "SNOL":
        if lado not in lados: continue
        L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0
        nv = max(1, int(L / 5.0)); pv = L / nv
        for k in range(nv):
            u = u0 + pv * (k + 0.5)
            if perto(lado, u, (pv - 1.0) / 2 + 0.9): continue
            janela(com, lado, u, 0.4, pv - 1.0, 3.2, X0, X1, Y0, Y1, 2, 1, peit=False)
    com.objeto("Terreo_lojas", [M["esquadria"], M["vidro_claro"], M["esquadria_escura"]], colecao, pai=e)
    # marquise (cortada na escada) + faixa lisa + escada
    mq = Malha(); d = 1.5
    tiras = {"S": (X0 - d, X1 + d, Y0 - d, Y0), "N": (X0 - d, X1 + d, Y1, Y1 + d), "O": (X0 - d, X0, Y0, Y1), "L": (X1, X1 + d, Y0, Y1)}
    for l, (a, b, c, dd) in tiras.items():
        if esc and esc[0] == l:
            u = esc[1]
            if l in "SN": pecas = [(a, b, c, dd, u)]
            else: pecas = [(a, b, c, dd, u)]
            for a_, b_, c_, d_, u_ in pecas:
                if l in "SN":
                    mq.box(a_, u_ - 0.8, c_, d_, H_TERREO - 0.25, H_TERREO, 0, fundo=True); mq.box(u_ + 0.8, b_, c_, d_, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
                else:
                    mq.box(a_, b_, c_, u_ - 0.8, H_TERREO - 0.25, H_TERREO, 0, fundo=True); mq.box(a_, b_, u_ + 0.8, d_, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
        else:
            mq.box(a, b, c, dd, H_TERREO - 0.25, H_TERREO, 0, fundo=True)
    if esc:
        l, u = esc
        if l == "S": mq.box(u - 0.75, u + 0.75, Y0 - FAIXA, Y0, 0, H, 1)
        elif l == "N": mq.box(u - 0.75, u + 0.75, Y1, Y1 + FAIXA, 0, H, 1)
        elif l == "O": mq.box(X0 - FAIXA, X0, u - 0.75, u + 0.75, 0, H, 1)
        else: mq.box(X1, X1 + FAIXA, u - 0.75, u + 0.75, 0, H, 1)
        poe_escada(esc, X0, X1, Y0, Y1, H, colecao, e, FAIXA)
    mq.objeto("Marquise", [M["concreto"], pm], colecao, pai=e)
    kw, kd = min(6, (X1 - X0) * 0.4), min(5, (Y1 - Y0) * 0.4)
    ocupados = []
    if esc:
        gx, gy = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, -1.2); ocupados.append((gx - 1.3, gx + 1.3, gy - 1.3, gy + 1.3))
    for kx0, ky0 in ((X0 + 1.5, Y0 + 1.5), (X1 - 1.5 - kw, Y1 - 1.5 - kd), (X0 + 1.5, Y1 - 1.5 - kd), (X1 - 1.5 - kw, Y0 + 1.5)):
        if all(not (a_ - kw < kx0 < b_ and c_ - kd < ky0 < d_) for a_, b_, c_, d_ in ocupados): break
    mk = Malha(); mk.box(kx0, kx0 + kw, ky0, ky0 + kd, H, H + 3.0, 0)
    mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
    ocupados.append((kx0, kx0 + kw, ky0, ky0 + kd))
    caixa_glb(colecao, e, H, ocupados, X0, X1, Y0, Y1)
    marca(ocup, x0, x1, y0, y1)
    e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares))
    return e

def torre_redonda(t, X0, X1, Y0, Y1, cx, cy, H, hp, andares, lados, colecao, e):
    r = min(X1 - X0, Y1 - Y0) / 2; n = 28
    # escada num dos 4 pontos cardeais: faixa plana de 2,5 m tangente ao cilindro, até r + 0,65 (passa a base comercial)
    FX = r + 0.65
    esc = escolhe_escada(lados, -FX, FX, -FX, FX, cx, cy, 0.0, lambda l: [])
    ang = {"S": -math.pi / 2, "N": math.pi / 2, "O": math.pi, "L": 0.0}
    def rot(x, y, l):        # do quadro "S" (escada em -Y) para o lado l
        a = ang[l] + math.pi / 2; c, s = math.cos(a), math.sin(a); return (x * c - y * s, x * s + y * c)
    def caixa_rot(m, xa, xb, ya, yb, za, zb, mi, l):
        cs = [rot(x, y, l) for x in (xa, xb) for y in (ya, yb)]
        m.box(min(p[0] for p in cs), max(p[0] for p in cs), min(p[1] for p in cs), max(p[1] for p in cs), za, zb, mi)
    m = Malha(); m.cil(0, 0, 0, H, r, r, n, 0, topo=False)
    m.cil(0, 0, H - 0.02, H - 0.01, r, r, n, 3, topo=True)                         # laje
    # mureta em segmentos; com escada, tira os segmentos no eixo e fecha com 2 peças deixando 0,62 m
    fase = (ang[esc[0]] - math.pi / n) if esc else 0.0
    for i in range(n):
        a0 = fase + 2 * math.pi * i / n; a1 = fase + 2 * math.pi * (i + 1) / n
        if esc and i == 0: continue
        p0 = (r * math.cos(a0), r * math.sin(a0)); p1 = (r * math.cos(a1), r * math.sin(a1))
        m.quad((p0[0], p0[1], H), (p1[0], p1[1], H), (p1[0], p1[1], H + 1.0), (p0[0], p0[1], H + 1.0), 0)
        q0 = (p0[0] * 0.97, p0[1] * 0.97); q1 = (p1[0] * 0.97, p1[1] * 0.97)
        m.quad((q1[0], q1[1], H), (q0[0], q0[1], H), (q0[0], q0[1], H + 1.0), (q1[0], q1[1], H + 1.0), 0)
        m.quad((p0[0], p0[1], H + 1.0), (p1[0], p1[1], H + 1.0), (q1[0], q1[1], H + 1.0), (q0[0], q0[1], H + 1.0), 0)
    m.cil(0, 0, 0, H_TERREO + 0.4, r + 0.6, r + 0.6, n, 2, topo=True)
    if esc:
        l = esc[0]; meia = r * math.sin(math.pi / n) + 0.15
        caixa_rot(m, -meia, meia, -FX, -(r - 0.6), 0, H, 2, l)                    # faixa lisa
        caixa_rot(m, -meia, -0.31, -FX, -(r - 0.6), H, H + 1.0, 2, l)              # mureta com vão de 0,62
        caixa_rot(m, 0.31, meia, -FX, -(r - 0.6), H, H + 1.0, 2, l)
    m.objeto("Corpo", [M["bege_torre"], M["vidro"], M["concreto"], M["laje"]], colecao, pai=e)
    mb = Malha()
    for a in range(1, andares):
        z = H_TERREO + hp * (a - 1) + 0.9
        mb.cil(0, 0, z, z + 1.6, r + 0.04, r + 0.04, n, 0, topo=False)
        mb.cil(0, 0, z + 1.6, z + 1.9, r + 0.12, r + 0.12, n, 1, topo=True, fundo=True)
    mb.objeto("Janelas_faixas", [M["vidro"], M["verde_torre"]], colecao, pai=e)
    mt = Malha(); r2 = r * 0.6
    mt.cil(0, 0, H, H + 4.0, r2, r2, 20, 0, topo=False)
    mt.cil(0, 0, H + 1.5, H + 3.2, r2 + 0.05, r2 + 0.05, 20, 2, topo=False)
    prev = None; nn = 20
    for k in range(7):
        an = (k / 6) * math.pi / 2; rr = r2 * math.cos(an); zz = H + 4.0 + r2 * 0.9 * math.sin(an)
        ring = [(rr * math.cos(2 * math.pi * i / nn), rr * math.sin(2 * math.pi * i / nn), zz) for i in range(nn)]
        if prev is not None:
            for i in range(nn):
                j = (i + 1) % nn
                if rr > 0.01: mt.quad(prev[i], prev[j], ring[j], ring[i], 1)
                else: mt.tri(prev[i], prev[j], (0, 0, zz), 1)
        prev = ring
    mt.objeto("Coroamento_cupula", [M["bege_torre"], M["cupula"], M["vidro"]], colecao, pai=e)
    if esc:
        px_, py_ = rot(0, -FX, esc[0])
        me_e = malha_escada_mao(H)
        ob = instancia("EscadaMao", me_e, colecao, (px_, py_, 0.0), ROT[esc[0]], 1.0, e)
        ob["escada_mao"] = json.dumps(dict(lado=esc[0], topo=round(H + ALT_CALCADA, 3), chao=ALT_CALCADA, passo=0.25, afasta=0.18, meia_largura=0.22, vao_mureta=0.62))

# ---------------------------------------------------------------- interiores
INT_SLOTS = ["LojaPipas", "LojaRoupas", "Lanchonete", "Oficina", "SedeLinhaFrente"]
INT_FEITOS = {}
AV_X0, AV_X1 = -10.92, 7.28      # meio-fio da avenida central
def slot_interior(cx, cy, x0, x1, y0, y1, lados, andares):
    W, D = x1 - x0, y1 - y0
    if W < 9 or D < 9: return None
    frente_av = None
    if "L" in lados and abs(x1 - (AV_X0 - CALCADA)) < 0.6: frente_av = "L"
    if "O" in lados and abs(x0 - (AV_X1 + CALCADA)) < 0.6: frente_av = "O"
    def ok(n): return n not in INT_FEITOS
    if ok("LojaPipas") and frente_av and 30 < cy < 140 and andares <= 7:
        INT_FEITOS["LojaPipas"] = (cx, cy); return ("LojaPipas", frente_av)
    if ok("LojaRoupas") and frente_av and -140 < cy < -15 and andares <= 7:
        INT_FEITOS["LojaRoupas"] = (cx, cy); return ("LojaRoupas", frente_av)
    if ok("Lanchonete") and len(lados) >= 2 and abs(cx) > 30 and andares <= 6:
        INT_FEITOS["Lanchonete"] = (cx, cy); return ("Lanchonete", sorted(lados)[0])
    if ok("Oficina") and not frente_av and lados and abs(cx) > 50 and cy < -20 and W * D >= 180 and andares <= 5:
        INT_FEITOS["Oficina"] = (cx, cy); return ("Oficina", sorted(lados)[0])
    if ok("SedeLinhaFrente") and lados and andares >= 5 and W >= 13 and D >= 12 and abs(cx) < 100 and abs(cy) < 120:
        INT_FEITOS["SedeLinhaFrente"] = (cx, cy); return ("SedeLinhaFrente", sorted(lados)[0])
    return None

def vaos_frente(lado, X0, X1, Y0, Y1):
    """Porta (1,6 × 2,6 m) no meio e duas vitrines (0,6–3,4 m de altura)."""
    L = (X1 - X0) if lado in "SN" else (Y1 - Y0); u0 = X0 if lado in "SN" else Y0; um = u0 + L / 2
    v = [(um - 0.8, um + 0.8, 0.0, 2.6, "porta")]
    if um - 1.4 - (u0 + 0.7) > 1.0: v.append((u0 + 0.7, um - 1.4, 0.6, 3.4, "vitrine"))
    if (u0 + L - 0.7) - (um + 1.4) > 1.0: v.append((um + 1.4, u0 + L - 0.7, 0.6, 3.4, "vitrine"))
    return v

def terreo_com_vaos(m, frente, X0, X1, Y0, Y1, mi, T=0.2):
    """Paredes do térreo (0..H_TERREO) com espessura T; na frente, vãos reais de porta e vitrines."""
    for lado in "SNOL":
        if lado in "SN":
            a, b = X0, X1; ya, yb = (Y0, Y0 + T) if lado == "S" else (Y1 - T, Y1)
        else:
            a, b = Y0 + T, Y1 - T; xa, xb = (X0, X0 + T) if lado == "O" else (X1 - T, X1)
        vaos = vaos_frente(lado, X0, X1, Y0, Y1) if lado == frente else []
        cortes = sorted({a, b} | {v[0] for v in vaos} | {v[1] for v in vaos})
        for u_a, u_b in zip(cortes[:-1], cortes[1:]):
            um = (u_a + u_b) / 2; zs = [(0.0, H_TERREO)]
            for v in vaos:
                if v[0] <= um <= v[1]:
                    zs = [(0.0, v[2]), (v[3], H_TERREO)]
            for z0, z1 in zs:
                if z1 - z0 < 0.01: continue
                if lado in "SN": m.box(u_a, u_b, ya, yb, z0, z1, mi)
                else: m.box(xa, xb, u_a, u_b, z0, z1, mi)

def monta_interior(tipo, F, X0, X1, Y0, Y1, colecao, e, pm):
    """Interior do térreo: piso, vidros das vitrines, batentes, luz e móveis de Elementos Lojas."""
    ci = col(f"Interior_{tipo}", colecao)
    T = 0.2
    piso = {"LojaPipas": "piso_madeira", "LojaRoupas": "piso_porcelanato", "Lanchonete": "piso_xadrez", "Oficina": "piso_cimento", "SedeLinhaFrente": "piso_madeira"}[tipo]
    mp = Malha(); mp.quad_z(X0 + T, X1 - T, Y0 + T, Y1 - T, 0.01, 0)
    mp.objeto("Piso", [M[piso]], ci, pai=e)
    # vidros (dupla face) e batentes
    mv = Malha(); mb = Malha()
    for a, b, z0, z1, tipo_v in vaos_frente(F, X0, X1, Y0, Y1):
        if F in "SN":
            y = (Y0 if F == "S" else Y1 - T) + T / 2
            if tipo_v == "vitrine":
                mv.quad((a, y, z0), (b, y, z0), (b, y, z1), (a, y, z1), 0); mv.quad((b, y, z0), (a, y, z0), (a, y, z1), (b, y, z1), 0)
            yy = (Y0 - 0.05, Y0 + T + 0.05) if F == "S" else (Y1 - T - 0.05, Y1 + 0.05)
            mb.box(a - 0.08, a, yy[0], yy[1], z0, z1, 0); mb.box(b, b + 0.08, yy[0], yy[1], z0, z1, 0); mb.box(a - 0.08, b + 0.08, yy[0], yy[1], z1, z1 + 0.08, 0)
            if tipo_v == "vitrine": mb.box(a - 0.08, b + 0.08, yy[0], yy[1], z0 - 0.08, z0, 0)
        else:
            x = (X0 if F == "O" else X1 - T) + T / 2
            if tipo_v == "vitrine":
                mv.quad((x, b, z0), (x, a, z0), (x, a, z1), (x, b, z1), 0); mv.quad((x, a, z0), (x, b, z0), (x, b, z1), (x, a, z1), 0)
            xx = (X0 - 0.05, X0 + T + 0.05) if F == "O" else (X1 - T - 0.05, X1 + 0.05)
            mb.box(xx[0], xx[1], a - 0.08, a, z0, z1, 0); mb.box(xx[0], xx[1], b, b + 0.08, z0, z1, 0); mb.box(xx[0], xx[1], a - 0.08, b + 0.08, z1, z1 + 0.08, 0)
            if tipo_v == "vitrine": mb.box(xx[0], xx[1], a - 0.08, b + 0.08, z0 - 0.08, z0, 0)
    mv.objeto("Vitrines_vidro", [M["vidro_transp"]], ci, pai=e)
    mb.objeto("Batentes", [M["esquadria_escura"]], ci, pai=e)
    # quadro da loja: s ao longo da frente (0..W), d da frente para o fundo (0..D)
    L = (X1 - X0) if F in "SN" else (Y1 - Y0); u0 = (X0 if F in "SN" else Y0) + T
    W = L - 2 * T; D = ((Y1 - Y0) if F in "SN" else (X1 - X0)) - 2 * T
    rf = ROT[F]                             # frente do móvel (-Y do modelo) olhando para a entrada
    def p(s, d):
        return ponto_lado(F, u0 + s, X0, X1, Y0, Y1, -(T + d))
    def poe(nome, s, d, z=0.0, giro=0.0, esc_=1.0):
        me = bpy.data.meshes.get("Movel_" + nome)
        if me is None: return None
        x, y = p(s, d)
        return instancia(nome.capitalize(), me, ci, (x, y, z), rf + giro, esc_, e)
    def caixa(nome, s, d, w, dd, h, mat_, z=0.0):
        """Caixa alinhada ao quadro da loja (bancada, mesa, armário, tatame)."""
        x, y = p(s, d); mm = Malha()
        if F in "SN": mm.box(x - w / 2, x + w / 2, y - dd / 2, y + dd / 2, z, z + h, 0)
        else: mm.box(x - dd / 2, x + dd / 2, y - w / 2, y + w / 2, z, z + h, 0)
        return mm.objeto(nome, [M[mat_]], ci, pai=e)
    def mesa(s, d, w=0.8, dd=0.8, h=0.75):
        x, y = p(s, d); mm = Malha()
        mm.box(x - w / 2, x + w / 2, y - dd / 2, y + dd / 2, h - 0.04, h, 0)
        for sx in (-1, 1):
            for sy in (-1, 1):
                mm.box(x + sx * (w / 2 - 0.08) - 0.03, x + sx * (w / 2 - 0.08) + 0.03, y + sy * (dd / 2 - 0.08) - 0.03, y + sy * (dd / 2 - 0.08) + 0.03, 0, h - 0.04, 1)
        return mm.objeto("Mesa", [M["porta"], M["metal"]], ci, pai=e)
    # luz e ventilador no teto (todos)
    for s_ in (W * 0.3, W * 0.7):
        poe("lampada", s_, D * 0.5, H_TERREO - 0.5)
    poe("ventilador", W * 0.5, D * 0.45, H_TERREO - 0.65)
    poe("relogio", 0.05, D * 0.5, 2.4, -math.pi / 2)
    if tipo == "LojaPipas":
        caixa("Balcao_base", W * 0.5, D - 1.4, 2.4, 0.7, 1.0, "porta"); poe("caixa_registradora", W * 0.5 - 0.6, D - 1.4, 1.0); poe("radio", W * 0.5 + 0.7, D - 1.4, 1.0)
        poe("painel_perfurado", W * 0.25, D - 0.05, 0.6, math.pi / 2)
        poe("painel_perfurado", W * 0.75, D - 0.05, 0.6, math.pi / 2)
        for i, s_ in enumerate((0.8, 1.6, 2.4)):
            poe("cesto_redondo", s_, D * 0.35); poe("varetas_bambu", s_, D * 0.35, 0.05)
        mesa(W - 1.5, D * 0.4, 1.6, 0.9, 0.85); poe("papel_seda", W - 1.5, D * 0.4, 0.85); poe("cones_linha", W - 1.5, D * 0.4 + 0.3, 0.85)
        poe("tesoura_grande", W * 0.5 + 0.2, D - 1.3, 1.0)
        poe("engradado_madeira", W - 0.6, D - 0.6); poe("engradado_madeira", W - 0.6, D - 0.6, 0.3)
    elif tipo == "LojaRoupas":
        for k_, s_ in enumerate((W * 0.25, W * 0.5, W * 0.75)):
            poe(["arara1", "arara2", "arara3"][k_], s_, D * 0.45)
        poe("espelho", 0.25, D * 0.25, 0.0, -math.pi / 2)
        poe("expositor_chinelos", W - 0.1, D * 0.3, 0.0, math.pi / 2)
        poe("cabideiro_parede", W - 0.06, D * 0.65, 1.6, math.pi / 2)
        poe("provador", W - 0.7, D - 0.6, 0.0); poe("provador", W - 1.8, D - 0.6, 0.0)
        mesa(W * 0.35, D - 1.0, 1.6, 0.8, 0.8); poe("pilhas_roupas", W * 0.35 - 0.4, D - 1.0, 0.8); poe("pilhas_roupas", W * 0.35 + 0.4, D - 1.0, 0.8)
        caixa("Balcao_base", 1.6, D * 0.75, 1.8, 0.6, 1.0, "porta"); poe("caixa_registradora", 1.6, D * 0.75, 1.0)
    elif tipo == "Lanchonete":
        caixa("Balcao_base", W * 0.5, D - 1.3, min(W - 1.0, 5.0), 0.7, 1.05, "porta")
        poe("filtro_barro", W * 0.5 + 1.2, D - 1.3, 1.05); poe("caixa_registradora", W * 0.5 - 1.2, D - 1.3, 1.05)
        for s_ in [W * 0.5 + k * 0.8 for k in (-2, -1, 0, 1, 2)]:
            if 0.4 < s_ < W - 0.4: poe("banco_madeira1", s_, D - 2.0)
        poe("quadro_negro", W * 0.5, D - 0.08, 1.5)
        for s_ in (W * 0.25, W * 0.75):
            mesa(s_, D * 0.35)
            for ds in (-0.6, 0.6): poe("banco_madeira2", s_ + ds, D * 0.35)
        poe("engradado_plastico", 0.5, D - 0.5); poe("engradado_plastico", 0.5, D - 0.5, 0.3); poe("engradado_plastico", 1.1, D - 0.5)
    elif tipo == "Oficina":
        for s_ in (W * 0.3, W * 0.7):
            caixa("Bancada_tampo", s_, D - 0.6, 2.4, 0.8, 0.06, "porta", 0.86); caixa("Bancada_base", s_, D - 0.6, 2.3, 0.7, 0.86, "metal")
            poe("painel_perfurado", s_, D - 0.04, 1.2, math.pi / 2)
            poe("tesoura_grande", s_ - 0.4, D - 0.6, 0.92); poe("cones_linha", s_ + 0.4, D - 0.6, 0.92)
        for d_ in (D * 0.25, D * 0.5):
            caixa("Armario", 0.3, d_, 1.0, 0.55, 2.0, "metal")
        poe("varetas_bambu", W - 0.4, D * 0.3); poe("varetas_bambu", W - 0.6, D * 0.35)
        poe("quadro_avisos", W - 0.03, D * 0.6, 1.3, math.pi / 2)
        for k in range(3): poe("engradado_madeira", W - 0.7, 0.8 + k * 0.95)
        mesa(W * 0.5, D * 0.35, 2.0, 1.0, 0.85); poe("banco_madeira1", W * 0.5 - 0.6, D * 0.35 - 0.8); poe("banco_madeira1", W * 0.5 + 0.6, D * 0.35 - 0.8)
    elif tipo == "SedeLinhaFrente":
        # salão de treino na frente; salas reservadas no fundo (parede com porta)
        dp = D * 0.62
        caixa("Tatame", W * 0.5, dp * 0.5 + 0.3, W * 0.7, dp * 0.6, 0.04, "tatame")
        poe("quadro_negro", W * 0.5, dp - 0.15, 1.3)
        poe("quadro_avisos", 0.05, dp * 0.5, 1.3, -math.pi / 2)
        for k in range(3): poe("banco_madeira2", W - 0.4, 1.0 + k * 0.9)
        for k in range(2): poe("engradado_plastico", 0.5 + k * 0.6, 0.7)
        # parede divisória (0,15 m) com porta de 1,0 m e duas salas
        x, y = p(0, dp); mm = Malha()
        segs = [(0, W * 0.25 - 0.5), (W * 0.25 + 0.5, W * 0.75 - 0.5), (W * 0.75 + 0.5, W)]
        for a, b in segs:
            (xa, ya), (xb, yb) = p(a, dp), p(b, dp + 0.15)
            mm.box(min(xa, xb), max(xa, xb), min(ya, yb), max(ya, yb), 0, H_TERREO, 0)
        (xa, ya), (xb, yb) = p(W * 0.5 - 0.075, dp), p(W * 0.5 + 0.075, D)
        mm.box(min(xa, xb), max(xa, xb), min(ya, yb), max(ya, yb), 0, H_TERREO, 0)
        mm.objeto("Divisorias", [pm], ci, pai=e)
        for s_ in (W * 0.25, W * 0.75):
            mesa(s_, dp + (D - dp) * 0.55, 1.4, 0.8)
            poe("banco_madeira1", s_ - 0.4, dp + (D - dp) * 0.55 - 0.7); poe("banco_madeira1", s_ + 0.4, dp + (D - dp) * 0.55 - 0.7)
    print("interior", tipo, "frente", F, "W×D", round(W, 1), round(D, 1))

# ---------------------------------------------------------------- terraços acessíveis por escada de laje
# Medidas da escada de laje de referência (escadas_laje_plano.json / Escada_1461): largura 0,9; piso 0,27; espelho 0,1875;
# 16 espelhos por lance (3,0 m); patamar de 0,9 m na virada; patamar de chegada 0,43 m. Terraço a 3,0 m (1 lance) ou 6,0 m (2 lances).
ESP, PISO, LARG = 0.1875, 0.27, 0.9
TERRACOS = []

def rot_local(x, y, rz):
    c, s = math.cos(rz), math.sin(rz); return (x * c - y * s, x * s + y * c)

def terraco(n, cx, cy, rz, TW, TD, Ht, colecao):
    """Anexo de um ou dois pavimentos com terraço na laje. Quadro local: escada no lado S (-Y)."""
    X0, X1, Y0, Y1 = -TW / 2, TW / 2, -TD / 2, TD / 2
    e = empty(f"Terraco_{n:02d}", (cx, cy, ALT_CALCADA), colecao); e.rotation_euler = (0, 0, rz)
    cor = M[random.choice([k for k in M if k.startswith("parede")])]
    m = Malha(); m.box(X0, X1, Y0, Y1, 0, Ht, 0, topo=False); m.quad_z(X0, X1, Y0, Y1, Ht + 0.001, 1)
    esc = Malha(); cor_ = Malha(); segs = []
    def degrau(xa, xb, ya, yb, z): esc.box(xa, xb, ya, yb, 0, z, 0)
    def corrimao_x(xa, xb, y, z0, z1):            # corrimão inclinado ao longo de x (de z0 a z1)
        nposte = max(2, int(abs(xb - xa) / 1.0) + 1)
        for i in range(nposte):
            t = i / (nposte - 1); x = xa + (xb - xa) * t; z = z0 + (z1 - z0) * t
            cor_.box(x - 0.02, x + 0.02, y - 0.02, y + 0.02, z, z + 0.9, 0)
        cor_.quad((xa, y - 0.025, z0 + 0.9), (xb, y - 0.025, z1 + 0.9), (xb, y + 0.025, z1 + 0.95), (xa, y + 0.025, z0 + 0.95), 0)
        cor_.quad((xa, y + 0.025, z0 + 0.95), (xb, y + 0.025, z1 + 0.95), (xb, y - 0.025, z1 + 0.9), (xa, y - 0.025, z0 + 0.9), 0)
    def corrimao_y(ya, yb, x, z0, z1):
        nposte = max(2, int(abs(yb - ya) / 1.0) + 1)
        for i in range(nposte):
            t = i / (nposte - 1); y = ya + (yb - ya) * t; z = z0 + (z1 - z0) * t
            cor_.box(x - 0.02, x + 0.02, y - 0.02, y + 0.02, z, z + 0.9, 0)
        cor_.quad((x + 0.025, ya, z0 + 0.9), (x + 0.025, yb, z1 + 0.9), (x - 0.025, yb, z1 + 0.95), (x - 0.025, ya, z0 + 0.95), 0)
        cor_.quad((x - 0.025, ya, z0 + 0.95), (x - 0.025, yb, z1 + 0.95), (x + 0.025, yb, z1 + 0.9), (x + 0.025, ya, z0 + 0.9), 0)
    if Ht <= 3.01:
        # um lance perpendicular à parede S, chegando num patamar de 0,43 m colado à laje
        ux = X0 + 1.4; xa, xb = ux - LARG / 2, ux + LARG / 2
        esc.box(xa, xb, Y0 - 0.43, Y0, 0, Ht, 0)                                       # patamar de chegada
        for k in range(1, 16):
            ya = Y0 - 0.43 - (16 - k) * PISO; degrau(xa, xb, ya, ya + PISO, k * ESP)
        y_ini = Y0 - 0.43 - 15 * PISO
        for x in (xa, xb): corrimao_y(y_ini, Y0 - 0.43, x, ESP, Ht)
        gap = ("S", ux)
        segs.append(dict(lance=True, a=(ux, y_ini, 0.0), dir=(0, 1), degraus=16, comp=round(15 * PISO, 4)))
        segs.append(dict(lance=False, a=(ux, Y0 - 0.43, Ht), dir=(0, 1), degraus=0, comp=0.43))
        area = (min(X0, xa) - 0.3, max(X1, xb), y_ini - 1.5, Y1)
    else:
        # lance 1 ao longo da parede S (+X) até um patamar na quina; vira 90° e sobe pela parede L (+Y)
        x_ini = X1 - 15 * PISO
        for k in range(1, 16): degrau(x_ini + (k - 1) * PISO, x_ini + k * PISO, Y0 - LARG, Y0, k * ESP)
        esc.box(X1, X1 + LARG, Y0 - LARG, Y0, 0, 3.0, 0)                                 # patamar da virada (0,9 × 0,9)
        for k in range(17, 32): degrau(X1, X1 + LARG, Y0 + (k - 17) * PISO, Y0 + (k - 16) * PISO, k * ESP)
        y_top = Y0 + 15 * PISO
        esc.box(X1, X1 + LARG, y_top, y_top + LARG, 0, Ht, 0)                            # patamar de chegada
        corrimao_x(x_ini, X1, Y0 - LARG, ESP, 3.0); corrimao_x(X1, X1 + LARG, Y0 - LARG, 3.0, 3.0)
        corrimao_y(Y0 - LARG, Y0, X1 + LARG, 3.0, 3.0); corrimao_y(Y0, y_top, X1 + LARG, 3.0 + ESP, Ht); corrimao_y(y_top, y_top + LARG, X1 + LARG, Ht, Ht)
        gap = ("L", y_top + LARG / 2)
        segs += [dict(lance=True, a=(x_ini, Y0 - LARG / 2, 0.0), dir=(1, 0), degraus=16, comp=round(15 * PISO, 4)),
                 dict(lance=False, a=(X1, Y0 - LARG / 2, 3.0), dir=(1, 0), degraus=0, comp=LARG),
                 dict(lance=True, a=(X1 + LARG / 2, Y0, 3.0), dir=(0, 1), degraus=16, comp=round(15 * PISO, 4)),
                 dict(lance=False, a=(X1 + LARG / 2, y_top, Ht), dir=(0, 1), degraus=0, comp=LARG)]
        area = (x_ini - 0.3, X1 + LARG + 1.5, Y0 - LARG - 1.5, Y1)
    # mureta com vão de 0,9 m na chegada da escada
    for lado in "SNOL":
        if lado in "SN":
            ya, yb = (Y0, Y0 + 0.2) if lado == "S" else (Y1 - 0.2, Y1); pecas = [(X0, X1)]
        else:
            xa_, xb_ = (X0, X0 + 0.2) if lado == "O" else (X1 - 0.2, X1); pecas = [(Y0 + 0.2, Y1 - 0.2)]
        if gap[0] == lado:
            a, b = pecas[0]; pecas = [(a, gap[1] - LARG / 2), (gap[1] + LARG / 2, b)]
        for a, b in pecas:
            if b - a < 0.05: continue
            if lado in "SN": m.box(a, b, ya, yb, Ht, Ht + 1.0, 0)
            else: m.box(xa_, xb_, a, b, Ht, Ht + 1.0, 0)
    # porta de depósito no lado N (térreo)
    if ref_mesh("AbGLB_porta_loja"): instancia("Porta", ref_mesh("AbGLB_porta_loja"), colecao, (0.0, Y1 + 0.06, 0.0), ROT["N"], 1.0, e)
    m.objeto("Corpo", [cor, M["laje"]], colecao, pai=e)
    esc.objeto("EscadaLaje", [M["degrau"]], colecao, pai=e)
    cor_.objeto("Corrimao", [M["metal"]], colecao, pai=e)
    # banco e vasos no terraço (ponto de soltar pipa)
    if bpy.data.meshes.get("Movel_banco_madeira2"): instancia("Banco", bpy.data.meshes["Movel_banco_madeira2"], colecao, (X0 + 1.0, Y1 - 1.0, Ht), 0.0, 1.0, e)
    pl = ref_mesh("PlantaGLB_dypsis")
    if pl: instancia("Vaso", pl, colecao, (X1 - 0.8, Y1 - 0.8, Ht), 0.0, 1.0, e)
    p = bpy.data.objects.new(f"PontoPipa_Terraco_{n:02d}", None); p.empty_display_type = 'CONE'; p.empty_display_size = 1.0
    colecao.objects.link(p); p.parent = e; p.location = (0.0, 0.0, Ht + 0.01)
    # dados da escada em coordenadas do mundo (como escadas_laje_plano.json)
    wseg = []
    for s in segs:
        ax, ay = rot_local(s["a"][0], s["a"][1], rz); dx, dy = rot_local(s["dir"][0], s["dir"][1], rz)
        wseg.append(dict(lance=s["lance"], ax=round(cx + ax, 4), ay=round(cy + ay, 4), az=round(ALT_CALCADA + s["a"][2], 4), dx=round(dx, 4), dy=round(dy, 4),
                         degraus=s["degraus"], espelho=ESP if s["lance"] else 0.0, comp=s["comp"], largura=LARG, piso=PISO))
    e["escada_laje"] = json.dumps(dict(base=ALT_CALCADA, topo=round(ALT_CALCADA + Ht, 4), largura=LARG, piso=PISO, espelho=ESP, segmentos=wseg))
    e["planta"] = json.dumps(dict(x0=cx - TW / 2, x1=cx + TW / 2, y0=cy - TD / 2, y1=cy + TD / 2, altura=Ht, terraco=True, rz=rz))
    TERRACOS.append(dict(nome=e.name, x=cx, y=cy, topo=ALT_CALCADA + Ht))
    return area

def etapa_terracos():
    """Até 8 terraços (metade a 3 m, metade a 6 m) nos miolos de quadra com espaço livre; giro em múltiplos de 90°."""
    c = col("Terracos", col("Centro")); n = 0
    alvo = 8; tent = 0
    while n < alvo and tent < 4000:
        tent += 1
        q = random.choice(QUADRAS)
        TW, TD = random.uniform(7.0, 10.0), random.uniform(6.0, 8.0)
        Ht = 3.0 if n % 2 == 0 else 6.0
        rz = random.choice([0.0, math.pi / 2, math.pi, -math.pi / 2])
        cx = random.uniform(q["x0"] + 8, q["x1"] - 8); cy = random.uniform(q["y0"] + 8, q["y1"] - 8)
        # caixa ocupada (corpo + escada + 1,5 m livre na saída) no mundo
        X0, X1, Y0, Y1 = -TW / 2, TW / 2, -TD / 2, TD / 2
        loc = (X0 - 0.3 + 1.4 - 1.0, X1, Y0 - 0.43 - 15 * PISO - 1.5, Y1) if Ht <= 3.01 else (X1 - 15 * PISO - 0.3, X1 + LARG + 1.5, Y0 - LARG - 1.5, Y1)
        loc = (min(loc[0], X0), loc[1], loc[2], loc[3])
        pts = [rot_local(x, y, rz) for x in (loc[0], loc[1]) for y in (loc[2], loc[3])]
        wx0, wx1 = cx + min(p[0] for p in pts), cx + max(p[0] for p in pts); wy0, wy1 = cy + min(p[1] for p in pts), cy + max(p[1] for p in pts)
        if not (cheio(livre, wx0 - 0.5, wx1 + 0.5, wy0 - 0.5, wy1 + 0.5) and vazio(ocup, wx0 - 1.0, wx1 + 1.0, wy0 - 1.0, wy1 + 1.0)): continue
        if any(abs(t["x"] - cx) < 40 and abs(t["y"] - cy) < 40 for t in TERRACOS): continue      # espalhados pelo Centro
        n += 1
        terraco(n, cx, cy, rz, TW, TD, Ht, c)
        marca(ocup, wx0, wx1, wy0, wy1)
    print("terraços:", n, [(t["nome"], round(t["x"], 1), round(t["y"], 1), round(t["topo"], 2)) for t in TERRACOS])

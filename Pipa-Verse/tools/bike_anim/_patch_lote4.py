p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


# (1) bike em escala (proposta numa CÓPIA do .blend): as medidas fixas da BMX acompanham a escala do objeto
rep('''MAN = globals()["MANOBRA_G"]; NOME = "bmx_" + MAN; G_ACEL = 9.81; FPS = 30''',
    '''MAN = globals()["MANOBRA_G"]; NOME = "bmx_" + MAN; G_ACEL = 9.81; FPS = 30
ESC_B = float(bpy.data.objects["BMX_Azul"].get("escala_proposta", 1.0))
if ESC_B != 1.0:                                     # proposta: BMX menor (aro 16) — só na cópia do .blend
    MANOPLA = {l: v * ESC_B for l, v in MANOPLA.items()}; CENTRO = CENTRO * ESC_B
    EIXO0 = {l: v * ESC_B for l, v in EIXO0.items()}; PEDAL0 = {l: v * ESC_B for l, v in PEDAL0.items()}
    R_MANOPLA = R_MANOPLA * ESC_B; RAIO_PEDIVELA = RAIO_PEDIVELA * ESC_B''')
rep('''    Bi = Bf(f).inverted(); c = pedal_b(l, TH(f)); topo = c.z + 0.0115''', '''    Bi = Bf(f).inverted(); c = pedal_b(l, TH(f)); topo = c.z + 0.0115 * ESC_B''')
rep('''    zs = [p.z for p in pts if abs(p.x - c.x) < 0.047 and abs(p.y - c.y) < 0.039]
    CORPO.evaluated_get(dg).to_mesh_clear()
    return (min(zs) - topo) if zs else None


def pose(f):''', '''    zs = [p.z for p in pts if abs(p.x - c.x) < 0.047 * ESC_B and abs(p.y - c.y) < 0.039 * ESC_B]
    CORPO.evaluated_get(dg).to_mesh_clear()
    return (min(zs) - topo) if zs else None


def pose(f):''')
# (2) mão fechada em cache entre avaliações (mesma manopla)
rep('''    if DEDOS is None:
        for l in ("Left", "Right"): fechar_na_manopla(l, B @ (O + MANOPLA[l]), R_MANOPLA)''', '''    _ck = ("dedos_bmx", round(R_MANOPLA, 5))
    if DEDOS is None and _ck in bpy.app.driver_namespace: DEDOS = bpy.app.driver_namespace[_ck]
    if DEDOS is None:
        for l in ("Left", "Right"): fechar_na_manopla(l, B @ (O + MANOPLA[l]), R_MANOPLA)''')
rep('''        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:''', '''        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
        bpy.app.driver_namespace[_ck] = DEDOS
    else:''')
# (3) eixo de giro do quadro inclinado (nariz para baixo) no tailwhip
rep('''    a = math.radians(chave("QUADRO", f))
    return Matrix.Translation(_stem) @ Matrix.Rotation(a, 4, EIXO_DIR) @ Matrix.Translation(-_stem)''',
    '''    a = math.radians(chave("QUADRO", f))
    eixo_q = Matrix.Rotation(math.radians(RT.get("QUADRO_INCL", 0.0)), 3, EIXO) @ EIXO_DIR     # + = eixo inclina p/ a frente
    return Matrix.Translation(_stem) @ Matrix.Rotation(a, 4, eixo_q) @ Matrix.Translation(-_stem)''')
# (4) pé de lado no apoio (footjam: pé atravessado em cima do pneu, atrás da coroa)
rep('''        QFV[l] = (qf.copy(), polo.copy())''', '''        if apoio and RT.get("PE_YAW", {}).get(l):                         # pé atravessado (gira em volta da vertical da bike)
            qy = Quaternion(Rb_ @ U, math.radians(RT["PE_YAW"][l] * w)); qf = qy @ qf
            tornozelo = bola - Rb_ @ (qf @ PE0[l]); ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
        QFV[l] = (qf.copy(), polo.copy())''')
rep('''NORMAL_APOIO = {"pneu": _rad}''', '''NORMAL_APOIO = {"pneu": _rad, "pneu_tras": U}
APOIO0["pneu_tras"] = _cen("Front Wheel") + (U * math.cos(math.radians(-24)) + F * math.sin(math.radians(-24))).normalized() * (0.254 * ESC_B + 0.024)''')
rep('''    return (Rs4(f) @ p0) if (nome in ("Peg.002", "Peg.003", "pneu")) else (Rq4(f) @ p0)''',
    '''    return (Rs4(f) @ p0) if (nome in ("Peg.002", "Peg.003", "pneu", "pneu_tras")) else (Rq4(f) @ p0)''')
rep('''            peca = PECAS["Front Wheel"] if ap == "pneu" else PECAS[ap]; bp = _bvh_obj(peca)
            for _ in range(18):''', '''            peca = PECAS["Front Wheel"] if ap.startswith("pneu") else PECAS[ap]; bp = _bvh_obj(peca)
            for _ in range(18):''')
rep('''            peca = PECAS["Front Wheel"] if ap == "pneu" else PECAS[ap]; bp = _bvh_obj(peca)
            dmin''', '''            peca = PECAS["Front Wheel"] if ap.startswith("pneu") else PECAS[ap]; bp = _bvh_obj(peca)
            dmin''')
# (5) resultado do teste num dicionário (o otimizador lê e calcula o custo)
rep('''if globals().get("TESTE_G"):                 # modo de teste: só posa os quadros pedidos e mede (não grava nada)
    _POL = [tuple(p.vertices) for p in CORPO.data.polygons]
    for f in TESTE_G:''', '''if globals().get("TESTE_G"):                 # modo de teste: só posa os quadros pedidos e mede (não grava nada)
    _POL = [tuple(p.vertices) for p in CORPO.data.polygons]
    RESULTADO = []
    for f in TESTE_G:''')
rep('''        print("   bio fora:", bio.fora(bio.medir()), "| colisão:", {k: round(v[0]*1000, 1) for k, v in colisoes().items() if v[0] > 0}, "| bike:", toq)''',
    '''        _bf = bio.fora(bio.medir()); _co = {k: v[0] for k, v in colisoes().items()}
        RESULTADO.append(dict(q=f, bio=_bf, col=_co, toq=toq, erros=dict(erros), msol=dict(msol), psol=dict(psol), sola=fs))
        print("   bio fora:", _bf, "| colisão:", {k: round(v * 1000, 1) for k, v in _co.items() if v > 0}, "| bike:", toq)''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

# 11/11/2026 (agente 1B): cria tools/pipas_3varetas/1B/blender/quadrada/gerar_pipa.py e texturas_pipa.py = os geradores APROVADOS da
# pipa realista (tools/historia/cap2/pipa) + o formato "quadrada" (pipa quadrada brasileira de 3 varetas, Eduardo 11/11:
# "uns 70% dela de seda, o resto aberto mostrando a vareta na vertical e a linha que sustenta a armação").
# Medidas tiradas das quadradas de seda das referências (r2/r3, modelos_ref/forma): largura W, bico (triângulo de baixo) 0,34 W,
# retângulo 0,75 W, vareta vertical 0,24 W acima da seda; travessas retas (sem arco) no alto e na base do retângulo.
# Os originais não são tocados.
import re, sys
ORIG = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa"
AQUI = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1B/blender/quadrada"
s = open(ORIG + "/gerar_pipa.py", encoding="utf-8").read()
def rep(a, b, n=1):
    global s
    c = s.count(a); assert c == n, (a[:70], c); s = s.replace(a, b)

rep('''    "raia":     dict(tipo="raia",    ALT=0.64, LARG=0.52, CRUZ=0.32, LADO=0.15),   # LADO: altura das pontas da diagonal (± do meio)
}''', '''    "raia":     dict(tipo="raia",    ALT=0.64, LARG=0.52, CRUZ=0.32, LADO=0.15),   # LADO: altura das pontas da diagonal (± do meio)
    # 11/11/2026: quadrada brasileira. CRUZ = travessa de baixo (base do retângulo, emenda das folhas), TOPO = travessa de cima
    # (borda de cima da seda), ALT = ponta da vareta vertical (24 % da largura acima da seda: o triângulo aberto)
    "quadrada": dict(tipo="quadrada", ALT=0.69, LARG=0.52, CRUZ=0.177, TOPO=0.565),
}''')
rep('''RAIA = _F["tipo"] == "raia"
ARCO = 0.045 if ETAPA not in ("varetas", "cruz") else 0.0   # a linha da armação é que arqueia a horizontal''',
'''RAIA = _F["tipo"] == "raia"
QUAD = _F["tipo"] == "quadrada"
TOPO = _F.get("TOPO", ALT)
ARCO = 0.0 if QUAD else (0.045 if ETAPA not in ("varetas", "cruz") else 0.0)   # a linha da armação é que arqueia a horizontal (a quadrada é reta)''')
# cantos / varetas da quadrada
rep('''else:
    CANTOS = [T, R, B, L]
    VARETAS_P = [(L, R, YH0, LARG / 2)]
    N_CAMADAS = 2''', '''elif QUAD:
    TL = Vector((-(LARG / 2 - ENT), YH0 + VE / 2, TOPO)); TR = Vector((LARG / 2 - ENT, YH0 + VE / 2, TOPO))
    BL = Vector((-(LARG / 2 - ENT), YH0 + VE / 2, CRUZ)); BR = Vector((LARG / 2 - ENT, YH0 + VE / 2, CRUZ))
    X2 = Vector((0, 0, TOPO))                                            # cruzamento de cima
    # o papel cobre a travessa de cima (a borda de cima da seda passa 4,5 mm acima do eixo dela: de frente a travessa não aparece)
    TLp = TL + Vector((0, 0, VL / 2 + 0.002)); TRp = TR + Vector((0, 0, VL / 2 + 0.002))
    CANTOS = [TLp, TRp, BR, B, BL]                                       # o papel (pentágono)
    LINHA_PTS = [TL, T, TR, BR, B, BL]                                   # a linha da armação: triângulo aberto + lados e bico
    VARETAS_P = [(TL, TR, YH0, LARG / 2), (BL, BR, YH0, LARG / 2)]       # as duas travessas (atrás da vertical)
    N_CAMADAS = 2
else:
    CANTOS = [T, R, B, L]
    VARETAS_P = [(L, R, YH0, LARG / 2)]
    N_CAMADAS = 2''')
# teto: travessas e as duas amarrações
rep('''    if RAIA:
        t2 = 9.0
        for vp in VARETAS_P:                                                               # diagonais''', '''    if RAIA or QUAD:
        t2 = 9.0
        for vp in VARETAS_P:                                                               # diagonais / travessas''')
rep('''    r = math.hypot(p.x, p.z - CRUZ)''', '''    r = math.hypot(p.x, p.z - CRUZ) if not QUAD else min(math.hypot(p.x, p.z - CRUZ), math.hypot(p.x, p.z - TOPO))''')
# papel genérico (raia) também para a quadrada: cantos na vertical = |x| ~ 0
rep('''        if k in (0, 3): info.append((C, yX, None))                      # T e B: na vertical''',
    '''        if abs(C.x) < 1e-6: info.append((C, yX, None))                  # cantos na vertical (T, B)''')
rep('''next(vp for vp in VARETAS_P if (vp[0] - C).length < 1e-6 or (vp[1] - C).length < 1e-6)''',
    '''next(vp for vp in VARETAS_P if (vp[0] - C).length < 0.006 or (vp[1] - C).length < 0.006)''')
rep('''    if RAIA: pap = montar_papel_raia(prefixo + "_papel", mats_p, col, semente=semente)''',
    '''    if RAIA or QUAD: pap = montar_papel_raia(prefixo + "_papel", mats_p, col, semente=semente)''')
# varetas: as duas travessas retas
rep('''    if not RAIA:
        # vareta horizontal arqueada (atrás da vertical)''', '''    if QUAD:
        # quadrada: duas travessas retas atrás da vertical (a de cima na borda de cima da seda, a de baixo na base do retângulo)
        for nt, zt in (("cima", TOPO), ("baixo", CRUZ)):
            camh = [Vector((x, YH0 + VE / 2, zt + 0.0004 * math.sin(x * 30 + semente + len(nt)))) for x in np.linspace(-LARG / 2, LARG / 2, int(NA * 1.5) + 1)]
            varrer(f"{prefixo}_vareta_travessa_{nt}", camh, lambda i: Vector((0, 0, 1)), lambda i: Vector((0, -1, 0)), perf, M_VARETA, col,
                   v_escala=1 / 0.75, uv_u=(0.1, 0.9))
    elif not RAIA:
        # vareta horizontal arqueada (atrás da vertical)''')
# amarração nos dois cruzamentos
rep('''    for v in range(Q["amarra"]):
        if RAIA:''', '''    for v in range(Q["amarra"] * (2 if QUAD else 1)):
        XC = (X2 if v >= Q["amarra"] else X) if QUAD else X
        if RAIA:''')
rep('''        c = X + Vector((0, AMARRA_C, 0)) + o2 * off''', '''        c = XC + Vector((0, AMARRA_C, 0)) + o2 * off''')
# linha da armação e nós
rep('''    contorno = []
    for a, b in ARESTAS: contorno += segmento(a, b, Q["seg_linha"])[:-1]''', '''    contorno = []
    _pts = LINHA_PTS if QUAD else CANTOS
    for k_ in range(len(_pts)): contorno += segmento(_pts[k_], _pts[(k_ + 1) % len(_pts)], Q["seg_linha"])[:-1]''')
rep('''    for k, p in enumerate(CANTOS):
        # nó no entalhe: 3 voltas de linha em volta da ponta da vareta (eixo = a vareta, para fora)
        eixo = Vector((p.x - X.x, 0, p.z - X.z)).normalized()''', '''    for k, p in enumerate(LINHA_PTS if QUAD else CANTOS):
        # nó no entalhe: 3 voltas de linha em volta da ponta da vareta (eixo = a vareta, para fora)
        eixo = Vector((p.x - X.x, 0, p.z - X.z)).normalized()
        if QUAD: eixo = Vector((math.copysign(1, p.x), 0, 0)) if abs(p.x) > 0.01 else Vector((0, 0, 1 if p.z > CRUZ else -1))''')
rep('''        NAB = Q["aba"]
        if NAB == 0: continue''', '''        NAB = Q["aba"]
        if NAB == 0 or (QUAD and k == 0): continue                    # quadrada: na borda de cima a seda fica na frente da travessa''')
rep('''                f.material_index = (0 if k in (0, 3) else 1) if not RAIA else (0 if f.calc_center_median().z > CRUZ else 1)''',
    '''                f.material_index = (0 if k in (0, 3) else 1) if not (RAIA or QUAD) else (0 if f.calc_center_median().z > CRUZ else 1)''')
# cabresto: da travessa de cima e de perto do bico, nó na frente do meio do retângulo
rep('''    for nome, a in (("cima", X + Vector((0, -0.0012, 0))), ("baixo", Vector((0, -0.0012, 0.12)))):''',
    '''    if QUAD and not cabresto_deitado: K = Vector((0.0, -0.27, (TOPO + CRUZ) / 2 - 0.05))
    for nome, a in ((("cima", X2 + Vector((0, -0.0012, 0))), ("baixo", Vector((0, -0.0012, CRUZ * 0.55)))) if QUAD else
                    (("cima", X + Vector((0, -0.0012, 0))), ("baixo", Vector((0, -0.0012, 0.12))))):''')
open(AQUI + "/gerar_pipa.py", "w", encoding="utf-8").write(s)

t = open(ORIG + "/texturas_pipa.py", encoding="utf-8").read()
def rept(a, b):
    global t
    assert t.count(a) == 1, a[:60]; t = t.replace(a, b)
rept('''            "raia": ("raia", 0.64, 0.52, 0.32, 0.15)}''', '''            "raia": ("raia", 0.64, 0.52, 0.32, 0.15), "quadrada": ("quadrada", 0.69, 0.52, 0.177, 0.565)}''')
rept('''    if tipo == "losango":''', '''    if tipo == "quadrada":
        tl, tr = (-(larg / 2 - ENT), lado), (larg / 2 - ENT, lado); bl, br = (-(larg / 2 - ENT), cruz), (larg / 2 - ENT, cruz)
        cantos = [tl, tr, br, b, bl]; varetas = [(tl, tr), (bl, br)]
    elif tipo == "losango":''')
rept('''    r = np.hypot(x, z - CRUZ)''', '''    r = np.hypot(x, z - CRUZ)
    if formato == "quadrada": r = np.minimum(r, np.hypot(x, z - FORMATOS["quadrada"][4]))''')
open(AQUI + "/texturas_pipa.py", "w", encoding="utf-8").write(t)
print("ok")
# bloco principal (2 pipas para aprovação + conferidor): principal.py no lugar das 3 pipas do original
g = open(AQUI + "/gerar_pipa.py", encoding="utf-8").read(); i = g.index("# rabiola: índices das sacolas de texturas_pipa.py")
open(AQUI + "/gerar_pipa.py", "w", encoding="utf-8").write(g[:i] + open(AQUI + "/principal.py", encoding="utf-8").read())

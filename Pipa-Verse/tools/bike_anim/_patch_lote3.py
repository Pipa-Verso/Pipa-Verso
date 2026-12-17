p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


# ---- giro rígido para trás (backflip) em volta do centro da bike, que sobe junto no voo
rep('''def Bf(f): return Y4(f) @ B4(f)''', '''def FL4(f):
    """Giro do conjunto (bike + corpo) para trás em volta do eixo lateral (backflip), pelo centro que sobe no voo."""
    a = chave("FLIP", f)
    if not a: return Matrix.Identity(4)
    c = MEIO + U * (RT.get("FLIP_Z", 0.6) + altura_voo(f))
    return Matrix.Translation(c) @ Matrix.Rotation(math.radians(a), 4, EIXO) @ Matrix.Translation(-c)


def Bf(f): return Y4(f) @ FL4(f) @ B4(f)''')
rep('''    if abs(yaw_v) > 1e-6:
        setW("Hips", Y4(f) @ Wm("Hips"))''', '''    if abs(yaw_v) > 1e-6 or chave("FLIP", f):
        setW("Hips", Y4(f) @ FL4(f) @ Wm("Hips"))''')
# ---- quadro girando no eixo da direção (tailwhip/whiplash)
rep('''def Rs4(f):''', '''def Rq4(f):
    """Quadro (tudo menos a frente) girando em volta do eixo da caixa de direção (tailwhip)."""
    a = math.radians(chave("QUADRO", f))
    return Matrix.Translation(_stem) @ Matrix.Rotation(a, 4, EIXO_DIR) @ Matrix.Translation(-_stem)


def Rs4(f):''')
rep('''        o.matrix_local = (BR0.inverted() @ Rs4(f) @ BR0 @ base) if (n in FRENTE and RT.get("STEER")) else base''',
    '''        if n in FRENTE and RT.get("STEER"): base = BR0.inverted() @ Rs4(f) @ BR0 @ base
        elif n not in FRENTE and RT.get("QUADRO"): base = BR0.inverted() @ Rq4(f) @ BR0 @ base
        o.matrix_local = base''')
rep('''KEY_PECAS = sorted(set((FRENTE if RT.get("STEER") else []) + (GIRA_ROT if PEDALA else [])))''',
    '''KEY_PECAS = sorted(set((FRENTE if RT.get("STEER") else []) + (GIRA_ROT if PEDALA else []) + ([n for n in PECAS if n not in FRENTE] if RT.get("QUADRO") else [])))''')
# pedal acompanha o quadro girando
rep('''        bola_p = B @ pedal_b(l, TH(f)) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))''',
    '''        bola_p = B @ (Rq4(f) @ pedal_b(l, TH(f))) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))''')
# ---- pé apoiado em peg ou no pneu da frente
rep('''        cam = RT.get("PE_CAMINHO", {}).get(l)
        if cam:''', '''        cam = RT.get("PE_CAMINHO", {}).get(l); apoio = RT.get("PE_ALVO", {}).get(l)
        if apoio:                                                           # pé num peg / no pneu da frente
            bola = bola_p.lerp(B @ apoio_w(apoio, f) + Rb_ @ (U * APOIO_EXTRA.get((f, l), 0.0)), w)
        elif cam:''')
rep('''        if w > 0.0:
            # pé solto: a ponta fica no plano da perna''', '''        if w > 0.0 and not apoio:
            # pé solto: a ponta fica no plano da perna''')
rep('''def pedal_w(l, f): return Bf(f) @ pedal_b(l, TH(f))''', '''def pedal_w(l, f): return Bf(f) @ pedal_b(l, TH(f))


# apoios: pegs (centro do tubo) e topo do pneu da frente, no repouso; a bola do pé fica em cima
def _topo(n):
    bb = [M0[n] @ Vector(c) for c in PECAS[n].bound_box]
    return Vector((sum(v.x for v in bb) / 8, sum(v.y for v in bb) / 8, max(v.z for v in bb)))
APOIO0 = {n: _topo(n) + U * 0.024 for n in ("Peg", "Peg.001", "Peg.002", "Peg.003") if n in PECAS}
APOIO0["pneu"] = _cen("Front Wheel") + U * (0.254 + 0.024) - F * 0.03
APOIO_EXTRA = {}


def apoio_w(nome, f):
    """Ponto do apoio no referencial da bike no quadro f (pegs da frente e pneu giram com o guidão; os de trás com o quadro)."""
    p0 = APOIO0[nome]
    return (Rs4(f) @ p0) if (nome in ("Peg.002", "Peg.003", "pneu")) else (Rq4(f) @ p0)''')
# ---- mão pairando sobre a manopla (barspin) e na ponta da frente do selim
rep('''        if w > 0.0 and RT.get("MAO_ALVO", {}).get(l) == "banco":''', '''        alvo_tipo = RT.get("MAO_ALVO", {}).get(l)
        if w > 0.0 and alvo_tipo == "perto":
            # barspin: a mão solta e fica aberta logo acima de onde a manopla estava (o guidão gira por baixo)
            Rl = quadro_mao(l, (Rb_ @ (F - U * 0.35)).normalized(), (Rb_ @ (-U)).normalized())
            no_l = B @ (O + MANOPLA[l]) + Rb_ @ (U * RT.get("MAO_ALTURA", 0.14) + fora * 0.03)
            alvo = alvo.lerp(no_l - Rl @ OFF[l], w)
            Rm = Rm.to_quaternion().slerp(Rl.to_quaternion(), w).to_matrix()
        elif w > 0.0 and alvo_tipo == "banco_frente":
            # mão na ponta da frente do selim, pelo lado
            no_b = B @ (Rq4(f) @ (SEAT_FRENTE + fora * RT.get("PALMA_BANCO", 0.045)))
            Rl = quadro_mao(l, (no_b - P(l + "Arm")).normalized(), (Rb_ @ (-fora)).normalized())
            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ fora) * 0.18 * math.sin(math.pi * w)
            Rm = Rm.to_quaternion().slerp(Rl.to_quaternion(), w).to_matrix()
        elif w > 0.0 and alvo_tipo == "banco":''')
rep('''SEAT_NOSE = Vector((SEAT_TOP.x, max(v.y for v in _sb) - 0.035, max(v.z for v in _sb) - 0.012))   # traseira do selim''',
    '''SEAT_NOSE = Vector((SEAT_TOP.x, max(v.y for v in _sb) - 0.035, max(v.z for v in _sb) - 0.012))   # traseira do selim
SEAT_FRENTE = Vector((SEAT_TOP.x, min(v.y for v in _sb) + 0.03, max(v.z for v in _sb) - 0.015))   # bico do selim''')
rep('''            k = 1.0 - (0.85 if (RT.get("MAO_ALVO", {}).get(l) == "banco" and "Thumb" not in n) else 1.0) * msol[l]''',
    '''            k = 1.0 - (0.85 if (RT.get("MAO_ALVO", {}).get(l) in ("banco", "banco_frente") and "Thumb" not in n) else 1.0) * msol[l]''')
rep('''        if RT.get("MAO_ALVO", {}).get(l) == "banco" and msol[l] > 0.05:
            sb = _bvh_obj(PECAS["Seat"]); extra = 0.0''', '''        if RT.get("MAO_ALVO", {}).get(l) in ("banco", "banco_frente") and msol[l] > 0.05:
            sb = _bvh_obj(PECAS["Seat"]); extra = 0.0''')
# pegada mais para dentro da manopla (x-up)
rep('''        c = B @ (RS @ (O + MANOPLA[l]))
        y_t = (Rb_ @ RS3 @ (F - U * 0.35)).normalized(); p_t = Rb_ @ RS3 @ (-U)
        rg =''', '''        c = B @ (RS @ (O + MANOPLA[l] - fora * RT.get("MANOPLA_DENTRO", {}).get(l, 0.0)))
        y_t = (Rb_ @ RS3 @ (F - U * 0.35)).normalized(); p_t = Rb_ @ RS3 @ (-U)
        rg =''')
# ---- pé no apoio: sobe 3 mm por vez até não entrar no peg/pneu (depois do pose; guarda em APOIO_EXTRA)
rep('''    torc = {l: distribuir_torcao(l) for l in ("Left", "Right")}''', '''    for l in ("Left", "Right"):
        ap = RT.get("PE_ALVO", {}).get(l)
        if ap and psol[l] > 0.5 and not APOIO_FIXO:
            peca = PECAS["Front Wheel"] if ap == "pneu" else PECAS[ap]; bp = _bvh_obj(peca)
            for _ in range(15):
                hb = BVHTree.FromPolygons(_malha(), POLY_PE[l])
                if not hb.overlap(bp): break
                APOIO_EXTRA[(f, l)] = APOIO_EXTRA.get((f, l), 0.0) + 0.003
                bola2 = B @ apoio_w(ap, f) + Rb_ @ (U * APOIO_EXTRA[(f, l)])
                qf2 = Quaternion(EIXO, math.radians(-12)); fora2 = L if l == "Left" else -L
                ik2(l + "UpLeg", l + "Leg", l + "Foot", bola2 - Rb_ @ (qf2 @ PE0[l]), P(l + "UpLeg") + Rb_ @ (F * 0.6 + fora2 * 0.12 + U * 0.25))
                Mf2 = Wm(l + "Foot"); Rn2 = (Rb_ @ qf2.to_matrix() @ RF[l]).to_4x4(); Rn2.translation = Mf2.translation
                setW(l + "Foot", Rn2 @ Matrix.Diagonal(Mf2.to_scale().to_4d()))
    torc = {l: distribuir_torcao(l) for l in ("Left", "Right")}''')
rep('''POLY_MAO = {l: [p_ for p_ in _POLYS if all(_DONO[i].startswith(l + "Hand") for i in p_)] for l in ("Left", "Right")}''',
    '''POLY_MAO = {l: [p_ for p_ in _POLYS if all(_DONO[i].startswith(l + "Hand") for i in p_)] for l in ("Left", "Right")}
POLY_PE = {l: [p_ for p_ in _POLYS if all(_DONO[i].startswith((l + "Foot", l + "ToeBase")) for i in p_)] for l in ("Left", "Right")}
APOIO_FIXO = False''')
# conferência final: manoplas entram na checagem quando as duas mãos estão soltas (barspin); folga do pé no apoio
rep('''    for o in PECAS_CHECA:
        n_ = 0; partes = {}''', '''    _checa = PECAS_CHECA + ([o for n, o in PECAS.items() if n.startswith("Grip")] if (msol["Left"] > 0.5 and msol["Right"] > 0.5) else [])
    for l in ("Left", "Right"):
        ap = RT.get("PE_ALVO", {}).get(l)
        if ap and psol[l] > 0.99:
            peca = PECAS["Front Wheel"] if ap == "pneu" else PECAS[ap]; bp = _bvh_obj(peca)
            dmin = min((bp.find_nearest(vs[i])[3] or 9.0) for i in set(v for p_ in POLY_PE[l] for v in p_))
            PIOR["apoio"] = max(PIOR.get("apoio", 0.0), dmin)
    for o in _checa:
        n_ = 0; partes = {}''')
rep('''print(f"RESUMO {NOME}: tornozelo''', '''if "apoio" in PIOR: print(f"pé no apoio (peg/pneu): maior folga entre a malha do pé e a peça {PIOR['apoio']*1000:.1f} mm")
print(f"RESUMO {NOME}: tornozelo''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

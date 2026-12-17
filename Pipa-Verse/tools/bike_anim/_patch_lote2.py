p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)


rep('''    Rr = Matrix.Translation(O) @ Matrix.Rotation(-ro, 4, F) @ Matrix.Translation(-O)     # + = topo para a esquerda (como o sprint)''',
'''    _pr = O + U * RT.get("ROLL_Z", 0.0)                                                   # pivô do roll (chão, ou alto no tabletop)
    Rr = Matrix.Translation(_pr) @ Matrix.Rotation(-ro, 4, F) @ Matrix.Translation(-_pr)     # + = topo para a esquerda (como o sprint)''')
rep('''TH0 = min([(pedal_b("Right", th).y, th) for th in (math.pi / 2, -math.pi / 2)])[1]     # pé direito na frente (frente = −y)
''', '''TH0 = min([(pedal_b("Right", th).y, th) for th in (math.pi / 2, -math.pi / 2)])[1]     # pé direito na frente (frente = −y)


def TH(f):
    """Ângulo do pedivela no quadro f: fixo em TH0 (pedais nivelados) ou pedalando (uma volta por CICLO quadros, para a frente)."""
    return TH0 + (2 * math.pi * f / RT["CICLO"] if RT.get("PEDALA") else 0.0)


# assento (topo do selim no repouso) para a mão no banco
_sb = [M0["Seat"] @ Vector(c) for c in PECAS["Seat"].bound_box]
SEAT_TOP = Vector((sum(v.x for v in _sb) / 8, sum(v.y for v in _sb) / 8, max(v.z for v in _sb)))


def caminho(pts, w):
    """Ponto ao longo de uma lista de pontos (Catmull-Rom), w 0..1."""
    if len(pts) == 2: return pts[0].lerp(pts[1], w)
    n = len(pts) - 1; x = max(0.0, min(1.0, w)) * n; i = min(int(x), n - 1); t = x - i
    p0 = pts[max(0, i - 1)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(n, i + 2)]
    t2, t3 = t * t, t * t * t
    return 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)
''')
rep("def pedal_w(l, f): return Bf(f) @ pedal_b(l, TH0)", "def pedal_w(l, f): return Bf(f) @ pedal_b(l, TH(f))")
rep("    Bi = Bf(f).inverted(); c = pedal_b(l, TH0); topo = c.z + 0.0115", "    Bi = Bf(f).inverted(); c = pedal_b(l, TH(f)); topo = c.z + 0.0115")
rep('''    Mh = Wm("Hips"); Mh.translation = O + Vector((0.0, hy, hz)) + L''', '''    _qb = (B @ (O + Vector((0.0, hy, hz)))) if RT.get("QUAD_BIKE") else (O + Vector((0.0, hy, hz)))   # sentado: quadril preso ao selim
    Mh = Wm("Hips"); Mh.translation = _qb + L''')
rep('''    if ro: rotW("Spine1", Quaternion(F, math.radians(-0.6 * ro)))          # o tronco fica mais na vertical que a bike''',
'''    if ro and RT.get("SEGUE_ROLL"): rotW("Hips", Quaternion(F, math.radians(-RT["SEGUE_ROLL"] * ro)))   # corpo deita junto (tabletop)
    if ro: rotW("Spine1", Quaternion(F, math.radians(-0.6 * ro * (1 - RT.get("SEGUE_ROLL", 0.0)))))   # o tronco fica mais na vertical que a bike''')
rep('''    yaw_v = math.radians(chave("YAW", f)); yaw_d''', '''    otr = chave("OLHAR_TRAS", f)
    if otr:                                                                # olha por cima do ombro (fakie): tronco + pescoço
        rotW("Spine2", Quaternion(U, math.radians(0.35 * otr))); rotW("Neck", Quaternion(U, math.radians(0.65 * otr)))
    yaw_v = math.radians(chave("YAW", f)); yaw_d''')
rep('''        bola_p = B @ pedal_b(l, TH0) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))
        w = psol[l]
        bola_l = B @ (pedal_b(l, TH0) + fora * 0.22 - F * 0.08 + U * 0.06)   # pé solto: para trás, para cima e um pouco para fora (passa por fora do pedivela)
        bola = bola_p.lerp(bola_l, w)''', '''        bola_p = B @ pedal_b(l, TH(f)) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))
        w = psol[l]
        cam = RT.get("PE_CAMINHO", {}).get(l)
        if cam:                                                             # caminho do pé solto (bike, a partir do pedal)
            bola = bola_p + Rb_ @ caminho([Vector(c_) for c_ in cam], w)
        else:
            bola_l = B @ (pedal_b(l, TH(f)) + fora * 0.22 - F * 0.08 + U * 0.06)   # pé solto: para fora, um pouco para trás e para cima
            bola = bola_p.lerp(bola_l, w)''')
rep('''        w = msol[l]
        if w > 0.0:
            # mão solta: o braço abre para o lado e para cima, mão aberta com a palma para baixo
            ombro = P(l + "Arm"); dirl''', '''        w = msol[l]
        if w > 0.0 and RT.get("MAO_ALVO", {}).get(l) == "banco":
            # mão no banco: aberta, palma para baixo apoiada em cima do selim, dedos para a frente
            Rl = quadro_mao(l, (Rb_ @ F).normalized(), (Rb_ @ (-U)).normalized())
            no_b = B @ (SEAT_TOP + F * 0.03 + fora * 0.01) + (Rb_ @ U) * RT.get("PALMA_BANCO", 0.026)
            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ U) * 0.12 * math.sin(math.pi * w)
            Rm = Rm.to_quaternion().slerp(Rl.to_quaternion(), w).to_matrix()
        elif w > 0.0:
            # mão solta: o braço abre para o lado e para cima, mão aberta com a palma para baixo
            ombro = P(l + "Arm"); dirl''')
rep('''def colocar_bike(f):
    BR.matrix_world = Bf(f) @ BR0
    for n, o in PECAS.items():
        o.matrix_local = (BR0.inverted() @ Rs4(f) @ BR0 @ LOC_PECAS[n]) if (n in FRENTE and RT.get("STEER")) else LOC_PECAS[n]
    upd()''', '''for n in PECAS: BR["loc_th0_" + n] = [v for row in LOC_PECAS[n] for v in row]   # o player volta as peças a isto
PEDALA = bool(RT.get("PEDALA"))
GIRA_ROT = [n for n in PECAS if n in GIRA_PEDIVELA or n in PEDAIS.values() or n in RODAS_BMX]
LOCS = {}
if PEDALA:                                   # pedivela, pedais e rodas (2 voltas por volta do pedivela) em cada quadro
    for i in range(N):
        th = TH(i); BR.matrix_world = BR0
        rot_ = Matrix.Translation(C_W) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-C_W)
        for n, o in PECAS.items():
            if n in GIRA_PEDIVELA: o.matrix_world = rot_ @ M0[n]
            elif n in PEDAIS.values():
                l_ = [k for k, v in PEDAIS.items() if v == n][0]; m = M0[n].copy(); m.translation = M0[n].translation + (pedal_b(l_, th) - (O + PEDAL0[l_])); o.matrix_world = m
            elif n in RODAS_BMX:
                c_ = CR_W[n]; o.matrix_world = Matrix.Translation(c_) @ Matrix.Rotation(2 * (th - TH0), 4, 'X') @ Matrix.Translation(-c_) @ M0[n]
            else: o.matrix_world = M0[n]
        upd(); LOCS[i] = {n: o.matrix_local.copy() for n, o in PECAS.items()}


def colocar_bike(f):
    BR.matrix_world = Bf(f) @ BR0
    for n, o in PECAS.items():
        base = LOCS[f][n] if (PEDALA and f in LOCS) else LOC_PECAS[n]
        o.matrix_local = (BR0.inverted() @ Rs4(f) @ BR0 @ base) if (n in FRENTE and RT.get("STEER")) else base
    upd()''')
rep('''def toca_sela():
    vs = _malha(); arv = BVHTree.FromPolygons(vs, _POL0)
    return any(len(arv.overlap(_bvh_obj(o))) for o in SELA)''', '''def toca_sela():
    vs = _malha(); arv = BVHTree.FromPolygons(vs, _POL0)
    return any(not _PARTE[_POL0[ia][0]].startswith("braco") for o in SELA for ia, ib in arv.overlap(_bvh_obj(o)))''')
rep('''    for _ in range(14):
        SOBE[i] = s_; pose(i)
        if not toca_sela(): break
        s_ += 0.01''', '''    for _ in range(28):
        SOBE[i] = s_; pose(i)
        if not toca_sela(): break
        s_ += 0.005''')
rep('''for nm in [NOME, NOME + "_bike"] + [f"{NOME}_guidao_{n}" for n in FRENTE]:''', '''KEY_PECAS = sorted(set((FRENTE if RT.get("STEER") else []) + (GIRA_ROT if PEDALA else [])))
for nm in [NOME, NOME + "_bike"] + [f"{NOME}_guidao_{n}" for n in FRENTE] + [f"{NOME}_peca_{n}" for n in PECAS]:''')
rep('''if RT.get("STEER"):
    for n in FRENTE:
        o = PECAS[n]; o.animation_data_create(); o.animation_data.action = bpy.data.actions.new(f"{NOME}_guidao_{n}")
        o.animation_data.action.use_fake_user = True; o.rotation_mode = 'XYZ\'''', '''for n in KEY_PECAS:
    o = PECAS[n]; o.animation_data_create(); o.animation_data.action = bpy.data.actions.new(f"{NOME}_peca_{n}")
    o.animation_data.action.use_fake_user = True; o.rotation_mode = 'XYZ\'''')
rep('''    if RT.get("STEER"):
        for n in FRENTE:
            o = PECAS[n]; o.keyframe_insert("location", frame=i); o.keyframe_insert("rotation_euler", frame=i)''', '''    for n in KEY_PECAS:
        o = PECAS[n]; o.keyframe_insert("location", frame=i); o.keyframe_insert("rotation_euler", frame=i)''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

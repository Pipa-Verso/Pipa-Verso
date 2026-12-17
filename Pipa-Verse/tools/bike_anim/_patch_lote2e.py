p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


rep('''        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.30 + fora * 0.30 - Rb_ @ F * (0.35 * w))   # braço solto: cotovelo para trás''',
    '''        polo_m = P(l + "Arm") - U * 0.30 + fora * 0.30 - Rb_ @ F * (0.35 * w)   # braço solto: cotovelo para trás
        ALV[l] = (alvo.copy(), Rm.copy(), polo_m, fora)
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo_m)''')
rep('''    torc = {l: distribuir_torcao(l) for l in ("Left", "Right")}''', '''    # mão no banco: sai de dentro do selim (3 mm por vez, para fora) até não entrar mais
    for l in ("Left", "Right"):
        if RT.get("MAO_ALVO", {}).get(l) == "banco" and msol[l] > 0.05:
            sb = _bvh_obj(PECAS["Seat"]); extra = 0.0; a0, Rm0, pm0, fo0 = ALV[l]
            for _ in range(15):
                hb = BVHTree.FromPolygons(_malha(), POLY_MAO[l])
                if not hb.overlap(sb): break
                extra += 0.003
                ik2(l + "Arm", l + "ForeArm", l + "Hand", a0 + (Rb_ @ fo0) * extra, pm0)
                Mh3 = Wm(l + "Hand"); Rn3 = Rm0.to_4x4(); Rn3.translation = Mh3.translation
                setW(l + "Hand", Rn3 @ Matrix.Diagonal(Mh3.to_scale().to_4d()))
            DIAG["empurra_" + l] = extra
    torc = {l: distribuir_torcao(l) for l in ("Left", "Right")}''')
rep('''DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}; SOBE = {}; GIRO_MAO = {}''',
    '''DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}; SOBE = {}; GIRO_MAO = {}; ALV = {}''')
rep('''bio = Biomecanica(G)''', '''bio = Biomecanica(G)
POLY_MAO = {l: [p_ for p_ in _POLYS if all(_DONO[i].startswith(l + "Hand") for i in p_)] for l in ("Left", "Right")}''')
rep('''            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ fora) * 0.16 * math.sin(math.pi * w)   # passa por fora do corpo''',
    '''            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ fora) * 0.22 * math.sin(math.pi * w)   # passa por fora do corpo''')
# roteiros finais
rep('''R["seat_grab"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Left": [(0, 0.0), (18, 0.0), (22, 1.0), (26, 1.0), (31, 0.0), (41, 0.0)]},
                      MAO_ALVO={"Left": "banco"})''', '''R["seat_grab"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Left": [(0, 0.0), (18, 0.0), (22, 1.0), (26, 1.0), (31, 0.0), (41, 0.0)]},
                      MAO_ALVO={"Left": "banco"}, PALMA_BANCO=0.08, LAT=[(0, 0.0), (16, 0.0), (21, -0.09), (26, -0.09), (31, 0.0), (41, 0.0)])''')
rep('''R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.70, SEGUE_ROLL=0.65, STEER_OMBRO=0.0,''',
    '''R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.70, SEGUE_ROLL=0.65, STEER_OMBRO=0.0,
                     LAT=[(0, 0.0), (17, 0.0), (23, -0.05), (27, -0.05), (32, 0.0), (_tt["N"] - 1, 0.0)],''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

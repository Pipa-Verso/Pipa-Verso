p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


# corpo sobe junto com a parábola maior, quadro a quadro (mesma geometria corpo×bike do bunny hop aprovado)
rep('''    if auto:
        T0 = (HOP["VOO"][1] - HOP["VOO"][0]) / 30.0; T1 = voo_q / 30.0
        extra_alto = extra_alto + 9.81 * (T1 * T1 - T0 * T0) / 8.0''', '''    voo_ref = auto''')
rep('''    return dict(QUAD=quad, INC=mv(HOP["INC"]), PITCH=mv(HOP["PITCH"]), VOO=(16, 16 + voo_q), N=HOP["N"] + d)''',
    '''    return dict(QUAD=quad, INC=mv(HOP["INC"]), PITCH=mv(HOP["PITCH"]), VOO=(16, 16 + voo_q), N=HOP["N"] + d, VOO_REF=voo_ref)''')
rep('''    Mh = Wm("Hips"); Mh.translation = _qb + L''', '''    if RT.get("VOO_REF") and VOO:
        T_ = (VOO[1] - VOO[0]) / FPS; pico = G_ACEL * T_ * T_ / 8.0
        _qb = _qb + U * (altura_voo(f) * max(0.0, 1.0 - 0.306 / pico))      # o que a parábola sobe além da do bunny hop
    Mh = Wm("Hips"); Mh.translation = _qb + L''')
# pneu: contato mais à frente (60° do topo), à frente das pernas do garfo
rep('''_rad = (U * math.cos(math.radians(40)) + F * math.sin(math.radians(40))).normalized()''',
    '''_rad = (U * math.cos(math.radians(62)) + F * math.sin(math.radians(62))).normalized()''')
rep('''R["footjam"] = dict(N=56, PIVO="frente", SEGUE=0.3, PE={"Right": _FJ}, PE_ALVO={"Right": "pneu"},
                    QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (14, -0.10, 0.98), (20, -0.18, 1.02), (36, -0.18, 1.02), (44, 0.0, 0.92), (55, 0.12, 0.88)],''',
    '''R["footjam"] = dict(N=56, PIVO="frente", SEGUE=0.3, PE={"Right": _FJ}, PE_ALVO={"Right": "pneu"}, PE_POLO={"Right": (0.7, 0.20, 0.4)},
                    QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (14, -0.22, 0.92), (20, -0.30, 0.94), (36, -0.30, 0.94), (44, -0.05, 0.90), (55, 0.12, 0.88)],''')
rep('''_tw = esticar_hop(19, extra_alto=0.12)''', '''_tw = esticar_hop(19, extra_alto=0.10)''')
rep('''_CAM_TW = {"Left": [(0.0, 0.0, 0.0), (0.24, -0.10, 0.40)], "Right": [(0.0, 0.0, 0.0), (-0.24, 0.10, 0.28)]}''',
    '''_CAM_TW = {"Left": [(0.0, 0.0, 0.0), (0.28, -0.08, 0.24)], "Right": [(0.0, 0.0, 0.0), (-0.28, 0.06, 0.16)]}''')
rep('''R["hop_tailwhip"] = dict(_tw, PIVO="tras", SEGUE=0.6, PE={"Left": _PT, "Right": _PT}, PE_CAMINHO=_CAM_TW,''',
    '''R["hop_tailwhip"] = dict(_tw, PIVO="tras", SEGUE=0.6, PE={"Left": _PT, "Right": _PT}, PE_CAMINHO=_CAM_TW, PE_POLO={"Left": (0.6, 0.35, 0.3), "Right": (0.6, 0.35, 0.3)},''')
rep('''R["tailwhip_360"] = dict(_t3, PIVO="tras", SEGUE=0.6, PE={"Left": _P3, "Right": _P3}, PE_CAMINHO=_CAM_TW,''',
    '''R["tailwhip_360"] = dict(_t3, PIVO="tras", SEGUE=0.6, PE={"Left": _P3, "Right": _P3}, PE_CAMINHO=_CAM_TW, PE_POLO={"Left": (0.6, 0.35, 0.3), "Right": (0.6, 0.35, 0.3)},''')
rep('''_t3 = esticar_hop(23, extra_alto=0.12)''', '''_t3 = esticar_hop(23, extra_alto=0.10)''')
# double barspin: voo de 19 q, 720° em 12 q
rep('''_db = esticar_hop(21)
_MD = [(0, 0.0), (17, 0.0), (19, 1.0), (33, 1.0), (35, 0.0), (_db["N"] - 1, 0.0)]''', '''_db = esticar_hop(19)
_MD = [(0, 0.0), (17, 0.0), (19, 1.0), (31, 1.0), (33, 0.0), (_db["N"] - 1, 0.0)]''')
rep('''STEER=[(0, 0.0), (19, 0.0), (33, 720.0), (_db["N"] - 1, 720.0)], STEER_OMBRO=0.0)''', '''STEER=[(0, 0.0), (19, 0.0), (31, 720.0), (_db["N"] - 1, 720.0)], STEER_OMBRO=0.0)''')
rep('''                        STEER=[(0, 0.0), (19, 0.0), (33, 360.0), (_db["N"] - 1, 360.0)], STEER_OMBRO=0.0,
                        YAW=[(0, 0.0), (12, 0.0), (16, 40.0), (26, 200.0), (35, 350.0), (37, 360.0), (_db["N"] - 1, 360.0)])''',
    '''                        STEER=[(0, 0.0), (19, 0.0), (31, 360.0), (_db["N"] - 1, 360.0)], STEER_OMBRO=0.0,
                        YAW=[(0, 0.0), (12, 0.0), (16, 40.0), (25, 200.0), (33, 350.0), (35, 360.0), (_db["N"] - 1, 360.0)])''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

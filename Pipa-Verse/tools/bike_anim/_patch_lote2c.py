p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)


# mão no banco: segura a LATERAL do bico do selim (o quadril ocupa o topo no salto), mão no prolongamento do braço,
# palma para dentro, dedos meio fechados
rep('''SEAT_TOP = Vector((sum(v.x for v in _sb) / 8, sum(v.y for v in _sb) / 8, max(v.z for v in _sb)))''',
    '''SEAT_TOP = Vector((sum(v.x for v in _sb) / 8, sum(v.y for v in _sb) / 8, max(v.z for v in _sb)))
SEAT_NOSE = Vector((SEAT_TOP.x, min(v.y for v in _sb) + 0.035, max(v.z for v in _sb) - 0.012))''')
rep('''            Rl = quadro_mao(l, (Rb_ @ F).normalized(), (Rb_ @ (-U)).normalized())
            no_b = B @ (SEAT_TOP + F * 0.03 + fora * 0.01) + (Rb_ @ U) * RT.get("PALMA_BANCO", 0.026)''',
    '''            no_b = B @ (SEAT_NOSE + fora * RT.get("PALMA_BANCO", 0.048))
            Rl = quadro_mao(l, (no_b - P(l + "Arm")).normalized(), (Rb_ @ (-fora)).normalized())''')
rep('''            l = "Left" if n.startswith("Left") else "Right"; k = 1.0 - msol[l]''',
    '''            l = "Left" if n.startswith("Left") else "Right"
            k = 1.0 - (0.4 if RT.get("MAO_ALVO", {}).get(l) == "banco" else 1.0) * msol[l]   # no banco: meio fechada''')
# roteiros
rep('''R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, PE={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                    PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (-0.02, -0.18, 0.42), (-0.12, -0.26, 0.50), (-0.26, -0.30, 0.30)]})''',
    '''_INC_CC = [(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 0.9), (23, 0.55), (26, 0.55), (31, 0.9), (33, 1.1), (41, 1.0)]
R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, INC=_INC_CC, PE={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                    PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.04, -0.22, 0.30), (-0.08, -0.40, 0.36), (-0.24, -0.44, 0.22)]})''')
rep('''STEER=[(0, 0.0), (17, 0.0), (22, 170.0), (25, 170.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.05)''',
    '''STEER=[(0, 0.0), (17, 0.0), (22, 100.0), (25, 100.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.15)''')
rep('''R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.55, SEGUE_ROLL=0.35, STEER_OMBRO=0.0,
                     ROLL=[(0, 0.0), (17, 0.0), (23, -50.0), (27, -52.0), (32, 0.0), (_tt["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (17, 0.0), (23, -25.0), (27, -25.0), (32, 0.0), (_tt["N"] - 1, 0.0)])''',
    '''R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.70, SEGUE_ROLL=0.55, STEER_OMBRO=0.0,
                     ROLL=[(0, 0.0), (17, 0.0), (23, -35.0), (27, -36.0), (32, 0.0), (_tt["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (17, 0.0), (23, -15.0), (27, -15.0), (32, 0.0), (_tt["N"] - 1, 0.0)])''')
rep('''MAO_ALVO={"Left": "banco"}, STEER=[(0, 0.0), (18, 0.0), (23, 80.0), (27, 80.0), (32, 0.0), (_tt["N"] - 1, 0.0)])''',
    '''MAO_ALVO={"Left": "banco"}, STEER=[(0, 0.0), (18, 0.0), (23, 60.0), (27, 60.0), (32, 0.0), (_tt["N"] - 1, 0.0)])''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()
ANCORA = '''RT = dict(R[MAN], **globals().get("RT_G", {}))'''
assert ANCORA in s
BLOCO = '''# ================================================================ LOTE 3 (18/10/2026)
# Pesquisa: barspin = bunny hop alto, uma mão empurra o guidão e a outra pega de volta antes do pouso (o garfo e a roda da
# frente giram junto); tailwhip = o quadro dá uma volta em volta da direção enquanto as mãos seguram o guidão parado e os pés
# saem (o pé de trás chuta), o corpo fica por cima; footjam = um pé trava o pneu da frente e a traseira sobe; whiplash = na
# posição de hang five a perna livre passa por cima do quadro e o quadro gira; hang five = nose manual com um pé no peg da
# frente e a outra perna solta para equilibrar; peg wheelie = em pé nos pegs de trás com a frente no ar; backflip = sai de
# rampa e corpo e bike giram juntos para trás; decade = com a frente no ar o corpo passa em volta da caixa de direção junto
# com o guidão.
_bs = esticar_hop(17, extra_alto=0.04)
_MB = [(0, 0.0), (17, 0.0), (19, 1.0), (29, 1.0), (31, 0.0), (_bs["N"] - 1, 0.0)]
R["hop_barspin"] = dict(_bs, PIVO="tras", SEGUE=0.6, MAO={"Left": _MB, "Right": _MB}, MAO_ALVO={"Left": "perto", "Right": "perto"},
                        STEER=[(0, 0.0), (19, 0.0), (29, 360.0), (_bs["N"] - 1, 360.0)], STEER_OMBRO=0.0)
_db = esticar_hop(21, extra_alto=0.08)
_MD = [(0, 0.0), (17, 0.0), (19, 1.0), (33, 1.0), (35, 0.0), (_db["N"] - 1, 0.0)]
R["double_barspin"] = dict(_db, PIVO="tras", SEGUE=0.6, MAO={"Left": _MD, "Right": _MD}, MAO_ALVO={"Left": "perto", "Right": "perto"},
                           STEER=[(0, 0.0), (19, 0.0), (33, 720.0), (_db["N"] - 1, 720.0)], STEER_OMBRO=0.0)
R["truckdriver"] = dict(_db, PIVO="tras", SEGUE=0.6, MAO={"Left": _MD, "Right": _MD}, MAO_ALVO={"Left": "perto", "Right": "perto"},
                        STEER=[(0, 0.0), (19, 0.0), (33, 360.0), (_db["N"] - 1, 360.0)], STEER_OMBRO=0.0,
                        YAW=[(0, 0.0), (12, 0.0), (16, 40.0), (26, 200.0), (35, 350.0), (37, 360.0), (_db["N"] - 1, 360.0)])
_tw = esticar_hop(19, extra_alto=0.16)
_PT = [(0, 0.0), (17, 0.0), (20, 1.0), (30, 1.0), (33, 0.0), (_tw["N"] - 1, 0.0)]
_CAM_TW = {"Left": [(0.0, 0.0, 0.0), (0.22, -0.02, 0.36)], "Right": [(0.0, 0.0, 0.0), (-0.22, 0.04, 0.32)]}
R["hop_tailwhip"] = dict(_tw, PIVO="tras", SEGUE=0.6, PE={"Left": _PT, "Right": _PT}, PE_CAMINHO=_CAM_TW,
                         QUADRO=[(0, 0.0), (20, 0.0), (30, 360.0), (_tw["N"] - 1, 360.0)])
_t3 = esticar_hop(23, extra_alto=0.20)
_P3 = [(0, 0.0), (17, 0.0), (20, 1.0), (34, 1.0), (37, 0.0), (_t3["N"] - 1, 0.0)]
R["tailwhip_360"] = dict(_t3, PIVO="tras", SEGUE=0.6, PE={"Left": _P3, "Right": _P3}, PE_CAMINHO=_CAM_TW,
                         QUADRO=[(0, 0.0), (21, 0.0), (33, 360.0), (_t3["N"] - 1, 360.0)],
                         YAW=[(0, 0.0), (12, 0.0), (16, -40.0), (27, -200.0), (37, -350.0), (39, -360.0), (_t3["N"] - 1, -360.0)])
# footjam: pé direito (da frente) trava o pneu da frente, traseira sobe ~15°, corpo à frente sobre o guidão
_FJ = [(0, 0.0), (6, 0.0), (12, 1.0), (40, 1.0), (46, 0.0), (55, 0.0)]
R["footjam"] = dict(N=56, PIVO="frente", SEGUE=0.3, PE={"Right": _FJ}, PE_ALVO={"Right": "pneu"},
                    QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (14, -0.10, 0.98), (20, -0.18, 1.02), (36, -0.18, 1.02), (44, 0.0, 0.92), (55, 0.12, 0.88)],
                    INC=[(0, 1.0), (14, 1.1), (20, 1.1), (36, 1.1), (44, 1.0), (55, 1.0)],
                    PITCH=[(0, 0.0), (12, 0.0), (20, -14.0), (36, -14.0), (44, 0.0), (55, 0.0)])
_FJW = [(0, 0.0), (6, 0.0), (12, 1.0), (62, 1.0), (68, 0.0), (75, 0.0)]
R["footjam_tailwhip"] = dict(N=76, PIVO="frente", SEGUE=0.3, PE={"Right": _FJW, "Left": [(0, 0.0), (18, 0.0), (24, 1.0), (54, 1.0), (60, 0.0), (75, 0.0)]},
                             PE_ALVO={"Right": "pneu"}, PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.24, 0.0, 0.42)]},
                             QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (14, -0.10, 0.98), (20, -0.18, 1.04), (56, -0.18, 1.04), (64, 0.0, 0.92), (75, 0.12, 0.88)],
                             INC=[(0, 1.0), (14, 1.1), (60, 1.1), (66, 1.0), (75, 1.0)],
                             PITCH=[(0, 0.0), (12, 0.0), (20, -12.0), (58, -12.0), (66, 0.0), (75, 0.0)],
                             QUADRO=[(0, 0.0), (26, 0.0), (52, 360.0), (75, 360.0)])
# hang five: nose manual em laço com o pé direito no peg da frente direito, perna esquerda solta para trás
R["hang_five"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.4, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002"},
                      PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.18, 0.30, 0.20)]},
                      QUAD=lambda f: (-0.42 - 0.008 * math.sin(2 * math.pi * f / 40), 0.98 + 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                      INC=lambda f: 1.1, PITCH=lambda f: -10.0 - 1.0 * math.sin(2 * math.pi * f / 40 + 0.5))
# peg wheelie: em pé nos dois pegs de trás, frente no ar em laço
R["peg_wheelie"] = dict(N=41, LACO=True, PIVO="tras", SEGUE=0.5, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg", "Left": "Peg.001"},
                        QUAD=lambda f: (0.42 + 0.008 * math.sin(2 * math.pi * f / 40), 0.98 - 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                        INC=lambda f: 0.9, PITCH=lambda f: 15.0 + 1.2 * math.sin(2 * math.pi * f / 40 + 0.5))
# hitchhiker: os dois pés nos pegs da frente, bike inclinada à frente na roda da frente, em laço
R["hitchhiker"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.3, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002", "Left": "Peg.003"},
                       QUAD=lambda f: (-0.55 - 0.008 * math.sin(2 * math.pi * f / 40), 1.0 + 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                       INC=lambda f: 0.9, PITCH=lambda f: -16.0 - 1.0 * math.sin(2 * math.pi * f / 40 + 0.5))
# whiplash: hang five + a perna livre passa por cima do quadro enquanto o quadro dá a volta
R["whiplash"] = dict(N=76, PIVO="frente", SEGUE=0.4, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002"},
                     PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.18, 0.30, 0.20), (0.10, 0.0, 0.55), (0.18, 0.30, 0.20)]},
                     PE_FASE={"Left": [(0, 0.0), (20, 0.33), (40, 0.66), (60, 1.0), (75, 1.0)]},
                     QUAD=[(0, -0.42, 0.98), (75, -0.42, 0.98)], INC=[(0, 1.1), (75, 1.1)],
                     PITCH=[(0, -10.0), (75, -10.0)], QUADRO=[(0, 0.0), (15, 0.0), (60, -360.0), (75, -360.0)])
# backflip: rampa; voo de 1 s, corpo e bike giram juntos 360° para trás, corpo encolhido
_bf = esticar_hop(30, extra_alto=0.0)
R["backflip"] = dict(_bf, PIVO="tras", SEGUE=0.6, FLIP_Z=0.75, FLIP=[(0, 0.0), (17, 0.0), (21, 20.0), (34, 200.0), (43, 345.0), (46, 360.0), (_bf["N"] - 1, 360.0)])
# decade: frente no ar, o corpo dá a volta em volta da caixa de direção junto com o guidão (pés soltos)
R["decade"] = dict(N=70, PIVO="tras", SEGUE=0.0, PE={"Right": [(0, 0.0), (10, 0.0), (16, 1.0), (54, 1.0), (60, 0.0), (69, 0.0)], "Left": [(0, 0.0), (10, 0.0), (16, 1.0), (54, 1.0), (60, 0.0), (69, 0.0)]},
                   PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.10, -0.10, 0.30)], "Right": [(0.0, 0.0, 0.0), (-0.10, -0.10, 0.30)]},
                   QUAD=[(0, 0.12, 0.88), (10, 0.12, 0.88), (16, 0.0, 1.10), (54, 0.0, 1.10), (60, 0.12, 0.88), (69, 0.12, 0.88)],
                   PITCH=[(0, 0.0), (8, 0.0), (16, 25.0), (54, 25.0), (62, 0.0), (69, 0.0)],
                   STEER=[(0, 0.0), (18, 0.0), (52, 360.0), (69, 360.0)], ORBITA=[(0, 0.0), (18, 0.0), (52, 360.0), (69, 360.0)], STEER_OMBRO=0.0)
# can-can (caminho novo): a bike inclina para o lado da perna que fica (direita) e a perna esquerda passa POR CIMA do tubo
# superior, à frente do joelho direito, sem cruzar por dentro da outra perna
R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, ROLL_Z=0.45, SEGUE_ROLL=0.3,
                    ROLL=[(0, 0.0), (17, 0.0), (22, -18.0), (27, -18.0), (32, 0.0), (41, 0.0)],
                    PE={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                    PE_POLO={"Left": (0.7, -0.10, 0.7)},
                    PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.05, -0.20, 0.32), (-0.04, -0.42, 0.40), (-0.14, -0.50, 0.30)]},
                    INC=[(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 0.8), (23, 0.6), (26, 0.6), (31, 0.9), (33, 1.1), (41, 1.0)])
# x-up (caminho novo): giro menor (70°), as mãos pegam mais para dentro da manopla e o corpo vai à frente
R["x_up"] = dict(HOP, PIVO="tras", SEGUE=0.6, STEER=[(0, 0.0), (17, 0.0), (22, 70.0), (25, 70.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.2,
                 MANOPLA_DENTRO={"Left": 0.04, "Right": 0.04},
                 QUAD=[(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.20, 1.12), (22, 0.04, 1.13), (25, 0.04, 1.12), (29, 0.12, 1.02), (33, 0.11, 0.84), (41, 0.12, 0.88)],
                 INC=[(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 1.15), (22, 1.25), (25, 1.25), (29, 0.9), (33, 1.1), (41, 1.0)])
# seat grab (caminho novo): mão esquerda na ponta da frente do selim; o quadril sai para trás e para a direita
_LT = [(0, 0.0), (16, 0.0), (21, -0.06), (26, -0.06), (31, 0.0), (41, 0.0)]
_QSG = [(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.36, 1.12), (24, 0.30, 1.15), (29, 0.14, 1.02), (33, 0.11, 0.84), (41, 0.12, 0.88)]
R["seat_grab"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Left": [(0, 0.0), (18, 0.0), (22, 1.0), (26, 1.0), (31, 0.0), (41, 0.0)]},
                      MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=0.045, LAT=_LT, QUAD=_QSG)
# superman seat grab: as duas pernas saem para trás esticadas, corpo quase na horizontal, mão esquerda no bico do selim
_sm = esticar_hop(21, extra_alto=0.10)
_PS = [(0, 0.0), (17, 0.0), (22, 1.0), (31, 1.0), (35, 0.0), (_sm["N"] - 1, 0.0)]
R["superman_seat_grab"] = dict(_sm, PIVO="tras", SEGUE=0.6, PE={"Left": _PS, "Right": _PS},
                               PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.08, 0.35, 0.30), (0.10, 0.62, 0.45)], "Right": [(0.0, 0.0, 0.0), (-0.08, 0.50, 0.30), (-0.10, 0.78, 0.45)]},
                               MAO={"Left": [(0, 0.0), (18, 0.0), (23, 1.0), (31, 1.0), (35, 0.0), (_sm["N"] - 1, 0.0)]}, MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=0.045,
                               INC=[(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 1.2), (24, 1.45), (30, 1.45), (35, 0.95), (_sm["N"] - 1, 1.0)])
# toboggan (caminho novo): mão esquerda no bico do selim, quadril para trás e para o lado, guidão girado 45° com a mão direita
_tb = esticar_hop(17)
R["toboggan"] = dict(_tb, PIVO="tras", SEGUE=0.6, STEER_OMBRO=0.1, MAO={"Left": [(0, 0.0), (17, 0.0), (22, 1.0), (27, 1.0), (32, 0.0), (_tb["N"] - 1, 0.0)]},
                     MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=0.045, LAT=[(0, 0.0), (17, 0.0), (22, -0.06), (27, -0.06), (32, 0.0), (_tb["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (18, 0.0), (23, 45.0), (27, 45.0), (32, 0.0), (_tb["N"] - 1, 0.0)])

'''
s = s.replace(ANCORA, BLOCO + ANCORA, 1)
open(p, "w", encoding="utf-8").write(s)
print("ok")
s = open(p, encoding="utf-8").read()
def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)
# caminho do pé com fase própria (whiplash: a perna passa por cima do quadro e volta)
rep('''            bola = bola_p + Rb_ @ caminho([Vector(c_) for c_ in cam], w)''',
    '''            fase_ = cr(RT["PE_FASE"][l], f) if RT.get("PE_FASE", {}).get(l) else w
            bola = bola_p.lerp(bola_p + Rb_ @ caminho([Vector(c_) for c_ in cam], fase_), w)''')
# decade: o corpo dá a volta na caixa de direção junto com o guidão (mãos posadas no guidão reto; depois tudo gira junto)
rep('''    B = B4(f); Rb_ = B.to_3x3(); inc = chave("INC", f, padrao=1.0); RS = Rs4(f); RS3 = RS.to_3x3()''',
    '''    B = B4(f); Rb_ = B.to_3x3(); inc = chave("INC", f, padrao=1.0); RS = Rs4(f) if not RT.get("ORBITA") else Matrix.Identity(4); RS3 = RS.to_3x3()''')
rep('''    if abs(yaw_v) > 1e-6 or chave("FLIP", f):''', '''    orb = chave("ORBITA", f)
    if orb:
        Ro = Matrix.Translation(_stem) @ Matrix.Rotation(math.radians(orb), 4, EIXO_DIR) @ Matrix.Translation(-_stem)
        setW("Hips", B @ Ro @ B.inverted() @ Wm("Hips"))
    if abs(yaw_v) > 1e-6 or chave("FLIP", f):''')
open(p, "w", encoding="utf-8").write(s)
print("ok2")

p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


# inclinação extra da bike só (sem o corpo acompanhar): nariz para baixo durante o giro do quadro
rep('''    p = math.radians(chave("PITCH", f)); h = altura_voo(f); ro = math.radians(chave("ROLL", f))''',
    '''    p = math.radians(chave("PITCH", f) + chave("PITCH_EXTRA", f)); h = altura_voo(f); ro = math.radians(chave("ROLL", f))''')
ANC = '''RT = dict(R[MAN], **globals().get("RT_G", {}))'''
BLOCO = '''# ================================================================ LOTE 4 (18/10/2026): roteiros PARAMÉTRICOS (o otimizador escolhe
# poucos números que valem a manobra inteira — nada de ajuste quadro a quadro). PARAM_G = {nome: valor}.
PAR = globals().get("PARAM_G", {})
def par(k, d): return float(PAR.get(k, d))


def _tailwhip(yaw=0.0):
    v = int(round(par("voo", 25))); tw = esticar_hop(v, extra_alto=par("alto", 0.10))
    q0 = 16 + 0.12 * v; q1 = 16 + 0.82 * v; meio = (q0 + q1) / 2; fim = tw["N"] - 1
    PE4 = [(0, 0.0), (15, 0.0), (q0, 1.0), (q1, 1.0), (16 + v + 1, 0.0), (fim, 0.0)]
    fo, ci = par("pe_fora", 0.10), par("pe_cima", 0.26)
    cam = {"Left": [(0.0, 0.0, 0.0), (fo, -0.08, ci)], "Right": [(0.0, 0.0, 0.0), (-fo - 0.04, 0.06, ci - 0.04)]}
    d = dict(tw, PIVO="tras", SEGUE=0.6, SOBE_MAX=int(par("sobe_max", 30)), PE={"Left": PE4, "Right": PE4}, PE_CAMINHO=cam,
             PE_POLO={"Left": (0.7, 0.30, 0.4), "Right": (0.7, 0.30, 0.4)}, QUADRO_INCL=par("incl", 20.0),
             QUADRO=[(0, 0.0), (q0 + 1, 0.0), (q1 - 1, 360.0), (fim, 360.0)],
             PITCH_EXTRA=[(0, 0.0), (q0, 0.0), (meio, par("pitch_whip", -12.0)), (q1, 0.0), (fim, 0.0)],
             JOELHO_FORA_Right=[(0, 0.0), (15, 0.0), (q0, 0.06), (q1, 0.06), (q1 + 3, 0.0), (fim, 0.0)])
    if yaw:
        d["YAW"] = [(0, 0.0), (12, 0.0), (16, yaw * 0.11), (meio, yaw * 0.55), (16 + v, yaw * 0.97), (16 + v + 2, yaw), (fim, yaw)]
    return d


R["hop_tailwhip"] = _tailwhip()
R["tailwhip_360"] = _tailwhip(-360.0)
# footjam: pé direito ATRAVESSADO em cima do pneu da frente, logo atrás da coroa do garfo; bike quase parada, corpo à frente
_FJ4 = [(0, 0.0), (6, 0.0), (12, 1.0), (40, 1.0), (46, 0.0), (55, 0.0)]
R["footjam"] = dict(N=56, PIVO="frente", SEGUE=0.3, PE={"Right": _FJ4}, PE_ALVO={"Right": "pneu_tras"}, PE_YAW={"Right": par("pe_yaw", 75.0)},
                    PE_POLO={"Right": (0.4, par("joelho_fora", 0.45), 0.4)}, GIRO_SEMPRE=True,
                    QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (14, par("hy", -0.30) * 0.7, par("hz", 0.98)), (20, par("hy", -0.30), par("hz", 0.98)),
                          (36, par("hy", -0.30), par("hz", 0.98)), (44, -0.05, 0.90), (55, 0.12, 0.88)],
                    LAT=[(0, 0.0), (8, 0.0), (16, par("lat", -0.06)), (36, par("lat", -0.06)), (44, 0.0), (55, 0.0)],
                    INC=[(0, 1.0), (14, par("inc", 1.1)), (36, par("inc", 1.1)), (44, 1.0), (55, 1.0)],
                    PITCH=[(0, 0.0), (12, 0.0), (20, par("pitch", -12.0)), (36, par("pitch", -12.0)), (44, 0.0), (55, 0.0)])
_fjt = dict(R["footjam"]); _NF = 76
R["footjam_tailwhip"] = dict(_fjt, N=_NF, PE={"Right": [(0, 0.0), (6, 0.0), (12, 1.0), (62, 1.0), (68, 0.0), (75, 0.0)], "Left": [(0, 0.0), (18, 0.0), (24, 1.0), (54, 1.0), (60, 0.0), (75, 0.0)]},
                             PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (par("pe_fora", 0.12), -0.05, par("pe_cima", 0.35))]},
                             QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (14, par("hy", -0.30) * 0.7, par("hz", 0.98)), (20, par("hy", -0.30), par("hz", 0.98)),
                                   (56, par("hy", -0.30), par("hz", 0.98)), (64, -0.05, 0.90), (75, 0.12, 0.88)],
                             LAT=[(0, 0.0), (8, 0.0), (16, par("lat", -0.06)), (56, par("lat", -0.06)), (64, 0.0), (75, 0.0)],
                             INC=[(0, 1.0), (14, par("inc", 1.1)), (60, par("inc", 1.1)), (66, 1.0), (75, 1.0)],
                             PITCH=[(0, 0.0), (12, 0.0), (20, par("pitch", -12.0)), (58, par("pitch", -12.0)), (66, 0.0), (75, 0.0)],
                             QUADRO=[(0, 0.0), (26, 0.0), (52, 360.0), (75, 360.0)], QUADRO_INCL=par("incl", 15.0), SOBE_MAX=0)
# whiplash: em pé no peg da frente (hang five), a perna livre sobe e o quadro (inclinado) passa por baixo dela
R["whiplash"] = dict(N=76, PIVO="frente", SEGUE=0.4, SOBE_MAX=0, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002"}, GIRO_SEMPRE=True,
                     PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.16, -0.38, 0.12), (par("pe_fora", 0.22), par("pe_y", -0.30), par("pe_cima", 0.30)), (0.16, -0.38, 0.12)]},
                     PE_FASE={"Left": [(0, 0.5), (12, 0.5), (18, 0.75), (55, 0.75), (62, 0.5), (75, 0.5)]},
                     PE_POLO={"Left": (0.6, 0.35, 0.3)},
                     QUAD=[(0, -0.34, par("hz", 0.95)), (75, -0.34, par("hz", 0.95))], INC=[(0, par("inc", 0.85)), (75, par("inc", 0.85))],
                     PITCH=[(0, par("pitch", -10.0)), (75, par("pitch", -10.0))], QUADRO_INCL=par("incl", 25.0),
                     QUADRO=[(0, 0.0), (15, 0.0), (60, -360.0), (75, -360.0)])
# decade: bike apoiada na traseira (frente alta); o corpo dá a volta na caixa de direção POR FORA do guidão, junto com ele
R["decade"] = dict(N=70, PIVO="tras", SEGUE=0.0, SOBE_MAX=0,
                   PE={"Right": [(0, 0.0), (10, 0.0), (16, 1.0), (54, 1.0), (60, 0.0), (69, 0.0)], "Left": [(0, 0.0), (10, 0.0), (16, 1.0), (54, 1.0), (60, 0.0), (69, 0.0)]},
                   PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.10, par("pe_y", -0.10), par("pe_cima", 0.30))], "Right": [(0.0, 0.0, 0.0), (-0.10, par("pe_y", -0.10), par("pe_cima", 0.30))]},
                   QUAD=[(0, 0.12, 0.88), (10, 0.12, 0.88), (16, par("hy", 0.20), par("hz", 1.05)), (54, par("hy", 0.20), par("hz", 1.05)), (60, 0.12, 0.88), (69, 0.12, 0.88)],
                   INC=[(0, 1.0), (16, par("inc", 0.6)), (54, par("inc", 0.6)), (60, 1.0), (69, 1.0)],
                   PITCH=[(0, 0.0), (8, 0.0), (16, par("pitch", 35.0)), (54, par("pitch", 35.0)), (62, 0.0), (69, 0.0)],
                   STEER=[(0, 0.0), (18, 0.0), (52, 360.0), (69, 360.0)], ORBITA=[(0, 0.0), (18, 0.0), (52, 360.0), (69, 360.0)], STEER_OMBRO=0.0)
# can-can, x-up, toboggan paramétricos
_INC_C4 = [(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 0.8), (23, par("inc", 0.6)), (26, par("inc", 0.6)), (31, 0.9), (33, 1.1), (41, 1.0)]
R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, ROLL_Z=0.45, SEGUE_ROLL=0.3, INC=_INC_C4,
                    ROLL=[(0, 0.0), (17, 0.0), (22, par("roll", -18.0)), (27, par("roll", -18.0)), (32, 0.0), (41, 0.0)],
                    PE={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                    PE_POLO={"Left": (0.7, -0.10, par("polo_cima", 0.7))},
                    PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.05, -0.20, par("cc_z", 0.32)), (-0.04, par("cc_y", -0.42), par("cc_z", 0.32) + 0.08), (par("cc_x", -0.14), par("cc_y", -0.42) - 0.08, par("cc_z", 0.32) - 0.02)]})
R["x_up"] = dict(HOP, PIVO="tras", SEGUE=0.6, STEER=[(0, 0.0), (17, 0.0), (22, par("steer", 70.0)), (25, par("steer", 70.0)), (30, 0.0), (41, 0.0)], STEER_OMBRO=par("ombro", 0.2),
                 MANOPLA_DENTRO={"Left": par("dentro", 0.04), "Right": par("dentro", 0.04)},
                 QUAD=[(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.20, 1.12), (22, par("hy", 0.04), 1.13), (25, par("hy", 0.04), 1.12), (29, 0.12, 1.02), (33, 0.11, 0.84), (41, 0.12, 0.88)],
                 INC=[(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 1.15), (22, par("inc", 1.25)), (25, par("inc", 1.25)), (29, 0.9), (33, 1.1), (41, 1.0)])
_tb4 = esticar_hop(17)
R["toboggan"] = dict(_tb4, PIVO="tras", SEGUE=0.6, STEER_OMBRO=0.0,
                     QUAD=[(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.36, 1.12), (25, par("hy", 0.30), 1.15), (31, 0.14, 1.02), (35, 0.11, 0.84), (_tb4["N"] - 1, 0.12, 0.88)],
                     MAO={"Left": [(0, 0.0), (17, 0.0), (22, 1.0), (27, 1.0), (32, 0.0), (_tb4["N"] - 1, 0.0)]},
                     MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=par("palma", 0.05),
                     LAT=[(0, 0.0), (17, 0.0), (22, par("lat", -0.08)), (27, par("lat", -0.08)), (32, 0.0), (_tb4["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (18, 0.0), (23, par("steer", 30.0)), (27, par("steer", 30.0)), (32, 0.0), (_tb4["N"] - 1, 0.0)])

'''
s = s.replace(ANC, BLOCO + ANC, 1)
open(p, "w", encoding="utf-8").write(s)
print("ok")

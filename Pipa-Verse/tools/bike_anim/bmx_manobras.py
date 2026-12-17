# MANOBRAS DA BMX (17/10/2026, Eduardo: "faça as animações ... da bike" — catálogo Bike.Catalogo, lote 1).
# Gerador ÚNICO da família, derivado do bmx_bunnyhop_APROVADA (só lendo): mesmas medidas da BMX azul, mão fechada na
# manopla, pé no pedal com a lei do tornozelo e contato da sola pela malha, pedais nivelados com o pé direito na frente.
# Cada manobra é um ROTEIRO (chaves Catmull-Rom): quadril no mundo, inclinação do tronco, giro da bike em volta do contato
# de uma roda (pitch), voo de gravidade real, giro do conjunto no ar (yaw), inclinação lateral (roll), guidão (steer),
# mão solta e pé solto. Conferências DENTRO do gerador, em TODOS os quadros: Biomecanica (todas as juntas), tornozelo,
# torção do antebraço repartida nos ForeArmTwist (≤ 36° por junta), membro × corpo / membro × membro (colisao.py),
# corpo × peças da BMX pela malha (manoplas e pedais = contatos de propósito, fora), sola × pedal, tremor.
# Grava SÓ ações novas bmx_<id> (corpo) + bmx_<id>_bike (BMX_Azul) [+ bmx_<id>_guidao_<peça> quando o guidão vira].
# Uso: MANOBRA_G = "manual"; exec(open(este arquivo).read())
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
SPRINT = r"D:\Pipa Verse\Pipa-Verse\tools\bike_anim\pedalar_bmx_sprint_APROVADA_fonte.py"
_s = open(SPRINT, encoding="utf-8").read()
_base = _s[:_s.index("DEDOS = None; LOG = []")]
_pecas = _s[_s.index("# ---- peças da BMX azul"):_s.index("def pecas_bmx(th, fr):")]
exec(compile(_base, SPRINT, "exec"), globals())
MAN = globals()["MANOBRA_G"]; NOME = "bmx_" + MAN; G_ACEL = 9.81; FPS = 30
ESC_B = float(bpy.data.objects["BMX_Azul"].get("escala_proposta", 1.0))
if ESC_B != 1.0:                                     # proposta: BMX menor (aro 16) — só na cópia do .blend
    MANOPLA = {l: v * ESC_B for l, v in MANOPLA.items()}; CENTRO = CENTRO * ESC_B
    EIXO0 = {l: v * ESC_B for l, v in EIXO0.items()}; PEDAL0 = {l: v * ESC_B for l, v in PEDAL0.items()}
    R_MANOPLA = R_MANOPLA * ESC_B; RAIO_PEDIVELA = RAIO_PEDIVELA * ESC_B


def cr(keys, f, i=1):
    """Catmull-Rom nas chaves (quadro, v1, v2...): velocidade contínua; patamar segura parado."""
    ks = [(k[0], k[i]) for k in keys]
    if f <= ks[0][0]: return ks[0][1]
    if f >= ks[-1][0]: return ks[-1][1]
    for j in range(len(ks) - 1):
        if ks[j][0] <= f <= ks[j + 1][0]: break
    p0 = ks[max(0, j - 1)]; p1 = ks[j]; p2 = ks[j + 1]; p3 = ks[min(len(ks) - 1, j + 2)]
    t = (f - p1[0]) / (p2[0] - p1[0])
    m1 = (p2[1] - p0[1]) / max(1e-6, (p2[0] - p0[0])) * (p2[0] - p1[0])
    m2 = (p3[1] - p1[1]) / max(1e-6, (p3[0] - p1[0])) * (p2[0] - p1[0])
    if p1[1] == p2[1]: m1 = m2 = 0.0
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * p1[1] + (t3 - 2 * t2 + t) * m1 + (-2 * t3 + 3 * t2) * p2[1] + (t3 - t2) * m2


def ss(x): x = max(0.0, min(1.0, x)); return x * x * (3 - 2 * x)


# ---------------------------------------------------------------- roteiros
# QUAD (q, y, z): quadril no mundo em relação ao chão sob o pedivela (+y = para trás); INC: fração da inclinação do tronco
# do pedalar em pé; PITCH graus (+ = frente sobe) em volta do contato da roda PIVO; VOO (decola, pousa) da roda PIVO… e o
# conjunto; YAW graus (giro no ar); ROLL graus (+ = bike para a esquerda); LAT m (quadril para a esquerda); STEER graus;
# MAO / PE: {lado: chaves (q, peso 0..1)}; SEGUE: quanto o corpo acompanha o pitch; LACO: ciclo (último = primeiro).
# Bunny hop aprovado (referência dos saltos): QUAD/INC/PITCH/VOO abaixo em HOP.
HOP = dict(QUAD=[(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.28, 1.12), (24, 0.14, 1.15),
                 (29, 0.12, 1.02), (33, 0.11, 0.84), (41, 0.12, 0.88)],
           INC=[(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 1.15), (24, 1.0), (29, 0.9), (33, 1.1), (41, 1.0)],
           PITCH=[(0, 0.0), (11, 0.0), (15, 20.0), (19, 15.0), (24, 0.0), (28, -2.0), (31, 0.0), (41, 0.0)],
           VOO=(16, 31), N=42)


def esticar_hop(voo_q, extra_alto=0.0, auto=True):
    """Bunny hop com o voo esticado para voo_q quadros (giros pedem mais tempo no ar): as chaves do voo e do pouso andam.
    auto: o corpo sobe também o que a parábola da bike sobe a mais que a do bunny hop aprovado (g·T²/8)."""
    d = voo_q - (HOP["VOO"][1] - HOP["VOO"][0])
    voo_ref = auto
    def mv(ks):
        out = []
        for k in ks:
            q = k[0]
            if q > 16: q = q + d if q >= 24 else 16 + (q - 16) * (voo_q / 15.0)
            out.append((round(q, 2),) + tuple(k[1:]))
        return out
    quad = [(q, y, z + (extra_alto * ss(1 - abs((q - (16 + voo_q / 2)) / (voo_q / 2))) if 16 < q < 16 + voo_q else 0.0)) for q, y, z in mv(HOP["QUAD"])]
    return dict(QUAD=quad, INC=mv(HOP["INC"]), PITCH=mv(HOP["PITCH"]), VOO=(16, 16 + voo_q), N=HOP["N"] + d, VOO_REF=voo_ref)


R = {}
# manual: equilíbrio na roda de trás, sem pedalar — quadril baixo e para trás, braços estendidos, joelhos dobrados
# (a frente é segurada pelo peso do quadril atrás do eixo de trás; o equilíbrio é fino: ±1,5° de pitch, quadril ±1 cm).
R["manual"] = dict(N=41, LACO=True, PIVO="tras",
                   QUAD=lambda f: (0.30 + 0.010 * math.sin(2 * math.pi * f / 40), 1.00 - 0.006 * math.sin(2 * math.pi * f / 40 + 0.8)),
                   INC=lambda f: 0.5, PITCH=lambda f: 18.0 + 1.5 * math.sin(2 * math.pi * f / 40 + 0.5), SEGUE=0.6)
# nose manual: na roda da frente, traseira no ar; quadril à frente sobre o guidão, cotovelos dobrados absorvendo
R["nose_manual"] = dict(N=41, LACO=True, PIVO="frente",
                        QUAD=lambda f: (-0.04 - 0.010 * math.sin(2 * math.pi * f / 40), 0.97 + 0.006 * math.sin(2 * math.pi * f / 40 + 0.8)),
                        INC=lambda f: 1.15, PITCH=lambda f: -9.0 - 1.2 * math.sin(2 * math.pi * f / 40 + 0.5), SEGUE=0.5)
# endo (pesquisa: chega devagar com pedais nivelados, mergulha os joelhos, freia a frente empurrando o guidão, cabeça sobre a
# roda da frente; a traseira sobe e o corpo controla a altura; sai jogando o peso para trás): pedivela sobe para ~0,55 m e vai
# 16 cm à frente no pico (−24°), então o quadril vai para a frente e para cima junto
R["endo"] = dict(N=50, PIVO="frente",
                 QUAD=[(0, 0.12, 0.88), (6, 0.10, 0.88), (10, 0.04, 0.85), (18, -0.24, 1.03), (24, -0.31, 1.06), (30, -0.30, 1.05),
                       (38, -0.02, 0.92), (44, 0.10, 0.87), (49, 0.12, 0.88)],
                 INC=[(0, 1.0), (6, 1.0), (10, 1.1), (18, 1.0), (24, 0.95), (30, 0.95), (38, 1.05), (44, 1.0), (49, 1.0)],
                 PITCH=[(0, 0.0), (8, 0.0), (18, -14.0), (24, -18.0), (30, -17.5), (38, -5.0), (42, 0.0), (49, 0.0)], SEGUE=0.2)
# track stand (pesquisa: guidão 30–45° para o lado do pé da frente, pedais nivelados, pressão no pedal da frente, olhar
# adiante): parado, em pé, micro-balanço de lado
R["track_stand"] = dict(N=41, LACO=True, PIVO="tras",
                        QUAD=lambda f: (0.0, 0.90), INC=lambda f: 0.9, PITCH=lambda f: 0.0, SEGUE=0.0,
                        ROLL=lambda f: 1.6 * math.sin(2 * math.pi * f / 40),
                        LAT=lambda f: -0.014 * math.sin(2 * math.pi * f / 40 + 0.4),
                        STEER=lambda f: -25.0 + 2.0 * math.sin(2 * math.pi * f / 40 + 1.2))
_h180 = esticar_hop(15)
R["hop_180"] = dict(_h180, PIVO="tras", SEGUE=0.6, YAW=[(0, 0.0), (15, 0.0), (17, 6.0), (24, 95.0), (31, 175.0), (33, 180.0), (_h180["N"] - 1, 180.0)])
_h360 = esticar_hop(17, extra_alto=0.07)
R["hop_360"] = dict(_h360, PIVO="tras", SEGUE=0.6, YAW=[(0, 0.0), (12, 0.0), (16, 40.0), (24, 200.0), (31, 350.0), (33, 360.0), (_h360["N"] - 1, 360.0)])
R["one_hander"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Right": [(0, 0.0), (19, 0.0), (23, 1.0), (26, 1.0), (31, 0.0), (41, 0.0)]})
R["one_footer"] = dict(HOP, PIVO="tras", SEGUE=0.6, PE={"Left": [(0, 0.0), (17, 0.0), (22, 1.0), (25, 1.0), (30, 0.0), (41, 0.0)]})

# ================================================================ LOTE 2 + wheelie andando (17/10/2026)
# Wheelie (pesquisa: na BMX é SENTADO, pedalando sem parar num ritmo calmo, braços dobrados confortáveis — diferente do
# manual, em que não se pedala e os braços ficam travados —; a frente sobe no empurrão do pedal e desce entre um empurrão e
# outro; o equilíbrio fino é com o freio de trás e os joelhos/guidão para os lados). Uma volta do pedivela por ciclo (36 q,
# 50 rpm), dois empurrões por volta, frente a ~22°.
R["wheelie_andando"] = dict(N=37, LACO=True, PIVO="tras", PEDALA=True, CICLO=36, QUAD_BIKE=True,
                            QUAD=lambda f: (0.14 + 0.006 * math.sin(4 * math.pi * f / 36), 0.88),
                            INC=lambda f: 0.85, SEGUE=0.5,
                            PITCH=lambda f: 22.0 + 1.2 * math.sin(4 * math.pi * f / 36 - 0.6),
                            ROLL=lambda f: 1.0 * math.sin(2 * math.pi * f / 36),
                            STEER=lambda f: 3.0 * math.sin(2 * math.pi * f / 36 + 0.8), STEER_OMBRO=0.25)
# fakie: rolando para trás em pé, pedais nivelados, olhando por cima do ombro direito para onde vai
R["fakie"] = dict(N=41, LACO=True, PIVO="tras", QUAD=lambda f: (0.02, 0.90), INC=lambda f: 0.85, PITCH=lambda f: 0.0, SEGUE=0.0,
                  ROLL=lambda f: 1.0 * math.sin(2 * math.pi * f / 40), LAT=lambda f: -0.008 * math.sin(2 * math.pi * f / 40 + 0.4),
                  OLHAR_TRAS=lambda f: -55.0 + 6.0 * math.sin(2 * math.pi * f / 40))
# half cab: sai do fakie (olhando para trás) com um bunny hop e gira 180° para o outro lado, terminando de frente
_hc = esticar_hop(15)
R["half_cab"] = dict(_hc, PIVO="tras", SEGUE=0.6, YAW=[(0, 0.0), (15, 0.0), (17, -6.0), (24, -95.0), (31, -175.0), (33, -180.0), (_hc["N"] - 1, -180.0)],
                     OLHAR_TRAS=[(0, -45.0), (7, -45.0), (12, -12.0), (17, 0.0), (_hc["N"] - 1, 0.0)], OLHAR_TRONCO=0.1,
                     JOELHO_FORA_Right=[(0, 0.0), (17, 0.0), (20, 0.04), (23, 0.04), (26, 0.0), (_hc["N"] - 1, 0.0)])
_K = [(0, 0.0), (18, 0.0), (22, 1.0), (25, 1.0), (30, 0.0), (41, 0.0)]
# no-footer: no alto do salto os dois pés saem dos pedais e as pernas abrem para os lados; voltam antes do pouso
R["no_footer"] = dict(HOP, PIVO="tras", SEGUE=0.6, PE={"Left": _K, "Right": _K})
# can-can: o pé de trás sai do pedal, passa por cima do quadro (à frente do selim) para o outro lado e volta
_INC_CC = [(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 0.9), (23, 0.55), (26, 0.55), (31, 0.9), (33, 1.1), (41, 1.0)]
R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, INC=_INC_CC, PE_POLO={"Left": (0.5, -0.30, 0.6)},
                    JOELHO_FORA_Right=[(0, 0.0), (17, 0.0), (22, 0.18), (27, 0.18), (32, 0.0), (41, 0.0)], PE={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                    PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.04, -0.22, 0.30), (-0.08, -0.40, 0.36), (-0.24, -0.44, 0.22)]})
# seat grab: a mão esquerda sai do guidão e apoia em cima do banco no ar; volta antes do pouso
R["seat_grab"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Left": [(0, 0.0), (18, 0.0), (22, 1.0), (26, 1.0), (31, 0.0), (41, 0.0)]},
                      MAO_ALVO={"Left": "banco"}, PALMA_BANCO=0.09, LAT=[(0, 0.0), (16, 0.0), (21, -0.09), (26, -0.09), (31, 0.0), (41, 0.0)])
# x-up: no ar o guidão gira ~170° sem soltar as mãos (os braços cruzam em X) e volta
R["x_up"] = dict(HOP, PIVO="tras", SEGUE=0.6, STEER=[(0, 0.0), (17, 0.0), (22, 75.0), (25, 75.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.15)
# tabletop: no ar a bike deita de lado (~50°) por baixo do corpo, guidão virado para dentro; volta reta para o pouso
_tt = esticar_hop(17)
R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.70, SEGUE_ROLL=0.65, STEER_OMBRO=0.0,
                     LAT=[(0, 0.0), (17, 0.0), (23, -0.05), (27, -0.05), (32, 0.0), (_tt["N"] - 1, 0.0)],
                     ROLL=[(0, 0.0), (17, 0.0), (23, -22.0), (27, -23.0), (32, 0.0), (_tt["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (17, 0.0), (23, -15.0), (27, -15.0), (32, 0.0), (_tt["N"] - 1, 0.0)])
# toboggan: a mão esquerda segura o banco, o guidão vira ~80° com a mão direita e a bike vai à frente do corpo
R["toboggan"] = dict(_tt, PIVO="tras", SEGUE=0.6, STEER_OMBRO=0.1, MAO={"Left": [(0, 0.0), (17, 0.0), (22, 1.0), (27, 1.0), (32, 0.0), (_tt["N"] - 1, 0.0)]},
                     MAO_ALVO={"Left": "banco"}, PALMA_BANCO=0.10, LAT=[(0, 0.0), (17, 0.0), (22, -0.03), (27, -0.03), (32, 0.0), (_tt["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (18, 0.0), (23, 30.0), (27, 30.0), (32, 0.0), (_tt["N"] - 1, 0.0)])

# ================================================================ LOTE 3 (18/10/2026)
# Pesquisa: barspin = bunny hop alto, uma mão empurra o guidão e a outra pega de volta antes do pouso (o garfo e a roda da
# frente giram junto); tailwhip = o quadro dá uma volta em volta da direção enquanto as mãos seguram o guidão parado e os pés
# saem (o pé de trás chuta), o corpo fica por cima; footjam = um pé trava o pneu da frente e a traseira sobe; whiplash = na
# posição de hang five a perna livre passa por cima do quadro e o quadro gira; hang five = nose manual com um pé no peg da
# frente e a outra perna solta para equilibrar; peg wheelie = em pé nos pegs de trás com a frente no ar; backflip = sai de
# rampa e corpo e bike giram juntos para trás; decade = com a frente no ar o corpo passa em volta da caixa de direção junto
# com o guidão.
_bs = esticar_hop(17)
_MB = [(0, 0.0), (17, 0.0), (19, 1.0), (29, 1.0), (31, 0.0), (_bs["N"] - 1, 0.0)]
R["hop_barspin"] = dict(_bs, PIVO="tras", SEGUE=0.6, MAO={"Left": _MB, "Right": _MB}, MAO_ALVO={"Left": "perto", "Right": "perto"},
                        STEER=[(0, 0.0), (19, 0.0), (29, 360.0), (_bs["N"] - 1, 360.0)], STEER_OMBRO=0.0)
_db = esticar_hop(19)
_MD = [(0, 0.0), (17, 0.0), (19, 1.0), (31, 1.0), (33, 0.0), (_db["N"] - 1, 0.0)]
R["double_barspin"] = dict(_db, PIVO="tras", SEGUE=0.6, MAO={"Left": _MD, "Right": _MD}, MAO_ALVO={"Left": "perto", "Right": "perto"},
                           STEER=[(0, 0.0), (19, 0.0), (31, 720.0), (_db["N"] - 1, 720.0)], STEER_OMBRO=0.0)
R["truckdriver"] = dict(_db, PIVO="tras", SEGUE=0.6, MAO={"Left": _MD, "Right": _MD}, MAO_ALVO={"Left": "perto", "Right": "perto"},
                        STEER=[(0, 0.0), (19, 0.0), (31, 360.0), (_db["N"] - 1, 360.0)], STEER_OMBRO=0.0,
                        YAW=[(0, 0.0), (12, 0.0), (16, 40.0), (25, 200.0), (33, 350.0), (35, 360.0), (_db["N"] - 1, 360.0)],
                        JOELHO_FORA_Right=[(0, 0.0), (17, 0.0), (20, 0.04), (24, 0.04), (27, 0.0), (_db["N"] - 1, 0.0)])
_tw = esticar_hop(19, extra_alto=0.10)
_PT = [(0, 0.0), (17, 0.0), (20, 1.0), (30, 1.0), (33, 0.0), (_tw["N"] - 1, 0.0)]
_CAM_TW = {"Left": [(0.0, 0.0, 0.0), (0.06, -0.10, 0.30)], "Right": [(0.0, 0.0, 0.0), (-0.12, 0.04, 0.24)]}
R["hop_tailwhip"] = dict(_tw, PIVO="tras", SEGUE=0.6, SOBE_MAX=30, PE={"Left": _PT, "Right": _PT}, PE_CAMINHO=_CAM_TW, PE_POLO={"Left": (0.6, 0.35, 0.3), "Right": (0.6, 0.35, 0.3)},
                         QUADRO=[(0, 0.0), (20, 0.0), (30, 360.0), (_tw["N"] - 1, 360.0)])
_t3 = esticar_hop(23, extra_alto=0.10)
_P3 = [(0, 0.0), (17, 0.0), (20, 1.0), (34, 1.0), (37, 0.0), (_t3["N"] - 1, 0.0)]
R["tailwhip_360"] = dict(_t3, PIVO="tras", SEGUE=0.6, SOBE_MAX=30, PE={"Left": _P3, "Right": _P3}, PE_CAMINHO=_CAM_TW, PE_POLO={"Left": (0.6, 0.35, 0.3), "Right": (0.6, 0.35, 0.3)},
                         QUADRO=[(0, 0.0), (21, 0.0), (33, 360.0), (_t3["N"] - 1, 360.0)],
                         JOELHO_FORA_Right=[(0, 0.0), (16, 0.0), (20, 0.10), (34, 0.10), (37, 0.0), (_t3["N"] - 1, 0.0)],
                         YAW=[(0, 0.0), (12, 0.0), (16, -40.0), (27, -200.0), (37, -350.0), (39, -360.0), (_t3["N"] - 1, -360.0)])
# footjam: pé direito (da frente) trava o pneu da frente, traseira sobe ~15°, corpo à frente sobre o guidão
_FJ = [(0, 0.0), (6, 0.0), (12, 1.0), (40, 1.0), (46, 0.0), (55, 0.0)]
_QFJ = [(0, 0.12, 0.88), (6, 0.10, 0.88), (14, -0.35, 0.96), (20, -0.45, 0.99), (36, -0.45, 0.99), (44, -0.10, 0.90), (55, 0.12, 0.88)]
_LFJ = [(0, 0.0), (8, 0.0), (16, -0.08), (36, -0.08), (44, 0.0), (55, 0.0)]
R["footjam"] = dict(N=56, PIVO="frente", SEGUE=0.3, PE={"Right": _FJ}, PE_ALVO={"Right": "pneu"}, PE_POLO={"Right": (0.5, 0.4, 0.3)}, GIRO_SEMPRE=True,
                    QUAD=_QFJ, LAT=_LFJ, JOELHO_FORA_Left=[(0, 0.0), (8, 0.0), (16, -0.06), (36, -0.06), (44, 0.0), (55, 0.0)],
                    INC=[(0, 1.0), (14, 1.0), (36, 1.0), (44, 1.0), (55, 1.0)],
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
                      PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.16, -0.38, 0.12)]}, GIRO_SEMPRE=True,
                      QUAD=lambda f: (-0.34 - 0.008 * math.sin(2 * math.pi * f / 40), 0.95 + 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                      INC=lambda f: 0.85, PITCH=lambda f: -10.0 - 1.0 * math.sin(2 * math.pi * f / 40 + 0.5))
# peg wheelie: em pé nos dois pegs de trás, frente no ar em laço
R["peg_wheelie"] = dict(N=41, LACO=True, PIVO="tras", SEGUE=0.5, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg", "Left": "Peg.001"},
                        QUAD=lambda f: (0.52 + 0.008 * math.sin(2 * math.pi * f / 40), 0.98 - 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                        INC=lambda f: 0.9, PITCH=lambda f: 12.0 + 1.0 * math.sin(2 * math.pi * f / 40 + 0.5))
# hitchhiker: os dois pés nos pegs da frente, bike inclinada à frente na roda da frente, em laço
R["hitchhiker"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.3, GIRO_SEMPRE=True, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002", "Left": "Peg.003"},
                       QUAD=lambda f: (-0.55 - 0.008 * math.sin(2 * math.pi * f / 40), 1.0 + 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                       INC=lambda f: 0.9, PITCH=lambda f: -16.0 - 1.0 * math.sin(2 * math.pi * f / 40 + 0.5))
# whiplash: hang five + a perna livre passa por cima do quadro enquanto o quadro dá a volta
R["whiplash"] = dict(N=76, PIVO="frente", SEGUE=0.4, SOBE_MAX=50, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002"}, GIRO_SEMPRE=True,
                     PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.16, -0.38, 0.12), (0.22, -0.30, 0.30), (0.16, -0.38, 0.12)]},
                     PE_FASE={"Left": [(0, 0.5), (12, 0.5), (18, 0.75), (55, 0.75), (62, 0.5), (75, 0.5)]},
                     QUAD=[(0, -0.34, 0.98), (75, -0.34, 0.98)], INC=[(0, 0.85), (75, 0.85)],
                     PITCH=[(0, -10.0), (75, -10.0)], QUADRO=[(0, 0.0), (15, 0.0), (60, -360.0), (75, -360.0)])
# backflip: rampa; voo de 1 s, corpo e bike giram juntos 360° para trás, corpo encolhido
_bf = esticar_hop(30)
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
R["seat_grab"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                      MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=0.045, LAT=_LT, QUAD=_QSG)
# superman seat grab: as duas pernas saem para trás esticadas, corpo quase na horizontal, mão esquerda no bico do selim
_sm = esticar_hop(21)
_PS = [(0, 0.0), (17, 0.0), (22, 1.0), (30, 1.0), (36, 0.0), (_sm["N"] - 1, 0.0)]
R["superman_seat_grab"] = dict(_sm, PIVO="tras", SEGUE=0.6, SOBE_MAX=40, PE={"Left": _PS, "Right": _PS},
                               PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.08, 0.30, 0.10), (0.10, 0.50, 0.02)], "Right": [(0.0, 0.0, 0.0), (-0.08, 0.45, 0.12), (-0.10, 0.66, 0.06)]},
                               PE_POLO={"Left": (-0.2, 0.15, -0.6), "Right": (-0.2, 0.15, -0.6)},
                               QUAD=[(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.40, 1.12), (25, 0.48, 1.12), (31, 0.46, 1.10), (35, 0.20, 1.02), (_sm["N"] - 1, 0.12, 0.88)],
                               MAO={"Left": [(0, 0.0), (18, 0.0), (23, 1.0), (31, 1.0), (35, 0.0), (_sm["N"] - 1, 0.0)]}, MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=0.045,
                               INC=[(0, 1.0), (7, 1.0), (11, 1.25), (15, 0.45), (19, 1.1), (24, 1.2), (30, 1.2), (35, 0.95), (_sm["N"] - 1, 1.0)])
# toboggan (caminho novo): mão esquerda no bico do selim, quadril para trás e para o lado, guidão girado 45° com a mão direita
_tb = esticar_hop(17)
R["toboggan"] = dict(_tb, PIVO="tras", SEGUE=0.6, STEER_OMBRO=0.0,
                     QUAD=[(0, 0.12, 0.88), (7, 0.12, 0.88), (11, 0.15, 0.80), (15, 0.37, 0.94), (19, 0.36, 1.12), (25, 0.30, 1.15), (31, 0.14, 1.02), (35, 0.11, 0.84), (_tb["N"] - 1, 0.12, 0.88)], MAO={"Left": [(0, 0.0), (17, 0.0), (22, 1.0), (27, 1.0), (32, 0.0), (_tb["N"] - 1, 0.0)]},
                     MAO_ALVO={"Left": "banco_frente"}, PALMA_BANCO=0.05, LAT=[(0, 0.0), (17, 0.0), (22, -0.08), (27, -0.08), (32, 0.0), (_tb["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (18, 0.0), (23, 22.0), (27, 22.0), (32, 0.0), (_tb["N"] - 1, 0.0)])

# ================================================================ LOTE 4 (18/10/2026): roteiros PARAMÉTRICOS (o otimizador escolhe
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

RT = dict(R[MAN], **globals().get("RT_G", {})); N = RT["N"]; LACO = RT.get("LACO", False)


def chave(nome, f, i=1, padrao=0.0):
    v = RT.get(nome)
    if v is None: return padrao
    if callable(v):
        r = v(f); return r[i - 1] if isinstance(r, tuple) else r
    return cr(v, f, i)


def peso(dic, l, f):
    ks = RT.get(dic, {}).get(l)
    return 0.0 if not ks else max(0.0, min(1.0, cr(ks, f)))


VOO = RT.get("VOO")


def altura_voo(f):
    """Parábola de gravidade real (como no bunny hop aprovado): decola em VOO[0], pousa em VOO[1]."""
    if not VOO: return 0.0
    a, b = VOO
    if f <= a or f >= b: return 0.0
    T = (b - a) / FPS; t = (f - a) / FPS; v0 = G_ACEL * T / 2
    return (v0 * t - G_ACEL * t * t / 2) * ss((f - a) / 3.0) * ss((b - f) / 2.0)


# ---------------------------------------------------------------- bike: pitch em volta do contato, voo, roll, yaw
for _o in [bpy.data.objects["BMX_Azul"]] + list(bpy.data.objects["BMX_Azul"].children):
    if _o.animation_data and _o.animation_data.action: _o.animation_data.action.use_fake_user = True
_BR = bpy.data.objects["BMX_Azul"]
if _BR.animation_data: _BR.animation_data.action = None
_BR.location = (O.x, O.y, 0.0); bpy.context.view_layer.update()   # a BMX no lugar do corpo (o empurrar a deixou de lado)
exec(compile(_pecas, SPRINT, "exec"), globals())     # BR, BR0, PECAS, M0, CR_W (repouso FIXO gravado)
for n in ('BMX_Vermelha', 'BMX_Lilas', 'BMX_Preta'):
    if bpy.data.objects.get(n): bpy.data.objects[n].hide_set(True)
_rb = CR_W[[n for n in CR_W if n.startswith("Back")][0]]
_rf = CR_W[[n for n in CR_W if n.startswith("Front")][0]]
CONTATO = {"tras": Vector((O.x, _rb.y, O.z)), "frente": Vector((O.x, _rf.y, O.z))}
MEIO = Vector((O.x, (_rb.y + _rf.y) / 2, O.z))
PIVO = CONTATO[RT.get("PIVO", "tras")]


def B4(f):
    """Bike no quadro f SEM o giro do conjunto (yaw)."""
    p = math.radians(chave("PITCH", f) + chave("PITCH_EXTRA", f)); h = altura_voo(f); ro = math.radians(chave("ROLL", f))
    Rp = Matrix.Translation(PIVO) @ Matrix.Rotation(p, 4, EIXO) @ Matrix.Translation(-PIVO)
    _pr = O + U * RT.get("ROLL_Z", 0.0)                                                   # pivô do roll (chão, ou alto no tabletop)
    Rr = Matrix.Translation(_pr) @ Matrix.Rotation(-ro, 4, F) @ Matrix.Translation(-_pr)     # + = topo para a esquerda (como o sprint)
    return Matrix.Translation(U * h) @ Rp @ Rr


def Y4(f):
    """Giro do conjunto (bike + corpo) em volta da vertical pelo meio da bike."""
    return Matrix.Translation(MEIO) @ Matrix.Rotation(math.radians(chave("YAW", f)), 4, 'Z') @ Matrix.Translation(-MEIO)


def FL4(f):
    """Giro do conjunto (bike + corpo) para trás em volta do eixo lateral (backflip), pelo centro que sobe no voo."""
    a = chave("FLIP", f)
    if not a: return Matrix.Identity(4)
    c = MEIO + U * (RT.get("FLIP_Z", 0.6) + altura_voo(f))
    return Matrix.Translation(c) @ Matrix.Rotation(math.radians(a), 4, EIXO) @ Matrix.Translation(-c)


def Bf(f): return Y4(f) @ FL4(f) @ B4(f)


# guidão: Bars, Stem, Forks, roda da frente, manoplas, pegs da frente giram no eixo da caixa de direção
FRENTE = [n for n in PECAS if n.startswith(("Bars", "Stem", "Forks", "Front", "Grip", "Silver")) or n in ("Peg.002", "Peg.003")]
def _cen(n): bb = [M0[n] @ Vector(c) for c in PECAS[n].bound_box]; return sum(bb, Vector()) / 8
_stem = _cen("Stem"); _hub = _cen("Front Wheel")
EIXO_DIR = (_stem - _hub).normalized()


STEER0 = False                               # True só para calcular a mão fechada (dedos) com o guidão reto


def Rq4(f):
    """Quadro (tudo menos a frente) girando em volta do eixo da caixa de direção (tailwhip)."""
    a = math.radians(chave("QUADRO", f))
    eixo_q = Matrix.Rotation(math.radians(RT.get("QUADRO_INCL", 0.0)), 3, EIXO) @ EIXO_DIR     # + = eixo inclina p/ a frente
    return Matrix.Translation(_stem) @ Matrix.Rotation(a, 4, eixo_q) @ Matrix.Translation(-_stem)


def Rs4(f):
    a = 0.0 if STEER0 else math.radians(chave("STEER", f))
    return Matrix.Translation(_stem) @ Matrix.Rotation(a, 4, EIXO_DIR) @ Matrix.Translation(-_stem)


# ---------------------------------------------------------------- conferidores
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
CORPO = bpy.data.objects["Default"]
PH = P; W = G.matrix_world
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\colisao.py", encoding="utf-8").read())
PB = G.pose.bones; Minv = G.matrix_world.inverted()


def rot_w(b): return (W @ PB[b].matrix).to_3x3().normalized()
def girar_w(b, q):
    mm = W @ PB[b].matrix; M_ = (q.to_matrix() @ rot_w(b)).to_4x4(); M_.translation = mm.translation; PB[b].matrix = Minv @ M_; upd()
def torcao_par(a, b):
    ra = G.data.bones[a].matrix_local.to_3x3().normalized(); rb = G.data.bones[b].matrix_local.to_3x3().normalized()
    q = ((ra.inverted() @ rb).inverted() @ rot_w(a).inverted() @ rot_w(b)).to_quaternion(); t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
def distribuir_torcao(l):
    """Torção antebraço→mão repartida nos ForeArmTwist1-3 (¼ ½ ¾) e a mão volta à orientação de antes."""
    TW = [f'{l}ForeArmTwist{k}Bind' for k in (1, 2, 3)]; PAR = [(l + 'ForeArm', TW[0]), (TW[0], TW[1]), (TW[1], TW[2]), (TW[2], l + 'Hand')]
    Mh_ = Wm(l + "Hand")
    for b in TW: PB[b].rotation_mode = 'QUATERNION'; PB[b].rotation_quaternion = (1, 0, 0, 0); PB[b].location = (0, 0, 0)
    upd(); t = torcao_par(l + 'ForeArm', l + 'Hand'); fa = (P(l + 'Hand') - P(l + 'ForeArm')).normalized(); melhor = None
    for sg in (1, -1):
        for b in TW: PB[b].rotation_quaternion = (1, 0, 0, 0)
        upd()
        for b, fr in zip(TW, (0.25, 0.5, 0.75)): girar_w(b, Quaternion(fa, math.radians(t * fr * sg)))
        setW(l + "Hand", Mh_)
        pior = max(abs(torcao_par(a, b)) for a, b in PAR)
        if melhor is None or pior < melhor[0]: melhor = (pior, sg)
    for b in TW: PB[b].rotation_quaternion = (1, 0, 0, 0)
    upd()
    for b, fr in zip(TW, (0.25, 0.5, 0.75)): girar_w(b, Quaternion(fa, math.radians(t * fr * melhor[1])))
    setW(l + "Hand", Mh_)
    return t, melhor[0]


DEDOS = None; LOG = []; AJ = {}; DIAG = {}; CORR = {}; SOBE = {}; GIRO_MAO = {}; ALV = {}
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
bio = Biomecanica(G)
POLY_MAO = {l: [p_ for p_ in _POLYS if all(_DONO[i].startswith(l + "Hand") for i in p_)] for l in ("Left", "Right")}
POLY_PE = {l: [p_ for p_ in _POLYS if all(_DONO[i].startswith((l + "Foot", l + "ToeBase")) for i in p_)] for l in ("Left", "Right")}
APOIO_FIXO = False
VPE_ALL = {l: sorted(set(v for p_ in POLY_PE[l] for v in p_)) for l in ("Left", "Right")}
BRACO = {l: (P(l + "ForeArm") - P(l + "Arm")).length + (P(l + "Hand") - P(l + "ForeArm")).length + 0.10 for l in ("Left", "Right")}
LBRACO = {l: (P(l + "ForeArm") - P(l + "Arm")).length + (P(l + "Hand") - P(l + "ForeArm")).length for l in ("Left", "Right")}
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
TH0 = min([(pedal_b("Right", th).y, th) for th in (math.pi / 2, -math.pi / 2)])[1]     # pé direito na frente (frente = −y)


def TH(f):
    """Ângulo do pedivela no quadro f: fixo em TH0 (pedais nivelados) ou pedalando (uma volta por CICLO quadros, para a frente)."""
    return TH0 + (2 * math.pi * f / RT["CICLO"] if RT.get("PEDALA") else 0.0)


# assento (topo do selim no repouso) para a mão no banco
_sb = [M0["Seat"] @ Vector(c) for c in PECAS["Seat"].bound_box]
SEAT_TOP = Vector((sum(v.x for v in _sb) / 8, sum(v.y for v in _sb) / 8, max(v.z for v in _sb)))
SEAT_NOSE = Vector((SEAT_TOP.x, max(v.y for v in _sb) - 0.035, max(v.z for v in _sb) - 0.012))   # traseira do selim
SEAT_FRENTE = Vector((SEAT_TOP.x, min(v.y for v in _sb) + 0.03, max(v.z for v in _sb) - 0.015))   # bico do selim


def caminho(pts, w):
    """Ponto ao longo de uma lista de pontos (Catmull-Rom), w 0..1."""
    if len(pts) == 2: return pts[0].lerp(pts[1], w)
    n = len(pts) - 1; x = max(0.0, min(1.0, w)) * n; i = min(int(x), n - 1); t = x - i
    p0 = pts[max(0, i - 1)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(n, i + 2)]
    t2, t3 = t * t, t * t * t
    return 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)


def pedal_w(l, f): return Bf(f) @ pedal_b(l, TH(f))


# apoios: pegs (centro do tubo) e topo do pneu da frente, no repouso; a bola do pé fica em cima
def _topo(n):
    bb = [M0[n] @ Vector(c) for c in PECAS[n].bound_box]
    return Vector((sum(v.x for v in bb) / 8, sum(v.y for v in bb) / 8, max(v.z for v in bb)))
APOIO0 = {n: _topo(n) + U * 0.014 for n in ("Peg", "Peg.001", "Peg.002", "Peg.003") if n in PECAS}
_rad = (U * math.cos(math.radians(62)) + F * math.sin(math.radians(62))).normalized()
APOIO0["pneu"] = _cen("Front Wheel") + _rad * (0.254 + 0.024)
NORMAL_APOIO = {"pneu": _rad, "pneu_tras": U}
APOIO0["pneu_tras"] = _cen("Front Wheel") + (U * math.cos(math.radians(-24)) + F * math.sin(math.radians(-24))).normalized() * (0.254 * ESC_B + 0.024)
APOIO_EXTRA = {}


def apoio_w(nome, f):
    """Ponto do apoio no referencial da bike no quadro f (pegs da frente e pneu giram com o guidão; os de trás com o quadro)."""
    p0 = APOIO0[nome]
    return (Rs4(f) @ p0) if (nome in ("Peg.002", "Peg.003", "pneu", "pneu_tras")) else (Rq4(f) @ p0)


def folga_sola(l, f):
    """Sola mais baixa sobre a área do pedal menos o topo do pedal, no referencial da bike (m): + flutua, − entra."""
    Bi = Bf(f).inverted(); c = pedal_b(l, TH(f)); topo = c.z + 0.0115 * ESC_B
    dg = bpy.context.evaluated_depsgraph_get(); m = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
    pts = [Bi @ (M @ m.vertices[i].co) for i in VPE[l]]
    zs = [p.z for p in pts if abs(p.x - c.x) < 0.047 * ESC_B and abs(p.y - c.y) < 0.039 * ESC_B]
    CORPO.evaluated_get(dg).to_mesh_clear()
    return (min(zs) - topo) if zs else None


def pose(f):
    """Corpo no quadro f (sem o yaw; o yaw gira o conjunto no fim, rígido)."""
    global DEDOS
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    B = B4(f); Rb_ = B.to_3x3(); inc = chave("INC", f, padrao=1.0); RS = Rs4(f) if not RT.get("ORBITA") else Matrix.Identity(4); RS3 = RS.to_3x3()
    hy, hz = chave("QUAD", f, 1), chave("QUAD", f, 2)
    _qb = (B @ (O + Vector((0.0, hy, hz)))) if RT.get("QUAD_BIKE") else (O + Vector((0.0, hy, hz)))   # sentado: quadril preso ao selim
    if RT.get("VOO_REF") and VOO:
        T_ = (VOO[1] - VOO[0]) / FPS; pico = G_ACEL * T_ * T_ / 8.0
        _qb = _qb + U * (altura_voo(f) * max(0.0, 1.0 - 0.306 / pico))      # o que a parábola sobe além da do bunny hop
    Mh = Wm("Hips"); Mh.translation = _qb + L * chave("LAT", f) + CORR.get(f, Vector()) + U * SOBE.get(f, 0.0); setW("Hips", Mh)
    pit = math.radians(chave("PITCH", f)); seg = RT.get("SEGUE", 0.6)
    rotW("Hips", Quaternion(EIXO, seg * pit))
    rotW("Hips", Quaternion(EIXO, math.radians(-INCL_TRONCO[0] * inc)))
    rotW("Spine1", Quaternion(EIXO, math.radians(-INCL_TRONCO[1] * inc)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-INCL_TRONCO[2] * inc)))
    ro = chave("ROLL", f)
    if ro and RT.get("SEGUE_ROLL"): rotW("Hips", Quaternion(F, math.radians(-RT["SEGUE_ROLL"] * ro)))   # corpo deita junto (tabletop)
    if ro: rotW("Spine1", Quaternion(F, math.radians(-0.6 * ro * (1 - RT.get("SEGUE_ROLL", 0.0)))))   # o tronco fica mais na vertical que a bike
    st = chave("STEER", f)
    if st: rotW("Spine2", Quaternion(U, math.radians(RT.get("STEER_OMBRO", 0.25) * st)))   # ombros acompanham o guidão virado
    msol = {l: ss(peso("MAO", l, f)) for l in ("Left", "Right")}
    psol = {l: ss(peso("PE", l, f)) for l in ("Left", "Right")}
    # alcance real do braço (só das mãos que seguram): o quadril vai na direção da manopla o que faltar
    DIAG["falta"] = 0.0; DIAG["vec"] = Vector()
    for _ in range(6):
        falta = 0.0; dirs = Vector()
        for l in ("Left", "Right"):
            if msol[l] > 0.01: continue
            ombro = P(l + "Arm"); alvo_m = B @ (RS @ (O + MANOPLA[l])) - (Rb_ @ (-U)) * (R_MANOPLA + 0.024)
            d = alvo_m - ombro; dmax = BRACO[l] * 0.97
            if d.length > dmax: falta = max(falta, d.length - dmax); dirs += d.normalized()
        if falta < 0.002: break
        DIAG["falta"] += falta; DIAG["vec"] += dirs.normalized() * falta
        Mh = Wm("Hips"); Mh.translation = Mh.translation + dirs.normalized() * falta; setW("Hips", Mh)
    olhar = 14 + 0.5 * (sum(INCL_TRONCO) * inc - 30) - math.degrees(seg * pit) * 0.7
    rotW("Neck", Quaternion(EIXO, math.radians(olhar)))
    rotW("Head", Quaternion(EIXO, math.radians(12 + 0.5 * (sum(INCL_TRONCO) * inc - 30))))
    pf = bio.medir()["pescoco_flex"]
    if pf < -86.0: rotW("Neck", Quaternion(EIXO, math.radians(-(-86.0 - pf))))        # extensão do pescoço no limite humano
    otr = chave("OLHAR_TRAS", f)
    if otr:                                                                # olha por cima do ombro (fakie): tronco + pescoço
        kt = RT.get("OLHAR_TRONCO", 0.35); rotW("Spine2", Quaternion(U, math.radians(kt * otr))); rotW("Neck", Quaternion(U, math.radians((1 - kt) * otr)))
    yaw_v = math.radians(chave("YAW", f)); yaw_d = (chave("YAW", f + 1) - chave("YAW", f - 1)) * 0.5
    if abs(yaw_d) > 0.1: rotW("Neck", Quaternion(U, math.radians(max(-18, min(18, yaw_d * 1.6)))))   # a cabeça puxa o giro
    info = {}; QFV = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        phi = 10.0
        bola_p = B @ (Rq4(f) @ pedal_b(l, TH(f))) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))
        w = psol[l]
        cam = RT.get("PE_CAMINHO", {}).get(l); apoio = RT.get("PE_ALVO", {}).get(l)
        bola_r = B @ pedal_b(l, TH(f)) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))   # pedal sem o giro do quadro
        if apoio:                                                           # pé num peg / no pneu da frente
            bola = bola_p.lerp(B @ apoio_w(apoio, f) + Rb_ @ (NORMAL_APOIO.get(apoio, U) * APOIO_EXTRA.get((f, l), 0.0)), w)
        elif cam:                                                             # caminho do pé solto (bike, a partir do pedal)
            fase_ = cr(RT["PE_FASE"][l], f) if RT.get("PE_FASE", {}).get(l) else w
            bola = bola_p.lerp(bola_r + Rb_ @ caminho([Vector(c_) for c_ in cam], fase_) + U * SOBE.get(f, 0.0), w)   # pé solto sobe junto com o corpo
        else:
            bola_l = B @ (pedal_b(l, TH(f)) + fora * 0.22 - F * 0.08 + U * 0.06)   # pé solto: para fora, um pouco para trás e para cima
            bola = bola_p.lerp(bola_l, w)
        pp = RT.get("PE_POLO", {}).get(l)
        jf = chave("JOELHO_FORA_" + l, f)
        polo = P(l + "UpLeg") + Rb_ @ (F * 0.6 + fora * ((0.16 if l == "Right" else 0.10) + 0.06 * w + jf) + U * 0.25)
        if pp: polo = polo.lerp(P(l + "UpLeg") + Rb_ @ (F * pp[0] + fora * pp[1] + U * pp[2]), w)
        phi0 = 10.0 + 8.0 * w
        phi = phi0
        for _ in range(110):
            qf = Quaternion(EIXO, math.radians(-phi))
            tornozelo = bola - Rb_ @ (qf @ PE0[l])
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe = (Rb_ @ (qf @ PE0[l])).normalized()
            ang_ = N0[l] - math.degrees(canela.angle(pe))
            if ang_ < -18 and phi < 70: phi += 1.0
            elif ang_ > 32 and phi > -40: phi -= 1.0
            else: break
        if apoio and RT.get("PE_YAW", {}).get(l):                         # pé atravessado (gira em volta da vertical da bike)
            qy = Quaternion(Rb_ @ U, math.radians(RT["PE_YAW"][l] * w)); qf = qy @ qf
            tornozelo = bola - Rb_ @ (qf @ PE0[l]); ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
        QFV[l] = (qf.copy(), polo.copy())
        Mf = Wm(l + "Foot"); Rn = (Rb_ @ qf.to_matrix() @ RF[l]).to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if w > 0.0 and not apoio:
            # pé solto: a ponta fica no plano da perna (perpendicular à canela, do lado do joelho) e desce 20°
            hip_, kn_, an_ = P(l + "UpLeg"), P(l + "Leg"), P(l + "Foot"); canela_ = (an_ - kn_).normalized()
            nrm_ = (kn_ - hip_).cross(an_ - kn_)
            if nrm_.length > 1e-6:
                fw_ = nrm_.normalized().cross(canela_).normalized()
                if fw_.dot(kn_ - (hip_ + an_) * 0.5) < 0: fw_ = -fw_
                alvo_ = (fw_ * math.cos(math.radians(20)) + canela_ * math.sin(math.radians(20))).normalized()
                cur_ = (P(l + "ToeBase") - an_).normalized()
                rotW(l + "Foot", cur_.rotation_difference(cur_.lerp(alvo_, w).normalized()))
        c = (P(l + "Foot") - P(l + "Leg")).normalized(); fo = (P(l + "ToeBase") - P(l + "Foot")).normalized()
        info[l] = (round(e, 4), round(N0[l] - math.degrees(c.angle(fo))), round(math.degrees((P(l + "UpLeg") - P(l + "Leg")).angle(P(l + "Foot") - P(l + "Leg")))))
    erros = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        c = B @ (RS @ (O + MANOPLA[l] - fora * RT.get("MANOPLA_DENTRO", {}).get(l, 0.0)))
        y_t = (Rb_ @ RS3 @ (F - U * 0.35)).normalized(); p_t = Rb_ @ RS3 @ (-U)
        rg = GIRO_MAO.get((f, l), 0.0)
        if rg:
            eixo_g = (Rb_ @ RS3 @ L).normalized(); qg = Quaternion(eixo_g, math.radians(rg)); y_t = qg @ y_t; p_t = qg @ p_t
        Rm = quadro_mao(l, y_t, p_t)
        no = c - p_t * (R_MANOPLA + 0.024)
        alvo = no - Rm @ OFF[l]
        w = msol[l]
        alvo_tipo = RT.get("MAO_ALVO", {}).get(l)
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
        elif w > 0.0 and alvo_tipo == "banco":
            # mão no banco: aberta, palma para baixo apoiada em cima do selim, dedos para a frente
            no_b = B @ (SEAT_NOSE + fora * RT.get("PALMA_BANCO", 0.056))
            Rl = quadro_mao(l, (no_b - P(l + "Arm")).normalized(), (Rb_ @ (-fora)).normalized())
            alvo = alvo.lerp(no_b - Rl @ OFF[l], w) + (Rb_ @ fora) * 0.22 * math.sin(math.pi * w)   # passa por fora do corpo
            Rm = Rm.to_quaternion().slerp(Rl.to_quaternion(), w).to_matrix()
        elif w > 0.0:
            # mão solta: o braço abre para o lado e para cima, mão aberta com a palma para baixo
            ombro = P(l + "Arm"); dirl = (fora * 0.90 + F * 0.35 + U * 0.20).normalized()   # para o lado, um pouco à frente (o tronco está inclinado)
            alvo_l = ombro + dirl * LBRACO[l] * 0.90
            Rl = quadro_mao(l, (fora * 0.85 + U * 0.25 + F * 0.25).normalized(), (-U + fora * 0.2).normalized())
            alvo = alvo.lerp(alvo_l, w) + U * 0.10 * math.sin(math.pi * w)
            Rm = Rm.to_quaternion().slerp(Rl.to_quaternion(), w).to_matrix()
        polo_m = P(l + "Arm") - U * 0.30 + fora * 0.30 - Rb_ @ F * (0.35 * w)   # braço solto: cotovelo para trás
        if RT.get("COTOVELO_ABERTO"): polo_m = polo_m + fora * (RT["COTOVELO_ABERTO"] * w)   # no banco: cotovelo bem aberto (longe do corpo)
        ALV[l] = (alvo.copy(), Rm.copy(), polo_m, fora)
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo_m)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    _ck = ("dedos_bmx", round(R_MANOPLA, 5))
    if DEDOS is None and _ck in bpy.app.driver_namespace: DEDOS = bpy.app.driver_namespace[_ck]
    if DEDOS is None:
        for l in ("Left", "Right"): fechar_na_manopla(l, B @ (O + MANOPLA[l]), R_MANOPLA)
        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
        bpy.app.driver_namespace[_ck] = DEDOS
    else:
        for n, e in DEDOS.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'
            l = "Left" if n.startswith("Left") else "Right"
            k = 1.0 - (0.85 if (RT.get("MAO_ALVO", {}).get(l) in ("banco", "banco_frente") and "Thumb" not in n) else 1.0) * msol[l]   # no banco: quase aberta, polegar aberto
            pb.rotation_euler = (e[0] * k, e[1] * k, e[2] * k)
        upd()
    # mão no banco: sai de dentro do selim (3 mm por vez, para fora) até não entrar mais
    for l in ("Left", "Right"):
        if RT.get("MAO_ALVO", {}).get(l) in ("banco", "banco_frente") and msol[l] > 0.05:
            sb = _bvh_obj(PECAS["Seat"]); extra = 0.0; a0, Rm0, pm0, fo0 = ALV[l]
            for _ in range(15):
                hb = BVHTree.FromPolygons(_malha(), POLY_MAO[l])
                if not hb.overlap(sb): break
                extra += 0.003
                ik2(l + "Arm", l + "ForeArm", l + "Hand", a0 + (Rb_ @ fo0) * extra, pm0)
                Mh3 = Wm(l + "Hand"); Rn3 = Rm0.to_4x4(); Rn3.translation = Mh3.translation
                setW(l + "Hand", Rn3 @ Matrix.Diagonal(Mh3.to_scale().to_4d()))
            DIAG["empurra_" + l] = extra
    for l in ("Left", "Right"):
        ap = RT.get("PE_ALVO", {}).get(l)
        if ap and psol[l] > 0.5 and not APOIO_FIXO:
            peca = PECAS["Front Wheel"] if ap.startswith("pneu") else PECAS[ap]; bp = _bvh_obj(peca)
            for _ in range(18):
                vs_ = _malha(); hb = BVHTree.FromPolygons(vs_, POLY_PE[l])
                ex0 = APOIO_EXTRA.get((f, l), 0.0)
                if hb.overlap(bp): ex1 = ex0 + 0.002
                else:
                    dmin_ = min((bp.find_nearest(vs_[i])[3] or 9.0) for i in VPE_ALL[l])
                    if dmin_ <= 0.002: break
                    ex1 = ex0 - min(dmin_ - 0.001, 0.006)
                ex1 = max(-0.015, min(0.05, ex1))                              # nunca afunda mais que 15 mm abaixo do alvo
                if abs(ex1 - ex0) < 1e-5: break
                APOIO_EXTRA[(f, l)] = ex1
                bola2 = B @ apoio_w(ap, f) + Rb_ @ (NORMAL_APOIO.get(ap, U) * APOIO_EXTRA[(f, l)])
                qf2, polo2 = QFV[l]                                            # mantém a ponta do pé já ajustada pela lei do tornozelo
                ik2(l + "UpLeg", l + "Leg", l + "Foot", bola2 - Rb_ @ (qf2 @ PE0[l]), polo2)
                Mf2 = Wm(l + "Foot"); Rn2 = (Rb_ @ qf2.to_matrix() @ RF[l]).to_4x4(); Rn2.translation = Mf2.translation
                setW(l + "Foot", Rn2 @ Matrix.Diagonal(Mf2.to_scale().to_4d()))
    torc = {l: distribuir_torcao(l) for l in ("Left", "Right")}
    # giro do conjunto: o corpo inteiro gira rígido com a bike (o quadril é a raiz de tudo abaixo do Root)
    orb = chave("ORBITA", f)
    if orb:
        Ro = Matrix.Translation(_stem) @ Matrix.Rotation(math.radians(orb), 4, EIXO_DIR) @ Matrix.Translation(-_stem)
        setW("Hips", B @ Ro @ B.inverted() @ Wm("Hips"))
    if abs(yaw_v) > 1e-6 or chave("FLIP", f):
        setW("Hips", Y4(f) @ FL4(f) @ Wm("Hips"))
    return info, erros, torc, msol, psol


# ---------------------------------------------------------------- peças paradas no repouso, pedivela em TH0
for n, o in PECAS.items(): o.matrix_world = M0[n]
upd()
C_W = O + CENTRO
_rot = Matrix.Translation(C_W) @ Matrix.Rotation(TH0, 4, 'X') @ Matrix.Translation(-C_W)
for n in GIRA_PEDIVELA: PECAS[n].matrix_world = _rot @ M0[n]
for l, n in PEDAIS.items():
    m = M0[n].copy(); m.translation = M0[n].translation + (pedal_b(l, TH0) - (O + PEDAL0[l])); PECAS[n].matrix_world = m
upd()
LOC_PECAS = {n: o.matrix_local.copy() for n, o in PECAS.items()}
BR_LOC0 = BR0


for n in PECAS: BR["loc_th0_" + n] = [v for row in LOC_PECAS[n] for v in row]   # o player volta as peças a isto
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
        if n in FRENTE and RT.get("STEER"): base = BR0.inverted() @ Rs4(f) @ BR0 @ base
        elif n not in FRENTE and RT.get("QUADRO"): base = BR0.inverted() @ Rq4(f) @ BR0 @ base
        o.matrix_local = base
    upd()


# mão fechada (dedos) calculada uma vez com o guidão reto: a pegada é a mesma na manopla virada
STEER0 = True; colocar_bike(0); pose(0); STEER0 = False

if not RT.get("ORBITA") and (RT.get("GIRO_SEMPRE") or any(abs(chave("STEER", i)) > 20 for i in range(N))):
    for i in (globals().get("TESTE_G") or range(N)):                               # teste: só os quadros testados
        if abs(chave("STEER", i)) <= 20 and not RT.get("GIRO_SEMPRE"): continue
        if RT.get("GIRO_SEMPRE") and i % 4 and i != N - 1 and not globals().get("TESTE_G"): continue   # de 4 em 4 (interpolado depois)
        colocar_bike(i)
        for l in ("Left", "Right"):
            if peso("MAO", l, i) > 0.5: continue
            melhor = None
            for a in (range(-70, 71, 10) if RT.get("GIRO_SEMPRE") else range(-40, 41, 10)):
                GIRO_MAO[(i, l)] = float(a); pose(i); m_ = bio.medir()
                cst = abs(m_[l + "_punho"]) + 2 * abs(m_[l + "_punho_lat"])
                if melhor is None or cst < melhor[0]: melhor = (cst, a)
            GIRO_MAO[(i, l)] = float(melhor[1])
    # suaviza no tempo (gaussiana σ 1,5 q)
    _g = dict(GIRO_MAO)
    for (i, l) in list(_g):
        acc = ws = 0.0
        for j in range(N):
            if (j, l) not in _g: continue
            w_ = math.exp(-((i - j) ** 2) / (2 * 1.5 ** 2)); acc += _g[(j, l)] * w_; ws += w_
        GIRO_MAO[(i, l)] = acc / ws
    # quadros sem busca (laço de 4 em 4): interpola entre os vizinhos calculados
    for l in ("Left", "Right"):
        ks = sorted(i for (i, l2) in GIRO_MAO if l2 == l)
        if not ks: continue
        for i in range(N):
            if (i, l) in GIRO_MAO or peso("MAO", l, i) > 0.5: continue
            a_ = max([k for k in ks if k < i], default=None); b_ = min([k for k in ks if k > i], default=None)
            if a_ is None: GIRO_MAO[(i, l)] = GIRO_MAO[(b_, l)]
            elif b_ is None: GIRO_MAO[(i, l)] = GIRO_MAO[(a_, l)]
            else: GIRO_MAO[(i, l)] = GIRO_MAO[(a_, l)] + (GIRO_MAO[(b_, l)] - GIRO_MAO[(a_, l)]) * (i - a_) / (b_ - a_)
    LOG.append("giro da mão na manopla (°): " + " ".join(f"q{i}{l[0]}:{v:.0f}" for (i, l), v in sorted(GIRO_MAO.items())))

if globals().get("TESTE_G"):                 # modo de teste: só posa os quadros pedidos e mede (não grava nada)
    _POL = [tuple(p.vertices) for p in CORPO.data.polygons]
    RESULTADO = []
    _SELA_T = [PECAS[n] for n in ("Seat", "Iron Bar", "Frameset") if n in PECAS]
    def _toca_t():
        vs_ = _malha(); arv_ = BVHTree.FromPolygons(vs_, _POL)
        return any(not _PARTE[_POL[ia][0]].startswith("braco") for o in _SELA_T for ia, ib in arv_.overlap(_bvh_obj(o)))
    for f in TESTE_G:
        colocar_bike(f); info, erros, torc, msol, psol = pose(f)
        if RT.get("SOBE_MAX", 28) > 0 and not globals().get("TESTE_SEM_SOBE"):   # a mesma subida do quadril da geração (neste quadro)
            s_ = 0.0
            for _ in range(RT.get("SOBE_MAX", 28)):
                if not _toca_t(): break
                s_ += 0.005; SOBE[f] = s_; info, erros, torc, msol, psol = pose(f)
        fs = {l: folga_sola(l, f) for l in ("Left", "Right")}
        vs = _malha(); arv = BVHTree.FromPolygons(vs, _POL); toq = {}
        for o in PECAS.values():
            if o.type != 'MESH' or o.name.startswith(("Grip", "Pedal")): continue
            for ia, ib in arv.overlap(_bvh_obj(o)):
                k = (o.name, _DONO[_POL[ia][0]]); toq[k] = toq.get(k, 0) + 1
        print(f"TESTE q{f}: tornozelo E {info['Left'][1]} D {info['Right'][1]} | joelho E {info['Left'][2]} D {info['Right'][2]} | mãos {erros['Left']*1000:.0f}/{erros['Right']*1000:.0f} mm | sola {fs} | alcance {DIAG['falta']*1000:.0f} mm")
        if RT.get("MAO_ALVO"):
            _bs = _bvh_obj(PECAS["Seat"]); _mv = _malha()
            _ids = [i for i, dn in enumerate(_DONO) if dn.startswith("LeftHand")]
            print("   mão×selim, menor distância (mm):", round(min(( _bs.find_nearest(_mv[i])[3] or 9) for i in _ids) * 1000, 1))
        _bf = bio.fora(bio.medir()); _co = {k: v[0] for k, v in colisoes().items()}
        RESULTADO.append(dict(q=f, bio=_bf, col=_co, toq=toq, erros=dict(erros), msol=dict(msol), psol=dict(psol), sola=fs))
        print("   bio fora:", _bf, "| colisão:", {k: round(v * 1000, 1) for k, v in _co.items() if v > 0}, "| bike:", toq)
    raise RuntimeError("TESTE_FIM (nada gravado)")

# alcance do braço suave (3 passadas, gaussiana σ 1,5 q; em laço a vizinhança dá a volta)
BR.animation_data_create(); BR.animation_data.action = None
for o in PECAS.values():
    if o.animation_data: o.animation_data.action = None
for passada in range(3 if RT.get("STEER") else 2):
    _vec = {}
    for i in range(N):
        colocar_bike(i); pose(i); _vec[i] = DIAG["vec"].copy()
    for i in range(N):
        acc = Vector(); wsum = 0.0
        for j in range(N):
            dj = abs(i - j)
            if LACO: dj = min(dj, (N - 1) - dj)
            w = math.exp(-(dj ** 2) / (2 * 1.5 ** 2)); acc += _vec[j] * w; wsum += w
        CORR[i] = CORR.get(i, Vector()) + acc / wsum * 1.2
    LOG.append(f"alcance passada {passada} (mm, faltava máx): {max(v.length for v in _vec.values())*1000:.0f}")

# contato da sola quadro a quadro (1 mm de folga) — só pé no pedal
for i in range(N):
    colocar_bike(i)
    for _ in range(25):
        info, erros, torc, msol, psol = pose(i); mudou = False
        for l in ("Left", "Right"):
            if psol[l] > 0.01: AJ[(i, l)] = AJ.get((i - 1, l), 0.0); continue     # pé saindo: mantém a altura do pedal
            fs = folga_sola(l, i)
            if fs is not None and abs(fs - 0.001) > 0.001:
                AJ[(i, l)] = AJ.get((i, l), 0.0) - 0.8 * (fs - 0.001); mudou = True
        if not mudou: break
if LACO:                                     # laço: o último quadro é o primeiro
    for l in ("Left", "Right"): AJ[(N - 1, l)] = AJ.get((0, l), 0.0)

# corpo × selim/canote/quadro: o quadril sobe (1 cm por vez) até sair; depois máximo numa janela de ±3 q e gaussiana
_POL0 = [tuple(p.vertices) for p in CORPO.data.polygons]
SELA = [PECAS[n] for n in ("Seat", "Iron Bar", "Frameset") if n in PECAS]
def toca_sela():
    vs = _malha(); arv = BVHTree.FromPolygons(vs, _POL0)
    return any(not _PARTE[_POL0[ia][0]].startswith("braco") for o in SELA for ia, ib in arv.overlap(_bvh_obj(o)))
_bruto = {}
for i in range(N):
    colocar_bike(i); s_ = 0.0
    for _ in range(RT.get("SOBE_MAX", 28)):
        SOBE[i] = s_; pose(i)
        if not toca_sela(): break
        s_ += 0.005
    _bruto[i] = s_
_jan = {}
for i in range(N):
    viz = [(j % (N - 1)) if LACO else j for j in range(i - 3, i + 4) if LACO or 0 <= j < N]
    _jan[i] = max(_bruto[j] for j in viz)
for i in range(N):
    acc = 0.0; ws = 0.0
    for j in range(N):
        dj = abs(i - j)
        if LACO: dj = min(dj, (N - 1) - dj)
        w = math.exp(-(dj ** 2) / (2 * 1.5 ** 2)); acc += _jan[j] * w; ws += w
    SOBE[i] = max(_jan[i], acc / ws)
# sola de novo, depois que o quadril subiu (o pé acompanha o pedal com a perna mais esticada)
if any(v > 0.004 for v in SOBE.values()):
    for i in range(N):
        if SOBE.get(i, 0.0) <= 0.004: continue
        colocar_bike(i)
        for _ in range(25):
            info, erros, torc, msol, psol = pose(i); mudou = False
            for l in ("Left", "Right"):
                if psol[l] > 0.01: continue
                fs = folga_sola(l, i)
                if fs is not None and abs(fs - 0.001) > 0.001:
                    AJ[(i, l)] = AJ.get((i, l), 0.0) - 0.8 * (fs - 0.001); mudou = True
            if not mudou: break
LOG.append("quadril sobe (selim/quadro), cm: " + " ".join(f"q{i}:{SOBE[i]*100:.0f}" for i in range(N) if SOBE[i] > 0.001))

# ---------------------------------------------------------------- grava + confere todos os quadros
KEY_PECAS = sorted(set((FRENTE if RT.get("STEER") else []) + (GIRA_ROT if PEDALA else []) + ([n for n in PECAS if n not in FRENTE] if RT.get("QUADRO") else [])))
for nm in [NOME, NOME + "_bike"] + [f"{NOME}_guidao_{n}" for n in FRENTE] + [f"{NOME}_peca_{n}" for n in PECAS]:
    a = bpy.data.actions.get(nm)
    if a: bpy.data.actions.remove(a)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
BR.animation_data.action = bpy.data.actions.new(NOME + "_bike"); BR.animation_data.action.use_fake_user = True
BR.rotation_mode = 'XYZ'
for n in KEY_PECAS:
    o = PECAS[n]; o.animation_data_create(); o.animation_data.action = bpy.data.actions.new(f"{NOME}_peca_{n}")
    o.animation_data.action.use_fake_user = True; o.rotation_mode = 'XYZ'
PECAS_CHECA = [o for n, o in PECAS.items() if o.type == 'MESH' and not n.startswith(("Grip", "Pedal"))]
_POLYS_ALL = [tuple(p.vertices) for p in CORPO.data.polygons]
OSSOS_TREMOR = [b.name for b in G.pose.bones if not any(s in b.name for s in ("Thumb", "Index", "Middle", "Ring", "Pinky")) and (not b.name.endswith("Bind") or "ForeArmTwist" in b.name)]
Q = {}
PIOR = {"torn_cima": 0, "torn_baixo": 0, "mao": 0.0, "sola_min": 9.0, "sola_max": -9.0, "col_mm": 0.0, "bike": {}, "twist": 0.0, "bio": []}
_prevq = {}
for i in range(N):
    colocar_bike(i)
    BR.keyframe_insert("location", frame=i); BR.keyframe_insert("rotation_euler", frame=i)
    for n in KEY_PECAS:
        o = PECAS[n]; o.keyframe_insert("location", frame=i); o.keyframe_insert("rotation_euler", frame=i)
    info, erros, torc, msol, psol = pose(i)
    for l in ("Left", "Right"):
        PIOR["torn_cima"] = min(PIOR["torn_cima"], info[l][1]); PIOR["torn_baixo"] = max(PIOR["torn_baixo"], info[l][1])
        if msol[l] < 0.01: PIOR["mao"] = max(PIOR["mao"], erros[l])
        if psol[l] < 0.01:
            fs = folga_sola(l, i)
            if fs is not None: PIOR["sola_min"] = min(PIOR["sola_min"], fs); PIOR["sola_max"] = max(PIOR["sola_max"], fs)
        PIOR["twist"] = max(PIOR["twist"], torc[l][1])
    for k, v, lim in bio.fora(bio.medir()): PIOR["bio"].append((i, k, v, lim))
    col = colisoes(); cm = max(c[0] for c in col.values()); PIOR["col_mm"] = max(PIOR["col_mm"], cm * 1000)
    if cm > 0.0003: LOG.append(f"   ! q{i} membro×corpo {cm*1000:.1f} mm " + ", ".join(f"{k} {v[0]*1000:.1f}" for k, v in col.items() if v[0] > 0.0003))
    vs = _malha(); arv = BVHTree.FromPolygons(vs, _POLYS_ALL)
    _checa = PECAS_CHECA + ([o for n, o in PECAS.items() if n.startswith("Grip")] if (msol["Left"] > 0.5 and msol["Right"] > 0.5) else [])
    for l in ("Left", "Right"):
        if RT.get("MAO_ALVO", {}).get(l) in ("banco", "banco_frente") and msol[l] > 0.99:
            bs_ = _bvh_obj(PECAS["Seat"])
            dmb = min((bs_.find_nearest(vs[i])[3] or 9.0) for i in set(v for p_ in POLY_MAO[l] for v in p_))
            PIOR["mao_banco"] = max(PIOR.get("mao_banco", 0.0), dmb)
        ap = RT.get("PE_ALVO", {}).get(l)
        if ap and psol[l] > 0.99:
            peca = PECAS["Front Wheel"] if ap.startswith("pneu") else PECAS[ap]; bp = _bvh_obj(peca)
            dmin = min((bp.find_nearest(vs[i])[3] or 9.0) for i in set(v for p_ in POLY_PE[l] for v in p_))
            PIOR["apoio"] = max(PIOR.get("apoio", 0.0), dmin)
    for o in _checa:
        n_ = 0; partes = {}
        for ia, ib in arv.overlap(_bvh_obj(o)):
            pt = _PARTE[_POLYS_ALL[ia][0]]; partes[pt] = partes.get(pt, 0) + 1
        if partes:
            PIOR["bike"].setdefault(o.name, []).append((i, partes))
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue
        if pb.rotation_mode == 'QUATERNION':                  # quaternion contínuo (o giro de 180°/360° não troca de sinal)
            q_ = pb.rotation_quaternion.copy()
            if pb.name in _prevq: q_.make_compatible(_prevq[pb.name])
            pb.rotation_quaternion = q_; _prevq[pb.name] = q_.copy()
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    Q[i] = {b: G.pose.bones[b].matrix_basis.to_quaternion() for b in OSSOS_TREMOR}
    if i % 5 == 0 or i == N - 1:
        LOG.append(f"q{i:2d} pitch {chave('PITCH', i):5.1f}° voo {altura_voo(i)*100:4.1f} cm yaw {chave('YAW', i):5.1f}° | tornozelo E {info['Left'][1]:+d}° D {info['Right'][1]:+d}° "
                   f"joelho E {info['Left'][2]}° D {info['Right'][2]}° | mãos {erros['Left']*1000:.0f}/{erros['Right']*1000:.0f} mm | torção {torc['Left'][1]:.0f}/{torc['Right'][1]:.0f}° | alcance {DIAG['falta']*1000:.0f} mm")

# tremor: 2ª diferença do giro local de cada osso (°/quadro²); manobra planejada acelera de propósito, então o relatório
# dá o pior osso e o quadro para eu olhar
tremor = (0.0, "", 0)
for i in range(1, N - 1):
    for b in OSSOS_TREMOR:
        a, m_, c = Q[i - 1][b], Q[i][b], Q[i + 1][b]
        meio = a.slerp(c, 0.5); d = math.degrees(2 * math.acos(min(1.0, abs(m_.dot(meio))))) * 2
        if d > tremor[0]: tremor = (d, b, i)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = FPS
print(f"=== {NOME}: {N} quadros ({N / FPS:.2f} s){' em laço' if LACO else ''} | pivô {RT.get('PIVO')} | voo {VOO}")
print("\n".join(LOG))
bike_txt = "nenhuma" if not PIOR["bike"] else "; ".join(f"{k}: q{v[0][0]}–q{v[-1][0]} {v[0][1]}" for k, v in PIOR["bike"].items())
if "mao_banco" in PIOR: print(f"mão no selim: maior folga entre a malha da mão e o selim {PIOR['mao_banco']*1000:.1f} mm")
if "apoio" in PIOR: print(f"pé no apoio (peg/pneu): maior folga entre a malha do pé e a peça {PIOR['apoio']*1000:.1f} mm")
print(f"RESUMO {NOME}: tornozelo {PIOR['torn_cima']}°…{PIOR['torn_baixo']:+d}° | mão fora da manopla máx {PIOR['mao']*1000:.0f} mm | "
      f"sola {PIOR['sola_min']*1000:.1f}…{PIOR['sola_max']*1000:.1f} mm | membro×corpo {PIOR['col_mm']:.1f} mm | corpo×bike: {bike_txt} | "
      f"torção por junta máx {PIOR['twist']:.0f}° | tremor máx {tremor[0]:.1f}°/q² ({tremor[1]} q{tremor[2]})")
if PIOR["bio"]:
    juntas = {}
    for f_, k, v, lim in PIOR["bio"]: juntas.setdefault(k, []).append((f_, v))
    print("BIOMECÂNICA FORA: " + "; ".join(f"{k} {min(x[1] for x in q):+.0f}…{max(x[1] for x in q):+.0f}° q{min(x[0] for x in q)}–{max(x[0] for x in q)}" for k, q in juntas.items()))
else:
    print("BIOMECÂNICA OK — todas as juntas dentro dos limites humanos em todos os quadros")

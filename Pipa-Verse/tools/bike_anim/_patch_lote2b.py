p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)


rep('''    if st: rotW("Spine2", Quaternion(U, math.radians(0.25 * st)))          # ombros acompanham o guidão virado''',
    '''    if st: rotW("Spine2", Quaternion(U, math.radians(RT.get("STEER_OMBRO", 0.25) * st)))   # ombros acompanham o guidão virado''')
rep('''RT = dict(R[MAN], **globals().get("RT_G", {}))''', '''# ================================================================ LOTE 2 + wheelie andando (17/10/2026)
# Wheelie (pesquisa: na BMX é SENTADO, pedalando sem parar num ritmo calmo, braços dobrados confortáveis — diferente do
# manual, em que não se pedala e os braços ficam travados —; a frente sobe no empurrão do pedal e desce entre um empurrão e
# outro; o equilíbrio fino é com o freio de trás e os joelhos/guidão para os lados). Uma volta do pedivela por ciclo (36 q,
# 50 rpm), dois empurrões por volta, frente a ~22°.
R["wheelie_andando"] = dict(N=37, LACO=True, PIVO="tras", PEDALA=True, CICLO=36, QUAD_BIKE=True,
                            QUAD=lambda f: (0.14 + 0.006 * math.sin(4 * math.pi * f / 36), 0.86),
                            INC=lambda f: 0.7, SEGUE=0.8,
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
                     OLHAR_TRAS=[(0, -45.0), (14, -45.0), (22, -10.0), (28, 0.0), (_hc["N"] - 1, 0.0)])
_K = [(0, 0.0), (18, 0.0), (22, 1.0), (25, 1.0), (30, 0.0), (41, 0.0)]
# no-footer: no alto do salto os dois pés saem dos pedais e as pernas abrem para os lados; voltam antes do pouso
R["no_footer"] = dict(HOP, PIVO="tras", SEGUE=0.6, PE={"Left": _K, "Right": _K})
# can-can: o pé de trás sai do pedal, passa por cima do quadro (à frente do selim) para o outro lado e volta
R["can_can"] = dict(HOP, PIVO="tras", SEGUE=0.6, PE={"Left": [(0, 0.0), (17, 0.0), (23, 1.0), (26, 1.0), (32, 0.0), (41, 0.0)]},
                    PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (-0.02, -0.18, 0.42), (-0.12, -0.26, 0.50), (-0.26, -0.30, 0.30)]})
# seat grab: a mão esquerda sai do guidão e apoia em cima do banco no ar; volta antes do pouso
R["seat_grab"] = dict(HOP, PIVO="tras", SEGUE=0.6, MAO={"Left": [(0, 0.0), (18, 0.0), (22, 1.0), (26, 1.0), (31, 0.0), (41, 0.0)]},
                      MAO_ALVO={"Left": "banco"})
# x-up: no ar o guidão gira ~170° sem soltar as mãos (os braços cruzam em X) e volta
R["x_up"] = dict(HOP, PIVO="tras", SEGUE=0.6, STEER=[(0, 0.0), (17, 0.0), (22, 170.0), (25, 170.0), (30, 0.0), (41, 0.0)], STEER_OMBRO=0.05)
# tabletop: no ar a bike deita de lado (~50°) por baixo do corpo, guidão virado para dentro; volta reta para o pouso
_tt = esticar_hop(17)
R["tabletop"] = dict(_tt, PIVO="tras", SEGUE=0.6, ROLL_Z=0.55, SEGUE_ROLL=0.35, STEER_OMBRO=0.0,
                     ROLL=[(0, 0.0), (17, 0.0), (23, -50.0), (27, -52.0), (32, 0.0), (_tt["N"] - 1, 0.0)],
                     STEER=[(0, 0.0), (17, 0.0), (23, -25.0), (27, -25.0), (32, 0.0), (_tt["N"] - 1, 0.0)])
# toboggan: a mão esquerda segura o banco, o guidão vira ~80° com a mão direita e a bike vai à frente do corpo
R["toboggan"] = dict(_tt, PIVO="tras", SEGUE=0.6, STEER_OMBRO=0.1, MAO={"Left": [(0, 0.0), (17, 0.0), (22, 1.0), (27, 1.0), (32, 0.0), (_tt["N"] - 1, 0.0)]},
                     MAO_ALVO={"Left": "banco"}, STEER=[(0, 0.0), (18, 0.0), (23, 80.0), (27, 80.0), (32, 0.0), (_tt["N"] - 1, 0.0)])

RT = dict(R[MAN], **globals().get("RT_G", {}))''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

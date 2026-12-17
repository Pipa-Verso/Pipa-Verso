p = "bmx_manobras.py"; s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:90]
    s = s.replace(a, b, 1)


# (1) altura do corpo acompanha a parábola mais alta da bike (voo maior que o do bunny hop aprovado)
rep('''def esticar_hop(voo_q, extra_alto=0.0):
    """Bunny hop com o voo esticado para voo_q quadros (giros pedem mais tempo no ar): as chaves do voo e do pouso andam."""
    d = voo_q - (HOP["VOO"][1] - HOP["VOO"][0])''', '''def esticar_hop(voo_q, extra_alto=0.0, auto=True):
    """Bunny hop com o voo esticado para voo_q quadros (giros pedem mais tempo no ar): as chaves do voo e do pouso andam.
    auto: o corpo sobe também o que a parábola da bike sobe a mais que a do bunny hop aprovado (g·T²/8)."""
    d = voo_q - (HOP["VOO"][1] - HOP["VOO"][0])
    if auto:
        T0 = (HOP["VOO"][1] - HOP["VOO"][0]) / 30.0; T1 = voo_q / 30.0
        extra_alto = extra_alto + 9.81 * (T1 * T1 - T0 * T0) / 8.0''')
# (2) pé solto num manobra de quadro girando: o caminho parte do pedal NO REPOUSO (o pé fica com o corpo, não com o pedal)
rep('''        if apoio:                                                           # pé num peg / no pneu da frente''',
    '''        bola_r = B @ pedal_b(l, TH(f)) + Rb_ @ (U * (0.025 + AJ.get((f, l), 0.0)))   # pedal sem o giro do quadro
        if apoio:                                                           # pé num peg / no pneu da frente''')
rep('''            bola = bola_p.lerp(bola_p + Rb_ @ caminho([Vector(c_) for c_ in cam], fase_), w)''',
    '''            bola = bola_p.lerp(bola_r + Rb_ @ caminho([Vector(c_) for c_ in cam], fase_), w)''')
# (3) tornozelo: o ajuste da ponta do pé corrige para os dois lados (pé no peg/pneu pode pedir ponta para cima)
rep('''        for _ in range(60):
            qf = Quaternion(EIXO, math.radians(-phi))
            tornozelo = bola - Rb_ @ (qf @ PE0[l])
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe = (Rb_ @ (qf @ PE0[l])).normalized()
            if N0[l] - math.degrees(canela.angle(pe)) >= -18 or phi >= 60: break
            phi += 1.0''', '''        for _ in range(110):
            qf = Quaternion(EIXO, math.radians(-phi))
            tornozelo = bola - Rb_ @ (qf @ PE0[l])
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, polo)
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe = (Rb_ @ (qf @ PE0[l])).normalized()
            ang_ = N0[l] - math.degrees(canela.angle(pe))
            if ang_ < -18 and phi < 70: phi += 1.0
            elif ang_ > 32 and phi > -40: phi -= 1.0
            else: break''')
# (4) pneu: a bola do pé na FRENTE do pneu (40° à frente do topo), empurrada para fora na direção do raio
rep('''APOIO0["pneu"] = _cen("Front Wheel") + U * (0.254 + 0.024) - F * 0.03''',
    '''_rad = (U * math.cos(math.radians(40)) + F * math.sin(math.radians(40))).normalized()
APOIO0["pneu"] = _cen("Front Wheel") + _rad * (0.254 + 0.024)
NORMAL_APOIO = {"pneu": _rad}''')
rep('''            bola = bola_p.lerp(B @ apoio_w(apoio, f) + Rb_ @ (U * APOIO_EXTRA.get((f, l), 0.0)), w)''',
    '''            bola = bola_p.lerp(B @ apoio_w(apoio, f) + Rb_ @ (NORMAL_APOIO.get(apoio, U) * APOIO_EXTRA.get((f, l), 0.0)), w)''')
rep('''                bola2 = B @ apoio_w(ap, f) + Rb_ @ (U * APOIO_EXTRA[(f, l)])''',
    '''                bola2 = B @ apoio_w(ap, f) + Rb_ @ (NORMAL_APOIO.get(ap, U) * APOIO_EXTRA[(f, l)])''')
# (5) giro da mão na manopla também sem guidão virado (hang five / hitchhiker: punho de lado)
rep('''if not RT.get("ORBITA") and any(abs(chave("STEER", i)) > 20 for i in range(N)):
    for i in range(N):
        if abs(chave("STEER", i)) <= 20: continue''', '''if not RT.get("ORBITA") and (RT.get("GIRO_SEMPRE") or any(abs(chave("STEER", i)) > 20 for i in range(N))):
    for i in range(N):
        if abs(chave("STEER", i)) <= 20 and not RT.get("GIRO_SEMPRE"): continue
        if RT.get("GIRO_SEMPRE") and LACO and i % 4 and i != N - 1: continue          # laço: de 4 em 4 quadros (suavizado depois)''')
# roteiros
rep('''R["hang_five"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.4, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002"},
                      PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.18, 0.30, 0.20)]},
                      QUAD=lambda f: (-0.42 - 0.008 * math.sin(2 * math.pi * f / 40), 0.98 + 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                      INC=lambda f: 1.1,''', '''R["hang_five"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.4, PE={"Right": [(0, 1.0)], "Left": [(0, 1.0)]}, PE_ALVO={"Right": "Peg.002"},
                      PE_CAMINHO={"Left": [(0.0, 0.0, 0.0), (0.16, -0.38, 0.12)]}, GIRO_SEMPRE=True,
                      QUAD=lambda f: (-0.34 - 0.008 * math.sin(2 * math.pi * f / 40), 0.98 + 0.005 * math.sin(2 * math.pi * f / 40 + 0.8)),
                      INC=lambda f: 0.85,''')
rep('''R["hitchhiker"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.3,''', '''R["hitchhiker"] = dict(N=41, LACO=True, PIVO="frente", SEGUE=0.3, GIRO_SEMPRE=True,''')
rep('''_tw = esticar_hop(19, extra_alto=0.16)''', '''_tw = esticar_hop(19, extra_alto=0.12)''')
rep('''_CAM_TW = {"Left": [(0.0, 0.0, 0.0), (0.22, -0.02, 0.36)], "Right": [(0.0, 0.0, 0.0), (-0.22, 0.04, 0.32)]}''',
    '''_CAM_TW = {"Left": [(0.0, 0.0, 0.0), (0.24, -0.10, 0.40)], "Right": [(0.0, 0.0, 0.0), (-0.24, 0.10, 0.28)]}''')
rep('''_t3 = esticar_hop(23, extra_alto=0.20)''', '''_t3 = esticar_hop(23, extra_alto=0.12)''')
rep('''_bs = esticar_hop(17, extra_alto=0.04)''', '''_bs = esticar_hop(17)''')
rep('''_db = esticar_hop(21, extra_alto=0.08)''', '''_db = esticar_hop(21)''')
rep('''_sm = esticar_hop(21, extra_alto=0.10)''', '''_sm = esticar_hop(21)''')
rep('''_bf = esticar_hop(30, extra_alto=0.0)''', '''_bf = esticar_hop(30)''')
open(p, "w", encoding="utf-8").write(s)
print("ok")

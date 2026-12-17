p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
novo = '''elif REACAO == "grogue":
    # PARADO GROGUE CAMBALEANDO, EM LAÇO (DAZED_IDLE só existiu no protótipo do GTA IV; não há clipe no anim.img final).
    # Referência combinada com o coordenador (16/10): reacao_cambalear_APROVADA (guarda caída/mãos fracas na frente, pelve 4,5 cm
    # mais baixa, cabeça pesada) + oscilações do melee_player_unarmed/stun_a (balanço lateral e frente/trás do corpo, giro do tronco).
    # Laço de 60 q (2 s) = mesmo período da guarda aprovada (base), então o q59 emenda no q0. Balanço lateral 1x por laço (4,5 cm),
    # frente/trás 2x (2,5 cm), pelve 3 cm abaixo + 1,2 cm de "afunda" 2x por laço; tronco e cabeça atrasados no balanço (pêndulo);
    # dois passinhos de equilíbrio no pico de cada lado (pé E q10-16 / volta q24-30; pé D q38-44 / volta q52-58).
    NOME = "reacao_grogue_laco"; N = 60
    _T = 2 * math.pi / 60
    def _k(f): return [(t, f(t)) for t in range(61)]
    C = dict(
        hl=_k(lambda t: 0.045 * math.sin(_T * t)),
        hf=_k(lambda t: 0.025 * math.sin(2 * _T * t + 0.8)),
        hz=_k(lambda t: -0.03 - 0.006 * (1 - math.cos(2 * _T * t))),
        inc=_k(lambda t: 6.0 + 4.0 * math.sin(2 * _T * t + 0.3)),
        lado=_k(lambda t: -8.0 * math.sin(_T * t - 0.6)),            # + = inclina p/ a direita: o tronco cai p/ o lado do balanço, atrasado
        gq=_k(lambda t: 6.0 * math.sin(_T * t + 1.2)),
        gs=_k(lambda t: 10.0 * math.sin(_T * t + 0.9)),
    )
    CAB = dict(e=_k(lambda t: -6.0 + 6.0 * math.sin(2 * _T * t - 0.6)),   # cabeça pesada: cai e levanta 2x por laço
               la=_k(lambda t: -9.0 * math.sin(_T * t - 1.2)),
               ro=_k(lambda t: 5.0 * math.sin(_T * t + 0.4)))
    PES = {"Left": dict(f=[(0, 0.0), (10, 0.0), (16, 0.02), (24, 0.02), (30, 0.0), (59, 0.0)],
                        l=[(0, 0.0), (10, 0.0), (16, 0.05), (24, 0.05), (30, 0.0), (59, 0.0)],
                        zb=[(10, 16, 0.025), (24, 30, 0.02)]),
           "Right": dict(f=[(0, 0.0), (38, 0.0), (44, -0.02), (52, -0.02), (58, 0.0), (59, 0.0)],
                         l=[(0, 0.0), (38, 0.0), (44, -0.05), (52, -0.05), (58, 0.0), (59, 0.0)],
                         zb=[(38, 44, 0.025), (52, 58, 0.02)])}
    W_B = [(0, 1.0), (59, 1.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # guarda caída (cambalear: mãos fracas na frente), balançando com atraso
                           traj=_k(lambda t: VV(0.20 + 0.015 * math.sin(_T * t - 1.0), 0.07, -0.12 + 0.02 * math.sin(2 * _T * t - 1.2))),
                           polo=[(0, VV(0.0, 0.30, -0.30)), (60, VV(0.0, 0.30, -0.30))]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=_k(lambda t: VV(0.18 + 0.015 * math.sin(_T * t + 2.1), 0.06, -0.14 + 0.02 * math.sin(2 * _T * t - 0.9))),
                            polo=[(0, VV(0.0, 0.30, -0.30)), (60, VV(0.0, 0.30, -0.30))])}
'''
a = 'elif REACAO == "empurrao_r":'
assert s.count(a) == 1
open(p, "w", encoding="utf-8").write(s.replace(a, novo + a, 1)); print("ok")

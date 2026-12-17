p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
novo = '''elif REACAO == "empurrao_l":
    # melee_hits_common/shoved_l (25 q, 0,8 s): EMPURRÃO PELA ESQUERDA. GTA: corpo vai 0,55 m p/ a DIREITA e 0,29 m p/ frente; pé D
    # abre p/ a direita (pousa q4), pé E cruza p/ a direita (pousa q16), pé D ajusta (q16-24); tronco inclina 20° p/ a ESQUERDA (q12-15)
    # e 14° p/ frente; giro de 30° p/ a direita no q3 que volta a 0 no q12; pelve desce; cabeça vai p/ trás (pescoço +31° de extensão,
    # q12). Aqui x0,81: 0,44 m p/ a direita, 0,24 m p/ frente; pelve desce 3,2 cm; pé D ajusta até q22 p/ terminar na guarda.
    NOME = "reacao_empurrao_esquerda"; N = 25
    C = dict(
        hf=[(0, 0.0), (3, 0.06), (6, 0.10), (9, 0.11), (12, 0.115), (15, 0.145), (18, 0.195), (21, 0.225), (24, 0.24)],
        hl=[(0, 0.0), (3, -0.11), (6, -0.18), (9, -0.24), (12, -0.29), (15, -0.32), (18, -0.35), (21, -0.40), (23, -0.435), (24, -0.44)],
        hz=[(0, 0.0), (3, -0.01), (6, -0.02), (12, -0.03), (15, -0.032), (19, -0.02), (24, 0.0)],
        inc=[(0, 0.0), (3, 6.0), (9, 11.0), (13, 12.0), (18, 9.0), (22, 3.0), (24, 0.0)],
        lado=[(0, 0.0), (3, -6.0), (6, -11.0), (9, -14.0), (13, -16.0), (18, -12.0), (21, -6.0), (24, 0.0)],
        gq=[(0, 0.0), (3, -12.0), (6, -9.0), (9, -4.0), (12, 0.0), (24, 0.0)],
        gs=[(0, 0.0), (3, -25.0), (6, -18.0), (9, -8.0), (13, 0.0), (24, 0.0)],
    )
    # pescoço: a base já estende 0,75 x inc; e = extensão do GTA menos essa parte (empurrão de costas: malha do pescoço)
    CAB = dict(e=[(0, 0.0), (3, 5.0), (9, 12.0), (12, 13.0), (15, 9.0), (20, 4.0), (24, 0.0)],
               la=[(0, 0.0), (3, 8.0), (9, -8.0), (13, -6.0), (19, -3.0), (24, 0.0)],
               ro=[(0, 0.0), (24, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (5, 0.0), (16, 0.24), (24, 0.24)],
                        l=[(0, 0.0), (5, 0.0), (16, -0.44), (24, -0.44)],
                        zb=[(5, 16, 0.06)]),
           "Right": dict(f=[(0, 0.0), (4, -0.10), (16, -0.10), (22, 0.24), (24, 0.24)],
                         l=[(0, 0.0), (4, -0.31), (16, -0.31), (22, -0.44), (24, -0.44)],
                         zb=[(0, 4, 0.05), (16, 22, 0.04)])}
    DEDO = [(0, 35.0), (3, 40.0), (20, 40.0), (23, 35.0), (24, 35.0)]
    W_B = [(0, 0.0), (2, 1.0), (19, 1.0), (23, 0.0), (24, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # braços abrem p/ equilibrar e voltam à guarda
                           traj=[(0, GL), (3, VV(0.20, 0.17, -0.04)), (10, VV(0.18, 0.22, -0.10)), (17, VV(0.22, 0.13, -0.04)), (22, GL), (24, GL)],
                           polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=[(0, GR), (3, VV(0.18, 0.15, -0.05)), (10, VV(0.17, 0.20, -0.10)), (17, VV(0.20, 0.11, -0.03)), (22, GR), (24, GR)],
                            polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)])}
'''
a = 'elif REACAO == "empurrao_b":'
assert s.count(a) == 1
open(p, "w", encoding="utf-8").write(s.replace(a, novo + a, 1)); print("ok")

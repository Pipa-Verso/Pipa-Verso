p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
s = open(p, encoding="utf-8").read()
novo = '''elif REACAO == "empurrao_r":
    # melee_hits_common/shoved_r (25 q, 0,8 s): EMPURRÃO PELA DIREITA. GTA: corpo vai 0,61 m p/ a ESQUERDA e 0,17 m p/ frente, girando
    # 88° p/ a direita (ombro direito vai p/ trás) e termina girado 73°; pé E abre p/ a esquerda (pousa q5) e anda de novo (q11-18), pé D
    # cruza por trás (no ar até q9); pelve desce 12 cm (q15); queixo desce no impacto (q3) e a cabeça inclina 27° p/ a direita, depois
    # vai p/ trás (q9-12). Aqui x0,81: 0,50 m p/ a esquerda, 0,14 m p/ frente, em 4 passos laterais (o nosso termina na guarda de
    # frente: giro até 40° nos ombros/28° no quadril e volta a 0 no q20); pelve desce 3 cm (calcanhar).
    NOME = "reacao_empurrao_direita"; N = 25
    C = dict(
        hf=[(0, 0.0), (3, 0.03), (6, 0.06), (9, 0.06), (12, 0.05), (15, 0.07), (18, 0.11), (21, 0.13), (24, 0.14)],
        hl=[(0, 0.0), (3, 0.10), (6, 0.19), (9, 0.25), (12, 0.31), (15, 0.36), (18, 0.41), (21, 0.47), (23, 0.495), (24, 0.50)],
        hz=[(0, 0.0), (3, -0.01), (6, -0.018), (12, -0.026), (15, -0.03), (19, -0.02), (24, 0.0)],
        inc=[(0, 0.0), (3, -3.0), (6, -4.0), (12, -1.0), (18, 2.0), (24, 0.0)],
        lado=[(0, 0.0), (3, -4.0), (6, -6.0), (12, -5.0), (18, -3.0), (24, 0.0)],
        gq=[(0, 0.0), (2, -10.0), (4, -20.0), (7, -28.0), (10, -24.0), (14, -14.0), (18, -5.0), (21, 0.0), (24, 0.0)],
        gs=[(0, 0.0), (2, -16.0), (4, -30.0), (7, -40.0), (10, -34.0), (14, -20.0), (18, -7.0), (21, 0.0), (24, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (2, -10.0), (3, -14.0), (6, 2.0), (9, 14.0), (12, 14.0), (16, 6.0), (20, 0.0), (24, 0.0)],
               la=[(0, 0.0), (3, 18.0), (6, 17.0), (9, 11.0), (12, 7.0), (16, 3.0), (20, 0.0), (24, 0.0)],
               ro=[(0, 0.0), (24, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (5, 0.10), (11, 0.10), (18, 0.14), (24, 0.14)],
                        l=[(0, 0.0), (5, 0.26), (11, 0.26), (18, 0.50), (24, 0.50)],
                        y=[(0, 0.0), (5, -15.0), (11, -15.0), (18, 0.0), (24, 0.0)],
                        zb=[(0, 5, 0.05), (11, 18, 0.05)]),
           "Right": dict(f=[(0, 0.0), (5, 0.0), (11, 0.08), (18, 0.08), (23, 0.14), (24, 0.14)],
                         l=[(0, 0.0), (5, 0.0), (11, 0.30), (18, 0.30), (23, 0.50), (24, 0.50)],
                         y=[(0, 0.0), (5, 0.0), (11, -18.0), (18, -18.0), (23, 0.0), (24, 0.0)],
                         zb=[(5, 11, 0.05), (18, 23, 0.04)])}
    DEDO = [(0, 35.0), (3, 40.0), (20, 40.0), (23, 35.0), (24, 35.0)]
    W_B = [(0, 0.0), (1, 1.0), (19, 1.0), (23, 0.0), (24, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # braços abrem p/ equilibrar e voltam à guarda
                           traj=[(0, GL), (4, VV(0.19, 0.18, -0.05)), (10, VV(0.17, 0.21, -0.10)), (17, VV(0.21, 0.13, -0.04)), (22, GL), (24, GL)],
                           polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=[(0, GR), (4, VV(0.17, 0.16, -0.06)), (10, VV(0.16, 0.19, -0.10)), (17, VV(0.19, 0.11, -0.03)), (22, GR), (24, GR)],
                            polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)])}
'''
a = 'elif REACAO == "empurrao_l":'
assert s.count(a) == 1
open(p, "w", encoding="utf-8").write(s.replace(a, novo + a, 1)); print("ok")

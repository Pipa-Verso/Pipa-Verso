import shutil
D = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/"
p = D + "reacao.py"; shutil.copy(p, D + "reacao_lote3_v8.py")
s = open(p, encoding="utf-8").read()
alvo = '''elif REACAO == "hit_counter":'''
assert s.count(alvo) == 1
novo = '''elif REACAO == "recoil":
    # RECOIL DO ATACANTE (LUT-11, melee_unarmed_base/cross_r_recoil 24 q = 0,8 s): o direto de direita bate na guarda do outro e
    # REBATE. q0 = punho esticado no impacto (mesma pose de soco do hit_counter, conferida), q0-5 o punho volta rápido e o tronco
    # recua (rebote), q5-14 recolhe à guarda, o pé de trás que tinha avançado volta (q6-12), q14-23 assenta na guarda.
    # (O kb_direto_APROVADA tem a ponta do pé D 27 mm dentro do chão no impacto — não serve de início.)
    NOME = "recoil"; N = 24
    C = dict(hf=[(0, 0.10), (3, 0.07), (8, 0.01), (14, 0.0), (23, 0.0)], hl=[(0, 0.0), (23, 0.0)],
             hz=[(0, -0.02), (4, -0.03), (10, -0.01), (16, 0.0), (23, 0.0)],
             inc=[(0, 10.0), (2, 4.0), (5, -5.0), (9, -2.0), (14, 0.0), (23, 0.0)],
             lado=[(0, 0.0), (23, 0.0)],
             gq=[(0, -16.0), (4, -7.0), (10, 0.0), (23, 0.0)],
             gs=[(0, -32.0), (2, -22.0), (5, -5.0), (9, 4.0), (14, 0.0), (23, 0.0)])
    CAB = dict(e=[(0, 2.0), (3, -6.0), (6, 3.0), (12, 0.0), (23, 0.0)], la=[(0, 0.0), (4, 3.0), (10, 0.0), (23, 0.0)], ro=[(0, 0.0), (23, 0.0)])
    PES = {"Right": dict(f=[(0, 0.08), (6, 0.08), (12, 0.0), (23, 0.0)], l=[(0, 0.0), (23, 0.0)], zb=[(6, 12, 0.04)]),
           "Left": dict(f=[(0, 0.0), (23, 0.0)], l=[(0, 0.0), (23, 0.0)], zb=[])}
    DEDO = [(0, 40.0), (12, 40.0), (18, 35.0), (23, 35.0)]
    BRACOS = {"Right": dict(rel="giro", w=[(0, 1.0), (22, 1.0), (23, 0.0)], palma_gira=True,
                            traj=[(0, VV(0.48, -0.02, 0.04)), (2, VV(0.42, 0.0, 0.05)), (5, VV(0.28, 0.04, 0.06)), (9, VV(0.22, 0.02, 0.05)), (14, GR), (23, GR)],
                            polo=[(0, VV(0.0, 0.40, -0.20)), (6, VV(0.02, 0.37, -0.22)), (12, PG), (23, PG)]),
              "Left": dict(rel="giro", w=[(0, 1.0), (22, 1.0), (23, 0.0)],
                           traj=[(0, VV(0.22, 0.04, 0.08)), (6, VV(0.24, 0.03, 0.07)), (14, GL), (23, GL)], polo=[(0, PG), (23, PG)])}
'''
s = s.replace(alvo, novo + alvo)
open(p, "w", encoding="utf-8").write(s); print("ok")

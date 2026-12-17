# 17/10/2026 lojas_casas: plantas finais (1 PNG por bairro) com os candidatos Reelo Bikes (verde) e Reelo Skate (roxo)
import os
from planta import desenhar, P
VERDE, ROXO = (60, 185, 90), (150, 85, 205); VT, RT = (20, 110, 40), (95, 40, 150)
VERDE_A, ROXO_A = (60, 185, 90), (150, 85, 205)
def C(caixa, frente, normal, rotulo, cor, ct, rot_pos, alt=False): return dict(caixa=caixa, frente=frente, normal=normal, rotulo=rotulo, cor=cor, cor_txt=ct, rot_pos=rot_pos, alt=alt)
vila = [C((55.21, 66.42, 47.50, 55.06), (60.89, 55.06), (0, 1), 'Reelo Bikes (Casa_G130)', VERDE, VT, (40.0, 71.0)),
        C((66.45, 78.76, 47.41, 54.47), (72.53, 54.47), (0, 1), 'Reelo Skate (Casa_G123)', ROXO, RT, (72.0, 64.5)),
        C((-67.93, -50.72, 47.84, 55.25), None, None, 'alt.: G126', VERDE_A, VT, (-59.3, 44.5), alt=True)]
desenhar((-90, 90, 28, 78), os.path.join(P, 'planta_vila.png'), 'Vila Reelo — Bikes = Casa_G130 · Skate = Casa_G123 (frente para a Vila_Avenida, +z)', vila, ppm=7, rotulos=True)
ln = [C((-97.45, -85.44, 271.04, 278.93), (-91.45, 271.04), (0, -1), 'Reelo Bikes (LN 0653)', VERDE, VT, (-91.5, 283.5)),
      C((-79.50, -67.49, 270.95, 278.83), (-73.50, 270.95), (0, -1), 'Reelo Skate (LN 0655)', ROXO, RT, (-73.5, 291.0)),
      C((42.03, 66.16, 271.00, 285.44), None, None, 'alt.: Predio1 (0579), as duas lado a lado', VERDE_A, VT, (54.1, 289.0), alt=True)]
desenhar((-130, 100, 236, 318), os.path.join(P, 'planta_laje_nova.png'), 'Laje Nova — Bikes = CasaNova_LajeNova_0653 · Skate = CasaNova_LajeNova_0655 (frente para a LN_Rua_Baixa, −z)', ln, ppm=5.5, rotulos=True)
ce = [C((347.71, 357.98, 336.59, 363.87), (356.88, 343.3), (1, 0), 'Reelo Bikes (Q15_044 sul)', VERDE, VT, (404.0, 330.0)),
      C((347.71, 357.98, 336.59, 363.87), (356.88, 358.1), (1, 0), 'Reelo Skate (Q15_044 norte)', ROXO, RT, (338.0, 399.0)),
      C((339.75, 357.98, 456.18, 470.34), None, None, 'alt.: Q21_046', VERDE_A, VT, (348.0, 452.5), alt=True),
      C((341.83, 357.02, 501.57, 515.24), None, None, 'alt.: Q21_048', ROXO_A, RT, (349.0, 498.0), alt=True)]
# Q15_044 aparece duas vezes (as duas lojas no mesmo prédio): pinto metade de cada cor
ce[0]['caixa'] = (347.71, 357.98, 336.59, 350.7); ce[1]['caixa'] = (347.71, 357.98, 350.7, 363.87)
desenhar((280, 470, 318, 525), os.path.join(P, 'planta_centro.png'), 'Centro — Predio_Q15_044, térreo na Av. Central (face leste, +x)', ce, ppm=5.5, rotulos=True)
print('ok')

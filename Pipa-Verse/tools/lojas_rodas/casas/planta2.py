# 17/10/2026 lojas_casas: plantas 2 — lojas decididas + pista de skate 32x22 (+1 m de folga) escolhida por pista_busca.py
import os, json, sys
from planta import desenhar, P, fonte
VERDE, ROXO, VT, RT = (60, 185, 90), (150, 85, 205), (20, 110, 40), (95, 40, 150)
def C(caixa, frente, normal, rotulo, cor, ct, rot_pos): return dict(caixa=caixa, frente=frente, normal=normal, rotulo=rotulo, cor=cor, cor_txt=ct, rot_pos=rot_pos)
LOJAS = {
 'vila': [C((-61.0, -51.0, 51.2, 55.0), (-56.0, 55.0), (0, 1), 'Reelo Bikes (Casa_G126)', VERDE, VT, (-56.0, 70.0)),
          C((66.45, 78.76, 47.41, 54.47), (72.53, 54.47), (0, 1), 'Reelo Skate (Casa_G123)', ROXO, RT, (72.0, 64.5))],
 'laje_nova': [C((-97.45, -85.44, 271.04, 278.93), (-91.45, 271.04), (0, -1), 'Reelo Bikes (LN 0653)', VERDE, VT, (-122.0, 262.5)),
               C((-79.50, -67.49, 270.95, 278.83), (-73.50, 270.95), (0, -1), 'Reelo Skate (LN 0655)', ROXO, RT, (-73.5, 291.0))],
 'centro': [C((347.71, 357.98, 336.59, 350.7), (356.88, 343.3), (1, 0), 'Reelo Bikes (Q15_044 sul)', VERDE, VT, (352.0, 329.5)),
            C((347.71, 357.98, 350.7, 363.87), (356.88, 358.1), (1, 0), 'Reelo Skate (Q15_044 norte)', ROXO, RT, (362.0, 401.0))]}
TIT = {'vila': 'Vila Reelo', 'laje_nova': 'Laje Nova', 'centro': 'Centro'}
def gerar(b, pista, reg, ppm):
    def extra(d, px):
        x0, z0, W, D = pista['x0'], pista['z0'], pista['W'], pista['D']
        d.rectangle([px(x0, z0 + D), px(x0 + W, z0)], outline=(230, 120, 0), width=3)                      # com folga
        d.rectangle([px(x0 + 1, z0 + D - 1), px(x0 + W - 1, z0 + 1)], fill=(255, 196, 60), outline=(0, 0, 0), width=2)   # 32x22
        cx, cy = px(x0 + W / 2, z0 + D / 2); f = fonte(20)
        d.text((cx, cy), 'PISTA DE SKATE 32×22', fill=(0, 0, 0), font=f, anchor='mm', stroke_width=3, stroke_fill=(255, 255, 255))
    t = '%s — lojas + pista de skate (centro %.0f, %.0f; rot %d°)' % (TIT[b], pista['cx'], pista['cz'], pista['rot'])
    return desenhar(reg, os.path.join(P, 'planta2_%s.png' % b), t, LOJAS[b], ppm=ppm, rotulos=True, extra=(extra,))

# 17/10/2026 lojas_casas: planta vista de cima (PIL) a partir dos dumps do Unity
import os, math, numpy as np
from PIL import Image, ImageDraw, ImageFont
import ler
P = ler.P
COR = {1: (52, 52, 56), 2: (178, 178, 172), 3: (120, 165, 100), 4: (232, 228, 214), 5: (88, 88, 92)}
def fonte(t):
    for f in ('C:/Windows/Fonts/segoeuib.ttf', 'C:/Windows/Fonts/arialbd.ttf'):
        if os.path.exists(f): return ImageFont.truetype(f, t)
    return ImageFont.load_default()
def todas_caixas():
    """[(nome, caminho, x0,x1,z0,z1, ativo)] de todos os prédios/casas lidos"""
    R = []
    for k, g in ler.vila().items():
        b = g['b']; R.append((k, 'ReeloCityBairros/Bairro_Vila/Vila_Casas/' + k + '_*', b[0], b[1], b[4], b[5], True))
    for c in ler.casasnovas():
        b = c['b']; R.append((c['nome'], 'ReeloCityBairros/CasasNovas/%s/%s' % (c['grupo'], c['nome']), b[0], b[1], b[4], b[5], c['ativo']))
    for p in ler.centro():
        b = p['b']
        if not b: continue
        nome = p['nome'].replace('LN/', ''); raiz = 'Bairro_LajeNova' if p['nome'].startswith('LN/') else 'Bairro_Centro'
        R.append((nome, 'ReeloCityBairros/%s/%s' % (raiz, nome), b[0], b[1], b[4], b[5], p['ativo']))
    return R
def desenhar(reg, saida, titulo, cand=(), ppm=4.0, rotulos=False, extra=()):
    x0, x1, z0, z1 = reg; W = int((x1 - x0) * ppm); H = int((z1 - z0) * ppm)
    img = Image.new('RGB', (W, H + 100), (246, 244, 238)); d = ImageDraw.Draw(img)
    def px(x, z): return ((x - x0) * ppm, (z1 - z) * ppm + 40)   # norte (+z) para cima
    a = ler.ruas(); v = a['v']
    m = (v[:, 0::2].max(1) >= x0) & (v[:, 0::2].min(1) <= x1) & (v[:, 1::2].max(1) >= z0) & (v[:, 1::2].min(1) <= z1)
    for cat in (4, 3, 2, 5, 1):
        for t in v[m & (a['c'] == cat)]:
            d.polygon([px(t[0], t[1]), px(t[2], t[3]), px(t[4], t[5])], fill=COR[cat])
    f9 = fonte(max(9, int(ppm * 2.2))); f14 = fonte(15); f20 = fonte(21); f18 = fonte(17)
    for (n, cam, bx0, bx1, bz0, bz1, at) in todas_caixas():
        if bx1 < x0 or bx0 > x1 or bz1 < z0 or bz0 > z1: continue
        if (bx1 - bx0) > 60 or (bz1 - bz0) > 60: continue   # grupos gigantes (Elevadores_Torres)
        d.rectangle([px(bx0, bz1), px(bx1, bz0)], fill=(150, 150, 150) if at else (205, 205, 205), outline=(95, 95, 95))
        if rotulos:
            s = n.replace('CasaNova_LajeNova_', 'LN').replace('CasaNova_Quadras_', 'Q').replace('Predio_', '').replace('Casa_', '')
            s = s.split('_Vila_')[0] + ('_' + s.split('_Vila_')[1][:6] if '_Vila_' in s else '')
            cx, cy = px((bx0 + bx1) / 2, (bz0 + bz1) / 2); d.text((cx, cy), s, fill=(20, 20, 20), font=f9, anchor='mm')
    for e in extra: e(d, px)
    for c in cand:
        bx0, bx1, bz0, bz1 = c['caixa']
        if c.get('alt'):
            d.rectangle([px(bx0, bz1), px(bx1, bz0)], outline=c['cor'], width=4)
            lx, ly = px(*c['rot_pos']); d.text((lx, ly), c['rotulo'], fill=c['cor_txt'], font=f14, anchor='mm', stroke_width=3, stroke_fill=(255, 255, 255)); continue
        d.rectangle([px(bx0, bz1), px(bx1, bz0)], fill=c['cor'], outline=(0, 0, 0), width=2)
        fx, fz = c['frente']; nx, nz = c['normal']; L = 9
        tx, tz = -nz, nx; w2 = c.get('w', 10) / 2; fu = 3.8   # planta da loja: 10 m x 3,8 m atrás da fachada
        q = [px(fx - tx * w2, fz - tz * w2), px(fx + tx * w2, fz + tz * w2), px(fx + tx * w2 - nx * fu, fz + tz * w2 - nz * fu), px(fx - tx * w2 - nx * fu, fz - tz * w2 - nz * fu)]
        d.polygon(q, outline=(255, 255, 255), width=2)
        cal = [px(fx - tx * w2, fz - tz * w2), px(fx + tx * w2, fz + tz * w2), px(fx + tx * w2 + nx * 3, fz + tz * w2 + nz * 3), px(fx - tx * w2 + nx * 3, fz - tz * w2 + nz * 3)]
        d.polygon(cal, outline=(255, 140, 0), width=2)
        p0 = px(fx, fz); p1 = px(fx + nx * L, fz + nz * L)
        d.line([p0, p1], fill=(220, 30, 30), width=4)
        ang = math.atan2(p1[1] - p0[1], p1[0] - p0[0])
        for s in (2.6, -2.6): d.line([p1, (p1[0] - 14 * math.cos(ang + s / 4 * math.pi / 2), p1[1] - 14 * math.sin(ang + s / 4 * math.pi / 2))], fill=(220, 30, 30), width=4)
        # largura de 10 m da loja na frente
        tx, tz = -nz, nx; w = c.get('w', 10) / 2
        d.line([px(fx - tx * w, fz - tz * w), px(fx + tx * w, fz + tz * w)], fill=(255, 210, 0), width=5)
        lx, ly = px(*c['rot_pos']); d.text((lx, ly), c['rotulo'], fill=c['cor_txt'], font=f20, anchor='mm', stroke_width=3, stroke_fill=(255, 255, 255))
    # escala, norte, título
    d.rectangle([0, 0, W, 38], fill=(255, 255, 255)); d.text((10, 9), titulo, fill=(0, 0, 0), font=f18)
    e0 = 20; ey = H + 55; m20 = 20 * ppm
    for i in range(5):
        d.rectangle([e0 + i * m20 / 2, ey - 8, e0 + (i + 1) * m20 / 2, ey], fill=(0, 0, 0) if i % 2 == 0 else (255, 255, 255), outline=(0, 0, 0))
    d.text((e0, ey - 26), '0', fill=(0, 0, 0), font=f14); d.text((e0 + 2.5 * m20, ey - 26), '50 m', fill=(0, 0, 0), font=f14, anchor='ma')
    d.text((W - 60, ey - 24), 'N ↑ (+z)', fill=(0, 0, 0), font=f14)
    d.text((e0 + 2.5 * m20 + 70, ey - 24), 'x %.0f..%.0f   z %.0f..%.0f   (1 px = %.2f m)' % (reg + (1 / ppm,)), fill=(40, 40, 40), font=f14)
    d.text((10, ey + 8), 'cinza = prédio/casa (rótulo = nome no Unity) · escuro = asfalto · claro = calçada · seta vermelha = frente da loja → rua', fill=(40, 40, 40), font=f14)
    d.text((10, ey + 26), 'amarelo = 10 m de fachada da loja · branco = loja 10 × 3,8 m por dentro · laranja = 3 m de calçada (paraciclo/expositor) · contorno = alternativa', fill=(40, 40, 40), font=f14)
    img.save(saida); return saida
if __name__ == '__main__':
    import sys
    desenhar((-100, 95, -20, 80), os.path.join(P, '_rasc_vila.png'), 'rascunho Vila', ppm=6, rotulos=True)
    desenhar((-185, 165, 240, 445), os.path.join(P, '_rasc_ln.png'), 'rascunho Laje Nova', ppm=4, rotulos=True)
    desenhar((203, 539, 208, 534), os.path.join(P, '_rasc_centro.png'), 'rascunho Centro', ppm=4, rotulos=True)

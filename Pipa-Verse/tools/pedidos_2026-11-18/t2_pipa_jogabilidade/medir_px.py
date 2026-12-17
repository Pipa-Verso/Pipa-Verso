# 18/11/2026 (T2): mede no PRINT do jogo a largura real (px) e o contraste das linhas nos pontos que o t2p_linha.cs gravou (10/30/60 m).
# Uso: python medir_px.py medidas/NOME   (lê NOME.png e NOME.json)
import sys, json, cv2, numpy as np
base = sys.argv[1]
img = cv2.imread(base + '.png').astype(np.float32)
pts = json.load(open(base + '.json', encoding='utf-8'))
def amostra(x, y):
    h, w = img.shape[:2]
    if x < 0 or y < 0 or x >= w - 1 or y >= h - 1: return None
    x0, y0 = int(x), int(y); fx, fy = x - x0, y - y0
    a = img[y0, x0] * (1 - fx) + img[y0, x0 + 1] * fx
    b = img[y0 + 1, x0] * (1 - fx) + img[y0 + 1, x0 + 1] * fx
    return a * (1 - fy) + b * fy
res = {}
for p in pts:
    nx, ny = -p['dy'], p['dx']
    perfis = []
    for k in (-1.0, 0.0, 1.0):   # três cortes ao longo da linha (1 px antes/depois)
        cx, cy = p['x'] + p['dx'] * k, p['y'] + p['dy'] * k
        offs = np.arange(-8, 8.01, 0.25)
        s = [amostra(cx + nx * o, cy + ny * o) for o in offs]
        if any(v is None for v in s): continue
        s = np.array(s)
        fundo = np.median(np.concatenate([s[offs <= -5], s[offs >= 5]]), axis=0)
        d = np.abs(s - fundo).max(axis=1)
        perfis.append((offs, d))
    if not perfis: continue
    melhor = max(perfis, key=lambda t: t[1][np.abs(t[0]) <= 2.5].max())
    offs, d = melhor
    centro = np.abs(offs) <= 2.5
    pico = d[centro].max()
    if pico < 6: largura = 0.0   # invisível no print
    else:
        # largura = pixels com mais da metade do contraste do pico (FWHM), contados na região central
        largura = (d[centro] >= pico * 0.5).sum() * 0.25
    chave = ('JOGADOR' if p['jogador'] else 'criança') + f" {int(p['z'])} m"
    res.setdefault(chave, []).append((largura, pico, p['px_teorico']))
for k in sorted(res):
    v = np.array(res[k])
    print(f"{k:14s} n={len(v):3d}  largura real (FWHM) mediana {np.median(v[:,0]):.2f} px (máx {v[:,0].max():.2f})  contraste mediano {np.median(v[:,1]):.0f}/255  teórica {np.median(v[:,2]):.2f} px")

# T5 CORRETOR — mesma medida do ANTES (vídeo do Eduardo) aplicada à gravação DEPOIS (gdigrab 30 qps da janela do Unity).
# Uso: python -I gravacao_cq.py <pasta_quadros_png> <x0,y0,x1,y1 da prévia> <xTrilho0,xTrilho1> <y das 4 linhas separados por vírgula>
# Por quadro: X da bolinha de cada linha, topo do boneco, nº de pixels do boneco, diferença média da cabeça para o quadro anterior.
import sys, glob, numpy as np
from PIL import Image
sys.stdout.reconfigure(encoding="utf-8")
pasta = sys.argv[1]; x0, y0, x1, y1 = map(int, sys.argv[2].split(',')); t0, t1 = map(int, sys.argv[3].split(',')); rows = list(map(int, sys.argv[4].split(',')))
fs = sorted(glob.glob(pasta + '/*.png'))
prev = None; R = []
for k, f in enumerate(fs):
    im = np.asarray(Image.open(f).convert('RGB')).astype(int)
    hs = []
    for y in rows:
        b = im[y-3:y+4, t0:t1]; sat = (b.max(2) - b.min(2)).min(0)
        idx = np.where(sat < 20)[0]; best = (0, 0); s = None; p = None
        for i in list(idx) + [10**6]:
            if s is None: s = p = i; continue
            if i == p + 1: p = i; continue
            if p - s > best[1] - best[0]: best = (s, p)
            s = p = i
        hs.append(t0 + (best[0] + best[1]) / 2 if best[1] - best[0] >= 4 else -1)
    av = im[y0:y1, x0:x1]; m = np.abs(av - av[10, 10]).sum(2) > 60
    ys, xs = np.nonzero(m); top = ys.min() + y0 if len(ys) else -1
    cab = im[top:top + (y1 - y0)//4, x0:x1].mean(2) if top > 0 else None
    d = float(np.abs(cab - prev).mean()) if prev is not None and cab is not None and cab.shape == prev.shape else 0.0
    prev = cab; R.append((k, hs, top, len(xs), d))
n = len(R)
mov = [k > 0 and any(abs(R[k][1][j] - R[k-1][1][j]) > 0.6 for j in range(len(rows))) for k in range(n)]
drag = [any(mov[max(0, k-3):k+4]) for k in range(n)]
with open(pasta + '/../medidas_gravacao_depois.csv', 'w', encoding='utf-8') as o:
    for (k, hs, top, pix, d), dr in zip(R, drag): o.write(f"{k};{k/30:.3f};{';'.join(f'{h:.1f}' for h in hs)};{top};{pix};{d:.2f};{int(dr)}\n")
def est(sel):
    if not sel: return "—"
    tops = [R[k][2] for k in sel]; pix = [R[k][3] for k in sel]; ds = [R[k][4] for k in sel]
    alt = max(tops) - min(tops); h = R[sel[0]][2]
    return f"quadros={len(sel)} topo {min(tops)}..{max(tops)} px (variação {alt}) pixels {min(pix)}..{max(pix)} saltos(dif>8)={sum(x > 8 for x in ds)} difMáx={max(ds):.2f}"
ar = [k for k in range(1, n) if drag[k]]; pa = [k for k in range(1, n) if not drag[k]]
rev = 0
for j in range(len(rows)):
    for k in range(2, n):
        a = R[k][1][j] - R[k-1][1][j]; b = R[k-1][1][j] - R[k-2][1][j]
        if abs(a) > 1.5 and abs(b) > 1.5 and a * b < 0: rev += 1
tv = [R[k][2] for k in ar]; tr = sum(1 for i in range(1, len(tv) - 1) if (tv[i] - tv[i-1]) * (tv[i+1] - tv[i]) < 0 and abs(tv[i] - tv[i-1]) > 2)
print("ARRASTANDO:", est(ar)); print("PARADO    :", est(pa)); print(f"vaivéns da bolinha={rev} | vaivéns do topo do boneco (>2 px) arrastando={tr}")

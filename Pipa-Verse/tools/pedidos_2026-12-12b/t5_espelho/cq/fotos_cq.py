# T5 CORRETOR — mesma medida do vídeo do Eduardo, nas fotos da tela tiradas a cada 3 quadros durante o arraste pelo mouse.
import sys; sys.stdout.reconfigure(encoding="utf-8")
# Uso: python -I fotos_cq.py <pasta_saida> <tag> <traço>   → topo do boneco, nº de pixels do boneco e diferença da cabeça por foto,
# e uma montagem com zoom na cabeça + controle.
import sys, glob, os, numpy as np
from PIL import Image
pasta, tag, tr = sys.argv[1:4]
fs = sorted(glob.glob(os.path.join(pasta, f"{tag}_{tr}_*.png")))
if not fs: print('sem fotos'); sys.exit()
im0 = Image.open(fs[0]); W, H = im0.size
# a prévia ocupa a metade esquerda (mesmo layout do vídeo): região do boneco = 3%..47% da largura
x0, x1, y0, y1 = int(W*0.11), int(W*0.48), int(H*0.095), int(H*0.93)
prev = None; linhas = []; tops = []
for f in fs:
    a = np.asarray(Image.open(f).convert('RGB')).astype(int)[y0:y1, x0:x1]
    m = np.abs(a - a[20, 20]).sum(2) > 60
    ys, xs = np.nonzero(m)
    top = ys.min() + y0 if len(ys) else -1
    cab = a[int((top - y0) - 5): int((top - y0) + H*0.2), :].mean(2) if top > 0 else None
    d = float(np.abs(cab - prev).mean()) if prev is not None and cab is not None and cab.shape == prev.shape else 0.0
    prev = cab; tops.append(top)
    linhas.append(f"{os.path.basename(f)};topo={top};pix={len(xs)};difCabeca={d:.2f}")
print("\n".join(linhas))
t = np.array(tops); dd = np.abs(np.diff(t))
print(f"RESUMO {tr}: fotos={len(fs)} topo {t.min()}..{t.max()} px (tela {W}x{H}); maior salto entre fotos {dd.max() if len(dd) else 0} px; vaivéns do topo {int(sum(1 for i in range(1,len(t)-1) if (t[i]-t[i-1])*(t[i+1]-t[i])<0 and abs(t[i]-t[i-1])>2))}")
# montagem: 10 fotos do arraste igualmente espaçadas
sel = [f for f in fs if '_arraste' in f]; sel = [sel[int(i*(len(sel)-1)/9)] for i in range(10)] if len(sel) >= 10 else sel
tw = 300; M = Image.new('RGB', (tw*len(sel), 560), 'white')
for i, f in enumerate(sel):
    im = Image.open(f)
    M.paste(im.crop((int(W*0.20), int(H*0.40), int(W*0.39), int(H*0.75))).resize((tw, 300)), (i*tw, 0))
    M.paste(im.crop((x0, y0, x1, y1)).resize((tw, 260)), (i*tw, 300))
M.save(os.path.join(pasta, f"montagem_{tag}_{tr}.jpg"), quality=90)

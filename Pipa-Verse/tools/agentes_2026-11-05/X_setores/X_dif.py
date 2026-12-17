# agente X 05/11/2026: diferença por pixel entre a foto COM setores e SEM setores da mesma vista (mesmo quadro de câmera).
# Uso: python X_dif.py <pasta> <prefixo>. Grava <prefixo><vista>_dif.png (diferença ×4) e imprime % de pixels com diferença > 12/255.
import sys, glob, os
import numpy as np
from PIL import Image
pasta, pre = sys.argv[1], sys.argv[2]
for a in sorted(glob.glob(os.path.join(pasta, pre + "*_setores.png"))):
    if a.endswith("_sem_setores.png"): continue
    b = a[:-len("_setores.png")] + "_sem_setores.png"
    if not os.path.exists(b): continue
    x = np.asarray(Image.open(a).convert("RGB")).astype(np.int16); y = np.asarray(Image.open(b).convert("RGB")).astype(np.int16)
    if x.shape != y.shape: print(os.path.basename(a), "tamanhos diferentes"); continue
    d = np.abs(x - y).sum(axis=2)
    # ignora a faixa de baixo/HUD? não: mede tudo
    muito = (d > 36).mean() * 100; media = d.mean() / 3
    Image.fromarray(np.clip(d * 4 / 3, 0, 255).astype(np.uint8)).save(a[:-len("_setores.png")] + "_dif.png")
    print(f"{os.path.basename(a)[len(pre):-len('_setores.png')]}: média {media:.2f}/255, {muito:.2f}% dos pixels com > 12/255")

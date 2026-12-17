# 30/10/2026 — texturas das roupas do Digo: o fundo fora das ilhas de UV é preto e a margem do assado é 8 px; nas
# emendas o preto vazava (pontinhos escuros). Estende a cor das ilhas por 32 px sobre o fundo (cópia antes em _antes).
import numpy as np, shutil, os, sys
from PIL import Image
D = r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/"
# 30/10: o mesmo no MetallicSmoothness (fundo = liso total: brilho pontual nas emendas) e no Normal.
def estender(arq, fundo, modo):
    if not os.path.exists(arq.replace('.png', '_antes.png')): shutil.copy(arq, arq.replace('.png', '_antes.png'))
    a = np.array(Image.open(arq.replace('.png', '_antes.png')).convert(modo)).astype(np.float32)
    m = ~fundo; cor = a * m[..., None]; peso = m.astype(np.float32)
    for _ in range(32):
        s = np.zeros_like(cor); w = np.zeros_like(peso)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            s += np.roll(cor, (dy, dx), (0, 1)); w += np.roll(peso, (dy, dx), (0, 1))
        novo = (~m) & (w > 0)
        cor[novo] = s[novo] / w[novo][:, None]; peso[novo] = 1; m = m | novo
    Image.fromarray(np.clip(cor, 0, 255).astype(np.uint8), modo).save(arq)
    return int(fundo.sum() - (~m).sum())


for peca in sys.argv[1:] or ['Camiseta_Digo', 'Bermuda_Digo', 'Meia_Digo', 'Tenis_Digo']:
    alb = D + peca + '_AlbedoTransparency.png'
    if not os.path.exists(alb.replace('.png', '_antes.png')): shutil.copy(alb, alb.replace('.png', '_antes.png'))
    fundo = np.array(Image.open(alb.replace('.png', '_antes.png')).convert('RGB')).max(2) < 3
    for suf, modo in (('_AlbedoTransparency', 'RGB'), ('_MetallicSmoothness', 'RGBA'), ('_Normal', 'RGB')):
        print(peca + suf, 'preenchido', estender(D + peca + suf + '.png', fundo, modo), 'px')

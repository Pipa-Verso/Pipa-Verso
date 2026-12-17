"""Hero do site (Digo empinando a pipa da logo): troca a logo antiga do Digo.gif pela logo nova
(PIPA_VERSO_Logo_Pipa_Em_Primeiro_Plano.gif), quadro a quadro, maior, mantendo a linha até o punho."""
from PIL import Image, ImageSequence
import numpy as np, sys
R = 'D:/Pipa Verse/Pipa-Verse/'
dg = [f.convert('RGBA') for f in ImageSequence.Iterator(Image.open(R + 'Digo.gif'))]
lg = [f.convert('RGBA') for f in ImageSequence.Iterator(Image.open(R + 'PIPA_VERSO_Logo_Pipa_Em_Primeiro_Plano.gif'))]
BB = (24, 6, 674, 523)                     # caixa de todos os quadros da logo nova
LARG = int(sys.argv[1]) if len(sys.argv) > 1 else 870
DIR, TOPO = 1388, 8                         # canto direito / topo da logo no quadro de 1396x1856
CORTE = 700                                 # acima disso no Digo.gif só há logo e linha
saida = []
PUNHO = (730.5, 758.0)          # onde a linha entra no punho do Digo (igual em todos os quadros)
def linha_corda(img, p0, p1, cor, larg=4.2):
    """corda reta de p0 a p1 desenhada POR CIMA (antisserrilhada, centro claro e bordas mais escuras)"""
    a = img
    x0, y0 = p0; x1, y1 = p1
    xa, xb = int(min(x0, x1)) - 6, int(max(x0, x1)) + 7; ya, yb = int(min(y0, y1)) - 6, int(max(y0, y1)) + 7
    yy, xx = np.mgrid[ya:yb, xa:xb].astype(float)
    dx, dy = x1 - x0, y1 - y0; L2 = dx * dx + dy * dy
    t = np.clip(((xx - x0) * dx + (yy - y0) * dy) / L2, 0, 1)
    d = np.hypot(xx - (x0 + t * dx), yy - (y0 + t * dy))
    al = np.clip(larg / 2 + 0.5 - d, 0, 1)
    tom = 1 - 0.28 * np.clip(d / (larg / 2), 0, 1) ** 2
    reg = a[ya:yb, xa:xb].astype(float)
    c = np.stack([cor[0] * tom, cor[1] * tom, cor[2] * tom], -1)
    reg[..., :3] = reg[..., :3] * (1 - al[..., None]) + c * al[..., None]
    reg[..., 3] = np.maximum(reg[..., 3], al * 255)
    a[ya:yb, xa:xb] = reg.astype(np.uint8)
for i, f in enumerate(dg):
    a = np.asarray(f).copy()
    # cor da corda original (média dos pixels da linha entre a logo antiga e o punho)
    cs = [a[y, x, :3] for y in range(640, 750) for x in range(720, 760) if a[y, x, 3] > 200]
    cor = np.median(np.array(cs), axis=0) if cs else np.array([235, 235, 235])
    a[:CORTE] = 0
    for y in range(CORTE, int(PUNHO[1])):           # tira o resto da linha antiga até o punho
        xs = np.where(a[y, 700:800, 3] > 0)[0]
        if 0 < len(xs) <= 12: a[y, 700:800] = 0
    base = Image.fromarray(a, 'RGBA')
    l = lg[i % len(lg)].crop(BB)
    la = np.asarray(l).astype(int)
    verde = (la[..., 1] > 150) & (la[..., 0] < 120) & (la[..., 2] < 120) & (la[..., 3] > 0)
    verde[300:] = False
    ys, xs = np.where(verde); k = ys.argmax()
    esc = LARG / l.width
    alt = round(LARG * l.height / l.width)
    l = l.resize((LARG, alt), Image.LANCZOS)
    base.alpha_composite(l, (DIR - LARG, TOPO))
    ponta = ((DIR - LARG) + (xs[k] + 1.5) * esc, TOPO + (ys[k] + 5) * esc)   # bico de baixo da pipa (onde amarra a linha)
    arr = np.asarray(base).copy(); linha_corda(arr, PUNHO, ponta, cor)
    saida.append(Image.fromarray(arr, 'RGBA'))
    if i == 0: print('cor da corda', cor, 'ponta da pipa', ponta)
# a linha precisa encostar na logo: medir no quadro 0 o fundo da logo na coluna da linha
peq = [s.resize((903, 1200), Image.LANCZOS) for s in saida]
peq[0].save(R + 'tools/logo_2026-12-07/v3/digo-pipa-logo.webp', save_all=True, append_images=peq[1:], duration=50, loop=0, quality=70, method=6, alpha_quality=80)
peq[0].save(R + 'tools/logo_2026-12-07/v3/digo-pipa-logo.png', optimize=True)
saida[0].save(R + 'tools/logo_2026-12-07/v3/hero_quadro0_grande.png')
print('ok')

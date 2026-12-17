"""Digo empinando a pipa da logo (07/12/2026, pedido do Eduardo).

Tira a pipa e a rabiola da imagem Digo.png (fica só o Digo, o carretel e a linha até a mão) e liga a linha da mão
na pipa da logo animada (PIPA_VERSO_Logo_Animada (1).gif), quadro a quadro: a pipa da logo balança, então a ponta
da linha segue o centro da pipa (onde a linha prende na frente da pipa) em cada quadro.
Saídas: GIF animado (pedido) e WebP animado (mesma animação com transparência suave, para o site).
Uso: python montar.py [escala_logo] [kx] [ky]   (kx, ky = onde fica o centro da pipa na tela, em px)
"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DIGO = os.path.join(RAIZ, "Digo_antes_2026-12-07.png")   # original intacta; o resultado vai para Digo.png/Digo.gif
LOGO = os.path.join(RAIZ, "PIPA_VERSO_Logo_Animada (1).gif")
SAIDA = os.path.join(RAIZ, "design", "logo_digo")
MAO = (731.0, 301.0)            # onde a linha sai do punho do Digo (px em Digo.png)
COR_LINHA = (238, 238, 242, 255)
LARG_LINHA = 3.2                # px
SS = 4                          # superamostragem da linha


def digo_sem_pipa():
    d = np.array(Image.open(DIGO).convert("RGBA"))
    h, w = d.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    # acima do punho e à direita da cabeça só tem a linha e a pipa; à direita de x=950 só a rabiola
    apagar = ((xx > 600) & (yy < MAO[1] - 1)) | (xx > 950)
    d[apagar] = 0
    return Image.fromarray(d)


def centro_pipa(q):
    """Centro da pipa da logo (cruzamento das varetas) = meio entre o centro do vermelho (alto-esq) e do verde (baixo-dir)."""
    a = np.array(q).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    zona = (yy < 240) & (xx > 120) & (xx < 360) & (al > 200)
    verm = zona & (r > 190) & (g < 90) & (b < 90)
    verde = zona & (g > 150) & (r < 120) & (b < 110)
    cv = (xx[verm].mean(), yy[verm].mean())
    cg = (xx[verde].mean(), yy[verde].mean())
    return ((cv[0] + cg[0]) / 2, (cv[1] + cg[1]) / 2)


def mascara_pipa(q, c):
    """Losango da pipa (com o contorno) no quadro da logo: só ali a linha fica por cima; nas letras ela passa por trás."""
    a = np.array(q).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    zona = (yy < 260) & (xx > 100) & (xx < 380) & (al > 200)
    cor = zona & (((r > 190) & (g < 90) & (b < 90)) | ((g > 150) & (r < 120) & (b < 110)) | ((b > 170) & (r < 90)) | ((r > 220) & (g > 180) & (b < 80) & (yy < c[1])))
    meia = max(abs(xx[cor] - c[0]).max(), abs(yy[cor] - c[1]).max()) + 16
    m = (abs(xx - c[0]) + abs(yy - c[1])) <= meia
    return Image.fromarray((m * 255).astype(np.uint8), "L")


def linha(tela, p0, p1, barriga=10):
    W, H = tela.size
    cam = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    dr = ImageDraw.Draw(cam)
    # leve barriga da linha (catenária aproximada por uma parábola) com 24 pontos
    pts = []
    for k in range(25):
        t = k / 24
        x = p0[0] + (p1[0] - p0[0]) * t
        y = p0[1] + (p1[1] - p0[1]) * t + barriga * 4 * t * (1 - t)
        pts.append((x * SS, y * SS))
    dr.line(pts, fill=(60, 60, 80, 110), width=int((LARG_LINHA + 1.6) * SS), joint="curve")   # contorno suave
    dr.line(pts, fill=COR_LINHA, width=int(LARG_LINHA * SS), joint="curve")
    tela.alpha_composite(cam.resize((W, H), Image.LANCZOS))


def silhueta(q):
    """Silhueta cheia da logo: fecha os vãos entre as letras (embaixo da rabiola) e preenche os buracos."""
    from scipy import ndimage
    m = np.array(q)[..., 3] > 100
    m = ndimage.binary_closing(m, structure=np.ones((3, 3)), iterations=18, border_value=0)
    m = ndimage.binary_fill_holes(m)
    return Image.fromarray((m * 255).astype(np.uint8), "L")


def borda_baixo(q, x):
    """Primeiro ponto transparente abaixo da logo na coluna x (borda de baixo do VERSO)."""
    al = np.array(q)[..., 3]
    ys = np.where(al[:, int(x)] > 128)[0]
    return float(ys.max())


def main():
    # 07/12 (Eduardo): a linha NÃO passa por cima das letras; ela sai de baixo do VERSO e vai até a mão.
    # A linha vai reta da mão até o meio da pipa, por TRÁS da logo inteira: só aparece entre a mão e a borda de baixo do VERSO.
    esc = float(sys.argv[1]) if len(sys.argv) > 1 else 1.15
    xv = float(sys.argv[2]) if len(sys.argv) > 2 else 175     # coluna da logo onde a linha sai (embaixo do V)
    vao = float(sys.argv[3]) if len(sys.argv) > 3 else 150    # px de linha visível entre a mão e a logo
    so = sys.argv[4] if len(sys.argv) > 4 else ""
    digo = digo_sem_pipa()
    g = Image.open(LOGO)
    q0 = g.convert("RGBA"); c0 = centro_pipa(q0)
    e0 = (xv, borda_baixo(q0, xv))
    d = np.array([c0[0] - e0[0], c0[1] - e0[1]]); d = d / np.linalg.norm(d)
    ec = np.array(MAO) + d * vao                               # onde a linha entra embaixo da logo (tela, sem topo)
    ox, oy = ec[0] - e0[0] * esc, ec[1] - e0[1] * esc
    lw, lh = int(q0.width * esc), int(q0.height * esc)
    topo = max(0, int(-oy) + 10)
    W = int(max(digo.width, ox + lw) + 10); H = digo.height + topo
    quadros, dur = [], []
    for i in range(g.n_frames):
        g.seek(i)
        q = g.convert("RGBA")
        c = centro_pipa(q)
        tela = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        # a linha fica escondida atrás de TODA a silhueta da logo (inclusive os vãos entre as letras)
        cam = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        linha(cam, (MAO[0], MAO[1] + topo), (ox + c[0] * esc, oy + topo + c[1] * esc), barriga=0)
        sil = silhueta(q).resize((lw, lh), Image.LANCZOS)
        tapa = Image.new("L", (W, H), 0); tapa.paste(sil, (int(round(ox)), int(round(oy)) + topo))
        ca = np.array(cam); ca[..., 3] = (ca[..., 3].astype(int) * (255 - np.array(tapa).astype(int)) // 255).astype(np.uint8)
        tela.alpha_composite(Image.fromarray(ca))
        tela.alpha_composite(q.resize((lw, lh), Image.LANCZOS), (int(round(ox)), int(round(oy)) + topo))
        tela.alpha_composite(digo, (0, topo))
        quadros.append(tela); dur.append(g.info.get("duration", 50))
        if so == "previa": break
    os.makedirs(SAIDA, exist_ok=True)
    if so == "previa":
        fundo = Image.new("RGBA", quadros[0].size, (40, 40, 70, 255)); fundo.alpha_composite(quadros[0])
        fundo.save(os.path.join(SAIDA, "previa.png")); print("previa", quadros[0].size); return
    quadros[0].save(os.path.join(SAIDA, "digo_pipa_logo.webp"), save_all=True, append_images=quadros[1:], duration=dur, loop=0, quality=88, method=6)
    # GIF: transparência de 1 bit; a borda fica em cima de fundo escuro do site (#1a0f3a) para não dar halo branco
    gq = []
    for t in quadros:
        a = np.array(t)
        fundo = Image.new("RGBA", t.size, (26, 15, 58, 255)); fundo.alpha_composite(t)
        f = np.array(fundo); f[..., 3] = np.where(a[..., 3] > 96, 255, 0)
        im = Image.fromarray(f).convert("RGB").quantize(colors=255, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
        pal = im.getpalette()[:765] + [0, 0, 0]
        idx = np.array(im); idx[f[..., 3] == 0] = 255
        o = Image.fromarray(idx.astype(np.uint8), "P"); o.putpalette(pal); gq.append(o)
    gq[0].save(os.path.join(SAIDA, "digo_pipa_logo.gif"), save_all=True, append_images=gq[1:], duration=dur, loop=0, transparency=255, disposal=2, optimize=False)
    print("ok", W, H, len(quadros), "quadros")


if __name__ == "__main__":
    main()

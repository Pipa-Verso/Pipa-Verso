# 29/10/2026 — logo Reelo Wear em uma cor (para bordado/estampa nas roupas no lugar de marcas famosas), a partir do letreiro
# aprovado da fachada (tools/fachadas/placa_reelo_wear.py): coroa de 3 pontas, "REELO" LilitaOne, "WEAR" PermanentMarker
# com sublinhado. versao: 'coroa' (troca símbolos: swoosh, jacaré, puma, jumpman), 'empilhado' (coroa + REELO + WEAR),
# 'linha' (coroa + REELO WEAR numa linha, troca letreiros).
from PIL import Image, ImageDraw, ImageFont
import os
F = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'fachadas', 'fontes')
COROA = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]


def _coroa(d, cx, base, larg, cor):
    s = larg / 0.84
    d.polygon([(cx + x * s, base - z * s) for x, z in COROA], fill=cor)


def logo(cor, versao='empilhado', alt=1024, saida=None):
    cor = tuple(cor) + ((255,) if len(cor) == 3 else ())
    if versao == 'coroa':
        im = Image.new('RGBA', (alt, int(alt * 0.6)), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        _coroa(d, alt / 2, alt * 0.56, alt * 0.94, cor)
    elif versao == 'linha':
        h = alt; im = Image.new('RGBA', (int(h * 7.5), h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        _coroa(d, h * 0.55, h * 0.78, h * 1.0, cor)
        f1 = ImageFont.truetype(os.path.join(F, 'LilitaOne-Regular.ttf'), int(h * 0.80))
        f2 = ImageFont.truetype(os.path.join(F, 'PermanentMarker-Regular.ttf'), int(h * 0.70))
        x = h * 1.15; d.text((x, h * 0.46), 'REELO', font=f1, fill=cor, anchor='lm')
        x += d.textlength('REELO', font=f1) + h * 0.18; d.text((x, h * 0.50), 'WEAR', font=f2, fill=cor, anchor='lm')
        im = im.crop(im.getbbox())
    else:
        W = alt; im = Image.new('RGBA', (W, int(W * 1.05)), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        _coroa(d, W / 2, W * 0.27, W * 0.36, cor)
        f1 = ImageFont.truetype(os.path.join(F, 'LilitaOne-Regular.ttf'), int(W * 0.30))
        f2 = ImageFont.truetype(os.path.join(F, 'PermanentMarker-Regular.ttf'), int(W * 0.25))
        d.text((W / 2, W * 0.45), 'REELO', font=f1, fill=cor, anchor='mm')
        d.text((W / 2, W * 0.74), 'WEAR', font=f2, fill=cor, anchor='mm')
        d.line([(W * 0.22, W * 0.90), (W * 0.5, W * 0.88), (W * 0.80, W * 0.91)], fill=cor, width=int(W * 0.03))
        im = im.crop(im.getbbox())
    if saida: im.save(saida)
    return im


if __name__ == '__main__':
    import sys
    d = sys.argv[1]
    for v in ('coroa', 'empilhado', 'linha'):
        logo((20, 20, 20), v, 512, os.path.join(d, f'reelo_{v}.png'))

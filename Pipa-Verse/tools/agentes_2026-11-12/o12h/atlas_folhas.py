# o12h 13/11: monta o atlas de "tufos de folhas" de cada planta a partir dos recortes renderizados do LOD0 (lowpoly_tex/brutos).
# Escolhe os 3 recortes laterais e o de cima com mais folha, recorta em forma de tufo (borda irregular, sem quadrado), corta o alfa
# (recorte duro, como o material cutout do Unity) e espalha a cor das folhas no fundo transparente (sem halo no mipmap).
# Saída: lowpoly_tex/<planta>_folhas.png (1024x1024, 2x2: lateral 1, lateral 2, lateral 3, de cima).
import glob, os, random
import numpy as np
from PIL import Image, ImageFilter

BASE = os.path.dirname(os.path.abspath(__file__))
BR = os.path.join(BASE, 'lowpoly_tex', 'brutos')
OUT = os.path.join(BASE, 'lowpoly_tex')
PL = ['Arbusto_A', 'Arbusto_B', 'Vinca_vermelha', 'Vinca_rosa', 'Vinca_branca']
S = 512


def mascara(seed):
    rnd = random.Random(seed)
    y, x = np.mgrid[0:S, 0:S]
    cx = cy = (S - 1) / 2
    ang = np.arctan2(y - cy, x - cx)
    r = np.hypot(x - cx, y - cy) / (S / 2)
    # raio irregular (tufo): soma de senos com fases aleatórias
    rr = 0.86 + sum(0.05 * np.sin(k * ang + rnd.uniform(0, 6.28)) for k in (3, 5, 7, 11))
    return np.clip((rr - r) / 0.12, 0, 1)


def cobertura(a):
    return float((a > 127).mean())


for p in PL:
    fs = sorted(glob.glob(os.path.join(BR, p + '_*.png')))
    lat = [f for f in fs if os.path.basename(f)[len(p) + 1] == 'l']
    top = [f for f in fs if os.path.basename(f)[len(p) + 1] == 't']
    def sc(f):
        im = np.array(Image.open(f).convert('RGBA')).astype(np.int32); a = im[..., 3] * mascara(1)
        r, g, b = im[..., 0], im[..., 1], im[..., 2]
        flor = ((r > g + 25) | ((r > 190) & (g > 190) & (b > 190))) & (a > 127)   # vincas: tufo com mais flor
        return cobertura(a) + (2.0 * float(flor.mean()) if p.startswith('Vinca') else 0.0)
    lat = sorted(lat, key=sc, reverse=True)[:3]
    top = sorted(top, key=sc, reverse=True)[:1]
    esc = lat + top
    atlas = np.zeros((S * 2, S * 2, 4), np.uint8)
    for i, f in enumerate(esc):
        im = np.array(Image.open(f).convert('RGBA').resize((S, S), Image.LANCZOS)).astype(np.float32)
        a = im[..., 3] * mascara(i + 7)
        a = np.where(a > 110, 255, 0).astype(np.uint8)
        rgb = im[..., :3]
        # espalha a cor das folhas para o fundo (blur repetido só onde não há folha)
        # só a cor das FOLHAS (verde) vaza para o fundo: flor e galho no fundo viram mancha marrom de longe (mipmap)
        folha = (a > 0) & (rgb[..., 1] > rgb[..., 0] + 10)
        cor = rgb.copy(); peso = folha.astype(np.float32)
        for _ in range(6):
            c = Image.fromarray(np.clip(cor * peso[..., None], 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))
            w = Image.fromarray((peso * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6))
            cn = np.array(c).astype(np.float32); wn = np.array(w).astype(np.float32) / 255
            fill = cn / np.maximum(wn[..., None], 1e-3)
            cor = np.where(peso[..., None] > 0, cor, fill); peso = np.maximum(peso, (wn > 0.02).astype(np.float32))
        cor = np.where((a > 0)[..., None], rgb, cor)   # pixel visível fica com a cor original
        tile = np.dstack([np.clip(cor, 0, 255), a]).astype(np.uint8)
        y0, x0 = (i // 2) * S, (i % 2) * S
        atlas[y0:y0 + S, x0:x0 + S] = tile
    Image.fromarray(atlas, 'RGBA').save(os.path.join(OUT, p + '_folhas.png'))
    print(p, [os.path.basename(f) for f in esc], 'cobertura', [round(sc(f), 2) for f in esc])

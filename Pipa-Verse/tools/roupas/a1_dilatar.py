# 30/10/2026 — preenche a "calha" (fundo preto não assado) das texturas com a cor do texel assado mais perto: depois da
# redução de triângulos (preparar.reduzir) alguns UVs caem na calha e apareciam pontinhos/triângulos pretos na peça.
import sys, os, glob, shutil, numpy as np
from PIL import Image
from scipy import ndimage
TEX = r"D:/Pipa Verse/Pipa-Verse/Roupas/tex/"
BK = TEX + "_antes_dilatar_2026-10-30/"; os.makedirs(BK, exist_ok=True)
for alb in sorted(glob.glob(TEX + "A1_*_AlbedoTransparency.png") + glob.glob(TEX + "A6_*_AlbedoTransparency.png") + glob.glob(TEX + "A11_*_AlbedoTransparency.png")):
    base = alb[:-len("AlbedoTransparency.png")]
    a = np.asarray(Image.open(alb).convert('RGB'))
    vazio = (a.max(axis=2) == 0)
    if not vazio.any(): continue
    _, (iy, ix) = ndimage.distance_transform_edt(vazio, return_indices=True)
    for suf in ("AlbedoTransparency", "Normal", "MetallicSmoothness", "RGBAMask"):
        f = base + suf + ".png"
        if not os.path.exists(f): continue
        if not os.path.exists(BK + os.path.basename(f)): shutil.copy2(f, BK)
        im = Image.open(f); modo = im.mode; x = np.asarray(im).copy()
        x[vazio] = x[iy[vazio], ix[vazio]]
        Image.fromarray(x, modo).save(f)
    print(os.path.basename(base), 'texels vazios preenchidos', int(vazio.sum()))

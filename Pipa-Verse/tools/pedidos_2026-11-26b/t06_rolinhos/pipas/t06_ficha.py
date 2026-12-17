# Ficha 3x3 por modelo (para conferir de olho as 45 pipas): geral de frente, geral de lado, cada mão de frente/de cima,
# os dedos de cada mão (1º ângulo que a pipa não tapa) e os cotovelos. As 26 fotos de cada modelo ficam na pasta também.
import bpy, os, glob
import numpy as np
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26b\t06_rolinhos\pipas\fotos"
def ler(f):
    im = bpy.data.images.load(f); w, h = im.size
    a = np.array(im.pixels[:]).reshape(h, w, 4); bpy.data.images.remove(im)
    # reduz para 300x300 (amostragem simples)
    iy = (np.arange(300) * h / 300).astype(int); ix = (np.arange(300) * w / 300).astype(int)
    return a[iy][:, ix]
feitas = []
for tag in globals().get("TAGS", []):
    fs = sorted(glob.glob(os.path.join(PASTA, tag + "_q*_geral.png")))
    if not fs: continue
    base = fs[0][:-len("_geral.png")]
    def um(suf):
        c = sorted(glob.glob(base + suf))
        return c[0] if c else None
    tiles = [um("_geral.png"), um("_geral_lado.png"), um("_Left_mao_frente.png"),
             um("_Left_dedos_*.png"), um("_Right_mao_frente.png"), um("_Right_dedos_*.png"),
             um("_Left_cotovelo_fora.png"), um("_Right_cotovelo_fora.png"), um("_Left_mao_cima.png")]
    imgs = [ler(t) if t else np.ones((300, 300, 4)) for t in tiles]
    linhas = [np.concatenate(imgs[i * 3:(i + 1) * 3], axis=1) for i in range(3)]
    f = np.concatenate(linhas[::-1], axis=0)   # pixels de baixo para cima
    im = bpy.data.images.new("ficha", 900, 900, alpha=True); im.pixels = f.ravel().tolist()
    im.filepath_raw = os.path.join(PASTA, "FICHA_" + tag + ".png"); im.file_format = 'PNG'; im.save(); bpy.data.images.remove(im)
    feitas.append(tag)
result = {"fichas": feitas}

# item 4 (29/10/2026): ícone do cachorro do mandado para o minimapa/mapa (gerado fora do jogo, como o T11).
# Saída: icones/cachorro.png (glifo branco 128, = Resources/Icones) e icones/cachorro__historia.png (cor da história, contorno tinta,
# = Resources/IconesMapaCor, que o GpsMapa.IconeColorido carrega).
import importlib.util, os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
spec = importlib.util.spec_from_file_location("t11", "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T11_icones_mapa/gerar_icones_cor.py")
t11 = importlib.util.module_from_spec(spec); spec.loader.exec_module(t11)
S = 512
im = Image.new("L", (S, S), 0); d = ImageDraw.Draw(im)
# cão de perfil, olhando para a direita (patas com vão entre elas)
d.rounded_rectangle((95, 215, 345, 320), radius=52, fill=255)            # tronco
d.polygon([(290, 230), (345, 150), (395, 165), (360, 285)], fill=255)    # pescoço
d.ellipse((318, 92, 430, 200), fill=255)                                 # cabeça
d.rounded_rectangle((385, 128, 472, 186), radius=26, fill=255)           # focinho
d.polygon([(330, 110), (352, 92), (318, 205), (300, 182)], fill=255)     # orelha caída
for x in (118, 168, 268, 314):                                           # 4 patas
    d.rounded_rectangle((x, 280, x + 34, 430), radius=16, fill=255)
d.line([(110, 240), (70, 190), (58, 140)], fill=255, width=30, joint="curve")   # rabo
d.ellipse((43, 125, 73, 155), fill=255)
d.ellipse((95, 225, 125, 255), fill=255)
a = gaussian_filter(np.asarray(im, float), 1.2)
mask = a > 127
# recorta e centra como o T11 (maior lado = S-2*PAD)
ys, xs = np.where(mask); bb = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
crop = Image.fromarray((mask * 255).astype(np.uint8)).crop(bb)
w, h = crop.size; k = (S - 2 * t11.PAD) / max(w, h)
big = crop.resize((round(w * k), round(h * k)), Image.BICUBIC)
tela = Image.new("L", (S, S), 0); tela.paste(big, ((S - big.size[0]) // 2, (S - big.size[1]) // 2))
m2 = gaussian_filter(np.asarray(tela, float), 1.0) > 127
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
branco = Image.new("RGBA", (S, S), (255, 255, 255, 0)); branco.putalpha(Image.fromarray((m2 * 255).astype(np.uint8)))
branco.resize((128, 128), Image.LANCZOS).save(os.path.join(out, "cachorro.png"), optimize=True)
t11.gerar(m2, "#ff8c14").save(os.path.join(out, "cachorro__historia.png"), optimize=True)   # COR_HISTORIA (1, 0.55, 0.08)
# prova ampliada sobre fundo de mapa
prova = Image.new("RGBA", (512, 256), (120, 130, 110, 255))
c = Image.open(os.path.join(out, "cachorro__historia.png"))
prova.alpha_composite(c.resize((256, 256), Image.LANCZOS), (0, 0)); prova.alpha_composite(c.resize((26, 26), Image.LANCZOS), (300, 115)); prova.alpha_composite(c.resize((20, 20), Image.LANCZOS), (360, 118))
prova.save(os.path.join(out, "prova_icone.png"))
print("ok")

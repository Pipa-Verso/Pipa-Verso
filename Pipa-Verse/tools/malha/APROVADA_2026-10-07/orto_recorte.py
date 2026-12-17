# Recorta das ortofotos o chão de grama do Unity que fica FORA do bairro (07/10/2026): verde escuro ligado à borda da imagem
# vira transparente, e a grama da planta aparece por baixo — sem faixa verde-escura sobrando entre bairro e quadras novas.
import os, numpy as np
from PIL import Image
from scipy import ndimage
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), "orto")
for f in sorted(os.listdir(P)):
    if not f.endswith("_c.jpg"): continue
    a = np.asarray(Image.open(os.path.join(P, f)).convert("RGB")).astype(int); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    verde = (g > r + 8) & (g >= b) & (r + g + b < 260)
    lab, n = ndimage.label(verde)
    borda = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    fora = np.isin(lab, list(borda)); fora = ndimage.binary_opening(fora, iterations=2)
    alfa = np.where(fora, 0, 255).astype(np.uint8)
    if f.startswith("Centro"):   # 07/10: só o Centro de verdade (limites da planta: ±164,84 x −161,46..161,2 em volta de 340/343,5);
        H, W = alfa.shape; ppm = W / 336.0  # a tira de fora (172–175 m) é rua velha do mapa antigo, que será desligada
        x0, x1 = int((340 - 163.1 - 172) * ppm), int((340 + 163.1 - 172) * ppm); y0, y1 = int((506 - (343.5 + 157.1)) * ppm), int((506 - (343.5 - 158.9)) * ppm)   # borda de fora do anel + 0,3 m
        m = np.zeros_like(alfa, bool); m[y0:y1, x0:x1] = True
        cor = np.array([218, 236, 243])                    # calçada do Centro (medida na ortofoto, borda leste)   # calçada do próprio Centro (faixa da borda norte)
        borda = ~m | fora                                  # tira de fora + grama do Unity entre a calçada do Centro e o limite dele
        a[borda] = cor; alfa[borda] = 255                        # a tira vira calçada do Centro: encosta direto na calçada nova, sem vão
    Image.fromarray(np.dstack([a.astype(np.uint8), alfa])).save(os.path.join(P, f.replace("_c.jpg", "_a.png")))
    print(f, "transparente: %.1f %%" % (100 * fora.mean()))

"""Listras das mangas do Otávio mais largas e em creme quente, como na ficha (10/12/2026).

Engorda cada mancha creme da textura (listras das mangas) em RAIO px para cada lado,
sem tocar na caixa da pipa do peito, e troca o creme claro por um creme mais quente
(no render o creme antigo lia como branco/cinza).

Uso: python listras_largas.py textura.png saida.png [raio]
"""
import sys
from PIL import Image, ImageFilter, ImageChops

CREME = (228, 210, 165)
PIPA = (600, 600, 1000, 900)  # caixa da pipa: fica como está (só recolore)


def main(entrada, saida, raio=3):
    im = Image.open(entrada).convert("RGBA")
    rgb = im.convert("RGB")
    r, g, b = rgb.split()
    # creme = claro e pouco azul relativo (o fundo é azul 37,56,155)
    mascara = ImageChops.subtract(r, b).point(lambda v: 255 if v > 15 else 0)
    claro = r.point(lambda v: 255 if v > 150 else 0)
    mascara = ImageChops.multiply(mascara, claro)
    larga = mascara.filter(ImageFilter.MaxFilter(2 * raio + 1))
    # suaviza só a borda nova (1 px) para não serrilhar
    larga = larga.filter(ImageFilter.GaussianBlur(0.6))
    pipa = Image.new("L", im.size, 0)
    pipa.paste(255, PIPA)
    fora_pipa = ImageChops.invert(pipa)
    larga = ImageChops.multiply(larga, fora_pipa)
    camada = Image.new("RGBA", im.size, CREME + (255,))
    saida_im = Image.composite(camada, im, larga)
    # recolore a pipa também (mesmo creme), mantendo os riscos azuis
    pipa_mask = ImageChops.multiply(mascara, pipa)
    saida_im = Image.composite(camada, saida_im, pipa_mask)
    saida_im.save(saida)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 3)

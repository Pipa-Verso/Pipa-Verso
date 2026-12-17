"""Pipa do peito do Otávio como DECALQUE (imagem própria com alfa) — 10/12/2026.

A pipa pintada na textura da camiseta saía torta e borrada: o UV do peito é deformado e
corta a pipa numa costura. Agora a pipa é um plano fino sobre o peito com esta imagem.

Forma medida na ficha (img0.png, pixels originais, altura do losango h = 47 px,
centro do losango = origem, y para baixo, x para o peito esquerdo do personagem):
  topo (0,053; −0,5)  esquerda (−0,436; −0,096)  direita (0,436; 0,053)  baixo (−0,117; 0,5)
  varetas: topo→baixo e esquerda→direita, azul (aqui transparentes: aparece o azul da camiseta)
  rabiola: fita creme em zigue-zague que sai 0,1·h abaixo da ponta de baixo e desce 0,6·h.
Uso: python pipa_decal.py saida.png [lado_px]
"""
import sys
import numpy as np
from PIL import Image, ImageDraw

DST = sys.argv[1]
N = int(sys.argv[2]) if len(sys.argv) > 2 else 1024
SS = 4  # superamostragem para borda lisa
# cor no PNG mais escura que a das faixas: o material do decalque não tem o escurecimento
# da camiseta (no viewport a creme 240,230,205 saía branca 255); acerto pela foto
CREME = tuple(int(sys.argv[3].split(",")[i]) for i in range(3)) if len(sys.argv) > 3 else (204, 190, 170)

TOPO, ESQ, DIR, BAIXO = (0.053, -0.5), (-0.436, -0.096), (0.436, 0.053), (-0.117, 0.5)
# pontos da rabiola medidos na ficha (img0, linhas 446–473)
RAB = [(-0.117, 0.60), (-0.175, 0.665), (-0.235, 0.735), (-0.215, 0.80), (-0.195, 0.86),
       (-0.27, 0.915), (-0.37, 0.96), (-0.39, 1.03), (-0.40, 1.09), (-0.46, 1.15)]
# janela justa da imagem em unidades de h: x −0,5..0,5, y −0,55..1,23 (o plano inteiro fica
# sobre o peito; janela larga deixava a borda do plano fora da camiseta e sem projeção)
X0, Y0, EXT, EXTX = -0.5, -0.55, 1.78, 1.0
S = N * SS          # altura em pixels (superamostrada)
SX = int(round(S * EXTX / EXT))


def px(p):
    return ((p[0] - X0) / EXT * S, (p[1] - Y0) / EXT * S)


def catmull(pts, n=24):
    """curva lisa passando pelos pontos (Catmull-Rom)."""
    P = np.array(pts, float)
    P = np.vstack([P[0] * 2 - P[1], P, P[-1] * 2 - P[-2]])
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for t in np.linspace(0, 1, n, endpoint=False):
            t2, t3 = t * t, t * t * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2
                              + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    out.append(P[-2])
    return out


img = Image.new('L', (SX, S), 0)
d = ImageDraw.Draw(img)
d.polygon([px(p) for p in (TOPO, DIR, BAIXO, ESQ)], fill=255)
# varetas: linhas transparentes de 0,032·h
lv = 0.032 / EXT * S
for a, b in ((TOPO, BAIXO), (ESQ, DIR)):
    d.line([px(a), px(b)], fill=0, width=int(round(lv)))
# rabiola: fita creme de 0,055·h com pontas redondas
lr = 0.055 / EXT * S
cur = [px(p) for p in catmull(RAB, 80)]
r = lr / 2
# fita = discos densos ao longo da curva (d.line com joint deixa riscos transparentes)
for p in cur:
    d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=255)

NX = SX // SS
alfa = img.resize((NX, N), Image.LANCZOS)
out = Image.new('RGBA', (NX, N), CREME + (0,))
out.putalpha(alfa)
out.save(DST)
print(DST, out.size, 'janela x', X0, X0 + EXTX, 'y', Y0, Y0 + EXT, '(unidades de h)')

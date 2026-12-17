# Gera a textura das pinturas do campinho da Vila (linhas + listras de corte), igual à referência
# Elementos Cenario/Campo de futebol/8083862_1137.jpg, com as proporções da FIFA escaladas ao campinho real.
# Uso (python do sistema): python tools/campinho/gerar_pinturas.py  -> tools/campinho/campinho_pinturas.png + medidas.json
# Coordenadas = Blender (X = x do Unity, Y = z do Unity). Medidas tiradas da cena ReeloCity (15/10/2026):
#   Trave_1 centro (37, -7), Trave_2 centro (37, 23): 30,00 m entre as linhas de gol; gol 5,00 m (bounds 5,117 com postes de 0,12)
#   grama grama_obj12_dfc8bc_0_0: X 21,90..52,00, Y -8,00..23,85, altura 3,025..3,045
import json, os, numpy as np
from PIL import Image

AQUI = os.path.dirname(os.path.abspath(__file__))

# ---------------- campo real
XC = 37.0                      # eixo das traves
Y_GOL = (-7.0, 23.0)           # linhas de gol (passam pelo centro dos postes)
L = Y_GOL[1] - Y_GOL[0]        # 30,00 m
YC = (Y_GOL[0] + Y_GOL[1]) / 2 # 8,00
GRAMA = (21.90, 52.00, -8.00, 23.85)
FOLGA_LATERAL = 1.0            # 1 m de grama entre a lateral e a borda (igual ao PeladaPES)
W = round((GRAMA[1] - GRAMA[0]) - 2 * FOLGA_LATERAL + (XC - (GRAMA[0] + GRAMA[1]) / 2) * 0, 2)  # 28,10
X0, X1 = XC - W / 2, XC + W / 2
GOL = 5.00

# ---------------- FIFA (105 x 68) escalada
sL, sW = L / 105.0, W / 68.0
M = dict(
    comprimento=L, largura=W, gol=GOL, linha=0.10,
    grande_area_larg=round(40.32 * sW, 3), grande_area_prof=round(16.5 * sL, 3),
    pequena_area_prof=round(5.5 * sL, 3),
    raio_circulo=round(9.15 * sL, 3), marca_penalti=round(11.0 * sL, 3), raio_escanteio=round(1.0 * sL, 3),
    raio_ponto_central=0.13, raio_marca_penalti=0.10,
)
# pequena área centrada no gol real: mesma regra da FIFA (5,5 m além de cada poste), com o 5,5 escalado
M["pequena_area_larg"] = round(GOL + 2 * M["pequena_area_prof"], 3)
M["listras"] = 14
M["listra_larg"] = round(W / M["listras"], 3)

# ---------------- imagem: cobre exatamente o retângulo da grama
RES_X, RES_Y = 4096, 4096
gx0, gx1, gy0, gy1 = GRAMA
xs = gx0 + (np.arange(RES_X) + 0.5) / RES_X * (gx1 - gx0)
ys = gy1 - (np.arange(RES_Y) + 0.5) / RES_Y * (gy1 - gy0)   # linha 0 da imagem = topo (Y maior)
X, Y = np.meshgrid(xs, ys)
px = max((gx1 - gx0) / RES_X, (gy1 - gy0) / RES_Y)
INF = np.float32(1e9)
d = np.full(X.shape, INF, np.float32)


def seg(ax, ay, bx, by):
    global d
    vx, vy = bx - ax, by - ay
    t = np.clip(((X - ax) * vx + (Y - ay) * vy) / (vx * vx + vy * vy), 0, 1)
    d = np.minimum(d, np.hypot(X - (ax + t * vx), Y - (ay + t * vy)).astype(np.float32))


def ret(xa, ya, xb, yb):
    seg(xa, ya, xb, ya); seg(xb, ya, xb, yb); seg(xb, yb, xa, yb); seg(xa, yb, xa, ya)


def arco(cx, cy, r, mascara=None):
    global d
    dd = np.abs(np.hypot(X - cx, Y - cy) - r).astype(np.float32)
    if mascara is not None:
        dd = np.where(mascara, dd, INF)
    d = np.minimum(d, dd)


def ponto(cx, cy, r):
    global d
    d = np.minimum(d, np.maximum(np.hypot(X - cx, Y - cy) - r + M["linha"] / 2, 0).astype(np.float32))


# contorno e meio
ret(X0, Y_GOL[0], X1, Y_GOL[1])
seg(X0, YC, X1, YC)
arco(XC, YC, M["raio_circulo"])
ponto(XC, YC, M["raio_ponto_central"])
for g, s in ((Y_GOL[0], 1), (Y_GOL[1], -1)):
    ga, pa = M["grande_area_larg"] / 2, M["pequena_area_larg"] / 2
    ret(XC - ga, g, XC + ga, g + s * M["grande_area_prof"])
    ret(XC - pa, g, XC + pa, g + s * M["pequena_area_prof"])
    py = g + s * M["marca_penalti"]
    ponto(XC, py, M["raio_marca_penalti"])
    fora = (Y - (g + s * M["grande_area_prof"])) * s > 0       # meia-lua só fora da grande área
    arco(XC, py, M["raio_circulo"], fora)
    for cx, sx in ((X0, 1), (X1, -1)):                          # escanteios, dentro do campo
        dentro = ((X - cx) * sx > 0) & ((Y - g) * s > 0)
        arco(cx, g, M["raio_escanteio"], dentro)

meia = M["linha"] / 2
a_linha = np.clip((meia - d) / px + 0.5, 0, 1)

# listras de corte: faixas no sentido do comprimento (Y), alternando na largura, alinhadas às laterais
k = np.floor((X - X0) / M["listra_larg"]).astype(np.int32)
escura = (k % 2 == 0)
# borda suave de 6 cm entre listras (como a grama cortada)
fr = ((X - X0) / M["listra_larg"]) % 1.0
borda = np.clip(np.minimum(fr, 1 - fr) * M["listra_larg"] / 0.06, 0, 1)
COR_ESC, A_ESC = np.array([0.10, 0.22, 0.05]), 0.20
COR_CLA, A_CLA = np.array([0.80, 0.95, 0.55]), 0.10
a_list = np.where(escura, A_ESC, A_CLA) * (0.5 + 0.5 * borda)
cor_list = np.where(escura[..., None], COR_ESC, COR_CLA)

LINHA = np.array([0.96, 0.96, 0.94])
alpha = a_linha + a_list * (1 - a_linha)
cor = (LINHA * a_linha[..., None] + cor_list * (a_list * (1 - a_linha))[..., None]) / np.maximum(alpha[..., None], 1e-6)
img = np.dstack([np.clip(cor, 0, 1), alpha]) * 255
Image.fromarray(img.round().astype(np.uint8), "RGBA").save(os.path.join(AQUI, "campinho_pinturas.png"), optimize=True)

M.update(dict(centro_unity=[XC, YC], linhas_de_gol_z_unity=list(Y_GOL), laterais_x_unity=[X0, X1],
              grama_rect=list(GRAMA), textura=[RES_X, RES_Y], px_por_m=round(1 / px, 1)))
json.dump(M, open(os.path.join(AQUI, "medidas.json"), "w"), indent=1)
print(json.dumps(M, indent=1))

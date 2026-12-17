"""Logo PIPA VERSO 07/12/2026: (1) linha da pipa continua por trás de VERSO e sai por baixo;
(2) letras na frente do Digo (dedos sobre o A passam para trás da placa)."""
from PIL import Image, ImageFilter
import numpy as np, sys
ent, sai = sys.argv[1], sys.argv[2]
L = Image.open(ent).convert('RGBA'); a = np.asarray(L).astype(np.float64); H0, W = a.shape[:2]

def cls_skin(p):
    r, g, b = p[..., 0], p[..., 1], p[..., 2]
    return (b > 70) & (r > 140) & (r > g + 25) & (g > b + 10) & (p[..., 3] > 128)

# ---------------- (2) mão atrás da placa
# borda branca externa da diagonal do A (linhas visíveis 630..715) e topo da placa (colunas 1030..1110)
def wht(p): return (p[..., 0] > 200) & (p[..., 1] > 200) & (p[..., 2] > 200)
pts = []
for y in range(630, 716, 5):
    xs = np.where(wht(a[y, 1200:1340]))[0]
    if len(xs): pts.append((y, 1200 + xs.max()))
pts = np.array(pts, float); kd, bd = np.polyfit(pts[:, 0], pts[:, 1], 1)   # x_ext = kd*y + bd
tp = []
for x in range(1030, 1111, 5):
    ys = np.where(wht(a[400:520, x]))[0]
    if len(ys): tp.append((x, 400 + ys.min()))
tp = np.array(tp, float); kt, bt = np.polyfit(tp[:, 0], tp[:, 1], 1)      # y_topo = kt*x + bt
print('diag x=%.3f*y+%.1f  topo y=%.3f*x+%.1f' % (kd, bd, kt, bt))

yy, xx = np.mgrid[0:H0, 0:W]
dentro = (xx <= kd * yy + bd + 0.5) & (yy >= kt * xx + bt - 0.5)
caixa = (xx > 1100) & (xx < 1310) & (yy > 430) & (yy < 640)
from PIL import ImageDraw
# contorno dos dedos medido na grade (recorte 1000,380 ampliado 2x)
P = [(240,300),(250,240),(275,180),(320,140),(400,145),(470,190),(545,235),(585,300),(595,385),(565,435),(525,490),(480,468),(425,425),(375,395),(325,375),(270,335)]
mk = Image.new('L', (W, H0), 0); ImageDraw.Draw(mk).polygon([(1000 + x / 2, 380 + y / 2) for x, y in P], fill=255)
mk = mk.filter(ImageFilter.MaxFilter(7))
mao = np.asarray(mk) > 0
R_, G_, B_ = a[..., 0], a[..., 1], a[..., 2]
mao_sombra = np.asarray(mk.filter(ImageFilter.MaxFilter(13))) > 0      # sombra da mão sobre a placa
ruim = mao_sombra | cls_skin(a) | ((R_ - B_ > 60) & (G_ < 0.75 * R_) & (R_ < 235))   # pele e sombra marrom não servem de origem
alvo = mao & dentro
# distância às duas bordas: decide se o pixel pertence à faixa do topo ou da diagonal
n = np.hypot(1, kd); dd = (kd * yy + bd - xx) / n
nt = np.hypot(1, kt); dt = (yy - (kt * xx + bt)) / nt
out = a.copy()
def bil(img, x, y):
    x0, y0 = int(np.floor(x)), int(np.floor(y)); fx, fy = x - x0, y - y0
    return (img[y0, x0] * (1 - fx) * (1 - fy) + img[y0, x0 + 1] * fx * (1 - fy)
            + img[y0 + 1, x0] * (1 - fx) * fy + img[y0 + 1, x0 + 1] * fx * fy)
# borda interna (início do amarelo) das duas faixas, para esticar o perfil à largura real em cada ponto
amar = (a[..., 0] > 190) & (a[..., 1] > 150) & (a[..., 2] < 120)
pi = []
for y in range(640, 716, 5):
    xs = np.where(amar[y, 1150:1320])[0]
    if len(xs): pi.append((y, 1150 + xs.max()))
pi = np.array(pi, float); kdi, bdi = np.polyfit(pi[:, 0], pi[:, 1], 1)
ti = []
for x in range(1040, 1101, 5):
    ys = np.where(amar[430:540, x])[0]
    if len(ys): ti.append((x, 430 + ys.min()))
ti = np.array(ti, float); kti, bti = np.polyfit(ti[:, 0], ti[:, 1], 1)
print('interna diag x=%.3f*y+%.1f  topo y=%.3f*x+%.1f' % (kdi, bdi, kti, bti))
ddi = (kdi * yy + bdi - xx) / n          # >0 dentro do amarelo (aprox., mesma normal)
dti = (yy - (kti * xx + bti)) / nt
def ref_d(d_o, d_i, wref):
    d_o = max(d_o, 1.0)          # fora da linha = ainda branco da borda (cobre a sombra do dedo na quina)
    w = d_o - d_i
    return d_o / w * wref if d_i < 0 else wref + d_i
brs = [a[y, x, :3] for y in range(640, 711, 5) for x in range(1200, 1330)
       if wht(a[y, x])[()] and 2 < (kd * y + bd - x) / n < 9]
BRANCO = np.array(list(np.mean(brs, axis=0)) + [255.0]); print('branco da borda', BRANCO[:3].round())
WW = 10.0     # largura da borda branca (perpendicular), medida nas linhas 620..700
from scipy.ndimage import distance_transform_edt
dist_mao = distance_transform_edt(~mao)                 # 0 dentro da mão, cresce para fora
EXT = 3.0 * np.clip(1 - dist_mao / 14.0, 0, 1)         # extensão da borda branca: 3 px na mão, some em 14 px
# área preenchida = dedos + a sombra deles na placa; transição de 5 px para o original fora dos dedos
alvo = ((mao_sombra & (dt > -1.0)) | ((dist_mao < 14) & (dd < 1.0) & (dt > 2.0) & (yy > 560))) & (dd > -EXT)
dist_borda = distance_transform_edt(mao_sombra)
FEATHER = np.where(mao, 1.0, np.clip(dist_borda / 5.0, 0, 1))
for y, x in zip(*np.where(alvo)):
    c = None
    RQ = 10.0   # quina do amarelo arredondada (raio em px), como a quina original
    q1, q2 = ddi[y, x], dti[y, x]
    dentro_amarelo = q1 > 0 and q2 > 0 and not (q1 < RQ and q2 < RQ and (RQ - q1) ** 2 + (RQ - q2) ** 2 > RQ ** 2)
    if q1 > 0 and q2 > 0 and not dentro_amarelo: ddi_q = -1.0
    else: ddi_q = ddi[y, x]
    if dentro_amarelo: usa_diag = ddi[y, x] <= dti[y, x]
    elif ddi_q < 0 and dti[y, x] > 0: usa_diag = True     # à direita da quina do amarelo = faixa da diagonal
    elif dti[y, x] < 0 and ddi[y, x] > 0: usa_diag = False    # acima da quina = faixa do topo
    else: usa_diag = dd[y, x] <= dt[y, x]
    if usa_diag:        # faixa da diagonal: desce até a linha limpa mais próxima
        for yr in range(y + 1, H0 - 1):
            wr = ((kd * yr + bd) - (kdi * yr + bdi)) / n
            rd = ref_d(dd[y, x], ddi_q, wr)
            if dti[y, x] < 0: rd = min(rd, wr - 4.0)  # acima da quina: nunca chega ao amarelo da diagonal
            xr = kd * yr + bd - rd * n
            ix, iy = int(round(xr)), yr
            if not ruim[iy, ix] and dentro[iy, ix] and not ruim[iy, min(ix + 1, W - 1)]:
                c = bil(a, xr, yr); break
    else:                            # faixa do topo: vai para a esquerda até a coluna limpa mais próxima
        for xr in range(x - 1, 0, -1):
            wr = ((kti * xr + bti) - (kt * xr + bt)) / nt
            rd = ref_d(dt[y, x], dti[y, x], wr)
            if ddi_q < 0: rd = min(rd, wr - 4.0)     # à direita da quina: nunca chega ao amarelo do topo
            yr = kt * xr + bt + rd * nt
            ix, iy = xr, int(round(yr))
            if not ruim[iy, ix] and not ruim[min(iy + 1, H0 - 1), ix]:
                c = bil(a, xr, yr); break
    if c is None: continue
    if usa_diag and dd[y, x] < WW + 1.5:
        t = float(np.clip((WW + 1.5 - dd[y, x]) / 1.5, 0, 1))   # branco puro na borda, 1,5 px de transição para o azul
        c = t * BRANCO + (1 - t) * c
    w = float(np.clip(min(dd[y, x] + EXT[y, x], dt[y, x] + 1.0), 0, 1)) if EXT[y, x] > 0 else float(np.clip(dd[y, x] + 1.0, 0, 1))
    if not mao[y, x]: w *= FEATHER[y, x]
    out[y, x] = w * c + (1 - w) * a[y, x]
# ---------------- (1) linha por baixo de VERSO
EXTRA = 60; H = H0 + EXTRA
xc = lambda y: 479.5 - 0.1077 * (y - 515)
corda = np.zeros((H, W, 4))
Y0, Y1 = 960, H - 4
for y in range(Y0, Y1):
    ys = 525 + ((y - Y0) % 170)
    fade = min(1.0, (Y1 - y) / 55.0)
    for dx in range(-8, 9):
        xt = xc(y) + dx; xs = xc(ys) + dx
        ix = int(round(xs)); it = int(round(xt))
        if not (0 <= it < W): continue
        al = np.clip((6.2 - abs(dx)) / 1.4, 0, 1) * fade
        if al <= 0: continue
        corda[y, it, :3] = a[ys, ix, :3]; corda[y, it, 3] = 255 * al
base = Image.fromarray(corda.astype(np.uint8), 'RGBA')
logo = np.zeros((H, W, 4)); logo[:H0] = out
res = Image.alpha_composite(base, Image.fromarray(logo.astype(np.uint8), 'RGBA'))
res.save(sai, optimize=True); print('ok', res.size)

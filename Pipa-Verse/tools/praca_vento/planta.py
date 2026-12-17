# Praça do Vento — planta técnica a partir da vista superior aprovada (imagem 0 do HTML).
# Saída: cenarios/Mapa Relo City/Praça do vento/gerado/planta.json (metros) + planta_debug.png
# Convenção: S m/px; origem no centro da praça (px OX,OY); Blender X = leste (direita), Y = norte (topo).
# Escala S = 0,22 m/px → travessia sul→norte (rua a rua) ≈ 175 m ≈ 87 s andando (Jogador.andar = 2,0 m/s).
import os, json, math
import numpy as np
from PIL import Image, ImageFilter, ImageDraw
from scipy import ndimage as ndi

PASTA = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.normpath(os.path.join(PASTA, "..", ".."))
GER = os.path.join(RAIZ, "cenarios", "Mapa Relo City", "Praça do vento", "gerado")
S = 0.22
OX, OY = 773, 475
W, H = 1536, 1024
X0, X1, Y0, Y1 = 108, 1438, 88, 862          # meio-fio da praça (px)

def m(x, y): return (round((x - OX) * S, 2), round((OY - y) * S, 2))

im = Image.open(os.path.join(GER, "html_0.png")).convert("RGB")
rgb = np.asarray(im.filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255
mx = rgb.max(-1); mn = rgb.min(-1); v = mx; s = (mx - mn) / np.maximum(mx, 1e-6)
r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]; d = np.maximum(mx - mn, 1e-6)
h = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60

quart = np.zeros((H, W), bool); quart[Y0:Y1, X0:X1] = True

# ---------- construções (px, caixas lidas na vista superior) ----------
CONSTR = {
    "Hall":        (655, 80, 842, 196),
    "Pavilhao":    (818, 198, 902, 262),
    "Skate":       (178, 122, 412, 332),
    "Quadra":      (1192, 128, 1352, 290),
    "Vestiario":   (1292, 284, 1362, 332),
    "Barraca1":    (1338, 386, 1382, 428),
    "Barraca2":    (1360, 476, 1402, 518),
    "Barraca3":    (1370, 526, 1414, 584),
    "Pergolado":   (160, 688, 258, 762),
    "Zeladoria":   (126, 783, 187, 840),
    "Jardineira":  (1150, 736, 1242, 794),
}
excl = np.zeros((H, W), bool)
for (a, b_, c, d_) in CONSTR.values(): excl[b_:d_, a:c] = True

# ---------- campão ----------
campo_px = (h > 38) & (h < 78) & (s > 0.35) & (v > 0.42) & (v < 0.9)
camp = ndi.binary_opening(ndi.binary_closing(campo_px & quart, iterations=4), iterations=3)
lab, _ = ndi.label(camp); camp = lab == lab[OY, OX]
camp = ndi.binary_fill_holes(camp)
camp = ndi.binary_opening(camp, structure=np.ones((15, 15)))
lab, _ = ndi.label(camp); camp = lab == lab[OY, OX]
cy, cx = ndi.center_of_mass(camp)
N = 160; rad = np.zeros(N)
for i in range(N):
    a = 2 * math.pi * i / N; ult = 0
    for rr in range(0, 900):
        x = int(round(cx + rr * math.cos(a))); y = int(round(cy + rr * math.sin(a)))
        if not (0 <= x < W and 0 <= y < H): break
        if camp[y, x]: ult = rr
        elif rr - ult > 25: break
    rad[i] = ult
Y_SUL = 742                                   # a língua do acesso sul vira escadaria, não campo
for i in range(N):
    sa = math.sin(2 * math.pi * i / N)
    if sa > 0.05: rad[i] = min(rad[i], (Y_SUL - cy) / sa)
rad = np.convolve(np.r_[rad[-3:], rad, rad[:3]], np.ones(7) / 7, mode="valid")
campao_px = [(cx + rad[i] * math.cos(2 * math.pi * i / N), cy + rad[i] * math.sin(2 * math.pi * i / N)) for i in range(N)]
mc = Image.new("L", (W, H), 0); ImageDraw.Draw(mc).polygon(campao_px, fill=255)
camp = np.asarray(mc) > 127

# ---------- vegetação → canteiros ----------
arv_px = (h > 55) & (h < 150) & (((v < 0.47) & (s > 0.3)) | ((h > 70) & (s > 0.45) & (v < 0.72)))
grama_px = (h > 60) & (h < 120) & (s > 0.35) & (v > 0.2) & (v < 0.75)
terra_px = (h > 15) & (h < 40) & (s > 0.4) & (v > 0.25) & (v < 0.6)      # terra marrom dos canteiros
anel = ndi.binary_dilation(camp, iterations=14) & ~camp                     # passeio cinza em volta do campão
veg = (arv_px | grama_px | terra_px) & quart & ~camp & ~excl & ~anel
cant = ndi.binary_closing(veg, structure=np.ones((7, 7)))
cant = ndi.binary_opening(cant, structure=np.ones((9, 9)))
cant = ndi.binary_fill_holes(cant)
lab, n = ndi.label(cant); tam = ndi.sum(cant, lab, range(1, n + 1))
cant = np.isin(lab, [i + 1 for i, t in enumerate(tam) if t * S * S > 12])

def contornos_px(mask, tol_px, passo=2):
    """Contornos externos (px) por arestas de grade (célula = passo px); simplificados (Douglas-Peucker)."""
    gm = np.asarray(Image.fromarray((mask * 255).astype(np.uint8)).resize((W // passo, H // passo), Image.BOX)) > 127
    gm = ndi.binary_closing(np.pad(gm, 3), iterations=2)[3:-3, 3:-3]     # fecha fendas estreitas (viravam mureta no meio do canteiro)
    gm = ndi.binary_fill_holes(gm)
    gh, gw = gm.shape; ar = {}
    def add(p, q): ar.setdefault(p, []).append(q)
    ys, xs = np.where(gm)
    for y, x in zip(ys, xs):
        if y == 0 or not gm[y - 1, x]: add((x, y), (x + 1, y))
        if x == gw - 1 or not gm[y, x + 1]: add((x + 1, y), (x + 1, y + 1))
        if y == gh - 1 or not gm[y + 1, x]: add((x + 1, y + 1), (x, y + 1))
        if x == 0 or not gm[y, x - 1]: add((x, y + 1), (x, y))
    usados = set(); loops = []
    for p0 in list(ar):
        for q0 in ar[p0]:
            if (p0, q0) in usados: continue
            lp = [p0]; p, q = p0, q0; usados.add((p, q))
            while q != p0:
                lp.append(q)
                c = [c for c in ar.get(q, []) if (q, c) not in usados]
                if not c: break
                if len(c) > 1:
                    dx, dy = q[0] - p[0], q[1] - p[1]
                    c = [max(c, key=lambda cc: math.atan2(dx * (cc[1] - q[1]) - dy * (cc[0] - q[0]), dx * (cc[0] - q[0]) + dy * (cc[1] - q[1])))]
                usados.add((q, c[0])); p, q = q, c[0]
            if len(lp) >= 8: loops.append(lp)
    def dp(pts, tol):
        if len(pts) < 3: return pts
        a, b_ = np.array(pts[0], float), np.array(pts[-1], float); ab = b_ - a; L = np.hypot(*ab)
        dist = [np.hypot(*(np.array(q) - a)) if L == 0 else abs(ab[0] * (q[1] - a[1]) - ab[1] * (q[0] - a[0])) / L for q in pts]
        i = int(np.argmax(dist))
        return dp(pts[:i + 1], tol)[:-1] + dp(pts[i:], tol) if dist[i] > tol else [pts[0], pts[-1]]
    out = []
    for lp in loops:
        pts = [(x * passo, y * passo) for x, y in lp]
        k2 = len(pts) // 2
        simp = dp(pts[:k2 + 1], tol_px)[:-1] + dp(pts[k2:] + [pts[0]], tol_px)[:-1]
        ar_ = 0.5 * sum(simp[i][0] * simp[(i + 1) % len(simp)][1] - simp[(i + 1) % len(simp)][0] * simp[i][1] for i in range(len(simp)))
        if len(simp) >= 3 and abs(ar_) * S * S > 10: out.append(simp)
    return out

canteiros_px = contornos_px(cant, 2.2)

# ---------- árvores (centro + raio de copa) ----------
arv = ndi.binary_closing(ndi.binary_opening(arv_px & ~camp, iterations=2), iterations=2)
dist = ndi.distance_transform_edt(arv)
pico = (dist == ndi.maximum_filter(dist, size=23)) & (dist > 8)
lab, n = ndi.label(pico)
arvores = []
for yy, xx in ndi.center_of_mass(pico, lab, range(1, n + 1)):
    rr = float(dist[int(yy), int(xx)])
    dentro = bool(quart[int(yy), int(xx)])
    if dentro and excl[int(yy), int(xx)]: continue
    x, y = m(xx, yy)
    arvores.append({"x": x, "y": y, "copa": round(rr * S * 2, 2), "praca": dentro})

# ---------- árvores por preenchimento dos canteiros (discos gulosos, grade de 2 px) ----------
F = 2
base = np.asarray(Image.fromarray((cant * 255).astype(np.uint8)).resize((W // F, H // F), Image.BOX)) > 127
base = ndi.binary_erosion(base, iterations=int(round(0.8 / (S * F))))       # tronco a >= 0,8 m da mureta
rest = base.copy(); densas = []
R_MAX, R_MIN = 5.2 / (S * F), 2.0 / (S * F)
gy, gx = np.mgrid[0:H // F, 0:W // F]
for _ in range(800):
    dd = ndi.distance_transform_edt(rest)
    i = int(np.argmax(dd)); y0, x0 = divmod(i, W // F); rr = float(min(dd[y0, x0] + 0.8 / (S * F), R_MAX))
    if dd[y0, x0] < 0.5 or rr < R_MIN: break
    densas.append((x0 * F + F / 2, y0 * F + F / 2, rr * F))
    rest &= (gy - y0) ** 2 + (gx - x0) ** 2 > (rr * 1.1) ** 2
arvores_densas = []
for x0, y0, rr in densas:
    x, y = m(x0, y0); arvores_densas.append({"x": x, "y": y, "copa": round(2 * rr * S * 1.15, 2)})

# ---------- desenho de conferência ----------
dbg = np.asarray(im).copy()
dbg[cant] = (dbg[cant] * 0.45 + np.array([255, 0, 255]) * 0.55).astype(np.uint8)
dbg[camp] = (dbg[camp] * 0.5 + np.array([0, 255, 0]) * 0.5).astype(np.uint8)
dim = Image.fromarray(dbg); dr = ImageDraw.Draw(dim)
for c in canteiros_px: dr.line(c + [c[0]], fill=(255, 255, 255), width=2)
dr.line(campao_px + [campao_px[0]], fill=(255, 0, 0), width=3)
for k, (a, b_, c, d_) in CONSTR.items(): dr.rectangle([a, b_, c, d_], outline=(0, 255, 255), width=2); dr.text((a + 3, b_ + 3), k, fill=(0, 255, 255))
for t in arvores_densas:
    x = t["x"] / S + OX; y = OY - t["y"] / S; rr = t["copa"] / S / 2
    dr.ellipse([x - rr, y - rr, x + rr, y + rr], outline=(255, 255, 0), width=2)
dr.rectangle([X0, Y0, X1, Y1], outline=(0, 128, 255), width=2)
dim.save(os.path.join(GER, "planta_debug.png"))

json.dump({
    "escala_m_por_px": S, "origem_px": [OX, OY],
    "praca": {"x0": m(X0, 0)[0], "x1": m(X1, 0)[0], "y0": m(0, Y1)[1], "y1": m(0, Y0)[1]},
    "campao": [m(x, y) for x, y in campao_px],
    "canteiros": [[m(x, y) for x, y in c] for c in canteiros_px],
    "construcoes": {k: {"x0": m(a, d_)[0], "y0": m(a, d_)[1], "x1": m(c, b_)[0], "y1": m(c, b_)[1]} for k, (a, b_, c, d_) in CONSTR.items()},
    "arvores": arvores,
    "arvores_densas": arvores_densas,
}, open(os.path.join(GER, "planta.json"), "w", encoding="utf-8"), indent=1)
print("árvores densas:", len(arvores_densas))
print("praça:", m(X0, Y1), m(X1, Y0), "| campão", len(campao_px), "pts | canteiros", len(canteiros_px), "| árvores", len(arvores), sum(t["praca"] for t in arvores), "na praça")

# Praça do Vento — lê a vista superior aprovada (HTML, imagem 0) e extrai o traçado:
# campão (polígono), caminhos pavimentados (polígonos com furos), árvores (centro + raio),
# textura do campão (recorte da própria imagem). Grava gerado/layout.json e gerado/debug_*.png.
# Escala: ESCALA m/px, origem no centro da imagem; Blender X = leste, Y = norte (topo da imagem).
import os, json, math
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as ndi

PASTA = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.normpath(os.path.join(PASTA, "..", ".."))
PRACA = os.path.join(RAIZ, "cenarios", "Mapa Relo City", "Praça do vento")
GER = os.path.join(PRACA, "gerado")
os.makedirs(GER, exist_ok=True)

ESCALA = 0.14          # m por pixel da imagem 1536x1024
CEL = 0.5              # m por célula da grade de análise
W, H = 1536, 1024
CX, CY = W / 2, H / 2

def px2m(x, y):
    return ((x - CX) * ESCALA, -(y - CY) * ESCALA)

im = Image.open(os.path.join(GER, "html_0.png")).convert("RGB")
ims = im.filter(ImageFilter.GaussianBlur(1.2))
rgb = np.asarray(ims).astype(np.float32) / 255.0
r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
mx = rgb.max(-1); mn = rgb.min(-1); v = mx; s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
d = np.maximum(mx - mn, 1e-6)
h = np.zeros_like(mx)
m1 = mx == r; m2 = (mx == g) & ~m1; m3 = ~(m1 | m2)
h[m1] = ((g - b)[m1] / d[m1]) % 6
h[m2] = (b - r)[m2] / d[m2] + 2
h[m3] = (r - g)[m3] / d[m3] + 4
h = h * 60.0

# ---- classes por cor (pixel) ----
campo_px = (h > 38) & (h < 78) & (s > 0.35) & (v > 0.42) & (v < 0.9)          # grama curta + terra
arvore_px = (h > 55) & (h < 150) & (((v < 0.47) & (s > 0.3)) | ((h > 70) & (s > 0.45) & (v < 0.72)))
pav_px = (h > 5) & (h < 40) & (s > 0.10) & (s < 0.36) & (v > 0.58)             # pavimento rosado/ocre (claro); canteiros de terra são mais escuros/saturados
cinza_px = (s < 0.14) & (v > 0.45) & (v < 0.85)                                # concreto/calçada clara
asfalto_px = (s < 0.12) & (v > 0.25) & (v < 0.5)
azul_px = (h > 195) & (h < 235) & (s > 0.25)

# limites do quarteirão da praça (px) — lidos da vista superior: faixa interna das ruas
X0, X1, Y0, Y1 = 108, 1438, 88, 862   # calçada interna da praça
def grade(mask):
    f = int(round(CEL / ESCALA))  # ~3.57 → usa reamostragem por média
    arr = mask.astype(np.float32)
    gh, gw = int(H * ESCALA / CEL), int(W * ESCALA / CEL)
    img = Image.fromarray((arr * 255).astype(np.uint8)).resize((gw, gh), Image.BOX)
    return np.asarray(img).astype(np.float32) / 255.0

quarteirao = np.zeros((H, W), bool); quarteirao[Y0:Y1, X0:X1] = True

# ---- campão: componente conexa que contém o centro ----
camp = ndi.binary_closing(campo_px & quarteirao, iterations=4)
camp = ndi.binary_opening(camp, iterations=3)
lab, n = ndi.label(camp)
camp = lab == lab[int(CY), int(CX)]
camp = ndi.binary_fill_holes(camp)
camp = ndi.binary_opening(camp, structure=np.ones((15, 15)))   # tira línguas finas (grama de canteiro grudada)
lab, n = ndi.label(camp); camp = lab == lab[int(CY), int(CX)]
# contorno por amostragem polar a partir do centro (campão é estrelado em relação ao centro)
cy, cx = ndi.center_of_mass(camp)
N = 144
poly = []
for i in range(N):
    a = 2 * math.pi * i / N
    ult = None
    for rr in range(0, 900):
        x = int(round(cx + rr * math.cos(a))); y = int(round(cy + rr * math.sin(a)))
        if x < 0 or y < 0 or x >= W or y >= H: break
        if camp[y, x]: ult = (x, y)
        elif ult is not None and rr - math.hypot(ult[0] - cx, ult[1] - cy) > 25: break
    poly.append(ult)
# suaviza raio (média móvel 3)
rad = np.array([math.hypot(p[0] - cx, p[1] - cy) for p in poly])
Y_SUL = 748
for i in range(N):
    a = 2 * math.pi * i / N
    if math.sin(a) > 0.05:
        rad[i] = min(rad[i], (Y_SUL - cy) / math.sin(a))
rad = np.convolve(np.r_[rad[-2:], rad, rad[:2]], np.ones(5) / 5, mode="valid")
campao_poly = [px2m(cx + rad[i] * math.cos(2 * math.pi * i / N), cy + rad[i] * math.sin(2 * math.pi * i / N)) for i in range(N)]
# máscara final do campão = polígono rasterizado
from PIL import ImageDraw
mcamp = Image.new("L", (W, H), 0)
ImageDraw.Draw(mcamp).polygon([(cx + rad[i] * math.cos(2 * math.pi * i / N), cy + rad[i] * math.sin(2 * math.pi * i / N)) for i in range(N)], fill=255)
camp = np.asarray(mcamp) > 127

# ---- árvores ----
arv = ndi.binary_opening(arvore_px & quarteirao & ~camp, iterations=2)
arv = ndi.binary_closing(arv, iterations=2)
dist = ndi.distance_transform_edt(arv)
pico = (dist == ndi.maximum_filter(dist, size=23)) & (dist > 9)
lab, n = ndi.label(pico)
arvores = []
for i, (yy, xx) in enumerate(ndi.center_of_mass(pico, lab, range(1, n + 1))):
    rpx = dist[int(yy), int(xx)]
    arvores.append({"x": round(px2m(xx, yy)[0], 2), "y": round(px2m(xx, yy)[1], 2), "raio": round(rpx * ESCALA, 2)})
# árvores do contorno (fora do quarteirão): calçada externa
arv2 = ndi.binary_opening(arvore_px & ~quarteirao, iterations=2)
dist2 = ndi.distance_transform_edt(arv2)
pico2 = (dist2 == ndi.maximum_filter(dist2, size=23)) & (dist2 > 8)
lab2, n2 = ndi.label(pico2)
arvores_rua = []
for yy, xx in ndi.center_of_mass(pico2, lab2, range(1, n2 + 1)):
    arvores_rua.append({"x": round(px2m(xx, yy)[0], 2), "y": round(px2m(xx, yy)[1], 2), "raio": round(dist2[int(yy), int(xx)] * ESCALA, 2)})

# ---- pavimento (caminhos) dentro do quarteirão ----
pav = (pav_px | cinza_px) & quarteirao & ~camp
EXCL = [(150,100,420,330),(640,80,850,215),(1185,110,1350,290),(1290,285,1360,340),(1320,370,1400,440),(1340,450,1420,520),(1360,520,1440,600),(120,780,200,840)]
for (ex0,ey0,ex1,ey1) in EXCL: pav[ey0:ey1, ex0:ex1] = False
# tapa buracos das árvores sobre o caminho e sombras: fecha forte, abre leve
pav = ndi.binary_closing(pav, structure=np.ones((9, 9)))
pav = ndi.binary_opening(pav, structure=np.ones((7, 7)))
# remove manchas pequenas
lab, n = ndi.label(pav)
tam = ndi.sum(pav, lab, range(1, n + 1))
pav = np.isin(lab, [i + 1 for i, t in enumerate(tam) if t > 1500])
pav = ndi.binary_fill_holes(pav) & ~camp if False else pav

# ---- grade de células e contornos ----
def contornos(mask, tol=0.35):
    """Contornos de uma máscara em pixels → loops em metros (orientação: interior à esquerda)."""
    gm = grade(mask) > 0.5
    gh, gw = gm.shape
    # arestas de borda: entre célula dentro e fora; orientadas com interior à esquerda
    arestas = {}
    def add(p, q):
        arestas.setdefault(p, []).append(q)
    for y in range(gh):
        for x in range(gw):
            if not gm[y, x]: continue
            # vizinhos (imagem y cresce para baixo; usamos coordenadas de grade e convertemos depois)
            if y == 0 or not gm[y - 1, x]: add((x, y), (x + 1, y))          # topo: esquerda→direita
            if x == gw - 1 or not gm[y, x + 1]: add((x + 1, y), (x + 1, y + 1))  # direita: topo→baixo
            if y == gh - 1 or not gm[y + 1, x]: add((x + 1, y + 1), (x, y + 1))  # baixo: direita→esquerda
            if x == 0 or not gm[y, x - 1]: add((x, y + 1), (x, y))          # esquerda: baixo→topo
    loops = []
    usados = set()
    for p0 in list(arestas.keys()):
        for q0 in arestas[p0]:
            if (p0, q0) in usados: continue
            loop = [p0]; p, q = p0, q0; usados.add((p, q))
            while q != p0:
                loop.append(q)
                cands = [c for c in arestas.get(q, []) if (q, c) not in usados]
                if not cands: break
                if len(cands) == 1: nxt = cands[0]
                else:
                    # escolhe a curva mais à direita (mantém regiões separadas em pontos de toque diagonal)
                    dx, dy = q[0] - p[0], q[1] - p[1]
                    def ang(c):
                        ex, ey = c[0] - q[0], c[1] - q[1]
                        return math.atan2(dx * ey - dy * ex, dx * ex + dy * ey)
                    nxt = max(cands, key=ang)
                usados.add((q, nxt)); p, q = q, nxt
            if len(loop) >= 4: loops.append(loop)
    def dp(pts, tol):
        if len(pts) < 3: return pts
        a, b = np.array(pts[0]), np.array(pts[-1])
        ab = b - a; L = np.hypot(*ab)
        if L == 0: d = [np.hypot(*(np.array(p) - a)) for p in pts]
        else: d = [abs(ab[0] * (p[1] - a[1]) - ab[1] * (p[0] - a[0])) / L for p in pts]
        i = int(np.argmax(d))
        if d[i] > tol: return dp(pts[:i + 1], tol)[:-1] + dp(pts[i:], tol)
        return [pts[0], pts[-1]]
    saida = []
    for lp in loops:
        pts = [((x * CEL) - W * ESCALA / 2, -((y * CEL) - H * ESCALA / 2)) for x, y in lp]
        pts.append(pts[0])
        # DP fechado: divide em duas metades
        k = len(pts) // 2
        simp = dp(pts[:k + 1], tol)[:-1] + dp(pts[k:], tol)[:-1]
        if len(simp) >= 3:
            area = 0.5 * sum(simp[i][0] * simp[(i + 1) % len(simp)][1] - simp[(i + 1) % len(simp)][0] * simp[i][1] for i in range(len(simp)))
            saida.append({"pts": [(round(x, 2), round(y, 2)) for x, y in simp], "area": round(area, 1)})
    return saida

pav_loops = contornos(pav)

# ---- textura do campão (recorte, fora do polígono preenchido pelo vizinho mais próximo) ----
ys, xs = np.where(camp)
bx0, bx1, by0, by1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
rec = np.asarray(im)[by0:by1, bx0:bx1].copy()
mrec = camp[by0:by1, bx0:bx1]
idx = ndi.distance_transform_edt(~mrec, return_distances=False, return_indices=True)
rec = rec[idx[0], idx[1]]
Image.fromarray(rec).resize((2048, int(2048 * (by1 - by0) / (bx1 - bx0))), Image.LANCZOS).save(os.path.join(GER, "campao_textura.png"))
tex_box = [px2m(bx0, by1)[0], px2m(bx0, by1)[1], px2m(bx1, by0)[0], px2m(bx1, by0)[1]]  # xmin ymin xmax ymax

# ---- debug ----
dbg = np.asarray(im).copy()
dbg[camp] = (dbg[camp] * 0.4 + np.array([0, 255, 0]) * 0.6).astype(np.uint8)
dbg[pav] = (dbg[pav] * 0.4 + np.array([255, 0, 255]) * 0.6).astype(np.uint8)
dbg[arv] = (dbg[arv] * 0.5 + np.array([0, 0, 255]) * 0.5).astype(np.uint8)
dim = Image.fromarray(dbg); dr = ImageDraw.Draw(dim)
for a in arvores + arvores_rua:
    x = a["x"] / ESCALA + CX; y = -a["y"] / ESCALA + CY; rr = a["raio"] / ESCALA
    dr.ellipse([x - rr, y - rr, x + rr, y + rr], outline=(255, 255, 0), width=2)
for lp in pav_loops:
    pts = [(x / ESCALA + CX, -y / ESCALA + CY) for x, y in lp["pts"]]
    dr.line(pts + [pts[0]], fill=(255, 255, 255), width=2)
pts = [(x / ESCALA + CX, -y / ESCALA + CY) for x, y in campao_poly]
dr.line(pts + [pts[0]], fill=(255, 0, 0), width=3)
dr.rectangle([X0, Y0, X1, Y1], outline=(0, 255, 255), width=2)
dim.save(os.path.join(GER, "debug_segmentacao.png"))

json.dump({
    "escala_m_por_px": ESCALA, "largura_m": W * ESCALA, "altura_m": H * ESCALA,
    "quarteirao_px": [X0, Y0, X1, Y1],
    "quarteirao_m": [px2m(X0, Y1)[0], px2m(X0, Y1)[1], px2m(X1, Y0)[0], px2m(X1, Y0)[1]],
    "campao": [(round(x, 2), round(y, 2)) for x, y in campao_poly],
    "campao_textura_box": [round(v, 2) for v in tex_box],
    "pavimento": pav_loops,
    "arvores": arvores, "arvores_rua": arvores_rua,
}, open(os.path.join(GER, "layout.json"), "w"), indent=1)
print("campão: centro px", round(cx), round(cy), "| raio médio", round(rad.mean() * ESCALA, 1), "m")
print("pavimento: loops", len(pav_loops), "| árvores praça", len(arvores), "| árvores rua", len(arvores_rua))
print("quarteirão (m):", [round(v, 1) for v in [px2m(X0, Y1)[0], px2m(X0, Y1)[1], px2m(X1, Y0)[0], px2m(X1, Y0)[1]]])

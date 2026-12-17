# Planta viária proposta da Reelo City (07/10/2026, Eduardo: "redesenhar os acessos das ruas da cidade, os acessos entre as
# regiões... reelo city precisa parecer uma cidade de verdade"). Gera duas imagens 2D vistas de cima, na mesma escala:
#   planta_hoje.png     — como está (limites reais dos bairros + asfalto da cena, tools/trafego/asfalto.bin)
#   planta_proposta.png — proposta: bairros em 2 fileiras x 3 colunas com corredores de avenida de 40 m, Avenida Central
#                          leste-oeste, 2 avenidas norte-sul, perimetral, rotatórias nos cruzamentos das avenidas, e cada rua
#                          interna que chega na borda de um bairro ligada à avenida ao lado.
# Vila fica no lugar (morro + lago ao sul). Mundo Unity: x = leste, z = norte. 1 px = 0,5 m.
import json, math, os
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw, ImageFont
PASTA = os.path.dirname(os.path.abspath(__file__))
G = json.load(open(os.path.join(PASTA, "asfalto.json")))
NX, NZ, X0, Z0 = G["nx"], G["nz"], G["x0"], G["z0"]
RAW = np.fromfile(os.path.join(PASTA, "asfalto.bin"), dtype=np.uint8, count=NX * NZ).reshape(NZ, NX).astype(bool)
# limites reais (Unity, 07/10): x0, x1, z0, z1
HOJE = {"Vila": (-95, 90, -110, 74), "Laje Nova": (-180, 160, 175, 406), "Centro": (172, 508, 180, 506),
        "Arena": (199, 542, -105, 168), "Praça do Vento": (547, 925, 23, 279), "Parque Solto": (540, 932, 293, 585)}
COR_BAIRRO = {"Vila": (196, 150, 110), "Laje Nova": (205, 160, 120), "Centro": (214, 196, 160), "Arena": (222, 190, 150),
              "Praça do Vento": (214, 170, 140), "Parque Solto": (150, 175, 120)}
# ---- proposta: corredores de 40 m (pista dupla 2 x 7 m + canteiro 4 m + calçadas 2 x 5 m + recuo)
CORR = 40.0
AV_A = 180.0                                    # Av. Oeste (N-S): entre Vila/Laje e Arena/Centro
COL_M = AV_A + CORR / 2                         # 200: começa a coluna do meio
AV_B = 542.0 + CORR / 2                         # 562: Av. Leste (N-S): entre Arena/Centro e Praça/Parque
COL_L = AV_B + CORR / 2                         # 582
TOPO_SUL = 168.0                                # topo da fileira sul (Arena fica onde está)
AV_C = TOPO_SUL + CORR / 2                      # 188: Avenida Central (L-O), a cidade toda
LIN_N = AV_C + CORR / 2                         # 208: começa a fileira norte
def nova(n):
    x0, x1, z0, z1 = HOJE[n]; w, h = x1 - x0, z1 - z0
    if n == "Vila": return (x0, x1, z0, z1)
    if n == "Arena": return (x0, x1, z0, z1)
    if n == "Laje Nova": return (x0, x1, LIN_N, LIN_N + h)
    if n == "Centro": c = (COL_M + 542.0) / 2; return (c - w / 2, c + w / 2, LIN_N, LIN_N + h)
    if n == "Praça do Vento": return (COL_L, COL_L + w, TOPO_SUL - h, TOPO_SUL)
    if n == "Parque Solto": return (COL_L, COL_L + w, LIN_N, LIN_N + h)
PROP = {n: nova(n) for n in HOJE}
NORTE = max(r[3] for r in PROP.values()) + CORR / 2 + 5         # perimetral norte
LESTE = max(r[1] for r in PROP.values()) + CORR / 2 + 5         # perimetral leste
SUL = min(PROP["Arena"][2], PROP["Praça do Vento"][2]) - CORR / 2 - 5
OESTE = PROP["Laje Nova"][0] - CORR / 2 - 5
# janela da imagem
WX0, WX1, WZ0, WZ1 = OESTE - 60, LESTE + 60, -175.0, NORTE + 60
ESC = 2.0                                                        # px por metro
W, H_MAPA = int((WX1 - WX0) * ESC), int((WZ1 - WZ0) * ESC); FAIXA_LEG = 300; H = H_MAPA + FAIXA_LEG
def px(x, z): return ((x - WX0) * ESC, (WZ1 - z) * ESC)
try:
    F_G = ImageFont.truetype("arialbd.ttf", 40); F_M = ImageFont.truetype("arialbd.ttf", 26); F_P = ImageFont.truetype("arial.ttf", 22)
except OSError:
    F_G = F_M = F_P = ImageFont.load_default()
GRAMA, ASF, CALC, FAIXA, AMAR, CANT = (112, 128, 70), (58, 60, 64), (196, 190, 178), (235, 235, 230), (236, 196, 40), (96, 140, 70)

def fundo():
    rng = np.random.default_rng(3); a = np.zeros((H, W, 3), np.uint8); a[:] = GRAMA
    ruido = rng.normal(0, 7, (H // 8 + 1, W // 8 + 1)); ruido = np.kron(ruido, np.ones((8, 8)))[:H, :W]
    ruido[H_MAPA:] = 0
    a = np.clip(a + ruido[..., None], 0, 255).astype(np.uint8)
    im = Image.fromarray(a); d = ImageDraw.Draw(im)
    # lago e morro ao sul da Vila (como na cena)
    d.ellipse([px(-223, -148), px(33, -323)][0] + px(33, -323), fill=(70, 120, 160))
    return im, d

def bairro(d, n, r, ruas_de=None, desloc=(0, 0)):
    x0, x1, z0, z1 = r
    d.rectangle([px(x0, z1), px(x1, z0)], fill=COR_BAIRRO[n], outline=(120, 100, 80), width=2)
    # ruas internas (asfalto real da cena, deslocado com o bairro)
    if ruas_de is not None:
        hx0, hx1, hz0, hz1 = HOJE[n]
        i0, i1 = int((hx0 - X0)), int((hx1 - X0)); j0, j1 = int((hz0 - Z0)), int((hz1 - Z0))
        sub = RAW[max(0, j0):j1, max(0, i0):i1]
        for (j, i) in zip(*np.nonzero(sub)):
            x = X0 + max(0, i0) + i + desloc[0]; z = Z0 + max(0, j0) + j + desloc[1]
            a, b = px(x, z + 1); d.rectangle([a, b, a + ESC, b + ESC], fill=ASF)
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    t = n.upper(); bb = d.textbbox((0, 0), t, font=F_G); p = px(cx, cz)
    d.rectangle([p[0] - (bb[2] - bb[0]) / 2 - 12, p[1] - 30, p[0] + (bb[2] - bb[0]) / 2 + 12, p[1] + 30], fill=(255, 255, 255, 200))
    d.text((p[0] - (bb[2] - bb[0]) / 2, p[1] - 24), t, fill=(40, 40, 40), font=F_G)

REDE = {"vias": [], "rotatorias": [], "semaforos": []}; GRAVAR = False
def via(d, pts, larg, dupla=False, nome=None):
    if GRAVAR: REDE["vias"].append({"pts": [list(map(float, p)) for p in pts], "larg": larg, "dupla": dupla, "nome": nome or ""})
    _via(d, pts, larg, dupla, nome)
def _via(d, pts, larg, dupla=False, nome=None):
    """pista com calçadas: larg = largura do asfalto; dupla = canteiro central com árvores e 2 faixas por sentido"""
    P = [px(*p) for p in pts]
    d.line(P, fill=CALC, width=int((larg + 10) * ESC), joint="curve")
    d.line(P, fill=ASF, width=int(larg * ESC), joint="curve")
    if dupla:
        d.line(P, fill=CANT, width=int(4 * ESC), joint="curve")
        for a, b in zip(pts[:-1], pts[1:]):
            L = math.dist(a, b); n = int(L // 14)
            if L < 0.01: continue
            for k in range(1, n):
                t = k / n; x, z = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t; q = px(x, z)
                d.ellipse([q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5], fill=(50, 105, 45))
            # tracejado das faixas (uma de cada lado do canteiro)
            ux, uz = (b[0] - a[0]) / L, (b[1] - a[1]) / L; nx, nz = -uz, ux
            for off in (-5.5, 5.5):
                s = 3.0
                while s < L - 3:
                    p1 = px(a[0] + ux * s + nx * off, a[1] + uz * s + nz * off); p2 = px(a[0] + ux * (s + 3) + nx * off, a[1] + uz * (s + 3) + nz * off)
                    d.line([p1, p2], fill=FAIXA, width=2); s += 9
    else:
        for a, b in zip(pts[:-1], pts[1:]):
            L = math.dist(a, b)
            if L < 0.01: continue
            ux, uz = (b[0] - a[0]) / L, (b[1] - a[1]) / L; s = 2.0
            while s < L - 2:
                d.line([px(a[0] + ux * s, a[1] + uz * s), px(a[0] + ux * (s + 3), a[1] + uz * (s + 3))], fill=AMAR, width=2); s += 7
    if nome:
        a, b = pts[len(pts) // 2 - 1], pts[len(pts) // 2]; m = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); q = px(*m)
        horiz = abs(b[0] - a[0]) >= abs(b[1] - a[1])
        if horiz:
            bb = d.textbbox((0, 0), nome, font=F_M); d.text((q[0] - (bb[2] - bb[0]) / 2, q[1] - (larg + 10) * ESC / 2 - 34), nome, fill=(255, 255, 255), font=F_M, stroke_width=3, stroke_fill=(30, 30, 30))
        else:
            tmp = Image.new("RGBA", (900, 50), (0, 0, 0, 0)); td = ImageDraw.Draw(tmp)
            td.text((5, 5), nome, fill=(255, 255, 255), font=F_M, stroke_width=3, stroke_fill=(30, 30, 30))
            tmp = tmp.rotate(90, expand=True); IM.paste(tmp, (int(q[0] + (larg + 10) * ESC / 2 + 6), int(q[1] - 450)), tmp)

def rotatoria(d, c, r=24):
    if GRAVAR: REDE["rotatorias"].append({"c": list(map(float, c)), "r": r})
    p = px(*c); R = r * ESC
    d.ellipse([p[0] - R - 10, p[1] - R - 10, p[0] + R + 10, p[1] + R + 10], fill=CALC)
    d.ellipse([p[0] - R, p[1] - R, p[0] + R, p[1] + R], fill=ASF)
    ri = (r - 9) * ESC; d.ellipse([p[0] - ri, p[1] - ri, p[0] + ri, p[1] + ri], fill=CANT, outline=(240, 240, 240), width=3)
    d.ellipse([p[0] - 10, p[1] - 10, p[0] + 10, p[1] + 10], fill=(50, 105, 45))

def semaforo(d, c):
    if GRAVAR: REDE["semaforos"].append(list(map(float, c)))
    p = px(*c); d.ellipse([p[0] - 7, p[1] - 7, p[0] + 7, p[1] + 7], fill=(220, 40, 30), outline=(20, 20, 20), width=2)

def legenda(d, titulo, itens):
    x, y = 30, H_MAPA + 18; d.rectangle([0, H_MAPA, W, H], fill=(250, 248, 242)); d.line([(0, H_MAPA), (W, H_MAPA)], fill=(80, 80, 80), width=3)
    d.text((x, y), titulo, fill=(30, 30, 30), font=F_G); y += 62
    for cor, txt in itens:
        d.rectangle([x, y + 4, x + 46, y + 26], fill=cor, outline=(60, 60, 60)); d.text((x + 60, y), txt, fill=(30, 30, 30), font=F_P); y += 38
    # escala e norte
    sx, sy = W - 360, H - 70; d.rectangle([sx - 20, sy - 50, W - 20, H - 20], fill=(250, 248, 242), outline=(80, 80, 80))
    d.line([(sx, sy), (sx + 100 * ESC, sy)], fill=(30, 30, 30), width=6); d.text((sx, sy - 40), "100 m", fill=(30, 30, 30), font=F_P)
    d.polygon([(W - 60, sy - 34), (W - 75, sy + 6), (W - 45, sy + 6)], fill=(30, 30, 30)); d.text((W - 68, sy + 8), "N", fill=(30, 30, 30), font=F_P)

# ================= HOJE
IM, D = fundo()
for n, r in HOJE.items(): bairro(D, n, r, ruas_de=True)
# ligações de hoje: asfalto fora dos bairros
mask_fora = RAW.copy()
for r in HOJE.values():
    mask_fora[int(r[2] - Z0):int(r[3] - Z0), int(r[0] - X0):int(r[1] - X0)] = False
for (j, i) in zip(*np.nonzero(mask_fora)):
    a, b = px(X0 + i, Z0 + j + 1); D.rectangle([a, b, a + ESC, b + ESC], fill=(150, 60, 60))
legenda(D, "Reelo City — HOJE", [((150, 60, 60), "Ligações entre bairros (tocos de rua de 9 m, cotovelos, becos sem saída)"),
                                  (ASF, "Ruas dentro dos bairros (asfalto real da cena)"),
                                  ((214, 196, 160), "Bairros (limites reais medidos no Unity)")])
IM.save(os.path.join(PASTA, "planta_hoje.png"))

# ================= PROPOSTA
IM, D = fundo(); GRAVAR = True
# 1) bairros no novo lugar (com as ruas internas deslocadas junto)
for n, r in PROP.items():
    h = HOJE[n]; bairro(D, n, r, ruas_de=True, desloc=(r[0] - h[0], r[2] - h[2]))
# 2) eixos: perimetral (cantos arredondados), Avenida Central, Av. Oeste, Av. Leste
def canto(c, r, a0, a1, n=8): return [(c[0] + r * math.cos(math.radians(a0 + (a1 - a0) * k / n)), c[1] + r * math.sin(math.radians(a0 + (a1 - a0) * k / n))) for k in range(n + 1)]
R = 40
peri = ([(OESTE + R, 70)] + canto((OESTE + R, 70 + R), R, 270, 180) + canto((OESTE + R, NORTE - R), R, 180, 90) + canto((LESTE - R, NORTE - R), R, 90, 0)
        + canto((LESTE - R, SUL + R), R, 0, -90) + [(PROP["Arena"][0] - 20, SUL)])
via(D, peri, 14, dupla=True, nome="Avenida Perimetral")
# ligação da perimetral oeste à Vila: desce até a avenida da Vila
via(D, [(OESTE + R, 70), (-95, 70)], 14, dupla=True)
via(D, [(PROP["Arena"][0] - 20, SUL), (AV_A, SUL + 20)], 14, dupla=True)
via(D, [(OESTE, AV_C), (LESTE, AV_C)], 14, dupla=True, nome="Avenida Central Reelo")
via(D, [(AV_A, SUL + 20), (AV_A, NORTE)], 14, dupla=True, nome="Av. Oeste")
via(D, [(AV_B, SUL), (AV_B, NORTE)], 14, dupla=True, nome="Av. Leste")
# avenida da Vila (hoje termina no nada) seguindo até a Av. Oeste
via(D, [(-95, 70), (AV_A, 70)], 9, nome="Rua da Vila (prolongada)")
# 3) ruas internas que chegam na borda do bairro -> ligação até a via ao lado
VIAS_X = [OESTE, AV_A, AV_B, LESTE]; VIAS_Z = [SUL, AV_C, NORTE, 70.0]
lig = 0; sinais = []
for n, r in PROP.items():
    h = HOJE[n]; dx, dz = r[0] - h[0], r[2] - h[2]
    sub = RAW[int(h[2] - Z0):int(h[3] - Z0), int(h[0] - X0):int(h[1] - X0)]
    for lado in ("O", "L", "S", "N"):
        if lado in "OL":
            col = 2 if lado == "O" else sub.shape[1] - 3
            faixa_b = sub[:, max(0, col - 2):col + 3].any(axis=1)
        else:
            row = 2 if lado == "S" else sub.shape[0] - 3
            faixa_b = sub[max(0, row - 2):row + 3, :].any(axis=0)
        rot, nn = ndimage.label(faixa_b)
        for k in range(1, nn + 1):
            idx = np.nonzero(rot == k)[0]
            if len(idx) < 6 or len(idx) > 40: continue                   # só ruas (6 a 40 m), não a borda inteira
            m = (idx[0] + idx[-1]) / 2
            if lado in "OL":
                z = h[2] + m + dz; xb = r[0] if lado == "O" else r[1]
                alvo = min((x for x in VIAS_X if (x < xb if lado == "O" else x > xb)), key=lambda x: abs(x - xb), default=None)
                if alvo is None or abs(alvo - xb) > 80: continue
                via(D, [(xb, z), (alvo, z)], 9); sinais.append((alvo + (8 if lado == "O" else -8), z)); lig += 1
            else:
                x = h[0] + m + dx; zb = r[2] if lado == "S" else r[3]
                alvo = min((z for z in VIAS_Z if (z < zb if lado == "S" else z > zb)), key=lambda z: abs(z - zb), default=None)
                if alvo is None or abs(alvo - zb) > 80: continue
                via(D, [(x, zb), (x, alvo)], 9); sinais.append((x, alvo + (8 if lado == "S" else -8))); lig += 1
A_, C_, P_, L_ = PROP["Arena"], PROP["Centro"], PROP["Parque Solto"], PROP["Laje Nova"]
dzL = L_[2] - HOJE["Laje Nova"][2]
MANUAIS = [  # (pontos, semáforo na ponta)
    ([(A_[0] + 12, (A_[2] + A_[3]) / 2), (AV_A, (A_[2] + A_[3]) / 2)], (AV_A + 8, (A_[2] + A_[3]) / 2)),       # anel da Arena -> Av. Oeste
    ([(A_[1] - 12, (A_[2] + A_[3]) / 2), (AV_B, (A_[2] + A_[3]) / 2)], (AV_B - 8, (A_[2] + A_[3]) / 2)),       # anel da Arena -> Av. Leste
    ([((A_[0] + A_[1]) / 2, A_[2] + 12), ((A_[0] + A_[1]) / 2, SUL)], ((A_[0] + A_[1]) / 2, SUL + 8)),        # anel da Arena -> Perimetral sul
    ([((C_[0] + C_[1]) / 2, C_[3]), ((C_[0] + C_[1]) / 2, NORTE)], ((C_[0] + C_[1]) / 2, NORTE - 8)),          # Av. Central do Centro -> Perimetral norte
    ([(P_[0] + 12, P_[2] + 0.35 * (P_[3] - P_[2])), (AV_B, P_[2] + 0.35 * (P_[3] - P_[2]))], (AV_B + 8, P_[2] + 0.35 * (P_[3] - P_[2]))),
    ([(P_[0] + 12, P_[2] + 0.75 * (P_[3] - P_[2])), (AV_B, P_[2] + 0.75 * (P_[3] - P_[2]))], (AV_B + 8, P_[2] + 0.75 * (P_[3] - P_[2]))),
    ([(116, 231 + dzL), (AV_A, 231 + dzL)], (AV_A - 8, 231 + dzL)),                                              # Laje: Rua Baixa -> Av. Oeste
    ([(-137, 231 + dzL), (OESTE, 231 + dzL)], (OESTE + 8, 231 + dzL)),                                           # Laje: Rua Baixa -> Perimetral oeste
    ([(97, 364 + dzL), (97, NORTE)], (97, NORTE - 8)),                                                             # Laje: Rua Alta -> Perimetral norte
]
for pts, sg in MANUAIS: via(D, pts, 9); sinais.append(sg); lig += 1
# 4) rotatórias nos cruzamentos das avenidas e semáforos nas entradas dos bairros
for c in ((AV_A, AV_C), (AV_B, AV_C), (AV_A, 70.0)): rotatoria(D, c)
for c in ((AV_A, NORTE), (AV_B, NORTE), (AV_B, SUL), (OESTE, AV_C), (LESTE, AV_C)): rotatoria(D, c, 20)
for s in sinais: semaforo(D, s)
legenda(D, "Reelo City — PROPOSTA de malha viária", [
    (CANT, "Avenidas de pista dupla (2 faixas por sentido, canteiro com árvores, corredor de 40 m)"),
    (ASF, "Ruas dos bairros (as de hoje) + ligações novas até a avenida ao lado (%d)" % lig),
    ((220, 40, 30), "Semáforo onde a rua do bairro encontra a avenida"),
    ((240, 240, 240), "Rotatória nos cruzamentos de avenidas"),
    ((214, 196, 160), "Bairros: Vila e Arena ficam; os outros andam para abrir os corredores")])
try: IM.save(os.path.join(PASTA, "planta_proposta.png"))
except OSError: print("planta_proposta.png aberta em outro programa; não regravei")
print("hoje e proposta salvas;", lig, "ligações; deslocamentos (x, z) em m:", {n: (round(PROP[n][0] - HOJE[n][0]), round(PROP[n][2] - HOJE[n][2])) for n in HOJE})
print("perimetral: oeste %.0f leste %.0f sul %.0f norte %.0f | Av. Oeste x=%.0f, Av. Leste x=%.0f, Av. Central z=%.0f" % (OESTE, LESTE, SUL, NORTE, AV_A, AV_B, AV_C))

REDE["bairros_novos"] = {n: list(r) for n, r in PROP.items()}; REDE["bairros_hoje"] = {n: list(r) for n, r in HOJE.items()}
REDE["eixos"] = {"oeste": OESTE, "leste": LESTE, "sul": SUL, "norte": NORTE, "av_oeste": AV_A, "av_leste": AV_B, "av_central": AV_C}
os.makedirs(os.path.join(PASTA, "..", "malha"), exist_ok=True)
json.dump(REDE, open(os.path.join(PASTA, "..", "malha", "rede.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("rede:", len(REDE["vias"]), "vias,", len(REDE["rotatorias"]), "rotatórias,", len(REDE["semaforos"]), "semáforos")

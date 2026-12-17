# Rotas do trânsito pelo mapa todo (06/10/2026, Eduardo: "quero esses carros circulando pelo mapa").
# Entrada: tools/trafego/asfalto.bin (grade de 1 m do asfalto da cena ReeloCity, por raio de cima: tools/ue/rs/raster_asfalto.cs).
# 1) limpa a máscara (fecha frestas, tira pedaços soltos); 2) eixo das ruas = esqueleto da máscara; largura = 2 x distância
#    até a borda; 3) grafo (cruzamentos = nós, trechos = arestas), tira os "tocos" de esquina; só trechos de mão dupla
#    (largura >= 6,5 m); 4) percursos: passeios pelo grafo sem voltar, virando nos cruzamentos (até ~120°), juntando os
#    trechos com curva de Bézier no cruzamento; 5) faixa da direita (mão inglesa não: Brasil = direita), a 1/4 da largura do
#    eixo; velocidade máxima pela curvatura (a lateral 2,2 m/s²) e pela largura; altura pela grade.
# A Laje Nova fica de fora (tem as rotas próprias, feitas da planta, com rampa e ruas em níveis).
# Saída: Assets/PipaVerse/Resources/Trafego/rotas_cidade.json (mesmo formato de rotas_laje_nova.json) + previa_rotas.png
import json, math, random, os
import numpy as np
from scipy import ndimage
from skimage.morphology import skeletonize, remove_small_objects
PASTA = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(PASTA, "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Resources", "Trafego", "rotas_cidade.json")
G = json.load(open(os.path.join(PASTA, "asfalto.json")))
NX, NZ, X0, Z0, PASSO = G["nx"], G["nz"], G["x0"], G["z0"], G["passo"]
raw = np.fromfile(os.path.join(PASTA, "asfalto.bin"), dtype=np.uint8, count=NX * NZ).reshape(NZ, NX)
ALT = np.fromfile(os.path.join(PASTA, "asfalto.bin"), dtype=np.float32, offset=NX * NZ).reshape(NZ, NX)
LAJE = (-185.0, 165.0, 203.0, 458.0)                     # 07/10: Laje Nova +33 z (malha viária)                     # x0, x1, z0, z1 (mundo): Laje Nova fora
rng = random.Random(7)

def mundo(i, j): return (X0 + (i + 0.5) * PASSO, Z0 + (j + 0.5) * PASSO)
def celula(x, z): return int((x - X0) / PASSO), int((z - Z0) / PASSO)

# ---- 1) máscara
m = raw.astype(bool)
jj, ii = np.mgrid[0:NZ, 0:NX]; xs = X0 + (ii + 0.5) * PASSO; zs = Z0 + (jj + 0.5) * PASSO
m &= ~((xs > LAJE[0]) & (xs < LAJE[1]) & (zs > LAJE[2]) & (zs < LAJE[3]))
m = ndimage.binary_closing(m, iterations=2)
m = ndimage.binary_fill_holes(m) & ndimage.binary_dilation(m, iterations=3)          # buracos pequenos (bueiro, faixa)
m = remove_small_objects(m, max_size=300)
DT = ndimage.distance_transform_edt(m) * PASSO                                        # meia largura
# ---- 2) esqueleto
sk = skeletonize(m)
viz = ndimage.convolve(sk.astype(np.uint8), np.ones((3, 3), np.uint8), mode="constant") - sk
grau = np.where(sk, viz, 0)
# ---- 3) grafo: nós = pontas (grau 1) e cruzamentos (grau >= 3, agrupados)
no_px = sk & (grau != 2)
rot, nn = ndimage.label(no_px, structure=np.ones((3, 3)))
centro_no = ndimage.center_of_mass(no_px, rot, range(1, nn + 1))
NOS = {k + 1: (mundo(c[1], c[0])) for k, c in enumerate(centro_no)}
VIZ8 = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]
visit = np.zeros_like(sk, bool); ARESTAS = []
for (j, i) in zip(*np.nonzero(no_px)):
    a = rot[j, i]
    for dj, di in VIZ8:
        y, x = j + dj, i + di
        if not (0 <= y < NZ and 0 <= x < NX) or not sk[y, x] or no_px[y, x] or visit[y, x]: continue
        cam = [(j, i), (y, x)]; visit[y, x] = True; py, px = y, x; fim = None
        while True:
            prox = None
            for dj2, di2 in VIZ8:
                y2, x2 = py + dj2, px + di2
                if not (0 <= y2 < NZ and 0 <= x2 < NX) or not sk[y2, x2] or (y2, x2) == cam[-2]: continue
                if no_px[y2, x2] and rot[y2, x2] != a or (no_px[y2, x2] and len(cam) > 3): fim = rot[y2, x2]; cam.append((y2, x2)); break
                if not visit[y2, x2] and not no_px[y2, x2]: prox = (y2, x2); break
            if fim is not None or prox is None: break
            visit[prox] = True; cam.append(prox); py, px = prox
        if fim is None: continue
        pts = [mundo(c[1], c[0]) for c in cam]
        larg = 2 * float(np.median([DT[c] for c in cam]))
        comp = sum(math.dist(p, q) for p, q in zip(pts[:-1], pts[1:]))
        ARESTAS.append({"a": a, "b": fim, "pts": pts, "larg": larg, "comp": comp})
# tocos: aresta que termina em ponta (grau 1) e é curta (canto de cruzamento) sai, 2 passadas
for _ in range(2):
    gr = {}
    for e in ARESTAS: gr[e["a"]] = gr.get(e["a"], 0) + 1; gr[e["b"]] = gr.get(e["b"], 0) + 1
    ARESTAS = [e for e in ARESTAS if not ((gr[e["a"]] == 1 or gr[e["b"]] == 1) and e["comp"] < max(14.0, e["larg"] * 1.5))]
LACOS = [e["pts"] for e in ARESTAS if e["a"] == e["b"] and e["larg"] >= 6.5 and e["comp"] > 80]
ARESTAS = [e for e in ARESTAS if e["larg"] >= 6.5 and e["a"] != e["b"]]
# anéis sem nenhum cruzamento (Parque): o esqueleto é um ciclo só; percorre pixel a pixel
comp_sk, ncomp = ndimage.label(sk, structure=np.ones((3, 3)))
for c in range(1, ncomp + 1):
    px_c = np.argwhere(comp_sk == c)
    if len(px_c) < 150 or no_px[comp_sk == c].any(): continue
    ordem_px = [tuple(px_c[0])]; vistos = {ordem_px[0]}
    while True:
        y, x = ordem_px[-1]; prox = None
        for dj, di in VIZ8:
            q = (y + dj, x + di)
            if 0 <= q[0] < NZ and 0 <= q[1] < NX and sk[q] and q not in vistos: prox = q; break
        if prox is None: break
        ordem_px.append(prox); vistos.add(prox)
    if 2 * float(np.median([DT[q] for q in ordem_px])) >= 6.5: LACOS.append([mundo(q[1], q[0]) for q in ordem_px])
print("laços (anéis):", len(LACOS))
print("grafo:", len(NOS), "nós,", len(ARESTAS), "trechos de mão dupla, %.1f km de rua" % (sum(e["comp"] for e in ARESTAS) / 1000))

def rdp(p, tol):
    if len(p) < 3: return p
    a, b = np.array(p[0]), np.array(p[-1]); ab = b - a; L = np.linalg.norm(ab) or 1e-9
    d = [abs(ab[0] * (q[1] - a[1]) - ab[1] * (q[0] - a[0])) / L for q in p[1:-1]]; k = int(np.argmax(d)) + 1
    return rdp(p[:k + 1], tol)[:-1] + rdp(p[k:], tol) if d[k - 1] > tol else [p[0], p[-1]]
for e in ARESTAS: e["s"] = rdp(e["pts"], 0.8)
ADJ = {}
for k, e in enumerate(ARESTAS): ADJ.setdefault(e["a"], []).append((k, +1)); ADJ.setdefault(e["b"], []).append((k, -1))
def pontos(k, sentido): return ARESTAS[k]["s"] if sentido > 0 else ARESTAS[k]["s"][::-1]
def rumo(p, q): return math.atan2(q[0] - p[0], q[1] - p[1])

# ---- 4) percursos
def passeio(k0, s0, alvo):
    seq = [(k0, s0)]; comp = ARESTAS[k0]["comp"]; usados = {k0}
    while comp < alvo:
        k, s = seq[-1]; no = ARESTAS[k]["b"] if s > 0 else ARESTAS[k]["a"]; p = pontos(k, s)
        r0 = rumo(p[-2], p[-1]); ops = []
        for k2, s2 in ADJ.get(no, []):
            if k2 == k or k2 in usados: continue
            q = pontos(k2, s2); vira = (rumo(q[0], q[1]) - r0 + math.pi) % (2 * math.pi) - math.pi
            if abs(vira) < math.radians(125): ops.append((k2, s2, vira))
        if not ops: break
        k2, s2, _ = rng.choice(ops); seq.append((k2, s2)); usados.add(k2); comp += ARESTAS[k2]["comp"]
    return seq

def bezier(a, c, b, n=8): return [((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * b[0], (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * b[1]) for t in (i / n for i in range(1, n))]
def cortar(p, d, do_fim):
    q = p[::-1] if do_fim else p[:]; acc = 0.0
    for i in range(len(q) - 1):
        L = math.dist(q[i], q[i + 1])
        if acc + L >= d:
            t = (d - acc) / L; pt = (q[i][0] + (q[i + 1][0] - q[i][0]) * t, q[i][1] + (q[i + 1][1] - q[i][1]) * t)
            r = [pt] + q[i + 1:]; return r[::-1] if do_fim else r
        acc += L
    return [q[-1]][::-1] if do_fim else [q[-1]]
def linha(seq):
    out = []
    for n, (k, s) in enumerate(seq):
        p = pontos(k, s); c = min(9.0, ARESTAS[k]["larg"] * 0.9)
        if n > 0: p = cortar(p, c, False)
        if n < len(seq) - 1: p = cortar(p, c, True)
        if n > 0:
            no = ARESTAS[seq[n - 1][0]]["b"] if seq[n - 1][1] > 0 else ARESTAS[seq[n - 1][0]]["a"]
            out += bezier(out[-1], NOS[no], p[0])
        out += p
    return out
def reamostrar(p, passo=1.0):
    r = [p[0]]; acc = 0.0
    for a, b in zip(p[:-1], p[1:]):
        L = math.dist(a, b); t = passo - acc
        while t <= L: r.append((a[0] + (b[0] - a[0]) * t / L, a[1] + (b[1] - a[1]) * t / L)); t += passo
        acc = (acc + L) % passo
    return r
def larg_em(x, z):
    i, j = celula(x, z); best = 0.0
    for dj in range(-6, 7):
        for di in range(-6, 7):
            y, xx = j + dj, i + di
            if 0 <= y < NZ and 0 <= xx < NX and sk[y, xx]: best = max(best, DT[y, xx])
    return 2 * best
def faixa(c):
    """centro da faixa da direita: eixo deslocado 1/4 da largura para a direita do sentido"""
    out = []
    for n in range(len(c)):
        a, b = c[max(0, n - 2)], c[min(len(c) - 1, n + 2)]
        dx, dz = b[0] - a[0], b[1] - a[1]; L = math.hypot(dx, dz) or 1e-9
        w = larg_em(*c[n]); off = min(3.5, max(1.6, w / 4))
        out.append((c[n][0] + dz / L * off, c[n][1] - dx / L * off))
    return out
def suavizar(p, it=3):
    for _ in range(it): p = [p[0]] + [((a[0] + 2 * b[0] + c[0]) / 4, (a[1] + 2 * b[1] + c[1]) / 4) for a, b, c in zip(p[:-2], p[1:-1], p[2:])] + [p[-1]]
    return p
def altura(x, z):
    i, j = celula(x, z); v = [ALT[y, xx] for y in range(j - 2, j + 3) for xx in range(i - 2, i + 3) if 0 <= y < NZ and 0 <= xx < NX and m[y, xx] and raw[y, xx]]
    return float(np.median(v)) if v else None
def vmax(p, n, larg):
    a, b, c = p[max(0, n - 4)], p[n], p[min(len(p) - 1, n + 4)]
    ab, bc, ca = math.dist(a, b), math.dist(b, c), math.dist(c, a)
    area2 = abs((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]))
    R = (ab * bc * ca) / (2 * area2) if area2 > 1e-6 else 1e9
    return min(11.0 if larg >= 9 else 8.0, math.sqrt(2.2 * R))

ROTAS = []; cobertas = set(); tent = 0
ordem = sorted(range(len(ARESTAS)), key=lambda k: -ARESTAS[k]["comp"])
while tent < 400 and len(ROTAS) < 48:
    tent += 1
    livres = [k for k in ordem if k not in cobertas and ARESTAS[k]["comp"] > 25]
    k0 = livres[0] if livres else rng.choice(ordem)
    seq = passeio(k0, rng.choice((1, -1)), rng.uniform(500, 900))
    if sum(ARESTAS[k]["comp"] for k, _ in seq) < 150: cobertas.add(k0); continue
    c = suavizar(reamostrar(linha(seq), 1.0)); f = suavizar(faixa(c), 2); f = reamostrar(f, 1.0)
    for a in (0, 1): f = f[3:-3]                                    # pontas: longe do meio do cruzamento
    fora = 0; P = []; V = []
    larg_min = min(ARESTAS[k]["larg"] for k, _ in seq)
    for n, (x, z) in enumerate(f):
        y = altura(x, z)
        if y is None: fora += 1; y = P[-2] if P else 0.0
        P += [round(x, 2), round(y, 2), round(z, 2)]; V.append(round(vmax(f, n, larg_min), 2))
    if fora > 0.03 * len(f): cobertas.add(k0); continue
    for k, _ in seq: cobertas.add(k)
    ROTAS.append({"nome": f"Cidade_{len(ROTAS) + 1:02d}", "p": P, "vmax": V, "largura_min": round(larg_min, 1), "comprimento": len(f)})
for n, lp in enumerate(LACOS):
    for sentido in (1, -1):
        c = reamostrar(rdp(lp if sentido > 0 else lp[::-1], 0.8) , 1.0); c = suavizar(c)
        f = reamostrar(suavizar(faixa(c), 2), 1.0); larg_min = min(larg_em(*q) for q in c[::10])
        P = []; V = []; fora = 0
        for k, (x, z) in enumerate(f):
            y = altura(x, z)
            if y is None: fora += 1; y = P[-2] if P else 0.0
            P += [round(x, 2), round(y, 2), round(z, 2)]; V.append(round(vmax(f, k, larg_min), 2))
        ROTAS.append({"nome": f"Anel_{n + 1}_{'h' if sentido > 0 else 'a'}", "p": P, "vmax": V, "largura_min": round(larg_min, 1), "comprimento": len(f), "laco": True})
        print("  anel", n + 1, "sentido", sentido, len(f), "m, fora do asfalto", fora)
print("rotas:", len(ROTAS), "| cobertura: %d de %d trechos" % (len(cobertas & set(range(len(ARESTAS)))), len(ARESTAS)))
for r in ROTAS: print(" ", r["nome"], r["comprimento"], "m, largura mín %.1f" % r["largura_min"])
# ---- cruzamentos (3+ ruas de mão dupla): centro, raio e cada braço (direção saindo do cruzamento, largura)
CRUZ = []
for no, lst in ADJ.items():
    if len(lst) < 3: continue
    cx, cz = NOS[no]; bracos = []
    for k, sgn in lst:
        p = pontos(k, sgn); alvo = None; acc = 0.0
        for a, b in zip(p[:-1], p[1:]):
            acc += math.dist(a, b)
            if acc >= 12.0: alvo = b; break
        alvo = alvo or p[-1]; dx, dz = alvo[0] - cx, alvo[1] - cz; L = math.hypot(dx, dz) or 1.0
        bracos.append({"dir": [round(dx / L, 4), round(dz / L, 4)], "larg": round(ARESTAS[k]["larg"], 2)})
    r = max(b["larg"] for b in bracos) / 2 + 1.5
    y = altura(cx, cz) or 0.0
    CRUZ.append({"c": [round(cx, 2), round(y, 2), round(cz, 2)], "r": round(r, 2), "bracos": bracos})
print("cruzamentos com semáforo:", len(CRUZ), "| braços:", sum(len(c["bracos"]) for c in CRUZ))
json.dump({"cruzamentos": CRUZ, "rotas": [dict({k: r[k] for k in ("nome", "p", "vmax")}, laco=r.get("laco", False)) for r in ROTAS], "largura": {r["nome"]: r["largura_min"] for r in ROTAS}},
          open(SAIDA, "w"))
# prévia de cima
try:
    from PIL import Image, ImageDraw
    esc = 2; im = Image.new("RGB", (NX * esc, NZ * esc), (40, 40, 40)); px = im.load()
    mm = np.flipud(m)
    img = np.zeros((NZ, NX, 3), np.uint8); img[mm] = (90, 90, 90); img[np.flipud(sk)] = (200, 200, 60)
    im = Image.fromarray(img).resize((NX * esc, NZ * esc), Image.NEAREST); d = ImageDraw.Draw(im)
    cores = [(255, 80, 80), (80, 200, 255), (120, 255, 120), (255, 160, 40), (220, 120, 255)]
    for n, r in enumerate(ROTAS):
        p = r["p"]; pts = [((p[3 * k] - X0) / PASSO * esc, (NZ - (p[3 * k + 2] - Z0) / PASSO) * esc) for k in range(len(p) // 3)]
        d.line(pts, fill=cores[n % len(cores)], width=2)
    im.save(os.path.join(PASTA, "previa_rotas.png")); print("prévia:", os.path.join(PASTA, "previa_rotas.png"))
except Exception as e: print("sem prévia:", e)

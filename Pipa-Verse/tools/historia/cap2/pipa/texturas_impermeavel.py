# 18/10/2026: texturas das PIPAS IMPERMEÁVEIS (loja; empinar na chuva). A forma não muda, só o material.
# Roda no Python comum (PIL + numpy), tudo procedural (sem baixar nada), e grava em cenarios/pipa_realista/tex_impermeavel:
#  (A) plástico liso: plastico_normal_<formato> (vincos finos em todas as direções + borda da fita adesiva),
#      plastico_borda_<formato> (R = fita adesiva na borda, sobre a linha; G = bolhinhas/rugas da fita; B = rugosidade)
#  (B) tecido de guarda-chuva: tecido_trama_cor / tecido_trama_altura (ladrilho sem emenda, trama tafetá 0,4 mm),
#      tecido_borda_<formato> (R = bainha dobrada 14 mm, G = linha da costura, B = costura das duas folhas no cruzamento),
#      tecido_normal_<formato> (degrau da bainha + pesponto afundando o pano), gotas_normal / gotas_mascara (variante molhada)
# Mapa (igual ao papel): u = (x + LARG/2 + 0,01) / (LARG + 0,02), v = z / (ALT + 0,02).
import numpy as np, math, os, runpy
from PIL import Image, ImageFilter

RAIZ = "D:/Pipa Verse/Pipa-Verse"
SAI = RAIZ + "/cenarios/pipa_realista/tex_impermeavel"
os.makedirs(SAI, exist_ok=True)
TP = runpy.run_path(RAIZ + "/tools/historia/cap2/pipa/texturas_pipa.py", run_name="modulo")
geometria, dist_seg, ruido, suave = TP["geometria"], TP["dist_seg"], TP["ruido"], TP["suave"]

def gravar(nome, arr, bits16=False):
    a = np.clip(arr, 0, 1)
    if bits16:
        Image.fromarray((a * 65535 + 0.5).astype(np.uint16)).save(f"{SAI}/{nome}.png")
    else:
        Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(f"{SAI}/{nome}.png")

def normal_de(h, forca, envolver=False):
    if envolver:
        gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2
    else:
        gy, gx = np.gradient(h)
    # linha 0 da imagem = topo (v = 1): para cima na imagem = +V
    n = np.dstack((-gx * forca, gy * forca, np.ones_like(h))); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5

def borrar(a, raio):
    k = np.arange(-int(raio * 3) - 1, int(raio * 3) + 2); g = np.exp(-(k / raio) ** 2 / 2); g /= g.sum()
    a = np.apply_along_axis(lambda l: np.convolve(l, g, "same"), 0, a.astype(np.float32))
    return np.apply_along_axis(lambda l: np.convolve(l, g, "same"), 1, a).astype(np.float32)

def malha(formato, N):
    ALT, LARG, CRUZ, cantos, varetas = geometria(formato)
    U0, UL, VLEN = -(LARG / 2 + 0.01), LARG + 0.02, ALT + 0.02
    v = (np.arange(N)[::-1, None] + 0.5) / N; u = (np.arange(N)[None, :] + 0.5) / N
    x = np.broadcast_to(U0 + u * UL, (N, N)).astype(np.float32); z = np.broadcast_to(v * VLEN, (N, N)).astype(np.float32)
    d = np.full((N, N), 9.0, np.float32); s = np.zeros((N, N), np.float32)
    for k in range(len(cantos)):
        a, b = cantos[k], cantos[(k + 1) % len(cantos)]
        dk, t = dist_seg(x, z, a, b)
        comp = math.hypot(b[0] - a[0], b[1] - a[1])
        perto = dk < d
        d = np.where(perto, dk, d); s = np.where(perto, t * comp + k * 0.37, s)   # s = posição ao longo da borda (m)
    return x, z, d, s, CRUZ, UL / N

# ------------------------------------------------------------------ (A) plástico liso
def vincos_plastico(N, sem):
    """Altura dos vincos de um plástico fino que foi dobrado e esticado: segmentos retos curtos em direções aleatórias
    (nunca paralelos entre si), em V raso, sumindo nas pontas; mais ondulação larga do esticamento."""
    r = np.random.default_rng(sem)
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
    h = np.zeros((N, N), np.float32)
    angs = r.permutation(np.linspace(0, math.pi, 22, endpoint=False)) + r.uniform(-0.05, 0.05, 22)
    for a in angs:
        cx, cy = r.uniform(0.05, 0.95, 2); comp = r.uniform(0.06, 0.32); larg = r.uniform(0.002, 0.005)
        dx, dy = math.cos(a), math.sin(a)
        ao_longo = (xx - cx) * dx + (yy - cy) * dy; ao_lado = -(xx - cx) * dy + (yy - cy) * dx
        fim = suave((comp / 2 - np.abs(ao_longo)) / (comp * 0.35))
        perfil = np.maximum(0, 1 - np.abs(ao_lado) / larg) ** 2                 # vinco raso e macio
        h += r.choice([-1, 1]) * r.uniform(0.15, 0.35) * perfil * fim
    h += 0.6 * (ruido(N, N, 380, 3, sem + 1) - 0.5) * 6 / N * 40               # ondulação larga
    h += 0.05 * (ruido(N, N, 24, 2, sem + 2) - 0.5)                              # micro-amassado
    return h

def plastico(formato, N=2048, sem=7):
    x, z, d, s, CRUZ, mpp = malha(formato, N)
    LF = 0.010                                                         # fita adesiva: 10 mm na frente, por cima da linha
    borda_fita = LF + 0.00025 * np.sin(s * 900) * 0                      # fita cortada reta
    fita = suave((borda_fita - d) / 0.0009)
    # rugas e bolhinhas de ar presas debaixo da fita (pequenas, irregulares)
    r = np.random.default_rng(sem + 11)
    bol = np.zeros((N, N), np.float32)
    ys, xs = np.nonzero((d < LF - 0.0015)[::7, ::7])
    if len(ys):
        idx = r.choice(len(ys), size=min(70, len(ys)), replace=False)
        for i in idx:
            cy, cx = ys[i] * 7, xs[i] * 7; rr = r.uniform(0.0004, 0.0011) / mpp
            y0, y1 = max(0, int(cy - rr - 2)), min(N, int(cy + rr + 3)); x0, x1 = max(0, int(cx - rr - 2)), min(N, int(cx + rr + 3))
            yy, xx = np.mgrid[y0:y1, x0:x1]
            q = np.clip(1 - ((yy - cy) ** 2 + (xx - cx) ** 2) / rr ** 2, 0, 1)
            bol[y0:y1, x0:x1] = np.maximum(bol[y0:y1, x0:x1], np.sqrt(q))
    bol *= fita
    h = vincos_plastico(N, sem) * 0.8
    h = h * (1 - 0.6 * fita)                                            # a fita alisa o plástico embaixo dela
    h += fita * 0.5 + bol * 0.2                                       # degrau da fita (0,05 mm) + bolhas
    gravar(f"plastico_normal_{formato}", normal_de(h, 9.0))
    rug = 0.10 + 0.03 * (ruido(N, N, 160, 3, sem + 5) - 0.5)            # plástico liso: rugosidade quase uniforme (sem manchas)
    rug = rug * (1 - fita) + 0.06 * fita
    gravar(f"plastico_borda_{formato}", np.dstack((fita, bol, np.clip(rug, 0, 1))))

# ------------------------------------------------------------------ (B) tecido de guarda-chuva
FIOS = 20                     # fios por ladrilho em cada direção (par = sem emenda); ladrilho = 8 mm -> fio de 0,4 mm
def trama(T=512, sem=21):
    r = np.random.default_rng(sem)
    p = (np.arange(T) + 0.5) / T * FIOS
    px = np.broadcast_to(p[None, :], (T, T)); py = np.broadcast_to(p[:, None], (T, T))
    ix, iy = np.floor(px).astype(int), np.floor(py).astype(int); fx, fy = px - ix, py - iy
    gross_u = 0.85 + 0.15 * r.random(FIOS); gross_v = 0.85 + 0.15 * r.random(FIOS)     # fios um pouco irregulares
    tom_u = 1 + 0.035 * (r.random(FIOS) - 0.5); tom_v = 1 + 0.035 * (r.random(FIOS) - 0.5)
    # urdume (vertical) sobe e desce passando sobre/sob a trama, alternando por coluna
    sec_u = np.clip(1 - ((fx - 0.5) / (0.5 * gross_u[ix])) ** 2, 0, 1) ** 0.5
    sec_v = np.clip(1 - ((fy - 0.5) / (0.5 * gross_v[iy])) ** 2, 0, 1) ** 0.5
    ond_u = 0.5 + 0.5 * np.cos(math.pi * (py - 0.5 + ix))        # período 2 fios, defasado por coluna
    ond_v = 0.5 + 0.5 * np.cos(math.pi * (px - 0.5 + iy + 1))
    hu = sec_u * (0.45 + 0.55 * ond_u); hv = sec_v * (0.45 + 0.55 * ond_v)
    h = np.maximum(hu, hv)
    cima_u = hu >= hv
    lum = np.where(cima_u, tom_u[ix], tom_v[iy]) * (0.80 + 0.20 * h)
    gravar("tecido_trama_altura", h, bits16=True)
    gravar("tecido_trama_cor", np.repeat(lum[..., None] / lum.max(), 3, 2))
    gravar("tecido_trama_normal", normal_de(h * 1.0, 2.0, envolver=True))

def tecido(formato, N=2048):
    x, z, d, s, CRUZ, mpp = malha(formato, N)
    BAINHA, COST = 0.014, 0.009                                        # bainha de 14 mm (a aba), pesponto a 9 mm da linha
    bainha = suave((BAINHA - d) / 0.0006)
    def pesponto(dist_linha, ao_longo, alvo):
        # ponto reto de máquina: 2,8 mm de linha à vista, 1,2 mm onde a linha entra no pano
        fase = (ao_longo / 0.004) % 1.0
        vis = suave((0.70 - np.abs(fase - 0.38) * 2 * 0.70 / 0.76) / 0.08)
        perfil = np.clip(1 - ((dist_linha - alvo) / 0.00035) ** 2, 0, 1) ** 0.5
        return perfil * vis, np.exp(-((dist_linha - alvo) / 0.0012) ** 2)   # linha, franzido em volta
    linha_b, franz_b = pesponto(d, s, COST)
    # costura das duas folhas no cruzamento (costura inglesa: dobra + 2 pespontos), só longe da bainha
    dz = z - CRUZ
    longe = suave((d - BAINHA - 0.002) / 0.002)
    l1, f1 = pesponto(dz, x, 0.004); l2, f2 = pesponto(dz, x, -0.004)
    costura = suave((0.006 - np.abs(dz)) / 0.0006) * longe
    linha_c = np.maximum(l1, l2) * longe
    linha = np.maximum(linha_b, linha_c)
    gravar(f"tecido_borda_{formato}", np.dstack((bainha, linha, costura)))
    h = bainha * 1.0 - (franz_b * 0.35) * bainha + costura * 0.8 - np.maximum(f1, f2) * 0.25 * longe
    h += linha * 0.9
    h += 0.25 * (ruido(N, N, 260, 3, 31) - 0.5)                         # pano levemente ondulado
    gravar(f"tecido_normal_{formato}", normal_de(borrar(h, 0.6), 7.0))

def gotas(T=2048, LADO=0.12, sem=41):
    """Gotas peroladas (o tecido repele a água): calotas quase esféricas, raios 0,4-2,8 mm, ladrilho sem emenda."""
    r = np.random.default_rng(sem); mpp = LADO / T
    h = np.zeros((T, T), np.float32); m = np.zeros((T, T), np.float32)
    for _ in range(900):
        rr = (r.uniform(0.4, 1.3) if r.random() < 0.75 else r.uniform(1.3, 2.8)) / 1000 / mpp
        cx, cy = r.uniform(0, T, 2); el = r.uniform(0.85, 1.15)
        R = int(rr * 1.2) + 3
        yy, xx = np.mgrid[-R:R + 1, -R:R + 1].astype(np.float32)
        q = 1 - ((xx + (cx % 1)) ** 2 * el + (yy + (cy % 1)) ** 2 / el) / rr ** 2
        cal = np.sqrt(np.clip(q, 0, 1)) * rr * 0.75                        # altura proporcional ao raio (contato alto)
        msk = np.clip(q * rr / 1.2, 0, 1)
        iy = (np.arange(-R, R + 1) + int(cy)) % T; ix = (np.arange(-R, R + 1) + int(cx)) % T
        if (m[np.ix_(iy, ix)] > 0).any(): continue                      # gotas não se sobrepõem (juntariam numa só)
        sub = h[np.ix_(iy, ix)]; h[np.ix_(iy, ix)] = np.maximum(sub, cal)
        subm = m[np.ix_(iy, ix)]; m[np.ix_(iy, ix)] = np.maximum(subm, msk)
    gravar("gotas_normal", normal_de(h, 0.9, envolver=True))
    gravar("gotas_mascara", m)

if __name__ == "__main__":
    trama(); print("trama ok")
    gotas(); print("gotas ok")
    for f in ("classica", "comprida", "raia"):
        plastico(f); tecido(f); print(f, "ok")
    print(sorted(os.listdir(SAI)))

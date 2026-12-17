# 17/10/2026: texturas REALISTAS da pipa (Eduardo: "nunca low poly e sempre textura realista").
# Roda no Python comum (PIL + numpy) e grava em cenarios/pipa_realista/tex:
#  - vareta_*: foto real de bambu (ambientCG Bamboo001A, CC0), uma faixa de um gomo, tingida na cor de vareta rachada
#  - linha_*: linha de algodão torcida (fibras em espiral)
#  - papel_<pipa>_cor/_rug: papel de seda com fibras (foto Paper006/Paper004), tingimento irregular, a sombra das varetas,
#    da aba e da amarração vista através do papel (seda é translúcida), manchas de cola, emenda das duas folhas e vincos
#  - sacola_<n>_cor: plástico de sacola esticado (estrias claras) para a rabiola
# Mapa do papel: u = (x + 0,27) / 0,54, v = z / 0,64 (x, z em metros na pipa; z = 0 na ponta de baixo).
import numpy as np, math, os, sys
from PIL import Image

RAIZ = "D:/Pipa Verse/Pipa-Verse"
TEXB = RAIZ + "/Texturas gratuitas/_baixar/ambientcg"
TEXP = RAIZ + "/cenarios/pipa_realista/tex"
os.makedirs(TEXP, exist_ok=True)
rng = np.random.default_rng(17)

ALT, LARG, CRUZ, ENT, VL, RL = 0.62, 0.52, 0.42, 0.006, 0.005, 0.0004
U0, UL, VLEN = -0.27, 0.54, 0.64

def carregar(caminho, tam=None, modo="RGB"):
    im = Image.open(caminho).convert(modo)
    if tam: im = im.resize(tam, Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255.0

def gravar(nome, arr):
    a = np.clip(arr, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(f"{TEXP}/{nome}.png")

def ruido(h, w, celula, oitavas=4, sem=0):
    """Ruído de valor suave (0..1), 'celula' em pixels da maior oitava."""
    r = np.random.default_rng(sem)
    tot = np.zeros((h, w), np.float32); amp, peso = 1.0, 0.0
    for o in range(oitavas):
        c = max(2, int(celula / 2 ** o))
        g = r.random((h // c + 2, w // c + 2)).astype(np.float32)
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((w + 2 * c, h + 2 * c), Image.BICUBIC)
        tot += amp * (np.asarray(im)[c:c + h, c:c + w].astype(np.float32) / 255.0); peso += amp; amp *= 0.5
    return tot / peso

def passa_alta(lum, raio):
    from PIL import ImageFilter
    im = Image.fromarray((np.clip(lum, 0, 1) * 255).astype(np.uint8))
    b = np.asarray(im.filter(ImageFilter.GaussianBlur(raio))).astype(np.float32) / 255.0
    return lum - b

def suave(t): t = np.clip(t, 0, 1); return t * t * (3 - 2 * t)

# ------------------------------------------------------------------ vareta (bambu de verdade)
def vareta():
    cor = carregar(f"{TEXB}/Bamboo001A/Bamboo001A_2K-JPG_Color.jpg")
    nor = carregar(f"{TEXB}/Bamboo001A/Bamboo001A_2K-JPG_NormalGL.jpg")
    rug = carregar(f"{TEXB}/Bamboo001A/Bamboo001A_2K-JPG_Roughness.jpg", modo="L")
    x0, x1 = 258, 300                              # miolo de um gomo (sem a borda escura entre gomos)
    faixa = lambda a: np.asarray(Image.fromarray((a[:, x0:x1] * 255).astype(np.uint8)).resize((128, 2048), Image.LANCZOS)).astype(np.float32) / 255.0
    c = faixa(cor); n = faixa(nor); r = faixa(rug)
    lum = c @ np.array([0.299, 0.587, 0.114], np.float32)
    rel = lum / lum.mean()
    tan = np.array([0.83, 0.70, 0.47], np.float32)          # bambu seco rachado (palha)
    verde = np.array([0.74, 0.70, 0.42], np.float32)        # resto da casca, um pouco esverdeado
    mist = suave((c[..., 1] - c[..., 0]) * 3)[..., None] * 0.25
    out = (tan * (1 - mist) + verde * mist) * rel[..., None] ** 1.15
    # lascas de fibra mais claras e marcas da faca ao raspar
    # fibras longitudinais (veios compridos do bambu rachado): ruído esticado ao longo da vareta
    veio = ruido(64, 128, 3, 3, 5)
    veio = np.asarray(Image.fromarray((veio * 255).astype(np.uint8)).resize((128, 2048), Image.BICUBIC)).astype(np.float32) / 255
    out *= (1 + (veio[..., None] - 0.5) * 0.18)
    gravar("vareta_cor", out); gravar("vareta_normal", n)
    gravar("vareta_rug", np.repeat(np.clip(r * 0.6 + 0.35, 0, 1)[..., None], 3, 2))

# ------------------------------------------------------------------ linha de algodão
def linha():
    h, w = 512, 64
    v = np.linspace(0, 1, h, endpoint=False)[:, None]; u = np.linspace(0, 1, w, endpoint=False)[None, :]
    torcao = 0.5 + 0.5 * np.sin(2 * math.pi * (u * 3 + v * 33))        # 3 cabos torcidos, passo ~1,5 mm
    fios = ruido(h, w, 4, 3, 9)
    lum = 0.80 + 0.12 * torcao + 0.08 * (fios - 0.5)
    cor = np.dstack([lum * 0.97, lum * 0.95, lum * 0.89])
    gravar("linha_cor", cor)
    gy, gx = np.gradient(torcao * 1.0 + fios * 0.3)
    nrm = np.dstack((-gx * 6, gy * 6, np.ones_like(gx))); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    gravar("linha_normal", nrm * 0.5 + 0.5)

# ------------------------------------------------------------------ papel de seda de cada pipa
T = (0.0, ALT - ENT); B = (0.0, ENT); R = (LARG / 2 - ENT, CRUZ); L = (-(LARG / 2 - ENT), CRUZ)
DOBRAS = [(-0.05, 0.30, 0.94, 0.34), (0.08, 0.50, 0.2, -0.98)]

def dist_seg(px, pz, a, b):
    ax, az = a; bx, bz = b
    abx, abz = bx - ax, bz - az
    t = np.clip(((px - ax) * abx + (pz - az) * abz) / (abx * abx + abz * abz), 0, 1)
    return np.hypot(px - ax - abx * t, pz - az - abz * t), t

# 17/10 (missão 2.2): formatos iguais aos do gerar_pipa.py (sombra das varetas no lugar certo de cada um)
FORMATOS = {"classica": ("losango", 0.62, 0.52, 0.42, 0), "comprida": ("losango", 0.72, 0.46, 0.50, 0),
            "raia": ("raia", 0.64, 0.52, 0.32, 0.15), "quadrada": ("quadrada", 0.69, 0.52, 0.177, 0.565)}
def geometria(formato):
    tipo, alt, larg, cruz, lado = FORMATOS[formato]
    t = (0.0, alt - ENT); b = (0.0, ENT)
    if tipo == "quadrada":
        tl, tr = (-(larg / 2 - ENT), lado), (larg / 2 - ENT, lado); bl, br = (-(larg / 2 - ENT), cruz), (larg / 2 - ENT, cruz)
        cantos = [tl, tr, br, b, bl]; varetas = [(tl, tr), (bl, br)]
    elif tipo == "losango":
        r = (larg / 2 - ENT, cruz); l = (-(larg / 2 - ENT), cruz)
        cantos = [t, r, b, l]; varetas = [(l, r)]
    else:
        d = math.hypot(larg / 2, lado); ux, uz = larg / 2 / d, lado / d; s = d - ENT
        ur, ll = (ux * s, cruz + uz * s), (-ux * s, cruz - uz * s); lr, ul = (ux * s, cruz - uz * s), (-ux * s, cruz + uz * s)
        cantos = [t, ur, lr, b, ll, ul]; varetas = [(ul, lr), (ur, ll)]
    return alt, larg, cruz, cantos, varetas

def papel(nome, cor_cima, cor_baixo, sem, rasgada=False, N=2048, formato="classica"):
    ALT, LARG, CRUZ, cantos, varetas = geometria(formato)
    U0, UL, VLEN = -(LARG / 2 + 0.01), LARG + 0.02, ALT + 0.02
    v = (np.arange(N)[::-1, None] + 0.5) / N; u = (np.arange(N)[None, :] + 0.5) / N
    x = U0 + u * UL; z = v * VLEN
    x = np.broadcast_to(x, (N, N)); z = np.broadcast_to(z, (N, N))
    # fibras e grão de foto (papel de seda é fino: só o detalhe fino da foto, bem fraco)
    f1 = carregar(f"{TEXB}/Paper006/Paper006_2K-JPG_Color.jpg", (N, N)) @ np.array([0.299, 0.587, 0.114], np.float32)
    # fibras curtas soltas na seda (fios finos tortos) + grão fino da foto
    fios = np.zeros((N, N), np.float32); r2 = np.random.default_rng(sem + 40)
    for _ in range(2600):
        cx, cy = r2.integers(0, N, 2); ang = r2.uniform(0, math.pi); comp = r2.integers(8, 40); curva = r2.uniform(-0.04, 0.04)
        for k in range(comp):
            a = ang + curva * k
            px = int(cx + k * math.cos(a)) % N; py = int(cy + k * math.sin(a)) % N
            fios[py, px] += 1
    from PIL import ImageFilter
    fios = np.asarray(Image.fromarray((np.clip(fios, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))).astype(np.float32) / 255
    fibras = passa_alta(f1, 6) * 1.2 - fios * 0.05
    # tingimento irregular da seda (manchas grandes e suaves)
    mancha = ruido(N, N, 260, 4, sem) - 0.5
    base_c = np.array(cor_cima, np.float32); base_b = np.array(cor_baixo, np.float32)
    emenda = suave((z - (CRUZ - 0.002)) / 0.004)                          # a folha de cima por cima da de baixo
    cor = base_b * (1 - emenda[..., None]) + base_c * emenda[..., None]
    cor = cor * (1 + 0.10 * mancha[..., None]) * (1 + fibras[..., None])
    # o que se vê ATRAVÉS do papel (fica mais escuro onde há outra coisa atrás)
    som = np.ones((N, N), np.float32)
    som *= 1 - 0.16 * suave((VL / 2 + 0.0004 - np.abs(x)) / 0.0008)                       # vareta vertical
    for a, b in varetas:                                                                   # horizontal / diagonais
        som *= 1 - 0.16 * suave((VL / 2 + 0.0004 - dist_seg(x, z, a, b)[0]) / 0.0008)
    som *= 1 - 0.10 * suave((0.004 - np.abs(z - CRUZ)) / 0.001) * (np.abs(x) > 0.003)     # emenda (2 folhas)
    r = np.hypot(x, z - CRUZ)
    if formato == "quadrada": r = np.minimum(r, np.hypot(x, z - FORMATOS["quadrada"][4]))
    som *= 1 - 0.22 * suave((0.0075 - r) / 0.0015)                                        # amarração
    dmin = np.full((N, N), 9.0, np.float32); tlado = np.zeros((N, N), np.float32)
    for k in range(len(cantos)):
        a, b = cantos[k], cantos[(k + 1) % len(cantos)]
        d, t = dist_seg(x, z, a, b)
        comp = math.hypot(b[0] - a[0], b[1] - a[1])
        aba = (d < 0.0145) & (t * comp > 0.025) & ((1 - t) * comp > 0.025)
        som *= np.where(aba, 1 - 0.07 * suave((0.0145 - d) / 0.0008), 1.0)               # aba dobrada por trás
        som *= 1 - 0.30 * suave((RL + 0.0003 - d) / 0.0004)                               # a linha da armação
        dmin = np.minimum(dmin, d)
    cor *= som[..., None]
    # cola: manchas irregulares ao longo das varetas e da aba (mais escura e lisa)
    cola_r = ruido(N, N, 40, 3, sem + 3)
    dvar = np.abs(x)
    for a, b in varetas: dvar = np.minimum(dvar, dist_seg(x, z, a, b)[0])
    perto = (dvar < 0.009) | (dmin < 0.016)
    cola = perto & (cola_r > 0.70)
    cor *= (1 - 0.035 * suave((cola_r - 0.70) / 0.08) * perto)[..., None]
    # vincos da dobra do pacote (um lado claro, outro escuro)
    for ax, az, dx, dz in DOBRAS:
        dd = (x - ax) * dz - (z - az) * dx
        cor *= (1 + 0.06 * np.exp(-(dd / 0.0012) ** 2) * np.sign(dd + 1e-6))[..., None]
    rug = 0.62 + 0.10 * (ruido(N, N, 30, 3, sem + 5) - 0.5)
    rug = np.where(cola, 0.55, rug)
    if rasgada:
        # sujeira de mão em volta do rasgo (alguém já tentou mexer) e fibras soltas mais claras na borda
        q = np.hypot(x - 0.10, z - 0.25)
        cor *= (1 - 0.10 * suave((0.07 - q) / 0.05) * ruido(N, N, 60, 3, sem + 8))[..., None]
    fora = np.zeros((N, N), bool)
    for a, b, c in ((T, R, L), (B, R, L)):
        pass
    if formato != "classica": nome = f"{nome}_{formato}"
    gravar(f"papel_{nome}_cor", cor ** 1.0)
    gravar(f"papel_{nome}_rug", np.repeat(rug[..., None], 3, 2))

# ------------------------------------------------------------------ sacola (rabiola)
def sacola(n, cor):
    h = w = 512
    estrias = ruido(h, w // 8, 6, 3, (n if isinstance(n, int) else 9) + 30)                      # esticado num sentido (o plástico estica ao cortar a tira)
    estrias = np.asarray(Image.fromarray((estrias * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)).astype(np.float32) / 255
    branco = suave((estrias - 0.62) / 0.2) * 0.35                  # estria esbranquiçada
    c = np.array(cor, np.float32) * (1 + 0.06 * (ruido(h, w, 80, 3, n if isinstance(n, int) else 9) - 0.5))[..., None]
    c = c * (1 - branco[..., None]) + np.array([0.95, 0.95, 0.95]) * branco[..., None]
    gravar(f"sacola_{n}_cor", c)

# ------------------------------------------------------------------ amassado do papel (normal própria, sem direção)
def papel_normal(N=2048):
    # vincos finos em todas as direções (ruído 'crista' em 3 escalas) + grão da foto de papel; nada de dobras paralelas
    h = np.zeros((N, N), np.float32)
    for celula, amp, sem in ((220, 1.0, 51), (90, 0.55, 52), (36, 0.3, 53)):
        n = ruido(N, N, celula, 3, sem)
        h += amp * (1 - np.abs(n - 0.5) * 2) ** 3          # cristas onde o ruído cruza o meio = vincos
    grao = carregar(f"{TEXB}/Paper006/Paper006_2K-JPG_Displacement.jpg", (N, N), "L")
    h = h * 0.6 + passa_alta(grao, 4) * 0.7
    gy, gx = np.gradient(h)
    n = np.dstack((-gx * 18, gy * 18, np.ones_like(h))); n /= np.linalg.norm(n, axis=2, keepdims=True)
    gravar("papel_normal", n * 0.5 + 0.5)

if __name__ == "__main__" and "formatos" in sys.argv:
    for f in ("comprida", "raia"): papel("neutro", (0.97, 0.97, 0.96), (0.97, 0.97, 0.96), 4, formato=f)
    print("papel neutro dos formatos ok"); sys.exit()
if __name__ == "__main__":
    papel_normal()
    vareta(); linha()
    papel("PipaA", (0.80, 0.07, 0.06), (0.97, 0.78, 0.08), 1)
    papel("PipaB", (0.06, 0.25, 0.78), (0.06, 0.25, 0.78), 2)
    papel("PipaC_rasgada", (0.12, 0.58, 0.22), (0.94, 0.94, 0.92), 3, rasgada=True)
    # neutras (o jogo tinge pela cor do material: loja, skins, NPCs)
    papel("neutro", (0.97, 0.97, 0.96), (0.97, 0.97, 0.96), 4)
    sacola("neutra", (0.97, 0.97, 0.97))
    for k, c in enumerate([(0.85, 0.08, 0.08), (0.97, 0.86, 0.10), (0.95, 0.95, 0.95), (0.06, 0.27, 0.82), (0.12, 0.58, 0.22), (0.18, 0.18, 0.18)]):
        sacola(k, c)
    print("texturas ok:", sorted(os.listdir(TEXP)))

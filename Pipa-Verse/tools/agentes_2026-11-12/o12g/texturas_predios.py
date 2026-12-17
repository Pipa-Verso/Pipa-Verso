# O12G — texturas compartilhadas dos prédios low poly (geradas por código, 1024 px).
# Roda dentro do Blender aberto (MCP). Grava PNG em tools/agentes_2026-11-12/o12g/texturas/ e cria as imagens no .blend.
import numpy as np, os, bpy

PASTA = r'D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12g/texturas'
os.makedirs(PASTA, exist_ok=True)
rng = np.random.default_rng(1211)


def ruido(n, oitavas=5, base=4, semente=0):
    """Ruído de valor tileável (soma de oitavas), 0..1."""
    r = np.random.default_rng(semente)
    out = np.zeros((n, n))
    amp, tot = 1.0, 0.0
    for o in range(oitavas):
        g = base * (2 ** o)
        grade = r.random((g, g))
        # interpolação bilinear tileável
        x = np.linspace(0, g, n, endpoint=False)
        i0 = np.floor(x).astype(int) % g
        i1 = (i0 + 1) % g
        f = x - np.floor(x)
        f = f * f * (3 - 2 * f)
        a = grade[i0][:, i0] * (1 - f)[None, :] + grade[i0][:, i1] * f[None, :]
        b = grade[i1][:, i0] * (1 - f)[None, :] + grade[i1][:, i1] * f[None, :]
        out += amp * (a * (1 - f)[:, None] + b * f[:, None])
        tot += amp
        amp *= 0.5
    return out / tot


def normal_de_altura(h, forca=4.0):
    gy, gx = np.gradient(h)
    nx, ny, nz = -gx * forca, gy * forca, np.ones_like(h)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / l * 0.5 + 0.5, ny / l * 0.5 + 0.5, nz / l * 0.5 + 0.5], -1)


def salvar(nome, rgb, alpha=None, nao_cor=False):
    n0, n1 = rgb.shape[:2]
    a = np.ones((n0, n1)) if alpha is None else alpha
    px = np.concatenate([np.clip(rgb, 0, 1), a[..., None]], -1)
    px = px[::-1]  # Blender guarda de baixo para cima
    img = bpy.data.images.get(nome) or bpy.data.images.new(nome, n1, n0, alpha=True)
    if tuple(img.size) != (n1, n0):
        img.scale(n1, n0)
    if nao_cor:
        img.colorspace_settings.name = 'Non-Color'   # antes dos pixels (trocar depois zera a imagem gerada)
    img.pixels = px.astype(np.float32).ravel()
    img.filepath_raw = os.path.join(PASTA, nome + '.png')
    img.file_format = 'PNG'
    img.save()
    img.pack()
    return img


N = 1024
# ---------- REBOCO (cinza claro neutro; a cor do prédio multiplica) ----------
r1 = ruido(N, 6, 4, 1); r2 = ruido(N, 4, 16, 2); r3 = ruido(N, 3, 64, 3)
manchas = np.clip((ruido(N, 3, 2, 4) - 0.55) * 2.0, 0, 1)            # manchas de umidade
escorrido = np.clip(ruido(N, 2, 3, 5) * np.linspace(1, 0.3, N)[:, None] - 0.45, 0, 1)
reb = 0.86 + (r1 - 0.5) * 0.10 + (r2 - 0.5) * 0.06 + (r3 - 0.5) * 0.05 - manchas * 0.10 - escorrido * 0.12
salvar('LP_reboco_cor', np.repeat(reb[..., None], 3, -1))
salvar('LP_reboco_normal', normal_de_altura(r3 * 0.6 + r2 * 0.4, 2.5), nao_cor=True)

# ---------- PASTILHA ~6 cm (1 m por textura = 16 pastilhas) ----------
k = 16; c = N // k
yy, xx = np.mgrid[0:N, 0:N]
gx = (xx % c); gy = (yy % c)
rejunte = ((gx < 3) | (gy < 3)).astype(float)
ti = rng.random((k, k))
tile = ti[(yy // c), (xx // c)]
past = 0.80 + (tile - 0.5) * 0.16 + (r3 - 0.5) * 0.04
past = past * (1 - rejunte) + 0.62 * rejunte
borda = np.minimum(np.minimum(gx, c - gx), np.minimum(gy, c - gy)) / (c / 2)
salvar('LP_pastilha_cor', np.repeat(past[..., None], 3, -1))
salvar('LP_pastilha_normal', normal_de_altura(np.clip(borda * 3, 0, 1) * (1 - rejunte), 6.0), nao_cor=True)

# ---------- CONCRETO (lajes, marquises, platibanda, laje de cobertura) ----------
cc = 0.58 + (r1 - 0.5) * 0.14 + (r2 - 0.5) * 0.08 + (r3 - 0.5) * 0.06 - manchas * 0.08
salvar('LP_concreto_cor', np.repeat(cc[..., None], 3, -1) * np.array([1.0, 0.99, 0.96]))
salvar('LP_concreto_normal', normal_de_altura(r3, 2.0), nao_cor=True)

# ---------- TELHA DE FIBROCIMENTO (ondulada) ----------
onda = 0.5 + 0.5 * np.sin(xx / N * 2 * np.pi * 18)
tf = 0.62 + (onda - 0.5) * 0.10 + (r2 - 0.5) * 0.10 - manchas * 0.18
salvar('LP_telha_cor', np.repeat(tf[..., None], 3, -1) * np.array([0.98, 0.98, 0.95]))
salvar('LP_telha_normal', normal_de_altura(onda, 30.0), nao_cor=True)

# ---------- GUARDA-CORPO (alumínio com montantes, alfa) 512x256 ----------
W2, H2 = 512, 256
gc = np.zeros((H2, W2, 3)) + np.array([0.78, 0.79, 0.80]); al = np.zeros((H2, W2))
al[0:14, :] = 1                                  # corrimão
al[H2 - 10:H2, :] = 1                            # rodapé
for x0 in range(4, W2, 26):                      # montantes a cada ~10 cm (2,0 m por textura)
    al[:, x0:x0 + 5] = 1
al[96:104, :] = 1                                # travessa
gc[0:14] *= 0.92
salvar('LP_guardacorpo_cor', gc, alpha=al)

# ---------- ATLAS DA FACHADA 4x4 células de 256 px ----------
A = np.zeros((N, N, 3)); AH = np.zeros((N, N)); AM = np.zeros((N, N, 3))  # cor, altura, máscara (R metal, G rugosidade)
C = 256


def celula(i):
    r, cl = divmod(i, 4)
    return slice(r * C, (r + 1) * C), slice(cl * C, (cl + 1) * C)


def base_vidro(cor_fundo, reflexo=0.25, s=0):
    g = np.zeros((C, C, 3)) + np.array(cor_fundo)
    ref = np.clip(ruido(C, 3, 2, 100 + s) - 0.35, 0, 1)
    grad = np.linspace(1, 0, C)[:, None]
    g += (ref * reflexo * (0.5 + grad * 0.5))[..., None] * np.array([0.75, 0.85, 1.0])
    return g


def quadro(cor, h, m, esp=12, cor_alu=(0.80, 0.81, 0.82), folhas=2, h_alto=1.0):
    """Moldura de alumínio + folhas de correr (montante no meio)."""
    cor[:esp] = cor_alu; cor[-esp:] = cor_alu; cor[:, :esp] = cor_alu; cor[:, -esp:] = cor_alu
    h[:esp] = h_alto; h[-esp:] = h_alto; h[:, :esp] = h_alto; h[:, -esp:] = h_alto
    for f in range(1, folhas):
        x = int(C * f / folhas)
        cor[:, x - 5:x + 5] = cor_alu; h[:, x - 5:x + 5] = h_alto * 0.8
    m[..., 0] = np.where(h > 0.5, 0.85, m[..., 0]); m[..., 1] = np.where(h > 0.5, 0.35, m[..., 1])


def cortina(cor, h, tom, de=0.0, ate=1.0, x0=0.0, x1=1.0):
    ys, ye = int(C * de), int(C * ate); xs, xe = int(C * x0), int(C * x1)
    pre = 0.5 + 0.5 * np.sin(np.arange(xe - xs) / 7.0)
    cor[ys:ye, xs:xe] = np.array(tom) * (0.82 + 0.18 * pre)[None, :, None]


for i in range(16):
    sy, sx = celula(i)
    cor = np.zeros((C, C, 3)); h = np.zeros((C, C)); m = np.zeros((C, C, 3)); m[..., 1] = 0.08  # vidro liso
    if i in (0, 1, 2, 3, 4, 8, 9):
        tom = {0: (0.10, 0.13, 0.16), 1: (0.05, 0.06, 0.07), 2: (0.12, 0.15, 0.18), 3: (0.10, 0.18, 0.24), 4: (0.08, 0.10, 0.12), 8: (0.08, 0.10, 0.13), 9: (0.09, 0.11, 0.13)}[i]
        cor = base_vidro(tom, 0.35 if i == 3 else 0.22, i)
        if i == 0: cortina(cor, h, (0.78, 0.70, 0.55), 0.05, 0.95, 0.04, 0.42)
        if i == 2: cor[int(C * 0.05):int(C * 0.55)] = 0.86 * (0.9 + 0.1 * (np.arange(int(C * 0.5)) % 8 < 6))[:, None, None]
        if i == 9: cortina(cor, h, (0.62, 0.66, 0.70), 0.02, 0.98, 0.55, 0.97)
        quadro(cor, h, m, folhas=2, cor_alu=(0.86, 0.86, 0.86) if i in (2, 4) else (0.72, 0.73, 0.74))
        if i == 4:  # grade de ferro na frente (térreo)
            for x0 in range(10, C, 22):
                cor[:, x0:x0 + 4] = (0.14, 0.14, 0.15); h[:, x0:x0 + 4] = 1.3; m[:, x0:x0 + 4, 0] = 0.6
            for y0 in (30, 128, 226):
                cor[y0:y0 + 4] = (0.14, 0.14, 0.15); h[y0:y0 + 4] = 1.3
        if i in (8, 9):  # porta-janela: travessa baixa
            cor[int(C * 0.78):int(C * 0.80)] = (0.72, 0.73, 0.74); h[int(C * 0.78):int(C * 0.80)] = 0.8
    elif i == 5:  # basculante (banheiro)
        cor = np.zeros((C, C, 3)) + (0.70, 0.72, 0.70)
        for y0 in range(16, C, 48):
            cor[y0:y0 + 40] = (0.62, 0.66, 0.64); h[y0:y0 + 40] = np.linspace(0, 0.6, 40)[:, None]
        quadro(cor, h, m, folhas=1); m[..., 1] = 0.3
    elif i in (6, 7):  # veneziana de enrolar (meio abaixada / fechada)
        cor = base_vidro((0.07, 0.08, 0.09), 0.2, i)
        ate = 0.55 if i == 6 else 1.0
        n = int(C * ate)
        lam = (np.arange(n) % 10 < 8).astype(float)
        cor[:n] = (np.array([0.84, 0.83, 0.80]) * (0.85 + 0.15 * lam[:, None]))[:, None, :]
        h[:n] = (lam * 0.5)[:, None]; m[:n, :, 1] = 0.45
        quadro(cor, h, m, folhas=1)
    elif i == 10:  # vitrine de loja
        cor = base_vidro((0.16, 0.17, 0.17), 0.25, 10)
        rr = ruido(C, 3, 4, 77)
        cor[int(C * 0.45):] += (rr[int(C * 0.45):, :, None] - 0.5) * np.array([0.5, 0.3, 0.2])  # produtos ao fundo
        quadro(cor, h, m, esp=10, folhas=3, cor_alu=(0.15, 0.15, 0.16))
        cor[int(C * 0.84):] = (0.15, 0.15, 0.16)
    elif i in (11, 12):  # porta de aço de enrolar
        lam = (np.arange(C) % 9 < 7).astype(float)
        tom = np.array([0.62, 0.63, 0.64]) if i == 11 else np.array([0.20, 0.42, 0.30])
        cor = (tom * (0.80 + 0.20 * lam[:, None]))[:, None, :].repeat(C, 1)
        cor += ((ruido(C, 4, 4, 11 + i) - 0.5) * 0.10)[..., None]
        h[:] = (lam * 0.6)[:, None]; m[..., 0] = 0.6; m[..., 1] = 0.5
        cor[-14:] = tom * 0.6; cor[:10] = tom * 0.7
    elif i == 13:  # porta de entrada do prédio (alumínio + vidro + grade)
        cor = base_vidro((0.10, 0.12, 0.13), 0.25, 13)
        quadro(cor, h, m, esp=14, folhas=2, cor_alu=(0.20, 0.20, 0.21))
        for x0 in range(20, C, 18):
            cor[:, x0:x0 + 3] = (0.18, 0.18, 0.19); h[:, x0:x0 + 3] = 1.2
    elif i == 14:  # janela em fita de escritório
        cor = base_vidro((0.12, 0.20, 0.22), 0.40, 14)
        quadro(cor, h, m, esp=8, folhas=4, cor_alu=(0.30, 0.31, 0.32))
    elif i == 15:  # metade de cima: letreiro; metade de baixo: frente do ar-condicionado
        cor[:] = (0.92, 0.92, 0.90)
        cor[:C // 2] = (0.93, 0.80, 0.12)                       # letreiro amarelo de loja
        bl = ruido(C, 3, 8, 15)[:C // 2]
        letras = (np.abs(np.sin(np.arange(C) / 6.0)) > 0.35) & (np.arange(C) > 20) & (np.arange(C) < C - 20)
        cor[34:94][:, letras] = (0.75, 0.10, 0.08)
        g = np.arange(C // 2) % 6 < 3
        cor[C // 2 + 10:C - 10, 20:C - 20] = np.where(g[10:C // 2 - 10, None, None], 0.55, 0.85)
        h[C // 2 + 10:C - 10, 20:C - 20] = g[10:C // 2 - 10, None] * 0.4
        m[..., 1] = 0.5
    A[sy, sx] = cor; AH[sy, sx] = h; AM[sy, sx] = m

salvar('LP_fachada_atlas_cor', A)
salvar('LP_fachada_atlas_normal', normal_de_altura(AH, 3.0), nao_cor=True)
AM[..., 2] = 0
salvar('LP_fachada_atlas_mascara', AM, nao_cor=True)
print('texturas ok')

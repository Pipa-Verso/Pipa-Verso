# Prepara as texturas realistas das fachadas (Python comum, PIL + numpy) em tools/fachadas/texturas/:
#   <nome>_cor.png (base NEUTRA em cinza claro: guarda relevo, desgaste e manchas; a cor da marca multiplica por cima,
#   igual ao _BaseColor × _BaseMap do URP), <nome>_normal.png (OpenGL) e <nome>_rug.png (rugosidade).
# Fontes CC0 do projeto (Texturas Drive/convertidas, Texturas gratuitas); lona, tecido e alumínio escovado são gerados aqui.
import os, numpy as np
from PIL import Image, ImageFilter

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
CONV = os.path.join(RAIZ, "Texturas Drive", "convertidas"); GRAT = os.path.join(RAIZ, "Texturas gratuitas")
SAI = os.path.join(RAIZ, "tools", "fachadas", "texturas"); os.makedirs(SAI, exist_ok=True)
T = 1024

def abrir(p, modo="RGB"): return Image.open(p).convert(modo).resize((T, T), Image.LANCZOS)

def neutra(img, media=0.9, contraste=1.25):
    a = np.asarray(img, dtype=np.float32) / 255.0
    l = 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]
    o = np.clip(media + (l - l.mean()) * contraste, 0, 1)
    return Image.fromarray((np.stack([o, o, o], -1) * 255).astype(np.uint8))

def de_arquivos(nome, cor, normal, rug, neutro=True, **kw):
    c = abrir(cor); (neutra(c, **kw) if neutro else c).save(os.path.join(SAI, nome + "_cor.png"))
    abrir(normal).save(os.path.join(SAI, nome + "_normal.png"))
    abrir(rug, "L").save(os.path.join(SAI, nome + "_rug.png"))
    print("ok", nome)

def normal_de_altura(h, forca):
    gy, gx = np.gradient(h)
    n = np.stack([-gx * forca, gy * forca, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8))

def salvar_gerada(nome, alb, h, forca, rug):
    o = np.clip(alb, 0, 1); Image.fromarray((np.stack([o, o, o], -1) * 255).astype(np.uint8)).save(os.path.join(SAI, nome + "_cor.png"))
    normal_de_altura(h, forca).save(os.path.join(SAI, nome + "_normal.png"))
    Image.fromarray((np.clip(rug, 0, 1) * 255).astype(np.uint8)).save(os.path.join(SAI, nome + "_rug.png"))
    print("ok", nome, "(gerada)")

def ruido(s, sigma, semente):
    r = np.random.default_rng(semente).random((s, s)).astype(np.float32)
    im = Image.fromarray((r * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(sigma))
    a = np.asarray(im, dtype=np.float32) / 255.0; return (a - a.mean()) / (a.std() + 1e-6)

# ---------------- das fontes CC0
de_arquivos("metal_pintado", os.path.join(CONV, "metal_pintado_cor.jpg"), os.path.join(CONV, "metal_pintado_normal.jpg"), os.path.join(CONV, "metal_pintado_rugosidade.jpg"), media=0.92, contraste=0.4)
de_arquivos("madeira", os.path.join(GRAT, "madeira", "madeira_cor.jpg"), os.path.join(GRAT, "madeira", "madeira_normal.jpg"), os.path.join(GRAT, "madeira", "madeira_rugosidade.jpg"), media=0.85, contraste=1.4)
de_arquivos("concreto", os.path.join(CONV, "concreto_cor.jpg"), os.path.join(CONV, "concreto_normal.jpg"), os.path.join(CONV, "concreto_rugosidade.jpg"))
de_arquivos("piso_loja", os.path.join(CONV, "piso_loja_cor.jpg"), os.path.join(CONV, "piso_loja_normal.jpg"), os.path.join(CONV, "piso_loja_rugosidade.jpg"), neutro=False)
de_arquivos("piso_xadrez", os.path.join(CONV, "piso_xadrez_cor.jpg"), os.path.join(CONV, "piso_xadrez_normal.jpg"), os.path.join(CONV, "piso_xadrez_rugosidade.jpg"), neutro=False)

# ---------------- geradas: lona do toldo, tecido de malha (roupas), alumínio escovado
S = 512; y, x = np.mgrid[0:S, 0:S].astype(np.float32)
# lona: trama tela (fios alternados por cima/por baixo) + irregularidade
p = 8.0
trama = np.where(((x // p) + (y // p)) % 2 == 0, np.abs(np.sin(np.pi * x / p)), np.abs(np.sin(np.pi * y / p)))
h = trama + 0.25 * ruido(S, 2, 1)
salvar_gerada("lona", 0.88 + 0.06 * (trama - 0.5) + 0.03 * ruido(S, 6, 2), h, 2.0, 0.85 + 0.05 * ruido(S, 8, 3))
# malha de camiseta (jersey): colunas de "V" finas
p = 6.0
v = np.abs(np.sin(np.pi * (x / p + 0.5 * np.abs(((y / p) % 2) - 1))))
h = v + 0.2 * ruido(S, 1.5, 4)
salvar_gerada("tecido", 0.9 + 0.05 * (v - 0.5) + 0.03 * ruido(S, 10, 5), h, 1.4, 0.9 + 0.03 * ruido(S, 6, 6))
# alumínio escovado: riscos horizontais longos
r = np.random.default_rng(7).random((S, S)).astype(np.float32)
im = Image.fromarray((r * 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(0)).resize((S, S))
riscos = np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((4, S)).resize((S, S), Image.BILINEAR), dtype=np.float32) / 255.0
riscos = (riscos - riscos.mean()) / (riscos.std() + 1e-6)
fino = np.asarray(Image.fromarray((r * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6)), dtype=np.float32) / 255.0
fino = np.repeat(fino.mean(axis=1, keepdims=True), S, axis=1) * 0.5 + fino * 0.5; fino = (fino - fino.mean()) / (fino.std() + 1e-6)
salvar_gerada("aluminio", 0.92 + 0.02 * fino + 0.015 * riscos, fino * 0.3, 0.6, 0.32 + 0.05 * fino + 0.04 * riscos)
# reboco pintado: grão de massa fina + manchas largas de tinta + pontinhos (sem blocos nem juntas)
grao = ruido(S, 1.0, 11) * 0.6 + ruido(S, 3.0, 12) * 0.4
mancha = ruido(S, 40, 13); ponto = (np.random.default_rng(14).random((S, S)) > 0.9985).astype(np.float32)
ponto = np.asarray(Image.fromarray((ponto * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)), dtype=np.float32) / 255.0
salvar_gerada("reboco", 0.92 + 0.025 * mancha + 0.012 * grao - 0.25 * ponto, grao * 0.6, 2.2, 0.88 + 0.04 * grao)
# pintura esmaltada (letras, ícones): quase lisa, casca de laranja leve, brilho variando pouco
casca = ruido(S, 2.5, 21)
salvar_gerada("pintura", 0.95 + 0.012 * ruido(S, 30, 22) + 0.006 * casca, casca * 0.25, 1.0, 0.42 + 0.05 * ruido(S, 20, 23))
print("texturas em", SAI)

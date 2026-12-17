# t10 (12/11/2026): prepara as texturas do chão natural do campão (grama) e da terra batida em volta.
# Fontes: ambientCG (CC0) já baixadas em "Texturas gratuitas". Saída: tools/agentes_12-11/t10_campo_grama/texturas/
import numpy as np, os
from PIL import Image
B = "D:/Pipa Verse/Pipa-Verse/Texturas gratuitas/"
S = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t10_campo_grama/texturas/"
def copia(src, dst, tam):
    im = Image.open(B + src).convert("RGB")
    if im.size[0] != tam: im = im.resize((tam, tam), Image.LANCZOS)
    im.save(S + dst, quality=95) if dst.endswith(".jpg") else im.save(S + dst)
copia("ambientcg_grama/Grass001/Grass001_2K-JPG_Color.jpg", "ChaoN_GramaB_Cor.jpg", 2048)
copia("ambientcg_chao/Ground003/Ground003_2K-JPG_Color.jpg", "ChaoN_Transicao_Cor.jpg", 2048)
copia("ambientcg_chao/Ground003/Ground003_2K-JPG_NormalGL.jpg", "ChaoN_Transicao_Normal.jpg", 2048)
copia("ambientcg_chao/Ground067/Ground067_2K-JPG_Color.jpg", "ChaoN_Terra_Cor.jpg", 2048)
copia("ambientcg_chao/Ground067/Ground067_2K-JPG_NormalGL.jpg", "ChaoN_Terra_Normal.jpg", 2048)

# ruído contínuo e repetível: ruído branco filtrado no espectro (1/f^beta) -> isotrópico, sem grade nem diagonal; cada canal
# equalizado (distribuição uniforme 0..1), então o limiar = fração da área
N = 1024
def ruido_fft(semente, beta, fmin):
    r = np.random.default_rng(semente); w = r.standard_normal((N, N))
    fx = np.fft.fftfreq(N)[:, None] * N; fy = np.fft.fftfreq(N)[None, :] * N; f = np.sqrt(fx * fx + fy * fy)
    filtro = np.where(f < 0.5, 0, 1.0 / np.maximum(f, fmin) ** beta)
    v = np.real(np.fft.ifft2(np.fft.fft2(w) * filtro))
    ordem = v.ravel().argsort().argsort().reshape(N, N)
    return (ordem + 0.5) / (N * N)
R = ruido_fft(11, 1.9, 1.5)
G = ruido_fft(22, 1.9, 1.5)
Bc = ruido_fft(33, 1.7, 2.0)
A = ruido_fft(44, 1.4, 3.0)
img = np.stack([R, G, Bc, A], -1)
Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGBA").save(S + "ChaoN_Ruido.png")
for n, c in zip("RGBA", [R, G, Bc, A]): print(n, round(float(c.mean()), 3), round(float(np.percentile(c, 10)), 3), round(float(np.percentile(c, 90)), 3))
print(sorted(os.listdir(S)))

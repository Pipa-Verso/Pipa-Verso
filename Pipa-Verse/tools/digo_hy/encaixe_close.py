# Encaixa o close do rosto (alta resolução) sobre a vista de frente da cabeça (cabeca4/front.png, mesma escala das costas):
# ORB + RANSAC de similaridade; dentro do close usa o close, fora usa a vista original.
import cv2, numpy as np
from PIL import Image
def ler(p, alfa=False):
    a = np.array(Image.open(p).convert('RGBA' if alfa else 'RGB'))
    return cv2.cvtColor(a, cv2.COLOR_RGBA2BGRA if alfa else cv2.COLOR_RGB2BGR)
def grava(p, a):
    Image.fromarray(cv2.cvtColor(a, cv2.COLOR_BGRA2RGBA if a.shape[2] == 4 else cv2.COLOR_BGR2RGB)).save(p)
P = r"D:/Pipa Verse/Pipa-Verse/tools/digo_hy/saida/"
fr = ler(P + "cabeca4/front.png", True)
cl = ler(r"C:/Users/Usuário/Pictures/Screenshots/Captura de tela 2026-10-20 231310.png")
g1 = cv2.cvtColor(fr[..., :3], cv2.COLOR_BGR2GRAY); g2 = cv2.cvtColor(cl, cv2.COLOR_BGR2GRAY)
orb = cv2.SIFT_create(4000); k1, d1 = orb.detectAndCompute(g1, None); k2, d2 = orb.detectAndCompute(g2, None)
mt = cv2.BFMatcher().knnMatch(d2, d1, k=2); bons = [m for m, n in mt if m.distance < 0.75 * n.distance]
A = np.float32([k2[m.queryIdx].pt for m in bons]); B = np.float32([k1[m.trainIdx].pt for m in bons])
M, inl = cv2.estimateAffinePartial2D(A, B, method=cv2.RANSAC, ransacReprojThreshold=4)
print('pares', len(bons), 'inliers', int(inl.sum()), 'escala', np.hypot(M[0, 0], M[0, 1]))
H, W = fr.shape[:2]
w = cv2.warpAffine(cl, M, (W, H), flags=cv2.INTER_LANCZOS4)
mk = cv2.warpAffine(np.ones(cl.shape[:2], np.float32), M, (W, H)); mk = cv2.erode(mk, np.ones((15, 15))); mk = cv2.GaussianBlur(mk, (31, 31), 0)
# só onde a vista original tem a cabeça (alfa) e o close não é fundo azul
hsv = cv2.cvtColor(w, cv2.COLOR_BGR2HSV); azul = ((hsv[..., 0] > 95) & (hsv[..., 0] < 125) & (hsv[..., 1] > 120)).astype(np.float32)
mk *= (1 - cv2.GaussianBlur(azul, (15, 15), 0)) * (fr[..., 3] / 255.0)
out = fr.copy(); out[..., :3] = (fr[..., :3] * (1 - mk[..., None]) + w * mk[..., None]).astype(np.uint8)
grava(P + "cabeca2v/front.png", out)
grava(P + "cabeca2v/back.png", ler(P + "cabeca4/back.png", True))
grava(P + "cabeca2v/cmp.png", np.ascontiguousarray(np.hstack([fr[..., :3], out[..., :3]])))

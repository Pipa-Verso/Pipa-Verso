# Texturas das 4 pelagens a partir de Image_1 (laranja malhado + branco): Laranjado (original), Branco, Preto, Siames.
# Olhos: original (amarelo-esverdeado) e azul (siamês). Salva em tools/gato/texturas e monta 4 gatos lado a lado para ver.
import bpy, numpy as np, colorsys, math, os
from mathutils import Vector
D = r"D:\Pipa Verse\Pipa-Verse\tools\gato\texturas"
g = bpy.data.objects["Gato"]; im = bpy.data.images["Image_1"]; W, H = im.size
px = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4); rgb = px[..., :3]
mx = rgb.max(2); mn = rgb.min(2); v = mx; s = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
r, gg, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
h = np.zeros_like(v); d = np.maximum(mx - mn, 1e-5)
h = np.where(mx == r, ((gg - b) / d) % 6, np.where(mx == gg, (b - r) / d + 2, (r - gg) / d + 4)) * 60
lum = 0.2126 * r + 0.7152 * gg + 0.0722 * b
preto = v < 0.12
rosa = (~preto) & (s > 0.18) & (s < 0.55) & (v > 0.55) & ((h > 330) | (h < 14))
laranja = (~preto) & (~rosa) & (s > 0.22)
branco = (~preto) & (~rosa) & (~laranja)
print("frações: preto %.3f rosa %.3f laranja %.3f branco %.3f" % (preto.mean(), rosa.mean(), laranja.mean(), branco.mean()))
def det(mask): m = np.median(lum[mask]) if mask.any() else 0.5; return np.clip(lum / max(m, 1e-3), 0.3, 1.8)
dL = det(laranja); dB = det(branco)
def salvar(arr, nome):
    o = np.concatenate([np.clip(arr, 0, 1), np.ones((H, W, 1), np.float32)], 2)
    img = bpy.data.images.get(nome) or bpy.data.images.new(nome, W, H, alpha=True)
    img.scale(W, H); img.pixels = o.ravel().tolist(); img.filepath_raw = os.path.join(D, nome + ".png"); img.file_format = 'PNG'; img.save(); return img
def tint(cor, dd, k=0.35): return np.array(cor, np.float32)[None, None, :] * (1 - k + k * dd)[..., None]
out = {}
out["Gato_Laranjado"] = rgb.copy()
x = rgb.copy(); cw = tint((0.92, 0.91, 0.89), np.where(laranja, dL, dB), 0.22); x[laranja | branco] = cw[laranja | branco]; out["Gato_Branco"] = x   # um branco só nas duas áreas
x = rgb.copy(); dAll = det(laranja | branco); cor_p = tint((0.055, 0.05, 0.05), dAll, 0.6)
x[laranja | branco] = cor_p[laranja | branco]; x[rosa] = tint((0.22, 0.17, 0.17), det(rosa), 0.3)[rosa]; out["Gato_Preto"] = x
# --- siamês: máscara das pontas por posição 3D, rasterizada no UV ---
vs = [vv.co for vv in g.data.vertices]; ymin = min(p.y for p in vs); base_rabo = ymin + 0.46
foc = Vector((0, ymin + 0.005, 0.282))
def ss(a, b, t): t = min(1, max(0, (t - a) / (b - a))); return t * t * (3 - 2 * t)
def pontas(p):
    m = 0.0
    m = max(m, 1 - ss(0.035, 0.075, (p - foc).length))                       # máscara do rosto
    if p.y < ymin + 0.12 and p.z > 0.315: m = max(m, ss(0.315, 0.335, p.z))   # orelhas
    m = max(m, 1 - ss(0.06, 0.14, p.z))                                        # patas
    m = max(m, ss(base_rabo - 0.01, base_rabo + 0.07, p.y))                    # rabo
    return m
mv = np.array([pontas(p) for p in vs], np.float32)
N = 1024; acc = np.zeros((N, N), np.float32); cnt = np.zeros((N, N), np.float32)
uvd = g.data.uv_layers.active.data
for poly in g.data.polygons:
    li = list(poly.loop_indices)
    for k in range(1, len(li) - 1):
        tri = [li[0], li[k], li[k + 1]]
        P = np.array([uvd[t].uv[:] for t in tri]) * (N - 1); val = mv[[g.data.loops[t].vertex_index for t in tri]]
        x0, y0 = np.floor(P.min(0)).astype(int); x1, y1 = np.ceil(P.max(0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, N - 1), min(y1, N - 1)
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
        (ax, ay), (bx, by), (cx, cy) = P; den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9: continue
        w1 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / den; w2 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / den; w3 = 1 - w1 - w2
        dentro = (w1 >= -0.02) & (w2 >= -0.02) & (w3 >= -0.02)
        acc[Y[dentro], X[dentro]] += (w1 * val[0] + w2 * val[1] + w3 * val[2])[dentro]; cnt[Y[dentro], X[dentro]] += 1
msk = np.where(cnt > 0, acc / np.maximum(cnt, 1), 0)
for _ in range(6):   # espalha para fora das ilhas (costuras)
    vazio = cnt == 0
    viz = np.zeros_like(msk); vc = np.zeros_like(msk)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        viz += np.roll(np.roll(msk * (cnt > 0), dy, 0), dx, 1); vc += np.roll(np.roll((cnt > 0).astype(np.float32), dy, 0), dx, 1)
    novo = vazio & (vc > 0); msk[novo] = viz[novo] / vc[novo]; cnt[novo] = 1
msk2 = np.kron(msk, np.ones((H // N, W // N), np.float32))
x = rgb.copy(); dS = det(laranja | branco)
creme = tint((0.92, 0.86, 0.74), dS, 0.3); foca = tint((0.20, 0.13, 0.09), dS, 0.45)
pel = creme * (1 - msk2[..., None]) + foca * msk2[..., None]
x[laranja | branco] = pel[laranja | branco]; x[rosa] = tint((0.30, 0.22, 0.21), det(rosa), 0.3)[rosa]; out["Gato_Siames"] = x
imgs = {k: salvar(a, k) for k, a in out.items()}
# olho azul para o siamês
e = bpy.data.images["Image_0"]; ew, eh = e.size; ep = np.array(e.pixels[:], np.float32).reshape(eh, ew, 4)
el = 0.2126 * ep[..., 0] + 0.7152 * ep[..., 1] + 0.0722 * ep[..., 2]
az = ep.copy(); az[..., :3] = np.array([0.30, 0.55, 0.95])[None, None, :] * (el / max(np.median(el), 1e-3))[..., None] * 0.55
az[..., :3] = np.where((el < 0.08)[..., None], ep[..., :3], az[..., :3])
oa = bpy.data.images.get("Olho_Azul") or bpy.data.images.new("Olho_Azul", ew, eh, alpha=True); oa.pixels = az.ravel().tolist()
oa.filepath_raw = os.path.join(D, "Olho_Azul.png"); oa.file_format = 'PNG'; oa.save()
print("texturas salvas:", sorted(os.listdir(D)))

# 18/11/2026 T15: mede nos PIXELS da foto o contraste do nome na etiqueta laranja.
# Lê as linhas "ETIQUETA_PX <foto> x0 y0 x1 y1" de prova_resumo.txt, recorta a etiqueta (sem os cantos redondos),
# fundo = mediana dos pixels perto do laranja; texto = média dos 4 % de pixels mais distantes do fundo (miolo das letras).
# Salva um zoom 6x de cada etiqueta ao lado da foto. Contraste WCAG 2.x.
import re, sys, numpy as np, cv2
PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t15_nome_balao/"
FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t15/"
def lum(rgb):
    c = np.asarray(rgb, float) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]
def contraste(a, b):
    la, lb = sorted([lum(a), lum(b)], reverse=True)
    return (la + 0.05) / (lb + 0.05)
out = []
for ln in open(PASTA + "prova_resumo.txt", encoding="utf-8"):
    m = re.search(r"ETIQUETA_PX (\S+) (-?\d+) (-?\d+) (-?\d+) (-?\d+)", ln)
    if not m: continue
    foto, x0, y0, x1, y1 = m.group(1), *map(int, m.groups()[1:])
    img = cv2.imread(FOTOS + foto)
    if img is None: out.append(f"{foto}: foto não encontrada"); continue
    h = y1 - y0; ins = max(2, h // 4)
    crop = img[y0 + 2:y1 - 2, x0 + ins:x1 - ins][:, :, ::-1].reshape(-1, 3).astype(float)  # RGB
    bg = np.median(crop, axis=0)
    d = np.linalg.norm(crop - bg, axis=1)
    k = max(10, int(len(d) * 0.04))
    txt = crop[np.argsort(d)[-k:]].mean(axis=0)
    cr = contraste(bg, txt)
    zoom = cv2.resize(img[max(0, y0 - 10):y1 + 10, max(0, x0 - 10):x1 + 10], None, fx=6, fy=6, interpolation=cv2.INTER_NEAREST)
    cv2.imwrite(FOTOS + foto.replace(".png", "_zoom_etiqueta.png"), zoom)
    hx = lambda c: "#%02x%02x%02x" % tuple(int(round(v)) for v in c)
    out.append(f"{foto}: etiqueta {x1-x0}x{h} px | fundo {hx(bg)} | texto {hx(txt)} | contraste {cr:.2f}:1 | AA texto normal (4,5): {'PASSA' if cr >= 4.5 else 'NÃO'}")
teo = contraste((0xff, 0x9d, 0x45), (0x26, 0x25, 0x3a)); teo_b = contraste((0xff, 0x9d, 0x45), (255, 255, 255))
out.append(f"teórico: tinta #26253a × laranja #ff9d45 = {teo:.2f}:1 ; branco antigo × laranja = {teo_b:.2f}:1")
open(PASTA + "contraste_pixels.txt", "w", encoding="utf-8").write("\n".join(out) + "\n")
print("\n".join(out))

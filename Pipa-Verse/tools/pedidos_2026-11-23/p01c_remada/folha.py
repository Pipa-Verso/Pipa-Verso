# P01c: monta folhas de comparação (antes em cima, depois embaixo) com as fotos do viewport.
import sys, os
from PIL import Image, ImageDraw
P = r"D:\Pipa Verse\Pipa-Verse\production\qa\evidence\pedidos_2026-11-23\p01c_remada"
def folha(nome, pref, quadros, vista, esc=0.5):
    ims = [[Image.open(os.path.join(P, f"{ad}_{pref}_q{q:02d}_{vista}.png")).convert("RGB") for q in quadros] for ad in ("antes", "depois")]
    w, h = ims[0][0].size; w2, h2 = int(w * esc), int(h * esc)
    out = Image.new("RGB", (w2 * len(quadros), h2 * 2 + 2), "white"); d = ImageDraw.Draw(out)
    for r, linha in enumerate(ims):
        for c, im in enumerate(linha):
            out.paste(im.resize((w2, h2)), (c * w2, r * (h2 + 2)))
            d.text((c * w2 + 6, r * (h2 + 2) + 4), f"{'ANTES' if r == 0 else 'DEPOIS'} q{quadros[c]} {vista}", fill=(255, 255, 0))
    out.save(os.path.join(P, nome)); print(nome, out.size)
if __name__ == "__main__":
    pref = sys.argv[1]; fases = [int(x) for x in sys.argv[2].split(",")]; zoom = [int(x) for x in sys.argv[3].split(",")]
    for v in ("lado", "frente", "cima"):
        folha(f"folha_{pref}_{v}_a.jpg", pref, fases[:len(fases) // 2], v); folha(f"folha_{pref}_{v}_b.jpg", pref, fases[len(fases) // 2:], v)
    for v in ("zfrente", "zlado", "ztras", "zbaixo"):
        folha(f"folha_{pref}_{v}.jpg", pref, zoom, v, esc=0.42)

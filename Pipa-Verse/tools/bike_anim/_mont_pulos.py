# montagens: fases (lado + 3/4) e zoom (mão/pé/virilha) por ação
import os
from PIL import Image
P = "fotos"
ACOES = {"bmx_pulo_rampa": (0, 10, 16, 20, 26, 31, 38, 44), "bmx_aterrissagem": (0, 6, 9, 12, 16, 22, 29),
         "bmx_subir_meio_fio": (0, 8, 12, 16, 20, 24, 28, 35), "bmx_descer_meio_fio": (0, 6, 10, 13, 16, 21, 29)}
for a, fs in ACOES.items():
    ims = [Image.open(f"{P}/{a}_{v}_{q:02d}.png").crop((60, 80, 580, 700)).resize((260, 310)) for v in ("lado", "tres4") for q in fs]
    n = len(fs); m = Image.new("RGB", (260 * n, 310 * 2))
    for k, i in enumerate(ims): m.paste(i, ((k % n) * 260, (k // n) * 310))
    m.save(f"{P}/_mont_{a}_fases.png")
    zf = fs[len(fs) // 2]; zs = (fs[1], zf, fs[-2])
    ims = [Image.open(f"{P}/{a}_zoom_{nm}_{q:02d}.png").resize((300, 356)) for q in zs for nm in ("mao", "pe", "virilha")]
    m = Image.new("RGB", (900, 356 * 3))
    for k, i in enumerate(ims): m.paste(i, ((k % 3) * 300, (k // 3) * 356))
    m.save(f"{P}/_mont_{a}_zoom.png")
print("montagens ok")

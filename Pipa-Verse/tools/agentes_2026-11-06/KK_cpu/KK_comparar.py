# agente KK 06/11/2026: fotos do modo -conferir ANTES (build 05/11g) x DEPOIS (build dev com as mudanças do KK), lado a lado,
# e a diferença média por foto (0-255). NPCs/carros/pássaros andam sozinhos: diferença local neles é esperada; o cenário tem de bater.
import glob, os, sys
from PIL import Image, ImageDraw, ImageChops, ImageStat
A = r"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/otimizacao-2026-11-05g/conferir/"
D = r"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/cpu-2026-11-06/conferir_depois/"
S = r"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/cpu-2026-11-06/"
nomes = [os.path.basename(f) for f in sorted(glob.glob(A + "*.png")) if os.path.exists(D + os.path.basename(f))]
linhas = []
for k in range(0, len(nomes), 4):
    W = Image.new("RGB", (1600, 4 * 230), "white"); dr = ImageDraw.Draw(W)
    for i, n in enumerate(nomes[k:k + 4]):
        a = Image.open(A + n).convert("RGB"); b = Image.open(D + n).convert("RGB")
        if b.size != a.size: b = b.resize(a.size)
        dif = ImageStat.Stat(ImageChops.difference(a, b)).mean; m = sum(dif) / 3
        linhas.append(f"{n}\t{m:.1f}")
        W.paste(a.resize((800, 225)), (0, i * 230)); W.paste(b.resize((800, 225)), (800, i * 230))
        dr.text((6, i * 230 + 4), "ANTES 05/11g  " + n, fill="yellow"); dr.text((806, i * 230 + 4), f"DEPOIS KK  dif média {m:.1f}", fill="yellow")
    W.save(S + f"comparacao_conferir_{k // 4:02d}.png")
open(S + "comparacao_conferir.txt", "w", encoding="utf-8").write("foto\tdiferença média 0-255\n" + "\n".join(linhas) + "\n")
print(len(nomes), "fotos"); print("\n".join(linhas))

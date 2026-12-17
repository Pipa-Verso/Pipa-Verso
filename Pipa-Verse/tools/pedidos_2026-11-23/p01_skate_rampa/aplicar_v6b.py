# P01 24/11/2026 23:0x — V6b: TirarRodasDaMalha afasta a r + 2 mm (V3 com V6: quarter leste W10 −10,2 → −1,4 mm; o Afastar sonda de 7,5° em
# 7,5° e o teste de 5° em 5°, a roda ficava 1,4 mm dentro da quina do lábio). Só a margem muda.
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "RampaSuperficie.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "RampaSuperficie_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v6b.cs"))
tr = [("var cT2 = cT; Afastar(ref cT2, f, up, r);", "var cT2 = cT; Afastar(ref cT2, f, up, r + 0.002f);"),
      ("var cF2 = cF; Afastar(ref cF2, f, up, r);", "var cF2 = cF; Afastar(ref cF2, f, up, r + 0.002f);")]
for a, b in tr:
    if t.count(a) != 1: sys.exit(f"ERRO {t.count(a)}x {a}")
    t = t.replace(a, b)
open(F, "w", encoding="utf-8", newline="").write(t); print("ok RampaSuperficie.cs (v6b)")

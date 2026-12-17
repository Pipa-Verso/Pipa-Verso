# P01 24/11/2026 22:4x — V5 (bike), causa isolada pelos logs/CSV da V2:
#  ledge 1/2 a W4 (0,48 m): a bike para na face (B1), mas a roda da frente SOBE no caixote: Bicicleta.ApoioRoda aceitava como apoio
#  qualquer chão até 0,35 m acima do eixo apoiado (ci − (y0+R) ≤ 0,35). O topo do ledge (0,48 m acima do deck; amostra a dx = 0,24 m)
#  dá ci − (y0+R) = 0,31 m → a roda da frente ia para cima do caixote (log: "flutuando" 282–477 mm = a roda em cima do caixote,
#  medida contra o deck; a de trás 5,0 mm dentro do deck com a bike empinada). Uma roda só apoia numa quina abaixo do próprio eixo
#  (metade de baixo da roda); acima é parede (batida). Agora: apoio só se o chão da amostra está até 0,6·R (15 cm) acima do chão da roda.
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Bicicleta.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Bicicleta_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v5.cs"))
a = "                if (ci > c && ci - (y0 + R) <= 0.35f) c = ci;"
b = "                if (ci > c && y - y0 <= 0.6f * R) c = ci;                                          // P01 V5: quina só abaixo do eixo; acima é parede (ledge 0,48 m)"
if "\r\n" in t: pass
if t.count(a) != 1: sys.exit(f"ERRO {t.count(a)}x")
open(F, "w", encoding="utf-8", newline="").write(t.replace(a, b)); print("ok Bicicleta.cs (v5)")

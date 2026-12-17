# P01 24/11/2026 23:0x — V7 (bike), log por roda da V3 com V6:
#  quarter leste W+Shift+Espaço: t=14,28 s=2,04 h=1,65, Front Wheel −158,6 mm, arfagem −37°, fora da rampa, cc no chão (no 1º quadro
#  depois de sair do vert para o deck): o corpo está na altura do deck mas ainda sobre a curva; NoChao lê o chão da roda de trás na
#  curva, 0,9 m abaixo, e inclina a bike 37° (atan 0,88/1,11) — a roda da frente corta o lábio. Uma roda cujo chão está mais de 0,35 m
#  abaixo do corpo não é apoio (a bike está no ar sobre ela): NoChao passa a ignorá-la (fica no nível da outra roda). Vale também para o
#  degrau da plataforma (a frente passa da quina e a bike não mergulha 27° para o degrau de baixo; segue reta e cai com o corpo).
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Bicicleta.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Bicicleta_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v7.cs"))
a = "            if (!okF && !okT) return p;"
b = ("            if (okF && yF < p.y - 0.35f) okF = false; if (okT && yT < p.y - 0.35f) okT = false;   // P01 V7: chão > 0,35 m abaixo do corpo não apoia (no ar sobre ele)\r\n"
     "            if (!okF && !okT) return p;")
if "\r\n" not in t: b = b.replace("\r\n", "\n")
if t.count(a) != 1: sys.exit(f"ERRO {t.count(a)}x")
open(F, "w", encoding="utf-8", newline="").write(t.replace(a, b)); print("ok Bicicleta.cs (v7)")

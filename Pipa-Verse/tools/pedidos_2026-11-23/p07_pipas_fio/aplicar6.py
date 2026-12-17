# -*- coding: utf-8 -*-
"""P07 (24/11 21:40) — puxada do fio sobre o clipe pipa_parado, sem os toques de puxada (a pose de empinar parada da mesma criança
deu 0,0 mm de roupa). Interruptor Rival.PuxarParado (padrão true) para a medição comparar no mesmo Play. SÓ com a trava, fora do Play."""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"; A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "antes")
SECO = "--seco" in sys.argv; C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
E = [("        public static bool EvitarFios = true;\n",
      "        public static bool EvitarFios = true;\n        /// <summary>24/11 (P07): puxando do fio, a criança fica na pose de empinar PARADA (clipe pipa_parado, sem os toques de\n        /// puxada): a dos toques punha a manga 9,7–20,9 mm dentro do tronco; parada = 0,0 mm na mesma criança. A linha é que puxa.</summary>\n        public static bool PuxarParado = true;\n"),
     ("                    controls.pull = true;\n", "                    controls.pull = !PuxarParado;   // 24/11 (P07): sem os toques de puxada (roupa na axila)\n"),
     ('if (!model.Ocupado && model.Animacao != "puxar_linha") model.Tocar("puxar_linha");',
      'var clipeP = PuxarParado ? "pipa_parado" : "puxar_linha"; if (!model.Ocupado && model.Animacao != clipeP) model.Tocar(clipeP);')]
raw = open(S + "Rival.cs", "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
for v, n in E:
    if t.count(v) != 1: print("NADA GRAVADO: âncora", t.count(v), v[:60]); sys.exit(1)
    t = t.replace(v, n)
if crlf: t = t.replace("\n", "\r\n")
if not SECO:
    shutil.copy2(S + "Rival.cs", os.path.join(A, f"Rival_antes_aplicar6_{C}.cs"))
    open(S + "Rival.cs", "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
print(("[seco] " if SECO else "") + "ok Rival.cs (3)")

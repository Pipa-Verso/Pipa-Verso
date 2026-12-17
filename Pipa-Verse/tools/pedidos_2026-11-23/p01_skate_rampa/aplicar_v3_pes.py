# P01 24/11/2026 21:4x — V2 no Play (bloco 0): pé×pé ainda 1–3 q na funbox, agora com a distância medida (CQ: "medir, não chutar 12 cm"):
#   toque com as linhas tornozelo→ponta a 88,1 / 89,2 / 88,9 / 92,2 mm, profundidade 6–12,6 mm → a pele encosta a ~100–105 mm.
#   pesDistMin = 120 mm cobre isso; o AfastarPes NÃO agiu porque os dois pés estavam sobre o shape (FolgaPes iguais ±1 cm → fora = −1 →
#   "return"): base parada, pé esquerdo com a ponta no pé direito. Agora, com os dois no shape, afasta os dois, metade cada, no plano do shape.
# + shape dentro da funbox 8,1 mm / 1,3 mm (V2, xp W10 e xn WS14): no topo da subida o skate sai do chão na quina (rodas medidas com o
#   shape reto acham 0 rodas) e, no ar, o shape fica com o caimento de 18° da rampa: as rodas de trás descem no deck do topo (−30,6 mm).
#   Agora a conferência das 4 rodas depois do cc.Move (AssentarDepoisDoMove, parte b) roda também no ar: roda abaixo do chão → o corpo sobe.
# Ensaio: python aplicar_v3_pes.py <pasta> <antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
F = os.path.join(S, "Skate.cs"); t = open(F, encoding="utf-8", newline="").read()
shutil.copy(F, os.path.join(A, "Skate_" + datetime.datetime.now().strftime("%Y-%m-%d_%H%M") + "_v3pes.cs"))
tr = [
("            if (fora < 0) return;                                                                 // os dois no shape (ou os dois fora): nada\n",
 "            bool ambos = fora < 0;   // P01 V3: os dois no shape também se tocavam (linhas a 88–92 mm; pele a ~105 mm): afasta os dois, metade cada\n"),
("                var coxa = ossoPerna[fora * 3]; var peFora = fora == 0 ? pL : pR; var peOutro = fora == 0 ? pR : pL;\n"
 "                var sai = peFora - peOutro; sai -= board.transform.up * Vector3.Dot(sai, board.transform.up);   // para o lado, no plano do shape\n"
 "                if (sai.sqrMagnitude < 1e-8f) sai = (fora == 0 ? -1f : 1f) * board.transform.right;\n"
 "                var quadrilPe = peFora - coxa.position; float L = Mathf.Max(0.3f, quadrilPe.magnitude);\n"
 "                var eixo = Vector3.Cross(quadrilPe, sai.normalized); if (eixo.sqrMagnitude < 1e-8f) return;\n"
 "                float ang = Mathf.Min(10f, (pesDistMin - d + 0.002f) / L * Mathf.Rad2Deg);\n"
 "                coxa.rotation = Quaternion.AngleAxis(ang, eixo.normalized) * coxa.rotation; PesAfastados++;\n",
 "                for (int q = 0; q < (ambos ? 2 : 1); q++)\n"
 "                {\n"
 "                    int lado = ambos ? q : fora;\n"
 "                    var coxa = ossoPerna[lado * 3]; var peFora = lado == 0 ? pL : pR; var peOutro = lado == 0 ? pR : pL;\n"
 "                    var sai = peFora - peOutro; sai -= board.transform.up * Vector3.Dot(sai, board.transform.up);   // para o lado, no plano do shape\n"
 "                    if (sai.sqrMagnitude < 1e-8f) sai = (lado == 0 ? -1f : 1f) * board.transform.right;\n"
 "                    var quadrilPe = peFora - coxa.position; float L = Mathf.Max(0.3f, quadrilPe.magnitude);\n"
 "                    var eixo = Vector3.Cross(quadrilPe, sai.normalized); if (eixo.sqrMagnitude < 1e-8f) return;\n"
 "                    float ang = Mathf.Min(10f, (pesDistMin - d + 0.002f) * (ambos ? 0.5f : 1f) / L * Mathf.Rad2Deg);\n"
 "                    coxa.rotation = Quaternion.AngleAxis(ang, eixo.normalized) * coxa.rotation; PesAfastados++;\n"
 "                }\n"),
]
tr.append(("            if (chao && !soCapsula) AssentarDepoisDoMove();",
           "            if ((chao && !soCapsula) || noAr) AssentarDepoisDoMove();                         // P01 V3: no ar também (quina do topo)"))
for a, b in tr:
    a = a.replace("\n", "\r\n"); b = b.replace("\n", "\r\n")
    if t.count(a) != 1: sys.exit(f"ERRO: {t.count(a)}x {a[:80]!r}")
    t = t.replace(a, b)
open(F, "w", encoding="utf-8", newline="").write(t); print("ok Skate.cs (v3 pés)")

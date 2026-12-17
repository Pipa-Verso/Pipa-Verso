# -*- coding: utf-8 -*-
"""P04 FIX15 (25/11 18:50): SOLA DOS MORADORES. Registro reg_moradores.csv: Morador da cidade 41 andando a 131 m da câmera, pé −18 mm (mín −35)
com correcaoMalha = 0 (a medida na malha do FIX10 só roda até 30 m); Morador da cidade 04 parado a 57 m, +131 mm (fora do teto −3 cm da correção).
Correção: a medida da sola na malha roda até 150 m (a cada 0,4 s até 30 m, 1,0 s além) e a correção vai de −15 a +8 cm."""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
T = [
 ("            if ((anim.transform.position - cam.transform.position).sqrMagnitude > 30f * 30f) return;",
  "            float d2 = (anim.transform.position - cam.transform.position).sqrMagnitude; if (d2 > 150f * 150f) return;   // P04 FIX15: até 150 m (era 30)" + NL +
  "            if (d2 > 30f * 30f) proxMalha = Time.time + 1.0f;   // P04 FIX15: longe, a cada 1 s"),
 ("correcaoMalha = Mathf.Clamp(correcaoMalha - (res - 0.0005f), -0.03f, 0.05f);",
  "correcaoMalha = Mathf.Clamp(correcaoMalha - (res - 0.0005f), -0.15f, 0.08f);   // P04 FIX15: Morador 04 +131 mm"),
 ("            if (Mathf.Abs(res) > 0.10f) return;   // escada/degrau/pulo: não é a sola",
  "            if (res < -0.10f || res > 0.20f) return;   // escada/degrau/pulo: não é a sola (P04 FIX15: flutuando até 20 cm entra)"),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX15" in t: print("ja aplicado"); return 0
    for a, b in T:
        if t.count(a) != 1: print("FALHA ancora", t.count(a), a[:60]); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())

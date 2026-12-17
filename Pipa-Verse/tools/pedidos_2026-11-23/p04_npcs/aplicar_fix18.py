# -*- coding: utf-8 -*-
"""P04 FIX18 (25/11 19:10): MORADOR SENTADO DESLIZA AO LEVANTAR. Registro reg_vila.csv: ele só se move (0,31–0,75 m/s) no clipe "levantar" —
o Morador leva o corpo do assento até a borda da frente (seatOffset 0 -> recuo) DURANTE o clipe, sem passo. Agora: levanta no lugar (o corpo
fica no assento durante o "levantar") e depois ANDA até a borda (fase "afastar": clipe "andar", 0,9 m/s), então fica "de_pe"."""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Morador.cs"
T = [
 ("                seatOffset = Mathf.Max(STAND, RecuoEmPe()) * Tri.Smooth(Mathf.Min(1f, seatT / Mathf.Max(0.1f, d * 0.8f)));   // P04 FIX3",
  "                seatOffset = 0f;   // P04 FIX18: levanta NO LUGAR (era levado à borda durante o clipe, sem passo: deslize 0,3–0,75 m/s)"),
 ("                if (seatT >= d) { seatPhase = \"de_pe\"; seatT = 0f; seatNext = 6f + Random.value * 6f; }",
  "                if (seatT >= d) { seatPhase = \"afastar\"; seatT = 0f; }   // P04 FIX18" + NL +
  "            }" + NL +
  "            else if (seatPhase == \"afastar\")   // P04 FIX18: anda (clipe andar) do assento até a borda da frente" + NL +
  "            {" + NL +
  "                m.Tocar(\"andar\", 0.15f);" + NL +
  "                float alvo = Mathf.Max(STAND, RecuoEmPe()); seatOffset = Mathf.MoveTowards(seatOffset, alvo, 0.9f * dt);" + NL +
  "                if (seatOffset >= alvo - 1e-3f) { seatPhase = \"de_pe\"; seatT = 0f; seatNext = 6f + Random.value * 6f; }"),
 ("seatPhase == \"de_pe\" ? 0f :", "seatPhase == \"de_pe\" || seatPhase == \"afastar\" ? 0f :"),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX18" in t: print("ja aplicado"); return 0
    for a, b in T:
        if t.count(a) != 1: print("FALHA ancora", t.count(a), a[:60]); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())

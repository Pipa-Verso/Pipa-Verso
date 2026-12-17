# -*- coding: utf-8 -*-
"""P04 FIX14 (25/11 18:40): VENDEDOR DA REELO BIKES +810 mm. Registro (reg_loja.csv): pé no ar a 0,97 m com o Piso a 0,16 m e ajuste = +0,90 m.
Causa: PesNoChaoNpc.ChaoSemMovel lança o raio do chão de 1,2 m ACIMA do osso do pé; atrás do balcão o 1º colisor é o TAMPO do balcão (~1 m) e
o corpo sobe até ele. Agora o raio parte de 0,6 m acima do pé (degraus/rampas continuam achados; balcão/mesa por cima do pé não)."""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
A = "            var de = p + Vector3.up * 1.2f; float falta = 61.2f;"
B = "            var de = p + Vector3.up * 0.6f; float falta = 60.6f;   // P04 FIX14: de 1,2 m achava o tampo do balcão (vendedor Reelo Bikes +810 mm)"
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX14" in t: print("ja aplicado"); return 0
    if t.count(A) != 1: print("FALHA ancora", t.count(A)); return 1
    t = t.replace(A, B); os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())

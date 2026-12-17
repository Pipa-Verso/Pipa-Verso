# -*- coding: utf-8 -*-
"""P04 FIX17 (25/11 19:10): BANCO. Registro reg_banco2.csv (Moço com o cachorro, 25 s sentado no Banco_passeio_012, assento a 0,60 m): elevação
= 0 o tempo todo (quadril 0,61 m, raiz 0,12 m) — o AssentoNpc só aplica a solução PROVADA na malha (vale = Medido && Dentro == 0 && bumbum
−2…+8 mm); sem ela fica 0 e o corpo afunda no assento (218 vértices, pelve −351 mm). Correção: sem solução provada, sentado usa a estimativa
pelos ossos (Provisoria: quadril a QUADRIL_SOBRE_ASSENTO × perna acima do tampo), e a medida na malha a substitui quando provar."""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Mundo/AssentoNpc.cs"
A = "            float alvoS = vale ? subidaMed : 0f, alvoF = vale ? frenteMed : 0f;"
B = "            float alvoS = vale ? subidaMed : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : 0f;   // P04 FIX17: sem prova, a estimativa dos ossos (era 0: afundava)"
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX17" in t: print("ja aplicado"); return 0
    if t.count(A) != 1: print("FALHA ancora", t.count(A)); return 1
    t = t.replace(A, B); os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())
